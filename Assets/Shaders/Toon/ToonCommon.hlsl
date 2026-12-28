#ifndef ELDREN_TOON_COMMON_INCLUDED
#define ELDREN_TOON_COMMON_INCLUDED

// Código comum a ToonStylized e ToonAnimeCharacter: propriedades, iluminação em faixas,
// contorno, sombra e profundidade. TOON_CHARACTER liga os campos de rosto e cabelo.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "MainLightToon.hlsl"

TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
TEXTURE2D(_RampTex);        SAMPLER(sampler_RampTex);
TEXTURE2D(_EmissionMap);    SAMPLER(sampler_EmissionMap);
#if defined(TOON_CHARACTER)
TEXTURE2D(_FaceShadowMap);  SAMPLER(sampler_FaceShadowMap);
#endif

// Globais escritos pelo SkyRegionController; ficam fora do CBUFFER do material
half4 _GlobalToonShadowTint;
half _GlobalToonShadowInfluence;

// O bloco precisa ser igual em todos os passes para o SRP Batcher funcionar
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _EnvironmentMode;

    half _ShadowThreshold;
    half _ShadowSmoothness;
    half _MidBandThreshold;
    half _MidBandStrength;

    half4 _ShadowTint;
    half _UseGlobalShadowTint;
    half _AmbientStrength;

    half _EnableSpecular;
    half4 _SpecularColor;
    half _SpecularSize;
    half _SpecularSmoothness;
    half _SpecularIntensity;

    half4 _RimColor;
    half _RimPower;
    half _RimThreshold;
    half _RimSmoothness;
    half _RimIntensity;
    half _RimLightAligned;

    half4 _EmissionColor;
    half _EmissionIntensity;

    half _EnableOutline;
    half4 _OutlineColor;
    float _OutlineWidth;
    float _OutlineDistanceFadeStart;
    float _OutlineDistanceFadeEnd;
    half _UseSmoothNormals;

#if defined(TOON_CHARACTER)
    float4 _FaceForwardWS;
    float4 _FaceRightWS;
    float4 _HeadUpWS;
    half _FaceShadowSmoothness;
    float _FaceShadowOffset;

    half4 _HaloColor;
    half _HaloIntensity;
    half _HaloHeight;
    half _HaloWidth;
    half _HaloSmoothness;
    half _HaloViewFollow;
#endif
CBUFFER_END

struct ToonAttributes
{
    float4 positionOS     : POSITION;
    float3 normalOS       : NORMAL;
    float2 uv             : TEXCOORD0;
    float3 smoothNormalOS : TEXCOORD3; // normais suavizadas opcionais (UV3)
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct ToonVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    half   fogFactor  : TEXCOORD3;
    half   fadeAlpha  : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

void ToonClip(float2 uv)
{
#if defined(_ALPHATEST_ON)
    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
#endif
}

ToonVaryings ToonBaseVertex(ToonAttributes input)
{
    ToonVaryings output = (ToonVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
}

// ---------------------------------------------------------------------------
// Iluminação
// ---------------------------------------------------------------------------

// 0 = sombra, 1 = luz plena. Duas faixas com _MidBandStrength = 0, três acima disso.
half ToonRamp(half NdotL, half shadowAtten)
{
#if defined(_USE_RAMP_TEX)
    half u = saturate(NdotL * 0.5h + 0.5h) * shadowAtten;
    return SAMPLE_TEXTURE2D(_RampTex, sampler_RampTex, float2(u, 0.5)).r;
#else
    half baseBand = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, NdotL);
    half midBand = smoothstep(_MidBandThreshold - _ShadowSmoothness, _MidBandThreshold + _ShadowSmoothness, NdotL);
    return lerp(baseBand, midBand, _MidBandStrength) * shadowAtten;
#endif
}

#if defined(TOON_CHARACTER)
float3 SafeAxis(float3 fromScript, float3 fallbackOS)
{
    // Sem o FaceLightDirection.cs o vetor vale zero: usa os eixos do próprio objeto
    return dot(fromScript, fromScript) > 0.01 ? normalize(fromScript) : TransformObjectToWorldDir(fallbackOS);
}

// Sombra do rosto pelo mapa: cada pixel guarda até que ângulo da luz (0 = frente, 1 = trás)
// ele continua iluminado, com a luz do lado direito do personagem (U cresce para a direita dele).
// Com a luz do lado esquerdo o mapa é lido espelhado.
half FaceRamp(float2 uv, float3 lightDir, half shadowAtten)
{
    float front = dot(SafeAxis(_FaceForwardWS.xyz, float3(0, 0, 1)), lightDir);
    float side = dot(SafeAxis(_FaceRightWS.xyz, float3(1, 0, 0)), lightDir);
    float angle = abs(atan2(side, front + 1e-5)) * INV_PI;
    uv.x = side >= 0 ? uv.x : 1 - uv.x;
    half litUntil = SAMPLE_TEXTURE2D(_FaceShadowMap, sampler_FaceShadowMap, uv).r;
    return smoothstep(angle - _FaceShadowSmoothness, angle + _FaceShadowSmoothness, litUntil) * shadowAtten;
}

// Arco de brilho no cabelo: faixa em torno do topo da cabeça que sobe e desce um pouco com a câmera
half HairHalo(float3 normalWS, float3 viewDirWS)
{
    float3 up = SafeAxis(_HeadUpWS.xyz, float3(0, 1, 0));
    half NdotV = dot(normalWS, viewDirWS);
    // O termo de NdotV faz as pontas caírem, formando o arco
    half center = _HaloHeight + dot(viewDirWS, up) * _HaloViewFollow - (1.0h - NdotV) * 0.6h;
    half band = 1.0h - smoothstep(_HaloWidth - _HaloSmoothness, _HaloWidth + _HaloSmoothness, abs(dot(normalWS, up) - center));
    // Só a parte virada para a câmera brilha, por isso é um arco e não um anel
    half facing = smoothstep(0.45h, 0.75h, NdotV);
    return band * facing;
}
#endif

half4 ToonForwardFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
#if defined(_ALPHATEST_ON)
    clip(albedo.a - _Cutoff);
#endif

    float3 normalWS = normalize(input.normalWS);
    float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half characterMode = 1.0h - saturate(_EnvironmentMode);

    // Cor da sombra: a do material misturada com a da região
    half3 shadowTint = lerp(_ShadowTint.rgb, _GlobalToonShadowTint.rgb, _UseGlobalShadowTint * saturate(_GlobalToonShadowInfluence));

    // 1. Luz principal
    float3 lightDir, lightColor;
    float shadowAtten;
#if defined(TOON_CHARACTER) && defined(_PART_FACE)
    // Lê a sombra um pouco à frente, na direção da luz: cabelo e nariz não recortam o rosto,
    // mas uma casa ou árvore ainda o escurece
    MainLightToon_float(input.positionWS + _MainLightPosition.xyz * _FaceShadowOffset, lightDir, lightColor, shadowAtten);
    half ramp = FaceRamp(input.uv, lightDir, shadowAtten);
#else
    MainLightToon_float(input.positionWS, lightDir, lightColor, shadowAtten);
    half ramp = ToonRamp(dot(normalWS, lightDir), shadowAtten);
#endif
    half NdotL = dot(normalWS, lightDir);
    lightColor = LimitToOne(lightColor);
    half3 lighting = lightColor * lerp(shadowTint, half3(1, 1, 1), ramp);

    // 2. Ambiente (Trilight)
    lighting = LimitToOne(lighting + SampleSH(normalWS) * _AmbientStrength);

    // SSAO puxa os cantos para a cor da sombra, não para o preto (vale 1 quando desligado)
    half occlusion = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS), false).indirectAmbientOcclusion;
    lighting *= lerp(shadowTint, half3(1, 1, 1), occlusion);

    // 3. Luzes adicionais (Forward e Forward+)
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

    half3 extra = 0;
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light addLight = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
        half addRamp = smoothstep(-0.05h, 0.15h, dot(normalWS, addLight.direction));
        extra += addLight.color * (addRamp * addLight.distanceAttenuation * addLight.shadowAttenuation);
    LIGHT_LOOP_END
    // Preenche só o que falta até 1: o lampião aquece a sombra e nunca escurece nem estoura
    lighting += saturate(extra) * (1.0h - lighting);
#endif

    half3 color = albedo.rgb * lighting;

    // 4. Especular em faixa nítida, só no modo personagem
    half NdotH = saturate(dot(normalWS, normalize(lightDir + viewDirWS)));
    half spec = smoothstep(_SpecularSize - _SpecularSmoothness, _SpecularSize + _SpecularSmoothness, NdotH);
    color += _SpecularColor.rgb * lightColor * (spec * _SpecularIntensity * ramp * characterMode * _EnableSpecular);

#if defined(TOON_CHARACTER) && defined(_PART_HAIR)
    color += _HaloColor.rgb * lightColor * (HairHalo(normalWS, viewDirWS) * _HaloIntensity * lerp(0.25h, 1.0h, ramp));
#endif

    // 5. Rim filtrado pelo lado iluminado
    half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
    half litSide = lerp(1.0h, saturate(NdotL), _RimLightAligned);
    half rim = smoothstep(_RimThreshold - _RimSmoothness, _RimThreshold + _RimSmoothness, fresnel * litSide);
    color += _RimColor.rgb * (rim * _RimIntensity * lerp(0.35h, 1.0h, characterMode) * shadowAtten);

    // 6. Emissão HDR
    color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb * _EmissionIntensity;

    return half4(MixFog(color, input.fogFactor), albedo.a);
}

// ---------------------------------------------------------------------------
// Contorno (inverted hull). Largura em metros, igual em objetos de qualquer escala.
// ---------------------------------------------------------------------------
ToonVaryings ToonOutlineVertex(ToonAttributes input)
{
    ToonVaryings output = ToonBaseVertex(input);

    float dist = distance(output.positionWS, _WorldSpaceCameraPos);
    float fade = 1.0 - smoothstep(_OutlineDistanceFadeStart, max(_OutlineDistanceFadeStart + 0.1, _OutlineDistanceFadeEnd), dist);
    fade *= _EnableOutline;
    if (fade < 0.05)
    {
        output.positionCS = float4(2, 2, 2, 1); // fora da tela: o triângulo é descartado
        return output;
    }

    // shortcut: a normal suavizada em UV3 não acompanha os ossos; em malha com skin, gravar em espaço tangente
    float3 normalWS = (_UseSmoothNormals > 0.5 && dot(input.smoothNormalOS, input.smoothNormalOS) > 0.001)
        ? TransformObjectToWorldNormal(input.smoothNormalOS)
        : normalize(output.normalWS);

    // Engrossa um pouco com a distância para a linha não sumir antes do fade
    float width = _OutlineWidth * fade * lerp(1.0, 0.35, saturate(_EnvironmentMode)) * clamp(dist * 0.12, 0.65, 2.2);
    output.positionCS = TransformWorldToHClip(output.positionWS + normalWS * width);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
}

half4 ToonOutlineFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ToonClip(input.uv);
    return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1.0h);
}

// ---------------------------------------------------------------------------
// Sombra, profundidade e normais (as normais alimentam o SSAO do projeto)
// ---------------------------------------------------------------------------
float3 _LightDirection;
float3 _LightPosition;

ToonVaryings ToonShadowVertex(ToonAttributes input)
{
    ToonVaryings output = ToonBaseVertex(input);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDir = normalize(_LightPosition - output.positionWS);
#else
    float3 lightDir = _LightDirection;
#endif
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, lightDir)));
    return output;
}

half4 ToonShadowFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ToonClip(input.uv);
    return 0;
}

half ToonDepthFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ToonClip(input.uv);
    return input.positionCS.z;
}

half4 ToonDepthNormalsFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ToonClip(input.uv);
    return half4(NormalizeNormalPerPixel(input.normalWS), 0);
}

#endif

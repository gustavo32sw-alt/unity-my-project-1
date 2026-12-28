Shader "Eldren/VFX/VFX_HexShield"
{
    Properties
    {
        [Header(Cores HDR do Escudo)]
        [HDR] _ShieldColor ("Cor Principal (Azul-Gelo)", Color) = (0.49, 0.83, 0.99, 1)
        [HDR] _RimColor ("Cor Borda Fresnel (Ciano)", Color) = (0.22, 0.74, 0.97, 1)
        _CenterAlpha ("Transparencia do Centro", Range(0.0, 0.4)) = 0.04

        [Header(Fresnel e Grade Hexagonal)]
        _FresnelPower ("Potencia Fresnel", Range(0.5, 8.0)) = 2.6
        _HexTex ("Textura Hexagonal (Opcional)", 2D) = "white" {}
        [Toggle] _UseHexTexture ("Usar Textura Hexagonal", Float) = 1
        _HexScale ("Escala Hexagonal", Range(1.0, 30.0)) = 9.0
        _HexLineWidth ("Espessura Linha Hex", Range(0.01, 0.2)) = 0.06
        _PulseSpeed ("Velocidade Pulso", Range(0.0, 6.0)) = 2.0

        [Header(Intersecao e Fade)]
        _DepthFadeDistance ("Fade de Intersecao (Depth)", Range(0.05, 2.0)) = 0.45
        _EdgeFade ("Fade na Borda Inferior", Range(0.0, 1.0)) = 0.25
        _AlphaMultiplier ("Opacidade Global", Range(0.0, 2.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            Name "HexShield"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_HexTex);
            SAMPLER(sampler_HexTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _HexTex_ST;
                half4  _ShieldColor;
                half4  _RimColor;
                half   _CenterAlpha;
                half   _FresnelPower;
                half   _UseHexTexture;
                float  _HexScale;
                half   _HexLineWidth;
                float  _PulseSpeed;
                float  _DepthFadeDistance;
                half   _EdgeFade;
                half   _AlphaMultiplier;
            CBUFFER_END

            // Grade hexagonal procedural leve (sem loops)
            half ProceduralHexGrid(float2 uv)
            {
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(abs(uv), r) - h;
                float2 b = fmod(abs(uv - h), r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float distToEdge = 0.5 - max(abs(gv.x), dot(abs(gv), normalize(r)));
                return 1.0h - smoothstep(0.0h, _HexLineWidth, (half)distToEdge);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _HexTex);
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Fresnel: centro quase transparente, bordas brilhantes
                half fresnel = pow(1.0h - abs((half)dot(normalWS, viewDirWS)), _FresnelPower);

                // Grade hexagonal (textura ou procedural)
                half hexPattern = _UseHexTexture > 0.5h
                    ? SAMPLE_TEXTURE2D(_HexTex, sampler_HexTex, input.uv * _HexScale).r
                    : ProceduralHexGrid(input.uv * _HexScale);

                // Pulso de energia suave percorrendo o escudo
                half wave = 0.78h + 0.22h * (half)sin(_Time.y * _PulseSpeed + input.uv.y * 8.0);

                // Intersecao suave com o chao / objetos via Depth Texture
                float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(sceneRawDepth, _ZBufferParams);
                float fragEyeDepth = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float depthDiff = max(0.0, sceneEyeDepth - fragEyeDepth);
                half intersectionGlow = 1.0h - saturate((half)(depthDiff / max(0.01, _DepthFadeDistance)));

                // Fade na borda inferior da semiesfera (UV.y perto de 0)
                half bottomFade = smoothstep(0.0h, max(0.01h, _EdgeFade), (half)input.uv.y);

                half gridVis = hexPattern * (0.35h + 0.65h * fresnel + 0.65h * intersectionGlow);
                half alpha = (_CenterAlpha + fresnel * 0.75h + gridVis * 0.65h + intersectionGlow * 0.55h) * wave * bottomFade * _AlphaMultiplier * input.color.a;

                half3 col = lerp(_ShieldColor.rgb, _RimColor.rgb, saturate(fresnel + intersectionGlow * 0.5h));
                col *= (0.85h + hexPattern * 0.75h) * input.color.rgb;

                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }

    Fallback Off
}

Shader "Eldren/VFX/VFX_AnimeStylized"
{
    Properties
    {
        [Header(Blending e Face)]
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend (SrcAlpha)", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dest Blend (One = Additive / OneMinusSrcAlpha = Alpha)", Float) = 1

        [Header(Texturas e Rolagem UV)]
        _MainTex ("Textura Principal (Branco no Preto)", 2D) = "white" {}
        _NoiseTex ("Textura de Ruido (Dissolve)", 2D) = "white" {}
        _ScrollSpeed ("Velocidade Scroll UV (XY)", Vector) = (0, 0, 0, 0)
        _NoiseScroll ("Velocidade Ruido (XY)", Vector) = (0.1, 0.1, 0, 0)

        [Header(Cor HDR e Dissolve Nitido)]
        [HDR] _HDRTint ("Cor HDR (Aciona Bloom)", Color) = (0.22, 0.74, 0.97, 1)
        _Dissolve ("Dissolve Manual (0 a 1)", Range(0.0, 1.0)) = 0.0
        _DissolveSoftness ("Suavidade Borda (Smoothstep)", Range(0.005, 0.25)) = 0.04
        [HDR] _EdgeColor ("Cor da Borda de Dissolve", Color) = (1.5, 1.35, 0.95, 1)
        _EdgeWidth ("Largura Borda de Dissolve", Range(0.0, 0.25)) = 0.06
        [Toggle] _UseVertexAlphaAsDissolve ("Usar Alpha do VertexColor como Dissolve", Float) = 1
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

        Blend [_SrcBlend] [_DstBlend]
        Cull Off
        ZWrite Off

        Pass
        {
            Name "AnimeVFX"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uvMain     : TEXCOORD0;
                float2 uvNoise    : TEXCOORD1;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _NoiseTex_ST;
                float4 _ScrollSpeed;
                float4 _NoiseScroll;
                half4  _HDRTint;
                half   _Dissolve;
                half   _DissolveSoftness;
                half4  _EdgeColor;
                half   _EdgeWidth;
                half   _UseVertexAlphaAsDissolve;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.uvMain = TRANSFORM_TEX(input.uv, _MainTex) + _ScrollSpeed.xy * _Time.y;
                output.uvNoise = TRANSFORM_TEX(input.uv, _NoiseTex) + _NoiseScroll.xy * _Time.y;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 mainSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uvMain);
                half noiseVal = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.uvNoise).r;

                // Mascara baseada na luminancia da textura branco-sobre-preto + alfa
                half shapeMask = max(mainSample.r, mainSample.a) * mainSample.a;

                // Se ativado, o Alpha de Color over Lifetime (1 -> 0) controla o dissolve (0 -> 1)
                half dissolveAmt = _UseVertexAlphaAsDissolve > 0.5h
                    ? saturate(_Dissolve + (1.0h - input.color.a))
                    : _Dissolve;

                half dissolveCut = smoothstep(dissolveAmt - _DissolveSoftness, dissolveAmt + _DissolveSoftness, noiseVal);
                half edgeMask = smoothstep(dissolveAmt - _DissolveSoftness, dissolveAmt + _DissolveSoftness, noiseVal + _EdgeWidth) - dissolveCut;

                half3 baseRGB = mainSample.rgb * _HDRTint.rgb * input.color.rgb;
                half3 finalRGB = baseRGB + _EdgeColor.rgb * saturate(edgeMask);

                half finalAlpha = shapeMask * dissolveCut * _HDRTint.a;
                if (_UseVertexAlphaAsDissolve <= 0.5h)
                    finalAlpha *= input.color.a;

                return half4(finalRGB, saturate(finalAlpha));
            }
            ENDHLSL
        }
    }

    Fallback Off
}

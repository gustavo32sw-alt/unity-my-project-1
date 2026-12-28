Shader "Eldren/Environment/ToonStylizedGrass"
{
    Properties
    {
        [Header(Base Surface and Gradient)]
        [MainTexture] _BaseMap ("Grass Blade Map (RGBA)", 2D) = "white" {}
        _RootColor ("Root Color (UV.y = 0)", Color) = (0.18, 0.34, 0.14, 1)
        _TipColor ("Tip Color (UV.y = 1)", Color) = (0.56, 0.78, 0.28, 1)
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.4

        [Header(Cel Shading)]
        _ShadowTint ("Shadow Tint (Cool)", Color) = (0.42, 0.50, 0.65, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-1.0, 1.0)) = 0.05
        _ShadowSmoothness ("Shadow Smoothness", Range(0.001, 0.5)) = 0.08

        [Header(Wind Waves)]
        _WindWaveStrength ("Wave Strength", Range(0.0, 1.5)) = 0.32
        _WindWaveSpeed ("Wave Speed", Range(0.0, 6.0)) = 2.0
        _WindWaveFrequency ("Wave Frequency", Range(0.05, 2.0)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off

        // No ShadowCaster pass intentionally for high-density grass performance
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../Toon/MainLightToon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // Global wind uniforms set by GlobalWindController.cs (outside UnityPerMaterial for SRP Batcher)
            float4 _GlobalWindDirection;
            float _GlobalWindSpeed;
            float _GlobalWindStrength;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _RootColor;
                half4 _TipColor;
                half _Cutoff;

                half4 _ShadowTint;
                half _ShadowThreshold;
                half _ShadowSmoothness;

                float _WindWaveStrength;
                float _WindWaveSpeed;
                float _WindWaveFrequency;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  bladeHeight: TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);

                float2 windDirXZ = _GlobalWindDirection.xz;
                float dirLenSq = dot(windDirXZ, windDirXZ);
                windDirXZ = dirLenSq > 0.0001 ? windDirXZ * rsqrt(dirLenSq) : float2(1.0, 0.0);

                float globalStrength = max(0.0, _GlobalWindStrength);
                float globalSpeed = max(0.0, _GlobalWindSpeed);

                // Keep base anchored at UV.y = 0 using pow(UV.y, 2)
                float heightFactor = saturate(input.uv.y);
                float bendMask = heightFactor * heightFactor;

                float wavePhase = dot(positionWS.xz, windDirXZ * _WindWaveFrequency) - _Time.y * _WindWaveSpeed * globalSpeed;
                float wave = sin(wavePhase) * 0.65 + sin(wavePhase * 2.1 + positionWS.x * 0.4) * 0.35;

                float displacement = wave * _WindWaveStrength * globalStrength * bendMask;
                positionWS.xz += windDirXZ * displacement;
                // Slight vertical dip when bending forward for natural arc
                positionWS.y -= abs(displacement) * 0.25;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.bladeHeight = heightFactor;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 texSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(texSample.a - _Cutoff);

                half3 gradientColor = lerp(_RootColor.rgb, _TipColor.rgb, (half)input.bladeHeight);
                half3 albedo = texSample.rgb * gradientColor;

                // Force upward normal (0, 1, 0) so grass blends seamlessly with terrain
                const float3 upNormalWS = float3(0.0, 1.0, 0.0);
                float3 lightDir, lightColor;
                float shadowAtten;
                MainLightToon_float(input.positionWS, lightDir, lightColor, shadowAtten);
                lightColor = LimitToOne(lightColor);

                half NdotL = dot(upNormalWS, lightDir);
                half celRamp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, NdotL);
                half shadowFactor = celRamp * shadowAtten;

                half3 litColor = lightColor;
                half3 shadowColor = _ShadowTint.rgb * lightColor;
                half3 ambient = SampleSH(upNormalWS) * 0.2h; // mesma força dos materiais toon

                half3 finalColor = albedo * LimitToOne(lerp(shadowColor, litColor, shadowFactor) + ambient);
                finalColor = MixFog(finalColor, input.fogFactor);

                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

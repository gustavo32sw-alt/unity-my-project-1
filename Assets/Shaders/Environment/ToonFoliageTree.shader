Shader "Eldren/Environment/ToonFoliageTree"
{
    Properties
    {
        [Header(Base Surface)]
        [MainTexture] _BaseMap ("Base Map (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        [Header(Cel Shading)]
        _ShadowTint ("Shadow Tint (Cool)", Color) = (0.45, 0.52, 0.68, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-1.0, 1.0)) = 0.1
        _ShadowSmoothness ("Shadow Smoothness", Range(0.001, 0.5)) = 0.05

        [Header(Wind Sway Layer 1 Trunk and Canopy)]
        _WindSwayStrength ("Sway Strength", Range(0.0, 2.0)) = 0.25
        _WindSwaySpeed ("Sway Speed", Range(0.0, 5.0)) = 1.2
        _WindSwayHeightPower ("Height Influence Power", Range(0.5, 3.0)) = 1.25

        [Header(Wind Flutter Layer 2 Foliage Tips)]
        _WindFlutterStrength ("Flutter Strength (Vertex Color R)", Range(0.0, 1.0)) = 0.14
        _WindFlutterSpeed ("Flutter Speed", Range(0.0, 12.0)) = 4.5
        _WindFlutterFrequency ("Flutter Spatial Frequency", Range(0.1, 5.0)) = 1.8
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_BaseMap);
    SAMPLER(sampler_BaseMap);

    // Global wind uniforms set by GlobalWindController.cs (outside UnityPerMaterial for SRP Batcher)
    float4 _GlobalWindDirection;
    float _GlobalWindSpeed;
    float _GlobalWindStrength;

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        half _Cutoff;

        half4 _ShadowTint;
        half _ShadowThreshold;
        half _ShadowSmoothness;

        float _WindSwayStrength;
        float _WindSwaySpeed;
        float _WindSwayHeightPower;

        float _WindFlutterStrength;
        float _WindFlutterSpeed;
        float _WindFlutterFrequency;
    CBUFFER_END

    // Shared 2-layer wind displacement in World Space converted back to Object Space
    float3 ApplyTreeWindOS(float3 positionOS, half vertexColorR)
    {
        float3 positionWS = TransformObjectToWorld(positionOS);
        float3 objectOriginWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));

        float2 windDirXZ = _GlobalWindDirection.xz;
        float dirLenSq = dot(windDirXZ, windDirXZ);
        windDirXZ = dirLenSq > 0.0001 ? windDirXZ * rsqrt(dirLenSq) : float2(1.0, 0.0);

        float globalStrength = max(0.0, _GlobalWindStrength);
        float globalSpeed = max(0.0, _GlobalWindSpeed);

        // Layer 1: Slow trunk/canopy sway anchored at local Y <= 0
        float heightMask = pow(max(0.0, positionOS.y), _WindSwayHeightPower);
        float swayPhase = _Time.y * _WindSwaySpeed * globalSpeed + dot(objectOriginWS.xz, float2(0.37, 0.71));
        float swayWave = sin(swayPhase) * 0.65 + sin(swayPhase * 1.7 + 1.1) * 0.35;
        float swayAmount = swayWave * _WindSwayStrength * globalStrength * heightMask;

        positionWS.xz += windDirXZ * swayAmount;

        // Layer 2: Fast tip flutter driven by Vertex Color R channel
        float flutterPhase = _Time.y * _WindFlutterSpeed * globalSpeed + dot(positionWS.xyz, float3(_WindFlutterFrequency, _WindFlutterFrequency * 0.7, _WindFlutterFrequency));
        float3 flutterOffset = float3(
            sin(flutterPhase) * windDirXZ.x,
            cos(flutterPhase * 1.3) * 0.35,
            sin(flutterPhase + 0.8) * windDirXZ.y
        );
        positionWS += flutterOffset * (_WindFlutterStrength * globalStrength * (float)vertexColorR);

        return TransformWorldToObject(positionWS);
    }
    ENDHLSL

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off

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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../Toon/MainLightToon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fogFactor    : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 displacedOS = ApplyTreeWindOS(input.positionOS.xyz, input.color.r);
                VertexPositionInputs posInputs = GetVertexPositionInputs(displacedOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(texColor.a - _Cutoff);

                // A normal não vira no verso da folha: a copa sombreia como um volume só
                float3 normalWS = normalize(input.normalWS);
                float3 lightDir, lightColor;
                float shadowAtten;
                MainLightToon_float(input.positionWS, lightDir, lightColor, shadowAtten);
                lightColor = LimitToOne(lightColor);

                half NdotL = dot(normalWS, lightDir);
                half celRamp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, NdotL);
                half shadowFactor = celRamp * shadowAtten;

                half3 litColor = lightColor;
                half3 shadowColor = _ShadowTint.rgb * lightColor;
                half3 ambient = SampleSH(normalWS) * 0.2h; // mesma força dos materiais toon

                half3 finalColor = texColor.rgb * LimitToOne(lerp(shadowColor, litColor, shadowFactor) + ambient);
                finalColor = MixFog(finalColor, input.fogFactor);

                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vertShadow(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 displacedOS = ApplyTreeWindOS(input.positionOS.xyz, input.color.r);
                float3 positionWS = TransformObjectToWorld(displacedOS);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 fragShadow(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vertDepth(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 displacedOS = ApplyTreeWindOS(input.positionOS.xyz, input.color.r);
                output.positionCS = TransformObjectToHClip(displacedOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half fragDepth(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Off

            // Normais para o SSAO do projeto
            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vertDepth(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 displacedOS = ApplyTreeWindOS(input.positionOS.xyz, input.color.r);
                output.positionCS = TransformObjectToHClip(displacedOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 fragDepth(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

Shader "Eldren/Environment/StylizedSkybox"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor ("Zenith Color (Top)", Color) = (0.28, 0.56, 0.86, 1)
        _MidColor ("Mid Color", Color) = (0.55, 0.78, 0.94, 1)
        _HorizonColor ("Horizon Color", Color) = (0.98, 0.86, 0.66, 1)
        _GroundColor ("Ground Color (Below Horizon)", Color) = (0.45, 0.42, 0.40, 1)
        _HorizonHeight ("Horizon Offset", Range(-0.5, 0.5)) = 0.0
        _HorizonSmoothness ("Horizon Band Smoothness", Range(0.02, 1.0)) = 0.35
        _ZenithSmoothness ("Zenith Transition", Range(0.05, 1.0)) = 0.55
        _GroundSmoothness ("Ground Transition", Range(0.01, 0.5)) = 0.12

        [Header(Horizon Glow)]
        _HorizonGlowColor ("Horizon Glow Color", Color) = (1.0, 0.72, 0.42, 1)
        _HorizonGlowIntensity ("Horizon Glow Intensity", Range(0, 2)) = 0.25
        _HorizonGlowPower ("Horizon Glow Tightness", Range(1, 16)) = 5.0

        [Header(Sun or Moon)]
        [Toggle] _UseMainLight ("Follow Main Directional Light", Float) = 1
        _SunDirection ("Fallback Sun Direction", Vector) = (0.3, 0.5, 0.8, 0)
        _SunColor ("Sun Disc Color", Color) = (1.0, 0.96, 0.84, 1)
        _SunIntensity ("Sun Intensity", Range(0, 5)) = 1.6
        _SunSize ("Sun Disc Size", Range(0.005, 0.25)) = 0.045
        _SunEdgeSoftness ("Sun Cel Edge Softness", Range(0.0005, 0.05)) = 0.004
        _SunHaloColor ("Sun Halo Color", Color) = (1.0, 0.82, 0.52, 1)
        _SunHaloSize ("Sun Halo Size", Range(0.02, 0.6)) = 0.18
        _SunHaloIntensity ("Sun Halo Intensity", Range(0, 2)) = 0.55

        [Header(Stylized Clouds)]
        _CloudLitColor ("Cloud Lit Color", Color) = (1.0, 0.97, 0.92, 1)
        _CloudShadowColor ("Cloud Shadow Color", Color) = (0.64, 0.62, 0.78, 1)
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.48
        _CloudEdgeSoftness ("Cloud Cel Softness", Range(0.005, 0.25)) = 0.045
        _CloudScale ("Cloud Scale", Range(0.5, 8.0)) = 2.2
        _CloudHeight ("Cloud Dome Curvature", Range(0.05, 1.0)) = 0.28
        _CloudSpeed ("Cloud Wind Speed", Vector) = (0.015, 0.006, 0, 0)
        _CloudHorizonFade ("Cloud Horizon Fade", Range(0.01, 0.5)) = 0.15
        _CloudSunRim ("Cloud Sun Rim Strength", Range(0, 1)) = 0.35

        [Header(Stars Night and Dusk)]
        _StarsColor ("Stars Color", Color) = (0.95, 0.97, 1.0, 1)
        _StarsIntensity ("Stars Intensity", Range(0, 2)) = 0.0
        _StarsDensity ("Stars Density", Range(0.01, 0.4)) = 0.14
        _StarsScale ("Stars Scale", Range(20, 200)) = 85.0
        _StarsTwinkleSpeed ("Stars Twinkle Speed", Range(0, 5)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "StylizedSkybox"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half _HorizonHeight;
                half _HorizonSmoothness;
                half _ZenithSmoothness;
                half _GroundSmoothness;

                half4 _HorizonGlowColor;
                half _HorizonGlowIntensity;
                half _HorizonGlowPower;

                half _UseMainLight;
                float4 _SunDirection;
                half4 _SunColor;
                half _SunIntensity;
                half _SunSize;
                half _SunEdgeSoftness;
                half4 _SunHaloColor;
                half _SunHaloSize;
                half _SunHaloIntensity;

                half4 _CloudLitColor;
                half4 _CloudShadowColor;
                half _CloudCoverage;
                half _CloudEdgeSoftness;
                half _CloudScale;
                half _CloudHeight;
                float4 _CloudSpeed;
                half _CloudHorizonFade;
                half _CloudSunRim;

                half4 _StarsColor;
                half _StarsIntensity;
                half _StarsDensity;
                half _StarsScale;
                half _StarsTwinkleSpeed;
            CBUFFER_END

            // Fast 2D hash for lightweight procedural clouds and stars
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            // Smooth 2D value noise (cheap, no loops)
            float ValueNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Lightweight 3-octave FBM unrolled for stylized painted clouds
            half StylizedCloudNoise(float2 uv)
            {
                float n = 0.0;
                n += 0.55 * ValueNoise(uv);
                uv = uv * 2.07 + float2(13.1, 7.7);
                n += 0.30 * ValueNoise(uv);
                uv = uv * 2.03 + float2(5.4, 19.2);
                n += 0.15 * ValueNoise(uv);
                return (half)n;
            }

            // Lightweight procedural star field using spherical grid
            half ComputeStars(float3 dir)
            {
                if (_StarsIntensity <= 0.001h || dir.y <= 0.01)
                    return 0.0h;

                // Octahedral-like / cylindrical-free projection above horizon
                float2 starUV = dir.xz / (dir.y + 0.55) * _StarsScale;
                float2 gridID = floor(starUV);
                float2 gridUV = frac(starUV) - 0.5;

                float2 rnd = Hash22(gridID);
                float starPresence = step(1.0 - _StarsDensity, rnd.x);

                float2 offset = (rnd - 0.5) * 0.65;
                float dist = length(gridUV - offset);
                float starShape = smoothstep(0.16, 0.02, dist) * starPresence;

                float twinkle = 0.72 + 0.28 * sin(_Time.y * _StarsTwinkleSpeed + rnd.y * 6.2831);
                half horizonMask = saturate((half)dir.y * 4.0h);

                return (half)(starShape * twinkle) * horizonMask * _StarsIntensity;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 dir = normalize(input.viewDirWS);
                half y = (half)dir.y - _HorizonHeight;

                // 1. Three-color stylized sky gradient + ground blend
                half horizonToMid = smoothstep(0.0h, max(0.02h, _HorizonSmoothness), y);
                half midToZenith = smoothstep(_HorizonSmoothness * 0.5h, max(0.05h, _HorizonSmoothness * 0.5h + _ZenithSmoothness), y);

                half3 skyColor = lerp(_HorizonColor.rgb, _MidColor.rgb, horizonToMid);
                skyColor = lerp(skyColor, _ZenithColor.rgb, midToZenith);

                // Below horizon blend
                half groundMask = smoothstep(0.0h, -max(0.01h, _GroundSmoothness), y);
                skyColor = lerp(skyColor, _GroundColor.rgb, groundMask);

                // 2. Soft horizon glow (great for dawn/dusk)
                half horizonBand = pow(saturate(1.0h - abs(y)), _HorizonGlowPower);
                skyColor += _HorizonGlowColor.rgb * (horizonBand * _HorizonGlowIntensity);

                // 3. Sun / Moon direction (URP _MainLightPosition.xyz points toward directional light)
                float3 sunDir = (_UseMainLight > 0.5h && dot(_MainLightPosition.xyz, _MainLightPosition.xyz) > 0.0001)
                    ? normalize(_MainLightPosition.xyz)
                    : normalize(_SunDirection.xyz);

                half sunDot = saturate((half)dot(dir, sunDir));
                half sunAngle = acos(clamp(sunDot, -1.0h, 1.0h));

                // Cel-shaded crisp sun disc + soft halo
                half sunDisc = 1.0h - smoothstep(_SunSize - _SunEdgeSoftness, _SunSize + _SunEdgeSoftness, sunAngle);
                half sunHalo = pow(saturate(1.0h - sunAngle / max(0.01h, _SunHaloSize)), 2.2h);

                // Mask sun below horizon smoothly
                half aboveHorizon = smoothstep(-0.08h, 0.05h, (half)dir.y);
                skyColor += _SunHaloColor.rgb * (sunHalo * _SunHaloIntensity * aboveHorizon);

                // 4. Discrete stars behind clouds
                half stars = ComputeStars(dir);
                skyColor += _StarsColor.rgb * stars;

                // Blend crisp sun disc over stars
                skyColor = lerp(skyColor, _SunColor.rgb * _SunIntensity, sunDisc * aboveHorizon);

                // 5. Stylized procedural clouds (above horizon only)
                if (dir.y > 0.005 && _CloudCoverage > 0.001h)
                {
                    float2 cloudUV = (dir.xz / (dir.y + _CloudHeight)) * _CloudScale;
                    cloudUV += _CloudSpeed.xy * _Time.y;

                    half baseNoise = StylizedCloudNoise(cloudUV);
                    // Secondary detail layer moving slightly slower for hand-painted silhouette
                    half detailNoise = ValueNoise(cloudUV * 2.3 - _CloudSpeed.xy * (_Time.y * 0.4));
                    half combinedNoise = baseNoise * 0.78h + detailNoise * 0.22h;

                    half threshold = 1.0h - _CloudCoverage;
                    half cloudMask = smoothstep(threshold - _CloudEdgeSoftness, threshold + _CloudEdgeSoftness, combinedNoise);

                    // Stylized two-tone cel shading on clouds: offset sample toward sun for lit/shadow split
                    float2 sunOffset = sunDir.xz * 0.06;
                    half shadowSample = StylizedCloudNoise(cloudUV + sunOffset);
                    half cloudLight = smoothstep(threshold - 0.08h, threshold + 0.14h, shadowSample);
                    // Combine height/sun alignment for a warm rim
                    half sunAlignment = saturate((half)dot(dir, sunDir) * 0.5h + 0.5h);
                    half litFactor = saturate(cloudLight * 0.65h + sunAlignment * _CloudSunRim);

                    half3 cloudColor = lerp(_CloudShadowColor.rgb, _CloudLitColor.rgb, litFactor);

                    // Fade clouds smoothly into the horizon so they merge with fog
                    half cloudFade = smoothstep(0.0h, _CloudHorizonFade, (half)dir.y);
                    skyColor = lerp(skyColor, cloudColor, cloudMask * cloudFade);
                }

                return half4(skyColor, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

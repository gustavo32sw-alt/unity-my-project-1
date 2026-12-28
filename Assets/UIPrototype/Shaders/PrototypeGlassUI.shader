Shader "Eldren/UIPrototype/PrototypeGlassUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Pearlescent Frosted Porcelain Glass)]
        _TopColor ("Top Multiplier", Color) = (1.05, 1.06, 1.08, 1.0)
        _BottomColor ("Bottom Multiplier", Color) = (0.87, 0.90, 0.94, 1.0)
        _SheenColor ("Diagonal Sheen", Color) = (1.0, 1.0, 1.0, 0.16)
        _WarmGlow ("Bottom Gold Rim", Color) = (0.90, 0.76, 0.46, 0.06)
        _SheenWidth ("Sheen Width", Range(0.05, 0.8)) = 0.35
        _SheenOffset ("Sheen Offset", Range(-1.0, 2.0)) = 0.42
        _NoiseStrength ("Frost Grain", Range(0.0, 0.04)) = 0.010

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                half4 color          : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _TopColor;
                half4 _BottomColor;
                half4 _SheenColor;
                half4 _WarmGlow;
                half _SheenWidth;
                half _SheenOffset;
                half _NoiseStrength;
                float4 _ClipRect;
            CBUFFER_END

            half HashGrain(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y) - 0.5h;
            }

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.worldPosition = v.vertex;
                OUT.vertex = TransformObjectToHClip(v.vertex.xyz);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.texcoord);

                half vGrad = saturate((half)IN.texcoord.y);
                half4 baseCol = IN.color * _Color;
                baseCol.rgb *= lerp(_BottomColor.rgb, _TopColor.rgb, vGrad);

                half diag = (half)(IN.texcoord.x * 0.58 + IN.texcoord.y * 0.42);
                half sheen = 1.0h - smoothstep(0.0h, _SheenWidth, abs(diag - _SheenOffset));
                baseCol.rgb += _SheenColor.rgb * (_SheenColor.a * sheen);

                half topRim = smoothstep(0.82h, 1.0h, vGrad);
                baseCol.rgb += half3(1.0h, 1.0h, 1.0h) * (0.08h * topRim);

                half botRim = smoothstep(0.22h, 0.0h, vGrad);
                baseCol.rgb += _WarmGlow.rgb * (_WarmGlow.a * botRim);

                baseCol.rgb += HashGrain(IN.vertex.xy) * _NoiseStrength;

                half4 col = half4(saturate(baseCol.rgb) * tex.rgb, saturate(baseCol.a * tex.a));

                #ifdef UNITY_UI_CLIP_RECT
                    half2 inside = step(_ClipRect.xy, IN.worldPosition.xy) * step(IN.worldPosition.xy, _ClipRect.zw);
                    col.a *= inside.x * inside.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                    clip(col.a - 0.001h);
                #endif

                return col;
            }
            ENDHLSL
        }
    }
}

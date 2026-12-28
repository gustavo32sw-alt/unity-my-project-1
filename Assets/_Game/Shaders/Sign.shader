// Texto de placa que respeita paredes; o material padrão do TextMesh desenha por cima de tudo.
Shader "Eldren/Sign"
{
    Properties { _MainTex ("Fonte", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct V { float4 pos : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            F vert(V v) { F o; o.pos = TransformObjectToHClip(v.pos.xyz); o.color = v.color; o.uv = v.uv; return o; }
            half4 frag(F i) : SV_Target { return half4(i.color.rgb, i.color.a * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a); }
            ENDHLSL
        }
    }
}

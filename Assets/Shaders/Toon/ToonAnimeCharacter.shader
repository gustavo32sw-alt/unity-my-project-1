Shader "Eldren/Toon/ToonAnimeCharacter"
{
    Properties
    {
        [Header(Parte do Personagem)]
        [KeywordEnum(Body, Face, Hair)] _Part ("Parte", Float) = 0
        [HideInInspector] _EnvironmentMode ("Modo Environment", Float) = 0

        [Header(Rosto)]
        [NoScaleOffset] _FaceShadowMap ("Mapa de Sombra SDF (linear, U para a direita do personagem)", 2D) = "gray" {}
        _FaceShadowSmoothness ("Suavidade da Sombra do Rosto", Range(0.001, 0.2)) = 0.015
        _FaceShadowOffset ("Ignorar Sombras a Menos de (m)", Range(0.0, 1.0)) = 0.3

        [Header(Cabelo)]
        _HaloColor ("Cor do Brilho", Color) = (1.0, 0.957, 0.851, 1)
        _HaloIntensity ("Intensidade do Brilho", Range(0.0, 2.0)) = 0.35
        _HaloHeight ("Altura do Arco", Range(-1.0, 1.0)) = 0.45
        _HaloWidth ("Largura do Arco", Range(0.0, 0.5)) = 0.07
        _HaloSmoothness ("Suavidade do Arco", Range(0.001, 0.2)) = 0.02
        _HaloViewFollow ("Quanto Acompanha a Camera", Range(0.0, 1.0)) = 0.3

        // Escritos por FaceLightDirection.cs
        [HideInInspector] _FaceForwardWS ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _FaceRightWS ("", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HeadUpWS ("", Vector) = (0, 0, 0, 0)

        [Header(Base e Recorte)]
        [MainTexture] _BaseMap ("Textura Base (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor Base", Color) = (1, 1, 1, 1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Ativar Alpha Clipping", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        [Header(Cel Shading 2 ou 3 Faixas)]
        _ShadowThreshold ("Limiar da Sombra", Range(-1.0, 1.0)) = 0.1
        _ShadowSmoothness ("Suavidade da Sombra", Range(0.001, 0.5)) = 0.035
        _MidBandThreshold ("Limiar Faixa Media (3 Faixas)", Range(-1.0, 1.0)) = 0.52
        _MidBandStrength ("Forca Faixa Media (0 = 2 Faixas)", Range(0.0, 1.0)) = 0.35
        [Toggle(_USE_RAMP_TEX)] _UseRampTex ("Usar Textura Ramp", Float) = 0
        [NoScaleOffset] _RampTex ("Textura Ramp (Point + Clamp)", 2D) = "white" {}

        [Header(Sombra Colorida Shadow Tint)]
        _ShadowTint ("Shadow Tint Local", Color) = (0.553, 0.620, 0.784, 1)
        _UseGlobalShadowTint ("Influencia do Shadow Tint Global", Range(0.0, 1.0)) = 0.35
        _AmbientStrength ("Forca da Luz Ambiente", Range(0.0, 1.0)) = 0.2

        [Header(Especular Estilizado Anime)]
        [Toggle] _EnableSpecular ("Ativar Especular", Float) = 1
        _SpecularColor ("Cor do Especular", Color) = (1.0, 0.96, 0.88, 1)
        _SpecularSize ("Tamanho do Especular", Range(0.01, 0.999)) = 0.96
        _SpecularSmoothness ("Suavidade do Especular", Range(0.001, 0.25)) = 0.005
        _SpecularIntensity ("Intensidade do Especular", Range(0.0, 3.0)) = 0.35

        [Header(Rim Light Contorno Iluminado)]
        _RimColor ("Cor do Rim Light", Color) = (1.0, 0.957, 0.851, 1)
        _RimPower ("Concentracao do Rim", Range(0.5, 10.0)) = 3.5
        _RimThreshold ("Limiar do Rim", Range(0.0, 1.0)) = 0.25
        _RimSmoothness ("Suavidade do Rim", Range(0.005, 0.3)) = 0.05
        _RimIntensity ("Intensidade do Rim", Range(0.0, 3.0)) = 0.4
        _RimLightAligned ("Alinhamento com Luz Principal", Range(0.0, 1.0)) = 0.75

        [Header(Emissao HDR)]
        [NoScaleOffset] _EmissionMap ("Mapa de Emissao", 2D) = "white" {}
        [HDR] _EmissionColor ("Cor de Emissao (HDR)", Color) = (0, 0, 0, 1)
        _EmissionIntensity ("Intensidade da Emissao", Range(0.0, 8.0)) = 1.0

        [Header(Outline Inverted Hull)]
        [Toggle] _EnableOutline ("Ativar Outline", Float) = 1
        _OutlineColor ("Cor do Outline", Color) = (0.275, 0.224, 0.212, 1)
        _OutlineWidth ("Espessura do Outline", Range(0.0, 0.02)) = 0.006
        _OutlineDistanceFadeStart ("Distancia Inicio Fade (m)", Float) = 18.0
        _OutlineDistanceFadeEnd ("Distancia Fim Fade (m)", Float) = 45.0
        [Toggle] _UseSmoothNormals ("Usar Normais Suavizadas (UV3)", Float) = 0
    }

    HLSLINCLUDE
    #define TOON_CHARACTER
    #include "ToonCommon.hlsl"
    ENDHLSL

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex ToonBaseVertex
            #pragma fragment ToonForwardFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma shader_feature_local_fragment _USE_RAMP_TEX
            #pragma shader_feature_local_fragment _PART_BODY _PART_FACE _PART_HAIR
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex ToonOutlineVertex
            #pragma fragment ToonOutlineFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ToonShadowVertex
            #pragma fragment ToonShadowFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex ToonBaseVertex
            #pragma fragment ToonDepthFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex ToonBaseVertex
            #pragma fragment ToonDepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            ENDHLSL
        }
    }

    Fallback Off
}

#ifndef ELDREN_MAIN_LIGHT_TOON_INCLUDED
#define ELDREN_MAIN_LIGHT_TOON_INCLUDED

// Mantém o matiz e impede que a soma das luzes passe de 1: a cor pintada não estoura
// e só a emissão ultrapassa o limiar do Bloom
half3 LimitToOne(half3 light)
{
    return light / max(1.0h, max(light.r, max(light.g, light.b)));
}

// Luz principal com sombras. Serve aos shaders HLSL do projeto e ao Shader Graph
// (Custom Function > File, nome "MainLightToon"). Em shader HLSL, inclua Lighting.hlsl antes.
void MainLightToon_float(float3 WorldPos, out float3 Direction, out float3 Color, out float ShadowAtten)
{
#if defined(SHADERGRAPH_PREVIEW)
    // A janela de preview do Shader Graph não tem luzes da cena
    Direction = normalize(float3(0.5, 0.7, -0.5));
    Color = float3(1, 1, 1);
    ShadowAtten = 1;
#else
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(WorldPos));
    #else
        float4 shadowCoord = TransformWorldToShadowCoord(WorldPos);
    #endif
    // Esta versão também desfaz a sombra aos poucos no limite da distância de sombras
    Light light = GetMainLight(shadowCoord, WorldPos, half4(1, 1, 1, 1));
    Direction = light.direction;
    Color = light.color;
    ShadowAtten = light.shadowAttenuation;
#endif
}

void MainLightToon_half(half3 WorldPos, out half3 Direction, out half3 Color, out half ShadowAtten)
{
    float3 direction, color;
    float shadowAtten;
    MainLightToon_float(WorldPos, direction, color, shadowAtten);
    Direction = direction;
    Color = color;
    ShadowAtten = shadowAtten;
}

#endif

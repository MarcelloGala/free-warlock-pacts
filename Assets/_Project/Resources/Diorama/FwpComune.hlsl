// Luce e foschia comuni agli shader del diorama. I valori globali li imposta DioramaRig (colori già lineari).
#ifndef FWP_COMUNE_INCLUDED
#define FWP_COMUNE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _FwpSky;   // luce dall'alto
float4 _FwpSoil;  // luce riflessa dal terreno
float4 _FwpFog;   // colore della foschia
float4 _FwpFogRange; // x = inizio, y = fine (distanza dalla telecamera)

half3 FwpLight(half3 albedo, half3 normalWS, float3 positionWS, half shadowed)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half shadow = lerp(1.0h, sun.shadowAttenuation, shadowed);
    half3 ambient = lerp(_FwpSoil.rgb, _FwpSky.rgb, normalWS.y * 0.5h + 0.5h);
    return albedo * (ambient + sun.color * saturate(dot(normalWS, sun.direction)) * shadow);
}

half3 FwpFog(half3 color, float3 positionWS)
{
    float depth = -TransformWorldToView(positionWS).z;
    return lerp(color, _FwpFog.rgb, saturate((depth - _FwpFogRange.x) / max(0.01, _FwpFogRange.y - _FwpFogRange.x)));
}

// Posizione per la mappa delle ombre, con lo scarto di URP e il taglio al piano vicino.
float3 _LightDirection;

float4 FwpShadowClip(float3 positionWS, float3 normalWS)
{
    float4 clip = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
#if UNITY_REVERSED_Z
    clip.z = min(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
#else
    clip.z = max(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE);
#endif
    return clip;
}

#endif

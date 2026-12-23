// Luce e foschia comuni agli shader del diorama. I valori globali li imposta DioramaRig (colori già lineari).
#ifndef FWP_COMUNE_INCLUDED
#define FWP_COMUNE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _FwpSky;   // luce dall'alto
float4 _FwpSoil;  // luce riflessa dal terreno
float4 _FwpFog;   // colore della foschia
float4 _FwpFogRange; // x = inizio, y = fine (distanza dalla telecamera)
float _FwpFogDensity; // se non è zero la foschia cresce col quadrato della distanza (luoghi della Fase 1)

// Luci puntiformi delle stanze (fiaccole, fossa, magie): le imposta PlaceRig. Nei viaggi sono zero.
#define FWP_MAX_LAMPS 12
float _FwpLampCount;
float4 _FwpLampPos[FWP_MAX_LAMPS];   // xyz = posizione, w = portata
float4 _FwpLampColor[FWP_MAX_LAMPS]; // colore lineare, già moltiplicato per la forza

half3 FwpLamps(half3 normalWS, float3 positionWS)
{
    float3 sum = 0;
    int count = min((int)_FwpLampCount, FWP_MAX_LAMPS);
    for (int i = 0; i < count; i++)
    {
        float3 to = _FwpLampPos[i].xyz - positionWS;
        float dist = max(length(to), 0.1);
        float edge = saturate(1.0 - pow(dist / max(_FwpLampPos[i].w, 0.01), 4.0));
        sum += _FwpLampColor[i].rgb * (saturate(dot(normalWS, to / dist)) * pow(dist, -1.6) * edge * edge);
    }
    return sum;
}

half3 FwpLight(half3 albedo, half3 normalWS, float3 positionWS, half shadowed)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half shadow = lerp(1.0h, sun.shadowAttenuation, shadowed);
    half3 ambient = lerp(_FwpSoil.rgb, _FwpSky.rgb, normalWS.y * 0.5h + 0.5h);
    return albedo * (ambient + sun.color * saturate(dot(normalWS, sun.direction)) * shadow + FwpLamps(normalWS, positionWS));
}

half3 FwpFog(half3 color, float3 positionWS)
{
    float depth = -TransformWorldToView(positionWS).z;
    float thick = depth * _FwpFogDensity;
    if (_FwpFogDensity > 0) return lerp(_FwpFog.rgb, color, exp(-thick * thick));
    return lerp(color, _FwpFog.rgb, saturate((depth - _FwpFogRange.x) / max(0.01, _FwpFogRange.y - _FwpFogRange.x)));
}

// Cambio di paesaggio: si vedono solo i puntini tra x e y. (0,1) = tutto; vecchio (f,1) e nuovo (0,f) si completano.
void FwpDissolve(float4 positionCS, float2 range)
{
    float2 p = floor(positionCS.xy * 0.5);
    float n = frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715))));
    clip(min(n - range.x, range.y - n - 1e-5));
}

// Pixel netti ma senza tremolio mentre la scena scorre: si sfuma solo sul bordo tra un texel e l'altro, per un pixel di schermo.
// Vuole la texture con filtro bilineare.
float2 FwpTexel(float2 uv, float4 texelSize)
{
    float2 p = uv * texelSize.zw;
    float2 seam = floor(p + 0.5);
    return (seam + clamp((p - seam) / max(fwidth(p), 1e-5), -0.5, 0.5)) * texelSize.xy;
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

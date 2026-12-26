// La Tela: allontanandosi il plastico si spegne, restano le curve di livello e il viola delle zone conquistate. I valori li imposta MapRig.
#ifndef FWP_TELA_INCLUDED
#define FWP_TELA_INCLUDED

float _FwpTela;      // 0 = plastico, 1 = Tela
float _FwpContour;   // quanto si dirada il disegno delle curve: 0 da vicino, +1 ogni volta che la distanza raddoppia
float4 _FwpWorld;    // larghezza e profondità del mondo; il sud è -z
float4 _FwpZoneRect; // x e d dell'angolo a nord-ovest della zona, larghezza e profondità
TEXTURE2D(_FwpZone); SAMPLER(sampler_FwpZone);
TEXTURE2D(_FwpRealms); SAMPLER(sampler_FwpRealms);
float _FwpRealmsOn;
float _FwpFar;       // +1 ogni volta che la distanza raddoppia, da quando le nuvole si leggono male
// Quello che si è visto: r = con le cime che bucano le nuvole, g = senza
TEXTURE2D(_FwpSeen); SAMPLER(sampler_FwpSeen);

float2 FwpSeen(float3 positionWS)
{
    return SAMPLE_TEXTURE2D_LOD(_FwpSeen, sampler_FwpSeen, float2(positionWS.x / _FwpWorld.x, 1.0 + positionWS.z / _FwpWorld.y), 0).rg;
}

float FwpHash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float FwpNoise(float2 p)
{
    float2 c = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(FwpHash(c), FwpHash(c + float2(1, 0)), f.x), lerp(FwpHash(c + float2(0, 1)), FwpHash(c + float2(1, 1)), f.x), f.y);
}

float FwpZone(float3 positionWS)
{
    float2 uv = (float2(positionWS.x, -positionWS.z) - _FwpZoneRect.xy) / max(_FwpZoneRect.zw, 0.01);
    if (any(uv < 0) || any(uv > 1)) return 0;
    return SAMPLE_TEXTURE2D_LOD(_FwpZone, sampler_FwpZone, uv, 0).r;
}

float FwpLine(float height, float spacing)
{
    float c = height / spacing, f = fwidth(c) * 0.9 + 1e-4;
    return (1.0 - smoothstep(0.0, f, abs(frac(c - 0.5) - 0.5))) * saturate(1.5 - fwidth(c) * 2.0);
}

// Il colore di un punto dopo il passaggio alla Tela. contour = 1 per il terreno, che porta le curve di livello.
half3 FwpToTela(half3 color, float3 positionWS, float normalY, float contour)
{
    if (_FwpRealmsOn > 0)
    {
        float4 realm = SAMPLE_TEXTURE2D_LOD(_FwpRealms, sampler_FwpRealms, float2(positionWS.x / _FwpWorld.x, 1.0 + positionWS.z / _FwpWorld.y), 0);
        color = lerp(color, realm.rgb, 0.45 * _FwpRealmsOn);
    }
    if (_FwpTela <= 0) return color;
    float l = dot(color, float3(0.3, 0.59, 0.11)), zone = FwpZone(positionWS);
    float3 v = float3(0.020, 0.018, 0.046) + l * float3(0.075, 0.07, 0.17) + zone * (float3(0.030, 0.012, 0.075) + l * float3(0.05, 0.03, 0.12));
    // La costa si legge sempre, o da lontano terra e mare sarebbero lo stesso buio.
    if (contour > 0) v += float3(0.10, 0.08, 0.26) * (1.0 - smoothstep(0.0, fwidth(positionWS.y) * 1.6 + 1e-4, abs(positionWS.y - 0.03)));
    if (contour > 0 && positionWS.y < 0.02) v = lerp(float3(0.008, 0.008, 0.026), v, 0.15);
    if (contour > 0 && positionWS.y > 0.05)
    {
        float spacing = 0.48 * exp2(floor(_FwpContour)), thin = frac(_FwpContour);
        float e = lerp(FwpLine(positionWS.y, spacing), FwpLine(positionWS.y, spacing * 2.0), thin);
        e *= smoothstep(0.998, 0.985, normalY);
        v += lerp(float3(0.055, 0.055, 0.14), float3(0.15, 0.08, 0.36), zone) * e;
    }
    if (_FwpRealmsOn > 0) v += color * 0.10 * _FwpRealmsOn;
    return lerp(color, v, _FwpTela);
}

#endif

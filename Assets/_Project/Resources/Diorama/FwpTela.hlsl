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
float _FwpNear;      // 1 = i riquadri del plastico, 0 = il mondo da lontano: in mezzo si scambiano a puntini
float4 _FwpWaterTint;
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

// Come FwpDissolve ma un pixel alla volta: il retino è così fine che non si nota.
void FwpSwap(float4 positionCS, float2 range)
{
    float n = frac(52.9829189 * frac(dot(floor(positionCS.xy), float2(0.06711056, 0.00583715))));
    clip(min(n - range.x, range.y - n - 1e-5));
}

float FwpNoise(float2 p)
{
    float2 c = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(FwpHash(c), FwpHash(c + float2(1, 0)), f.x), lerp(FwpHash(c + float2(0, 1)), FwpHash(c + float2(1, 1)), f.x), f.y);
}

// Il colore dell'acqua, uguale da vicino e da lontano. d = quanto è profonda (0-1).
float3 FwpWater(float2 at, float d)
{
    // Allontanandosi le onde si allargano a scatti, o diventerebbero una tinta sola.
    float t = _Time.y, wide = exp2(max(0.0, floor(_FwpFar) - 1.0));
    float2 p = floor(at * 24.0 / wide) / 24.0;
    float k = FwpNoise(float2(p.x * 1.6 + t * 0.25, p.y * 3.2 - t * 0.2)) * 0.6 + FwpNoise(float2(p.x * 4.0 - t * 0.4, p.y * 7.0)) * 0.4;
    float3 c = lerp(float3(0.09, 0.36, 0.42), float3(0.018, 0.085, 0.17), floor(smoothstep(0.0, 0.75, d) * 5.0 + k * 1.2) / 6.0);
    if (k > 0.76) c += float3(0.05, 0.1, 0.12);
    float wave = frac(d * 5.5 - t * 0.13 + FwpNoise(p * 0.8) * 0.5);
    if (d < 0.3 && wave < 0.16 * (1.0 - d * 3.0) && FwpNoise(p * 2.3 + t * 0.1) > 0.35) c = float3(0.62, 0.78, 0.8);
    if (d < 0.035 + 0.02 * sin(t * 0.8 + p.x)) c = float3(0.7, 0.84, 0.84);
    return c;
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
        // La tinta del regno tiene la luce di quello che c'è sotto, così case e strade si leggono ancora; l'acqua resta acqua.
        float3 grey = float3(0.3, 0.59, 0.11);
        float3 hue = realm.rgb * min(4.0, dot(color, grey) / max(0.02, dot(realm.rgb, grey)));
        // a: 0 = nessun regno, 0,5 = dentro, 1 = sul confine
        color = lerp(color, lerp(hue, realm.rgb, 0.3) * (1.0 - 0.7 * saturate(realm.a * 2.0 - 1.0)), 0.72 * saturate(realm.a * 2.0) * _FwpRealmsOn * smoothstep(0.0, 0.2, positionWS.y));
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

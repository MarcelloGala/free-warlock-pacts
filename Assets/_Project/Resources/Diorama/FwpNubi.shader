// Le nuvole sopra quello che nessuno dei tuoi ha ancora visto: cinque strati, uno sopra l'altro. Nella Tela diventano buio.
Shader "FWP/Nubi"
{
    Properties
    {
        _Seen ("Quello che si vede", 2D) = "black" {}
        _Color ("Colore", Vector) = (1, 1, 1, 1)
        _Layer ("Strato", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "FwpComune.hlsl"
            #include "FwpTela.hlsl"
            TEXTURE2D(_Seen); SAMPLER(sampler_Seen);
            CBUFFER_START(UnityPerMaterial)
            float4 _Seen_ST;
            float4 _Color;
            float _Layer;
            CBUFFER_END

            // Tre onde di rumore girate una rispetto all'altra: dritte si vedrebbe la griglia.
            float Puff(float2 p, float t)
            {
                // Prima si spostano un po' a caso: le macchie non hanno tutte la stessa forma e la stessa distanza.
                p += (float2(FwpNoise(p * 0.019), FwpNoise(p * 0.019 + 31.0)) - 0.5) * 13.0;
                p *= 0.2 * exp2(-floor(_FwpFar) * 0.62);
                float2 a = p + float2(t * 0.045 + _Layer * 7.0, _Layer * 3.0);
                float2 b = float2(p.x * 0.80 - p.y * 0.60, p.x * 0.60 + p.y * 0.80) * 2.1 - float2(t * 0.06, _Layer * 5.0);
                float2 c = float2(p.x * 0.28 + p.y * 0.96, p.y * 0.28 - p.x * 0.96) * 4.7 + float2(0, t * 0.08);
                return FwpNoise(a) * 0.52 + FwpNoise(b) * 0.31 + FwpNoise(c) * 0.17;
            }

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 at = float2(i.positionWS.x, -i.positionWS.z), uv = float2(at.x / _FwpWorld.x, 1.0 - at.y / _FwpWorld.y);
                float seen = any(uv < 0) || any(uv > 1) ? 0 : SAMPLE_TEXTURE2D_LOD(_Seen, sampler_Seen, uv, 0).r;
                clip(0.999 - seen);
                // Da lontano i pixel si ingrandiscono, ma meno della distanza: le nuvole restano morbide.
                float coarse = exp2(floor(_FwpFar)), grid = 8.0 / exp2(floor(_FwpFar * 0.75));
                float2 p = floor(at * grid) / grid;
                float t = _Time.y, k = Puff(p, t), k2 = Puff(p + float2(0.9, 0.7) * coarse, t);
                float a = smoothstep(0.0, 0.25, (1.0 - seen) * 1.55 - 0.28 - k * 0.75 - _Layer * 0.05);
                a = floor(a * 5.0 + 0.5) / 5.0;
                // Creste bianche al sole e conche azzurre in ombra, su banchi grandi: da lontano non è una macchia grigia.
                float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8);
                float bank = FwpNoise(q * 0.011 + 5.0) * 0.45 + FwpNoise(q * 0.03 + t * 0.006) * 0.33 + FwpNoise(p * 0.085 - t * 0.01) * 0.22;
                float light = saturate(0.07 * _Layer - 0.02 + 0.55 * k + 0.55 * bank + clamp((k - k2) * 1.7, -0.25, 0.32));
                light = floor(light * 16.0 + 0.5) / 16.0;
                float3 c = _Color.rgb * lerp(float3(0.50, 0.60, 0.84), float3(1.75, 1.66, 1.56), light);
                // Nella Tela si intravede la terra sotto, ma non il bordo del mondo.
                float2 rim = min(at, _FwpWorld.xy - at);
                float edge = smoothstep(40.0, 300.0, min(rim.x, rim.y) + (FwpNoise(at * 0.01) - 0.5) * 200.0);
                return half4(lerp(c, float3(0.008, 0.006, 0.02), _FwpTela), a * lerp(0.93, lerp(1.0, 0.3, edge), _FwpTela));
            }
            ENDHLSL
        }
    }
}

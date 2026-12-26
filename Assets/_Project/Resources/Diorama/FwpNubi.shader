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

            float Puff(float2 p, float t)
            {
                float s = exp2(-floor(_FwpFar) * 0.8);
                return FwpNoise(p * 0.22 * s + float2(t * 0.05 + _Layer * 7.0, _Layer * 3.0)) * 0.6 + FwpNoise(p * 0.6 * s - float2(t * 0.07, _Layer * 5.0)) * 0.4;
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
                float coarse = exp2(floor(_FwpFar)), grid = 8.0 / coarse;
                float2 p = floor(at * grid) / grid;
                float t = _Time.y, k = Puff(p, t), k2 = Puff(p + float2(1.1, 0.8) * coarse, t);
                float a = smoothstep(0.0, 0.25, (1.0 - seen) * 1.55 - 0.28 - k * 0.75 - _Layer * 0.05);
                a = floor(a * 5.0 + 0.5) / 5.0;
                // Banchi grandi e il lato in ombra: da lontano non è una macchia piatta.
                float bank = FwpNoise(p * 0.035 + t * 0.006) * 0.6 + FwpNoise(p * 0.1 - t * 0.01) * 0.4;
                float light = 0.42 + 0.09 * _Layer + 0.28 * k + 0.42 * bank + clamp((k - k2) * 1.5, -0.22, 0.3);
                float3 c = _Color.rgb * (floor(light * 14.0 + 0.5) / 14.0);
                // Nella Tela si intravede la terra sotto, ma non il bordo del mondo.
                float2 rim = min(at, _FwpWorld.xy - at);
                float edge = smoothstep(8.0, 60.0, min(rim.x, rim.y) + (FwpNoise(at * 0.05) - 0.5) * 40.0);
                return half4(lerp(c, float3(0.008, 0.006, 0.02), _FwpTela), a * lerp(0.93, lerp(1.0, 0.3, edge), _FwpTela));
            }
            ENDHLSL
        }
    }
}

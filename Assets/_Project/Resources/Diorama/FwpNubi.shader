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
                float2 p = floor(at * 8.0) / 8.0;
                float t = _Time.y, k = FwpNoise(p * 0.22 + float2(t * 0.05 + _Layer * 7.0, _Layer * 3.0)) * 0.6 + FwpNoise(p * 0.6 - float2(t * 0.07, _Layer * 5.0)) * 0.4;
                float a = smoothstep(0.0, 0.25, (1.0 - seen) * 1.55 - 0.28 - k * 0.75 - _Layer * 0.05);
                a = floor(a * 5.0 + 0.5) / 5.0;
                float3 c = _Color.rgb * (0.66 + 0.09 * _Layer + 0.28 * k);
                return half4(lerp(c, float3(0.008, 0.006, 0.02), _FwpTela), a * lerp(0.93, 0.45, _FwpTela));
            }
            ENDHLSL
        }
    }
}

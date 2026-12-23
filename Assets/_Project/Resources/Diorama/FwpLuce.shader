// Luce che si somma alla scena: raggi di sole (_Kind 0), aloni tondi (1) e pulviscolo che galleggia attorno alla telecamera (2).
// Pulviscolo: la posizione è il centro del granello, TEXCOORD1 = angolo (xy), fase (z) e velocità (w).
Shader "FWP/Luce"
{
    Properties
    {
        _Color ("Colore", Color) = (1, 1, 1, 1)
        _Kind ("Tipo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "FwpComune.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Kind;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 extra : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 pos = TransformObjectToWorld(i.positionOS.xyz);
                if (_Kind > 1.5)
                {
                    float t = _Time.y * i.extra.w;
                    pos.x += sin(t * 0.3 + i.extra.z) * 0.7;
                    pos.y += sin(t * 0.5 + i.extra.z * 2.0) * 0.35;
                    // il pulviscolo si ripete ogni 24 unità: ce n'è sempre davanti alla telecamera
                    pos.x = _WorldSpaceCameraPos.x + (frac((pos.x - _WorldSpaceCameraPos.x) / 24.0) - 0.5) * 24.0;
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    pos += (right * i.extra.x + up * i.extra.y) * 0.04;
                }
                o.positionCS = TransformWorldToHClip(pos);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half a;
                if (_Kind < 0.5) a = smoothstep(0, 0.5, i.uv.x) * smoothstep(1, 0.5, i.uv.x) * smoothstep(0, 0.45, i.uv.y);
                else { a = saturate(1.0 - length(i.uv * 2.0 - 1.0)); a *= a; }
                return half4(_Color.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}

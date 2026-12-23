// Acqua a pixel del diorama: scorre verso chi guarda, luccica; con uv.y > 1,5 è una cascata.
Shader "FWP/Acqua"
{
    Properties { _Tint ("Tinta", Color) = (1, 1, 1, 1)
        _Dissolve ("Dissolvenza", Vector) = (0, 1, 0, 0) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint;
        float4 _Dissolve;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                FwpDissolve(i.positionCS, _Dissolve.xy);
                bool fall = i.uv.y > 1.5;
                float t = _Time.y;
                float2 p = floor((fall ? i.positionWS.xy : float2(i.positionWS.x, -i.positionWS.z)) * 32.0) / 32.0;
                float k = fall ? Noise(float2(p.x * 9.0, p.y * 1.3 + t * 3.5))
                    : Noise(float2(p.x * 3.5, p.y * 2.0 - t * 1.2)) * 0.6 + Noise(float2(p.x * 9.0, p.y * 5.0 - t * 2.0)) * 0.4;
                float3 c = lerp(float3(0.02, 0.09, 0.16), float3(0.07, 0.27, 0.36), floor(k * 5.0) / 4.0);
                if (k > (fall ? 0.6 : 0.7)) c = float3(0.45, 0.68, 0.74);
                c *= _Tint.rgb;
                if (k > 0.8) c += _Tint.rgb * 0.8;
                return half4(FwpFog(c, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 Frag(float4 at : SV_POSITION) : SV_Target { FwpDissolve(at, _Dissolve.xy); return 0; }
            ENDHLSL
        }
    }
}

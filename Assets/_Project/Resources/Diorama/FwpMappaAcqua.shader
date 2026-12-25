// L'acqua della mappa: a pixel come il resto, più chiara e con la schiuma verso riva. uv.x = quanto è profonda.
Shader "FWP/MappaAcqua"
{
    Properties { _Tint ("Tinta", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        #include "FwpTela.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint;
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

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float depth : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.depth = i.uv.x;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y, d = i.depth;
                float2 p = floor(float2(i.positionWS.x, -i.positionWS.z) * 24.0) / 24.0;
                float k = FwpNoise(float2(p.x * 1.6 + t * 0.25, p.y * 3.2 - t * 0.2)) * 0.6 + FwpNoise(float2(p.x * 4.0 - t * 0.4, p.y * 7.0)) * 0.4;
                float3 c = lerp(float3(0.09, 0.36, 0.42), float3(0.018, 0.085, 0.17), floor(smoothstep(0.0, 0.75, d) * 5.0 + k * 1.2) / 6.0);
                if (k > 0.76) c += float3(0.05, 0.1, 0.12);
                float wave = frac(d * 5.5 - t * 0.13 + FwpNoise(p * 0.8) * 0.5);
                if (d < 0.3 && wave < 0.16 * (1.0 - d * 3.0) && FwpNoise(p * 2.3 + t * 0.1) > 0.35) c = float3(0.62, 0.78, 0.8);
                if (d < 0.035 + 0.02 * sin(t * 0.8 + p.x)) c = float3(0.7, 0.84, 0.84);
                float3 web = float3(0.010, 0.008, 0.030) + (d < 0.05 ? float3(0.10, 0.06, 0.26) * 0.6 : 0);
                return half4(lerp(FwpFog(c * _Tint.rgb, i.positionWS), web, _FwpTela), 1);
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
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

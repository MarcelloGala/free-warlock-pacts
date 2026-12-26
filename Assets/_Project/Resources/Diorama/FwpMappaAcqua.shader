// L'acqua della mappa: a pixel come il resto, più chiara e con la schiuma verso riva. uv.x = quanto è profonda.
Shader "FWP/MappaAcqua"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        #include "FwpTela.hlsl"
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
                if (_FwpNear < 1) FwpDissolve(i.positionCS, float2(0, _FwpNear));
                float d = i.depth;
                float3 c = FwpWater(float2(i.positionWS.x, -i.positionWS.z), d);
                float3 web = float3(0.010, 0.008, 0.030) + (d < 0.05 ? float3(0.10, 0.06, 0.26) * 0.6 : 0);
                return half4(lerp(FwpFog(c * _FwpWaterTint.rgb, i.positionWS), web, _FwpTela), 1);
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
            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                if (_FwpNear < 1) FwpDissolve(positionCS, float2(0, _FwpNear));
                return 0;
            }
            ENDHLSL
        }
    }
}

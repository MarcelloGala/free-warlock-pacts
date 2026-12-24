// Terreno, pareti e legno del diorama: colore della texture, sole con ombre, luce del cielo e foschia.
Shader "FWP/Terreno"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _Dissolve ("Dissolvenza", Vector) = (0, 1, 0, 0)
        _Tint ("Tinta", Vector) = (1, 1, 1, 1)
        _Emission ("Luce propria", Vector) = (0, 0, 0, 0)
        _Cutoff ("Taglio della trasparenza", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseMap_TexelSize;
        float4 _Dissolve;
        float4 _Tint;
        float4 _Emission;
        float _Cutoff;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Cut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        void Clip(Cut i)
        {
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
            FwpDissolve(i.positionCS, _Dissolve.xy);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                FwpDissolve(i.positionCS, _Dissolve.xy);
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, FwpTexel(i.uv, _BaseMap_TexelSize));
                clip(c.a - _Cutoff);
                return half4(FwpFog(FwpLight(c.rgb * _Tint.rgb, normalize(i.normalWS), i.positionWS, 1) + _Emission.rgb, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            Cut Vert(Attributes i)
            {
                Cut o;
                o.positionCS = FwpShadowClip(TransformObjectToWorld(i.positionOS.xyz), TransformObjectToWorldNormal(i.normalOS));
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Cut i) : SV_Target { Clip(i); return 0; }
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
            Cut Vert(Attributes i) { Cut o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv; return o; }
            half4 Frag(Cut i) : SV_Target { Clip(i); return 0; }
            ENDHLSL
        }
    }
}

// Disegni trasparenti senza luce: i segni sul pavimento, le ragnatele e i fili della Tessitrice.
Shader "FWP/Segno"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [HDR] _Tint ("Tinta", Color) = (1, 1, 1, 1)
        _Fogged ("Sbiadisce nella foschia", Float) = 0
        // Always (8) = si disegna ovunque; NotEqual (6) = mai sopra un personaggio.
        [Enum(UnityEngine.Rendering.CompareFunction)] _OverFigures ("Sopra i personaggi", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref 1 ReadMask 1 WriteMask 0 Comp [_OverFigures] }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "FwpComune.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Tint;
            float _Fogged;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _Tint;
                if (_Fogged > 0.5) c.rgb = FwpFog(c.rgb, i.positionWS);
                return c;
            }
            ENDHLSL
        }
    }
}

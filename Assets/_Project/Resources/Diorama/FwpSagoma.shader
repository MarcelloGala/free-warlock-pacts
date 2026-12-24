// Sprite in piedi nel diorama (alberi, cespugli, erba, personaggi): sagoma ritagliata, illuminata tutta allo stesso modo.
// Nella mappa delle ombre la sagoma si gira verso il sole attorno alla sua base, così l'ombra non è mai una riga sottile.
// TEXCOORD1: base della sagoma (xyz) e distanza del vertice dalla base in orizzontale (w).
Shader "FWP/Sagoma"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _ReceiveShadows ("Riceve ombre", Range(0, 1)) = 0
        _Normal ("Verso della luce ricevuta", Vector) = (0, 0.72, -0.69, 0)
        _Dissolve ("Dissolvenza", Vector) = (0, 1, 0, 0)
        _Glow ("Luce propria", Float) = 0
        // 1 = personaggio: i fili della Tessitrice non gli passano mai davanti (vedi FwpSegno).
        _Figure ("È un personaggio", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _Normal;
        float4 _Dissolve;
        float _ReceiveShadows;
        float _Glow;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 pivot : TEXCOORD1; half4 color : COLOR; };
        struct Cut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        void Clip(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - 0.5); }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref [_Figure] ReadMask 1 WriteMask 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; half4 color : COLOR; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(c.a - 0.5);
                FwpDissolve(i.positionCS, _Dissolve.xy);
                half3 lit = FwpLight(c.rgb * i.color.rgb, normalize(_Normal.xyz), i.positionWS, _ReceiveShadows) + c.rgb * i.color.rgb * _Glow;
                return half4(FwpFog(lit, i.positionWS), 1);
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
                float3 foot = TransformObjectToWorld(i.pivot.xyz);
                float height = TransformObjectToWorld(i.positionOS.xyz).y - foot.y;
                float2 toSun = normalize(_LightDirection.xz + float2(1e-4, 0));
                float3 pos = foot + float3(toSun.y, 0, -toSun.x) * -i.pivot.w + float3(0, height, 0);
                o.positionCS = FwpShadowClip(pos, float3(toSun.x, 0, toSun.y));
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Cut i) : SV_Target { Clip(i.uv); FwpDissolve(i.positionCS, _Dissolve.xy); return 0; }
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
            half4 Frag(Cut i) : SV_Target { Clip(i.uv); FwpDissolve(i.positionCS, _Dissolve.xy); return 0; }
            ENDHLSL
        }
    }
}

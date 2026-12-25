// Tutto quello che è solido sulla mappa: terreno, case e alberi del plastico, e il mondo visto da lontano.
Shader "FWP/Mappa"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _CliffMap ("Roccia dei dirupi", 2D) = "gray" {}
        _Tint ("Tinta", Vector) = (1, 1, 1, 1)
        _Emission ("Luce propria", Vector) = (0, 0, 0, 0)
        // 0 = case, 1 = terreno di un riquadro, 2 = il mondo intero (sotto i riquadri non ancora pronti), 3 = alberi
        _Kind ("Tipo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "FwpComune.hlsl"
        #include "FwpTela.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_CliffMap); SAMPLER(sampler_CliffMap);
        TEXTURE2D(_FwpTiles);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseMap_TexelSize;
        float4 _CliffMap_TexelSize;
        float4 _Tint;
        float4 _Emission;
        float _Kind;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Plain { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

        // Dove c'è già il riquadro costruito, il mondo da lontano lascia il posto.
        void Yield(float3 positionWS)
        {
            if (_Kind < 1.5 || _Kind > 2.5) return;
            int2 at = int2(floor(float2(positionWS.x, -positionWS.z) / 24.0));
            if (at.x >= 0 && at.y >= 0) clip(0.5 - LOAD_TEXTURE2D(_FwpTiles, at).r);
        }

        half3 Pixels(TEXTURE2D_PARAM(tex, samp), float2 uv, float4 texel)
        {
            return SAMPLE_TEXTURE2D_GRAD(tex, samp, FwpTexel(uv, texel), ddx(uv), ddy(uv)).rgb;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half3 color : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.color = 1;
                if (_Kind > 2.5)
                {
                    // Ogni albero è un po' più chiaro o più scuro del vicino.
                    float3 foot = TransformObjectToWorld(float3(0, 0, 0));
                    float shade = 0.82 + 0.34 * FwpHash(floor(foot.xz * 7.0));
                    o.color = i.color.rgb * float3(1.25, 1.25, 1.1) * shade;
                }
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Yield(i.positionWS);
                float3 n = normalize(i.normalWS);
                half3 c = Pixels(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), i.uv, _BaseMap_TexelSize) * _Tint.rgb * i.color;
                bool ground = _Kind > 0.5 && _Kind < 2.5;
                if (ground)
                {
                    float3 w = i.positionWS;
                    float2 q = abs(n.x) > abs(n.z) ? float2(w.z, w.y) : float2(w.x, w.y);
                    float steep = w.y < 0.35 ? 0 : smoothstep(0.80, 0.72, n.y);
                    half3 rock = Pixels(TEXTURE2D_ARGS(_CliffMap, sampler_CliffMap), float2(q.x / 5.33, q.y / 4.0), _CliffMap_TexelSize);
                    float snow = smoothstep(6.9, 7.1, w.y + n.y * 1.3 + (FwpHash(floor(w.xz * 3.0)) - 0.5) * 0.7);
                    rock = lerp(rock, half3(0.78, 0.82, 0.92), snow);
                    if (w.y < 2.6) rock *= half3(1.25, 1.12, 1);
                    c = lerp(c, rock, max(steep, smoothstep(2.9, 3.6, w.y)));
                    // Nel mondo da lontano anche l'acqua è terreno: si colora qui.
                    if (_Kind > 1.5 && w.y < 0.02) c = lerp(half3(0.09, 0.36, 0.42), half3(0.018, 0.085, 0.17), saturate(-w.y / 1.2));
                }
                half3 lit = FwpFog(FwpLight(c, n, i.positionWS, 1) + _Emission.rgb, i.positionWS);
                return half4(FwpToTela(lit, i.positionWS, n.y, ground ? 1 : 0), 1);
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
            #pragma multi_compile_instancing
            Plain Vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Plain o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = FwpShadowClip(o.positionWS, TransformObjectToWorldNormal(i.normalOS));
                return o;
            }
            half4 Frag(Plain i) : SV_Target { Yield(i.positionWS); return 0; }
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
            #pragma multi_compile_instancing
            Plain Vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Plain o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 Frag(Plain i) : SV_Target { Yield(i.positionWS); return 0; }
            ENDHLSL
        }
    }
}

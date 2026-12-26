// Tutto quello che è solido sulla mappa: terreno, case e alberi del plastico, e il mondo visto da lontano.
Shader "FWP/Mappa"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _CliffMap ("Roccia dei dirupi", 2D) = "gray" {}
        _Tint ("Tinta", Vector) = (1, 1, 1, 1)
        _Emission ("Luce propria", Vector) = (0, 0, 0, 0)
        // 0 = case, 1 = terreno di un riquadro, 2 = il mondo intero (sotto i riquadri non ancora pronti), 3 = alberi, 4 = tutti i luoghi visti da lontano, 5 = gli alberi del mondo intero, 6 = il terreno della mezza distanza, 7 = i suoi alberi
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
        TEXTURE2D(_FwpExpanses);
        float _FwpMiddle;    // come _FwpNear, tra la mezza distanza e il mondo intero
        float _FwpTownGrow;  // quanto sono più grandi del vero i luoghi visti da lontano
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseMap_TexelSize;
        float4 _CliffMap_TexelSize;
        float4 _Tint;
        float4 _Emission;
        float _Kind;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 foot : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Plain { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

        // Dove c'è già il riquadro costruito, il mondo da lontano gli lascia il posto un puntino alla volta.
        void Yield(float3 positionWS, float4 positionCS)
        {
            bool house = _Kind < 0.5 || _Kind > 3.5 && _Kind < 4.5;
            // Le case di chi non si è ancora scoperto non devono bucare le nuvole.
            if (house) clip(FwpSeen(positionWS).g - 0.35);
            if (_Kind < 1.5 || _Kind > 2.5 && _Kind < 3.5)
            {
                if (_FwpNear < 1) FwpSwap(positionCS, float2(0, _FwpNear));
                return;
            }
            // Tre strati uno sull'altro: vicino, mezza distanza, mondo intero. Ognuno riempie quello che lascia libero chi gli sta sopra.
            float2 where = float2(positionWS.x, -positionWS.z);
            float2 range = float2(0, 1);
            int2 at = int2(floor(where / 24.0));
            if (all(at >= 0) && LOAD_TEXTURE2D(_FwpTiles, at).r > 0.5) range.x = _FwpNear;
            if (_Kind > 5.5) range.y = _FwpMiddle;
            else if (!house)
            {
                at = int2(floor(where / 120.0));
                if (all(at >= 0) && LOAD_TEXTURE2D(_FwpExpanses, at).r > 0.5) range.x = max(range.x, _FwpMiddle);
            }
            if (range.x > 0 || range.y < 1) FwpSwap(positionCS, range);
        }

        bool Tree() { return _Kind > 2.5 && _Kind < 3.5 || _Kind > 4.5 && _Kind < 5.5 || _Kind > 6.5; }

        // Un albero dove non si è visto sparisce tutto intero.
        float4 Planted(float4 positionCS, float2 foot)
        {
            if (!Tree()) return positionCS;
            return FwpSeen(_Kind < 3.5 ? TransformObjectToWorld(float3(0, 0, 0)) : float3(foot.x, 0, foot.y)).g < 0.4 ? float4(2, 2, 2, 1) : positionCS;
        }

        // I luoghi visti da lontano si allargano attorno al loro centro.
        float3 Placed(float3 positionOS, float3 foot)
        {
            if (_Kind > 3.5 && _Kind < 4.5) positionOS = foot + (positionOS - foot) * _FwpTownGrow;
            return TransformObjectToWorld(positionOS);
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
                o.positionWS = Placed(i.positionOS.xyz, i.foot);
                o.positionCS = Planted(TransformWorldToHClip(o.positionWS), i.foot.xy);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.color = 1;
                if (Tree())
                {
                    // Ogni albero è un po' più chiaro o più scuro del vicino.
                    float2 foot = _Kind > 4.5 ? i.foot.xy : TransformObjectToWorld(float3(0, 0, 0)).xz;
                    float shade = 0.82 + 0.34 * FwpHash(floor(foot * 7.0));
                    o.color = i.color.rgb * float3(1.25, 1.25, 1.1) * shade;
                }
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Yield(i.positionWS, i.positionCS);
                float3 n = normalize(i.normalWS);
                half3 c = Pixels(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), i.uv, _BaseMap_TexelSize) * _Tint.rgb * i.color;
                bool ground = _Kind > 0.5 && _Kind < 2.5 || _Kind > 5.5 && _Kind < 6.5;
                if (ground)
                {
                    float3 w = i.positionWS;
                    // Sul piano la roccia si guarda da sopra, sulle pareti di lato: così non si stira mai.
                    float2 q = n.y > 0.66 ? float2(w.x, w.z * 0.75) : abs(n.x) > abs(n.z) ? float2(w.z, w.y) : float2(w.x, w.y);
                    // Le rive basse restano erba e sabbia: con la roccia si vedrebbero i triangoli del terreno.
                    float steep = smoothstep(0.80, 0.72, n.y) * smoothstep(0.6, 1.3, w.y);
                    half3 rock = Pixels(TEXTURE2D_ARGS(_CliffMap, sampler_CliffMap), float2(q.x / 5.33, q.y / 4.0), _CliffMap_TexelSize);
                    float snow = smoothstep(13.9, 14.3, w.y + n.y * 1.3 + (FwpHash(floor(w.xz * 3.0)) - 0.5) * 0.7);
                    float2 grain = floor(w.xz * 24.0) / 24.0;
                    float drift = FwpNoise(grain * 1.3) * 0.5 + FwpNoise(grain * 4.5 + 7.0) * 0.32 + FwpHash(floor(w.xz * 12.0)) * 0.18;
                    half3 white = lerp(half3(0.42, 0.50, 0.68), half3(0.80, 0.84, 0.92), floor(saturate(drift * 1.5 - 0.2) * 5.0) / 4.0);
                    rock = lerp(rock, white * lerp(0.72, 1.0, smoothstep(0.5, 0.9, n.y)), snow);
                    if (w.y < 2.6) rock *= half3(1.25, 1.12, 1);
                    c = lerp(c, rock, max(steep, smoothstep(2.9, 3.6, w.y)));
                }
                half3 lit = FwpLight(c, n, i.positionWS, 1) + _Emission.rgb;
                // Nel mondo da lontano anche l'acqua è terreno: si colora qui.
                if (ground && _Kind > 1.5 && i.positionWS.y < 0.02) lit = FwpWater(float2(i.positionWS.x, -i.positionWS.z), saturate(-i.positionWS.y / 1.6)) * _FwpWaterTint.rgb;
                lit = FwpFog(lit, i.positionWS);
                // Le cime che nessuno ha ancora raggiunto spuntano dalle nuvole velate.
                // Alla base sono dello stesso bianco delle nuvole, così non c'è un taglio netto.
                if (ground) lit = lerp(lit, _FwpFog.rgb * 1.25, lerp(1.0, 0.5, smoothstep(4.0, 9.0, i.positionWS.y)) * (1.0 - smoothstep(0.05, 0.5, FwpSeen(i.positionWS).g)));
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
                o.positionWS = Placed(i.positionOS.xyz, i.foot);
                o.positionCS = Planted(FwpShadowClip(o.positionWS, TransformObjectToWorldNormal(i.normalOS)), i.foot.xy);
                return o;
            }
            half4 Frag(Plain i) : SV_Target { Yield(i.positionWS, i.positionCS); return 0; }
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
                o.positionWS = Placed(i.positionOS.xyz, i.foot);
                o.positionCS = Planted(TransformWorldToHClip(o.positionWS), i.foot.xy);
                return o;
            }
            half4 Frag(Plain i) : SV_Target { Yield(i.positionWS, i.positionCS); return 0; }
            ENDHLSL
        }
    }
}

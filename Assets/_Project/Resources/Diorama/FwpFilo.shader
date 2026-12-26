// I fili di luce della mappa: ogni pezzo è una striscia girata verso chi guarda, mai più sottile di un pixel e mai davanti a un personaggio.
// POSITION = un capo, TEXCOORD1 = l'altro capo (xyz) e da che lato sta il vertice (w), TEXCOORD0.x = mezzo spessore.
Shader "FWP/Filo"
{
    Properties
    {
        _Strength ("Forza", Float) = 1
        _Cover ("Quanto copre quello che ha dietro", Float) = 0
        _Least ("Mezzo spessore minimo in pixel", Float) = 0.62
        // LEqual (4) = dietro alle cose non si vede; Always (8) = si vede sempre
        _Test ("Profondità", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [_Test]
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref 1 ReadMask 1 WriteMask 0 Comp NotEqual }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "FwpComune.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength;
            float _Test;
            float _Cover;
            float _Least;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 size : TEXCOORD0; float4 other : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 color : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(i.positionOS.xyz), to = TransformObjectToWorld(i.other.xyz), eye = _WorldSpaceCameraPos - at;
                float3 across = cross(to - at, eye);
                across /= max(length(across), 1e-5);
                float pixel = 2.0 * -TransformWorldToView(at).z / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y);
                float wide = max(i.size.x, _Least * pixel);
                o.positionCS = TransformWorldToHClip(at + across * (wide * i.other.w));
                // Se per farlo vedere si è allargato, la luce si spande: resta la stessa.
                o.color = i.color.rgb * (_Strength * max(0.12 + 0.5 * _Cover, i.size.x / wide));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(i.color, _Cover * saturate(max(i.color.r, max(i.color.g, i.color.b)) * 1.5)); }
            ENDHLSL
        }
    }
}

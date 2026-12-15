Shader "Noctal/Solar Light"
{
    Properties
    {
        _Mode ("Haz, origen, chispa, impacto", Float) = 0
        _Strength ("Intensidad", Float) = 1
        _BeamLength ("Longitud", Float) = 1
        _Clock ("Tiempo de juego", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            float _Mode, _Strength, _BeamLength, _Clock;

            static const half3 Copper = half3(.48, .14, .023);
            static const half3 Amber = half3(1, .49, .07);
            static const half3 Gold = half3(1, .76, .26);
            static const half3 Ivory = half3(1, .99, .79);

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            half4 beam(float2 uv, float frame)
            {
                // The columns keep their world spacing as the ray reaches a wall.
                float column = floor(uv.x * _BeamLength * 32);
                float row = abs(floor((uv.y - .5) * 14 + .5));
                float sweep = column - frame * 2;
                float dash = frac(sweep / 13) * 13;
                float spark = frac((column + frame) / 21) * 21;
                float brokenEdge = frac((column + floor(frame / 2)) / 7) * 7;

                if (row <= 1) return half4(dash < 2 && row > 0 ? Gold : Ivory, 1);
                if (row == 2) return half4(dash < 5 ? Ivory : Gold, 1);
                if (row == 3 && brokenEdge < 5) return half4(Amber, .95);
                if (row == 4 && brokenEdge < 3) return half4(Copper, .75);
                if ((row == 5 && spark < 2) || (row == 6 && spark < 1)) return half4(Gold, .9);
                return half4(0, 0, 0, 0);
            }

            half4 burst(float2 uv, float frame, bool contact)
            {
                float2 pixel = abs(floor((uv - .5) * 14 + .5));
                float wide = max(pixel.x, pixel.y);
                float diagonal = pixel.x + pixel.y;
                float flicker = frac(frame / 4) * 4;
                float span = contact ? 6 + step(2, flicker) : 4 + step(2, flicker);

                if (min(pixel.x, pixel.y) == 0 && wide <= span)
                    return half4(wide < 3 ? Ivory : Gold, 1);
                if (diagonal <= 3) return half4(Ivory, 1);
                if (wide <= 3 && diagonal <= 5) return half4(Gold, 1);
                if (wide <= 4 && diagonal <= 6) return half4(Amber, .9);
                if (wide <= 5 && diagonal <= 7 && flicker > 0) return half4(Copper, .75);
                return half4(0, 0, 0, 0);
            }

            half4 frag(v2f i) : SV_Target
            {
                float frame = floor(_Clock * 12);
                half4 color;
                if (_Mode < .5) color = beam(i.uv, frame);
                else if (_Mode < 1.5) color = burst(i.uv, frame, false);
                else if (_Mode < 2.5)
                {
                    float2 p = abs(floor((i.uv - .5) * 4 + .5));
                    color = p.x + p.y < 1.5 ? half4(Gold, .95) : half4(0, 0, 0, 0);
                }
                else color = burst(i.uv, frame, true);
                color.a *= saturate(_Strength);
                return color;
            }
            ENDCG
        }
    }
}

Shader "Custom/DestroyHexagon"
{
    Properties
    {
        _Width ("Width", Range(0.001, 1)) = 0.1
        _Color ("Color", Color) = (1,1,1,1)
        [HDR] _Emission ("Emission", Color) = (0,0,0,1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _Width;
            fixed4 _Color;
            fixed4 _Emission;

            void Unity_Polygon_float(float2 UV, float Sides, float Width, float Height, out float Out)
            {
                const float PI = 3.14159265359;
                float aWidth = Width * cos(PI / Sides);
                float aHeight = Height * cos(PI / Sides);
                float2 uv = (UV * 2 - 1) / float2(aWidth, aHeight);
                uv.y *= -1;
                float pCoord = atan2(uv.x, uv.y);
                float r = 2 * PI / Sides;
                float distance = cos(floor(0.5 + pCoord / r) * r - pCoord) * length(uv);
                Out = saturate((1 - distance) / fwidth(distance));
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float innerPolygon;
                float outerPolygon;

                Unity_Polygon_float(i.uv, 6.0, 1.0, 1.0, innerPolygon);

                float outerSize = 1.0 - _Width;
                Unity_Polygon_float(i.uv, 6.0, outerSize, outerSize, outerPolygon);

                float outline = saturate(innerPolygon - outerPolygon);

                fixed3 finalColor = _Color.rgb + _Emission.rgb;

                float finalAlpha = outline * _Color.a;

                return fixed4(finalColor, finalAlpha);
            }
            ENDCG
        }
    }
    FallBack "Hidden/InternalErrorShader"
}
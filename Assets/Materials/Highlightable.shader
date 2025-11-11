Shader "Custom/Highlightable"
{
    Properties
    {
        _Color ("Color (A)", Color) = (1,1,1,1)

        _HighlightProgress ("Highlight Progress (T)", Range(0, 1)) = 0.0

        _EndColor ("End Color (B)", Color) = (1,0,0,1)

        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        struct Input
        {
            float2 uv_MainTex;
        };

        fixed4 _Color;
        fixed4 _EndColor;
        half _HighlightProgress;
        half _Glossiness;
        half _Metallic;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 interpolatedColor = lerp(_Color, _EndColor, _HighlightProgress);

            o.Albedo = interpolatedColor.rgb;
            
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            
            o.Alpha = interpolatedColor.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
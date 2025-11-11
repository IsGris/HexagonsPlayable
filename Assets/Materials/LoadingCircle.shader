Shader "Custom/LoadingCircle"
{
    //
    // PROPERTIES
    // --------------------------------------------------
    Properties
    {
        // Standard UI Properties
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // New Properties, as requested
        _CirclesOutline ("Circles Outline", Range(0.001, 0.1)) = 0.01
        _OutlineColorMultiplier ("Outline Color Multiplier", Range(0, 5)) = 1.0
        _MinCirclesDistance ("Min Circles Distance", Range(0.01, 1)) = 0.1
        _MaxCirclesDistance ("Max Circles Distance", Range(0.01, 1)) = 0.2
        _MinCirclesSize ("Min Circles Size", Range(0.01, 1)) = 0.05
        _MaxCirclesSize ("Max Circles Size", Range(0.01, 1)) = 0.1
        _BGTimeMultiplier ("BG Time Multiplier", Range(0, 10)) = 1.0
        _BGCellsDensity ("BG Cells Density", Range(1, 50)) = 10.0

        // Standard UI Masking Properties
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use UI Alpha Clip", Float) = 0
    }

    //
    // SUB-SHADER
    // --------------------------------------------------
    SubShader
    {
        // Tags required for UI
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True" 
        }

        // Stencil Settings for Masking
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        // Standard Settings for UI
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode] // Uses ZTest setting from UI

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Directive for Alpha Clip support (masking)
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            // Include standard libraries
            #include "UnityCG.cginc"
            #include "UnityUI.cginc" // Required for ZTest and others

            //------------------------------------------------------------------
            // PROPERTY DECLARATION
            //------------------------------------------------------------------
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; // Color from Image component
                float _CirclesOutline;
                float _OutlineColorMultiplier;
                float _MinCirclesDistance;
                float _MaxCirclesDistance;
                float _MinCirclesSize;
                float _MaxCirclesSize;
                float _BGTimeMultiplier;
                float _BGCellsDensity;
            CBUFFER_END

            sampler2D _MainTex; // Texture from Image (not used, but needed)

            //------------------------------------------------------------------
            // STRUCTURES
            //------------------------------------------------------------------
            struct appdata
            {
                float4 vertex   : POSITION;
                float2 uv       : TEXCOORD0;
                float4 color    : COLOR; // Color from Image component
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float4 color    : COLOR; // Pass color to frag
            };

            //------------------------------------------------------------------
            // VERTEX SHADER (for Canvas)
            //------------------------------------------------------------------
            v2f vert(appdata v)
            {
                v2f o;
                // UI vertices are already in the correct space
                o.vertex = UnityObjectToClipPos(v.vertex); // FIXED: Was UnityWorldToClipPos
                o.uv = v.uv;
                o.color = v.color; // Pass color from Image
                return o;
            }

            //------------------------------------------------------------------
            // HELPER FUNCTIONS (Preserved)
            //------------------------------------------------------------------

            // Applies Tiling and Offset to UV
            void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
            {
                Out = UV * Tiling + Offset;
            }

            // Generates an ellipse/circle with anti-aliasing
            void Unity_Ellipse_float(float2 UV, float Width, float Height, out float4 Out)
            {
                float2 centeredUV = UV * 2 - 1;
                float d = length(centeredUV / float2(Width, Height));
                float result = saturate((1 - d) / fwidth(d));
                Out = float4(result, result, result, result);
            }

            // Rotates UV around the center (in Radians)
            void Unity_Rotate_Radians_float(float2 UV, float2 Center, float Rotation, out float2 Out)
            {
                UV -= Center;
                float s = sin(Rotation);
                float c = cos(Rotation);
                float2x2 rMatrix = float2x2(c, -s, s, c);
                UV.xy = mul(rMatrix, UV.xy);
                UV += Center;
                Out = UV;
            }

            // Rotates UV around the center (in Degrees)
            void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
            {
                Rotation = Rotation * (3.1415926f / 180.0f);
                UV -= Center;
                float s = sin(Rotation);
                float c = cos(Rotation);
                float2x2 rMatrix = float2x2(c, -s, s, c);
                UV.xy = mul(rMatrix, UV.xy);
                UV += Center;
                Out = UV;
            }

            // Main function for 8 circles (Preserved)
            float LoadingCircles(float2 baseUV, float circlesSize, float circlesDistance, float rotation)
            {
                float2 rotatedUV;
                Unity_Rotate_Radians_float(baseUV, float2(0.5, 0.5), rotation, rotatedUV);

                float diagonalDistance = circlesDistance / 1.41421356237; // sqrt(2)
                float totalResult = 0.0f;
                
                const float2 offsets[8] = {
                    float2(circlesDistance, 0),
                    float2(0, circlesDistance),
                    float2(-circlesDistance, 0),
                    float2(0, -circlesDistance),
                    float2(diagonalDistance, -diagonalDistance),
                    float2(-diagonalDistance, diagonalDistance),
                    float2(diagonalDistance, diagonalDistance),
                    float2(-diagonalDistance, -diagonalDistance)
                };

                float2 tiledUV;
                float4 ellipseOut;

                [unroll]
                for(int i = 0; i < 8; i++)
                {
                    Unity_TilingAndOffset_float(rotatedUV, float2(1,1), offsets[i], tiledUV);
                    Unity_Ellipse_float(tiledUV, circlesSize, circlesSize, ellipseOut);
                    totalResult += ellipseOut.x;
                }

                return saturate(totalResult);
            }

            //------------------------------------------------------------------
            // HELPER FUNCTIONS (New)
            //------------------------------------------------------------------
            
            // Linear to sRGB Color Conversion (as provided)
            void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
            {
                float3 sRGBLo = In * 12.92;
                float3 sRGBHi = (pow(max(abs(In), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
                Out = (In <= 0.0031308) ? sRGBLo : sRGBHi;
            }

            // Random Vector for Voronoi Noise (as provided)
            inline float2 unity_voronoi_noise_randomVector (float2 UV, float offset)
            {
                float2x2 m = float2x2(15.27, 47.63, 99.41, 89.98);
                UV = frac(sin(mul(UV, m)) * 46839.32);
                return float2(sin(UV.y*+offset)*0.5+0.5, cos(UV.x*offset)*0.5+0.5);
            }

            // Voronoi Noise (as provided)
            void Unity_Voronoi_float(float2 UV, float AngleOffset, float CellDensity, out float Out, out float Cells)
            {
                float2 g = floor(UV * CellDensity);
                float2 f = frac(UV * CellDensity);
                float t = 8.0;
                float3 res = float3(8.0, 0.0, 0.0);

                for(int y=-1; y<=1; y++)
                {
                    for(int x=-1; x<=1; x++)
                    {
                        float2 lattice = float2(x,y);
                        float2 offset = unity_voronoi_noise_randomVector(lattice + g, AngleOffset);
                        float d = distance(lattice + offset, f);
                        if(d < res.x)
                        {
                            res = float3(d, offset.x, offset.y);
                            Out = res.x;
                            Cells = res.y;
                        }
                    }
                }
            }


            //------------------------------------------------------------------
            // FRAGMENT SHADER (New Logic)
            //------------------------------------------------------------------
            fixed4 frag (v2f i) : SV_Target
            {
                // --- TIME ---
                // Create pulsating value [0, 1]
                float current_sin_time = (sin(_Time.y) + 1.0) * 0.5;
                // Create constant rotation
                float rotation_time = _Time.y * 2.0;

                // --- SIZE CALCULATION ---
                // currSize = Lerp(min circles size, max circles size, current_sin_time)
                float currSize = lerp(_MinCirclesSize, _MaxCirclesSize, current_sin_time);
                
                // currDistance = Lerp(min circles distance, max circles distance, current_sin_time)
                float currDistance = lerp(_MinCirclesDistance, _MaxCirclesDistance, current_sin_time);

                
                // --- LOADING CIRCLES SECTION ---

                // 1. Outline
                // outlineLoadingCircles = LoadingCircles(size = currSize + CirclesOutline, distance = currDistance, rotation = time)
                float outlineLoadingCircles = LoadingCircles(i.uv, currSize + _CirclesOutline, currDistance, rotation_time);
                
                // coloredOutlineLoadingCircle = ColorspaceConversion(x=0, y=outlineLoadingCircles * OutlineColorMultiplier, z=0)
                float3 linearOutlineColor = float3(0, outlineLoadingCircles * _OutlineColorMultiplier, 0);
                float3 coloredOutlineLoadingCircle;
                Unity_ColorspaceConversion_Linear_RGB_float(linearOutlineColor, coloredOutlineLoadingCircle);

                // 2. Main Circles
                // coloredLoadingCircles = ColorspaceConversion(x=0, y=LoadingCircles(size = currSize, distance = currDistance, rotation = time),z=0)
                float mainLoadingCircles = LoadingCircles(i.uv, currSize, currDistance, rotation_time);
                float3 linearMainColor = float3(0, mainLoadingCircles, 0);
                float3 coloredLoadingCircles;
                Unity_ColorspaceConversion_Linear_RGB_float(linearMainColor, coloredLoadingCircles);

                // 3. Combine Circles
                // loadingCirclesResult = (coloredLoadingCircles + coloredOutlineLoadingCircle) * 1.5f
                float3 loadingCirclesResult = (coloredLoadingCircles + coloredOutlineLoadingCircle) * 1.5f;


                // --- BACKGROUND SECTION ---

                // 1. Voronoi Background
                // bgVoronoi = Voronoi(AngleOffset = (current_sin_time + 100) * BGTimeMultiplier, CellDensity = BGCellsDensity).Cells
                float voronoiDist;
                float bgVoronoi; // .Cells
                Unity_Voronoi_float(i.uv, (current_sin_time + 100.0) * _BGTimeMultiplier, _BGCellsDensity, voronoiDist, bgVoronoi);

                // bgVoronoiWhiteWithoutLoading =  bgVoronoi - outlineLoadingCircles
                float bgVoronoiWhiteWithoutLoading = bgVoronoi - outlineLoadingCircles;

                // bgVoronoiColoredWithoutLoading = ColorspaceConversion(x=0,y=bgVoronoiWhite*0.005,z=bgVoronoiWhite)
                float3 linearVoronoiColor = float3(0, bgVoronoiWhiteWithoutLoading * 0.01, bgVoronoiWhiteWithoutLoading);
                float3 bgVoronoiColoredWithoutLoading;
                Unity_ColorspaceConversion_Linear_RGB_float(linearVoronoiColor, bgVoronoiColoredWithoutLoading);

                // 2. Background Highlight Circle
                // bgHighlightCircleWhiteWithoutLoading = Ellipse(width=0.9, height=0.9) - outlineLoadingCircles
                float4 ellipseHighlight;
                Unity_Ellipse_float(i.uv, 0.9, 0.9, ellipseHighlight);
                float bgHighlightCircleWhiteWithoutLoading = ellipseHighlight.x - outlineLoadingCircles;

                // bgHighlightCircleColoredWithoutLoading = ColorspaceConversion(x=0,y=bgHighlightCircleWhiteWithoutLoading * 0.005,z=bgHighlightCircleWhiteWithoutLoading)
                float3 linearHighlightColor = float3(0, bgHighlightCircleWhiteWithoutLoading * 0.01, bgHighlightCircleWhiteWithoutLoading);
                float3 bgHighlightCircleColoredWithoutLoading;
                Unity_ColorspaceConversion_Linear_RGB_float(linearHighlightColor, bgHighlightCircleColoredWithoutLoading);
                

                // --- FINAL ASSEMBLY ---
                
                // result = loadingCirclesResult + bgHighlightCircleColoredWithoutLoading + bgVoronoiColoredWithoutLoading
                float3 result = loadingCirclesResult + bgHighlightCircleColoredWithoutLoading + bgVoronoiColoredWithoutLoading;

                // base color is set to result
                fixed4 finalColor;
                finalColor.rgb = result;

                // alpha is set to Ellipse(0.95, 0.95)
                float4 alphaEllipse;
                Unity_Ellipse_float(i.uv, 0.95, 0.95, alphaEllipse);
                finalColor.a = alphaEllipse.x;

                // --- UI MODULATION ---
                // Multiply our color and alpha by the color from the Image component
                finalColor.rgb *= i.color.rgb;
                finalColor.a *= i.color.a;

                // UI Masking Support
                #ifdef UNITY_UI_ALPHACLIP
                clip (finalColor.a - 0.001);
                #endif

                return finalColor;
            }
            ENDHLSL
        }
    }
}
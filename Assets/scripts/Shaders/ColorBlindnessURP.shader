Shader "Custom/ColorBlindnessURP"
{
    Properties
    {
        _FilterType ("Filter Type", Float) = 0
        _Intensity ("Intensity", Range(0, 1)) = 1.0
    }
    
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always
        
        Pass
        {
            Name "ColorBlindnessPass"
            
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            
            float _FilterType;
            float _Intensity;
            
            // Channel mixing matrices based on Alan Zucconi's research
            // https://www.alanzucconi.com/2015/12/16/color-blindness/
            // These are the EXACT values from scientific research
            
            // Protanopia (Red-blind) - EXACT values from research
            // Red Channel: R=56.667%, G=43.333%, B=0%
            // Green Channel: R=55.833%, G=44.167%, B=0%
            // Blue Channel: R=0%, G=24.167%, B=75.833%
            float3 ApplyProtanopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.56667 + color.g * 0.43333 + color.b * 0.0;
                result.g = color.r * 0.55833 + color.g * 0.44167 + color.b * 0.0;
                result.b = color.r * 0.0 + color.g * 0.24167 + color.b * 0.75833;
                return result;
            }
            
            // Deuteranopia (Green-blind) - EXACT values from research
            // Red Channel: R=62.5%, G=37.5%, B=0%
            // Green Channel: R=70%, G=30%, B=0%
            // Blue Channel: R=0%, G=30%, B=70%
            float3 ApplyDeuteranopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.625 + color.g * 0.375 + color.b * 0.0;
                result.g = color.r * 0.7 + color.g * 0.3 + color.b * 0.0;
                result.b = color.r * 0.0 + color.g * 0.3 + color.b * 0.7;
                return result;
            }
            
            // Tritanopia (Blue-blind) - EXACT values from research
            // Red Channel: R=95%, G=5%, B=0%
            // Green Channel: R=0%, G=43.333%, B=56.667%
            // Blue Channel: R=0%, G=47.5%, B=52.5%
            float3 ApplyTritanopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.95 + color.g * 0.05 + color.b * 0.0;
                result.g = color.r * 0.0 + color.g * 0.43333 + color.b * 0.56667;
                result.b = color.r * 0.0 + color.g * 0.475 + color.b * 0.525;
                return result;
            }
            
            // Achromatopsia (Complete color blindness) - EXACT values from research
            // All channels use the same mixing: R=29.9%, G=58.7%, B=11.4%
            // This creates a grayscale effect
            float3 ApplyAchromatopsiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.299 + color.g * 0.587 + color.b * 0.114;
                result.g = color.r * 0.299 + color.g * 0.587 + color.b * 0.114;
                result.b = color.r * 0.299 + color.g * 0.587 + color.b * 0.114;
                return result;
            }
            
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                // Use _BlitTexture that Blitter API provides (VR stereo aware)
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                
                float3 finalColor = color.rgb;
                
                // Apply colorblindness simulation filters
                if (_FilterType >= 0.5 && _FilterType < 1.5) // Protanopia (Red-blind)
                {
                        float3 simulatedColor = ApplyProtanopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulatedColor, _Intensity);
                    }
                else if (_FilterType >= 1.5 && _FilterType < 2.5) // Deuteranopia (Green-blind)
                {
                        float3 simulatedColor = ApplyDeuteranopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulatedColor, _Intensity);
                    }
                else if (_FilterType >= 2.5 && _FilterType < 3.5) // Tritanopia (Blue-blind)
                {
                        float3 simulatedColor = ApplyTritanopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulatedColor, _Intensity);
                }
                else if (_FilterType >= 3.5 && _FilterType < 4.5) // Achromatopsia (Complete Color Blindness)
                {
                    float3 achromatopsiaColor = ApplyAchromatopsiaSimulation(finalColor);
                    finalColor = lerp(finalColor, achromatopsiaColor, _Intensity);
                }
                // Normal mode (_FilterType == 0) = no changes
                
                return half4(finalColor, color.a);
            }
            ENDHLSL
        }
    }
}


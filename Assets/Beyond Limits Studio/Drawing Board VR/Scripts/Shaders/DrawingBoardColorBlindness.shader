Shader "Custom/DrawingBoardColorBlindness"
{
    Properties
    {
        _BaseMap ("Drawing Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        
        // Colorblindness parameters (set by script)
        _FilterType ("Filter Type", Float) = 0
        _Intensity ("Intensity", Range(0, 1)) = 0
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        
        Pass
        {
            Name "DrawingBoardPass"
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            // URP lighting and shadows
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            
            // VR/XR support
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half _Metallic;
                float _FilterType;
                float _Intensity;
            CBUFFER_END
            
            // Colorblindness simulation functions
            float3 ApplyProtanopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.56667 + color.g * 0.43333;
                result.g = color.r * 0.55833 + color.g * 0.44167;
                result.b = color.g * 0.24167 + color.b * 0.75833;
                return result;
            }
            
            float3 ApplyDeuteranopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.625 + color.g * 0.375;
                result.g = color.r * 0.7 + color.g * 0.3;
                result.b = color.g * 0.3 + color.b * 0.7;
                return result;
            }
            
            float3 ApplyTritanopiaSimulation(float3 color)
            {
                float3 result;
                result.r = color.r * 0.95 + color.g * 0.05;
                result.g = color.g * 0.43333 + color.b * 0.56667;
                result.b = color.g * 0.475 + color.b * 0.525;
                return result;
            }
            
            float3 ApplyAchromatopsiaSimulation(float3 color)
            {
                float gray = color.r * 0.299 + color.g * 0.587 + color.b * 0.114;
                return float3(gray, gray, gray);
            }
            
            // Main colorblindness filter (simulation only)
            float3 ApplyColorBlindnessFilter(float3 color)
            {
                float3 finalColor = color;
                
                // Apply colorblindness simulation filters
                if (_FilterType >= 0.5 && _FilterType < 1.5) // Protanopia (Red-blind)
                {
                    float3 simulated = ApplyProtanopiaSimulation(finalColor);
                    finalColor = lerp(finalColor, simulated, _Intensity);
                }
                else if (_FilterType >= 1.5 && _FilterType < 2.5) // Deuteranopia (Green-blind)
                {
                    float3 simulated = ApplyDeuteranopiaSimulation(finalColor);
                    finalColor = lerp(finalColor, simulated, _Intensity);
                }
                else if (_FilterType >= 2.5 && _FilterType < 3.5) // Tritanopia (Blue-blind)
                {
                    float3 simulated = ApplyTritanopiaSimulation(finalColor);
                    finalColor = lerp(finalColor, simulated, _Intensity);
                }
                else if (_FilterType >= 3.5 && _FilterType < 4.5) // Achromatopsia (Complete colorblindness)
                {
                    float3 grayscale = ApplyAchromatopsiaSimulation(finalColor);
                    finalColor = lerp(finalColor, grayscale, _Intensity);
                }
                // Normal mode (_FilterType == 0) = no changes
                
                return finalColor;
            }
            
            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                output.normalWS = normalInputs.normalWS;
                
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                
                return output;
            }
            
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                // Sample the drawing texture (contains original colors)
                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texColor.rgb * _BaseColor.rgb;
                half alpha = texColor.a * _BaseColor.a;
                
                // Apply colorblindness transformation to the albedo
                half3 transformedAlbedo = ApplyColorBlindnessFilter(albedo);
                
                // Setup for lighting calculations
                half3 normalWS = normalize(input.normalWS);
                half3 viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                
                // Get main light with shadows
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                    Light mainLight = GetMainLight(shadowCoord);
                #else
                    Light mainLight = GetMainLight();
                #endif
                
                // Simple PBR-like lighting calculation
                half3 lighting = mainLight.color * mainLight.shadowAttenuation;
                
                // Lambert diffuse
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = transformedAlbedo * lighting * NdotL;
                
                // Add ambient/indirect lighting
                half3 ambient = transformedAlbedo * half3(unity_SHAr.w, unity_SHAg.w, unity_SHAb.w);
                
                // Simple specular (Blinn-Phong)
                half3 halfDir = normalize(mainLight.direction + viewDirectionWS);
                half NdotH = saturate(dot(normalWS, halfDir));
                half specularPower = exp2(10 * _Smoothness + 1);
                half3 specular = mainLight.color * pow(NdotH, specularPower) * _Smoothness * mainLight.shadowAttenuation;
                
                // Combine lighting
                half3 finalColor = ambient + diffuse + specular * _Metallic;
                
                // Add additional lights
                #ifdef _ADDITIONAL_LIGHTS
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                    {
                        Light light = GetAdditionalLight(lightIndex, input.positionWS);
                        half NdotL2 = saturate(dot(normalWS, light.direction));
                        half3 attenuatedLight = light.color * light.distanceAttenuation * light.shadowAttenuation;
                        finalColor += transformedAlbedo * attenuatedLight * NdotL2;
                    }
                #endif
                
                // Apply fog
                finalColor = MixFog(finalColor, input.fogFactor);
                
                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
        
        // Shadow caster pass for proper shadow rendering
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            
            ZWrite On
            ZTest LEqual
            ColorMask 0
            
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            
            // VR/XR support
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            float3 _LightDirection;
            
            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return output;
            }
            
            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                return 0;
            }
            ENDHLSL
        }
    }
    
    FallBack "Universal Render Pipeline/Lit"
}


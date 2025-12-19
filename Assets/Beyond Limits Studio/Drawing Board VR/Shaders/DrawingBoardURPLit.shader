Shader "Custom/DrawingBoardURPLit"
{
    Properties
    {
        // Base Properties (like URP Lit)
        _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Color", Color) = (1,1,1,1)
        
        // PBR Properties
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        
        // Normal Map
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1.0
        
        // Occlusion
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0.0, 1.0)) = 1.0
        
        // Emission
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}
        
        // Colorblindness Control
        _ApplyColorBlindness("Apply Color Blindness", Float) = 1.0
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline" 
            "Queue" = "Geometry"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment

            // Universal Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            // Unity defined keywords
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            
            // VR Support
            #pragma multi_compile _ _STEREO_INSTANCING_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Global Colorblindness parameters
            float _GlobalColorBlindnessFilterType;
            float _GlobalColorBlindnessIntensity;
            float _GlobalColorBlindnessRedAdjustment;
            float _GlobalColorBlindnessGreenAdjustment;
            float _GlobalColorBlindnessUseCorrectionMode;

            // Texture and Sampler declarations
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            
            TEXTURE2D(_OcclusionMap);
            SAMPLER(sampler_OcclusionMap);
            
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Metallic;
                float _Smoothness;
                float _BumpScale;
                float _OcclusionStrength;
                float4 _EmissionColor;
                float _ApplyColorBlindness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 tangentOS    : TANGENT;
                float2 texcoord     : TEXCOORD0;
                float2 lightmapUV   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS               : SV_POSITION;
                float2 uv                       : TEXCOORD0;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 1);
                float3 positionWS               : TEXCOORD2;
                float3 normalWS                 : TEXCOORD3;
                float4 tangentWS                : TEXCOORD4;
                float3 viewDirWS                : TEXCOORD5;
                half4 fogFactorAndVertexLight   : TEXCOORD6;
                float4 shadowCoord              : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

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

            // Colorblindness correction functions
            float3 ApplyRedBlindCorrection(float3 color)
            {
                float3 corrected = color;
                corrected.g = saturate(corrected.g * 1.25);
                corrected.b = saturate(corrected.b + color.r * 0.6);
                corrected.r = saturate(corrected.r * 0.65);
                
                float redGreenDiff = abs(corrected.r - corrected.g);
                if (redGreenDiff < 0.3)
                {
                    if (corrected.r > corrected.g)
                    {
                        corrected.b = saturate(corrected.b + 0.35);
                        corrected.r = saturate(corrected.r * 1.15);
                    }
                    else
                    {
                        corrected.g = saturate(corrected.g * 1.35);
                        corrected.r = saturate(corrected.r * 0.75);
                    }
                }
                return corrected;
            }

            float3 ApplyGreenBlindCorrection(float3 color)
            {
                float3 corrected = color;
                corrected.r = saturate(corrected.r * 1.25);
                corrected.b = saturate(corrected.b + color.g * 0.5);
                corrected.r = saturate(corrected.r + color.g * 0.35);
                corrected.g = saturate(corrected.g * 0.7);
                
                float redGreenDiff = abs(corrected.r - corrected.g);
                if (redGreenDiff < 0.3)
                {
                    if (corrected.r > corrected.g)
                    {
                        corrected.r = saturate(corrected.r * 1.35);
                        corrected.g = saturate(corrected.g * 0.65);
                    }
                    else
                    {
                        corrected.b = saturate(corrected.b + 0.35);
                        corrected.g = saturate(corrected.g * 0.85);
                    }
                }
                return corrected;
            }

            float3 ApplyBlueBlindCorrection(float3 color)
            {
                float3 corrected = color;
                corrected.g = saturate(corrected.g + color.b * 0.6);
                corrected.r = saturate(corrected.r + color.b * 0.5);
                
                float yellow = (corrected.r + corrected.g) * 0.5;
                if (yellow > 0.25 && color.b > 0.15)
                {
                    corrected.r = saturate(corrected.r * 1.45);
                    corrected.g = saturate(corrected.g * 1.35);
                    corrected.b = saturate(corrected.b * 0.55);
                }
                else if (color.b > 0.35)
                {
                    corrected.g = saturate(corrected.g + color.b * 0.7);
                    corrected.r = saturate(corrected.r + color.b * 0.35);
                }
                return corrected;
            }

            float3 ApplyPersonalAdjustments(float3 color, float redAdj, float greenAdj)
            {
                float3 adjusted = color;
                
                float redStrength = redAdj * 0.5;
                if (redStrength > 0.01)
                {
                    adjusted.r = saturate(adjusted.r + redStrength * 0.4);
                    adjusted.r = saturate(adjusted.r * (1.0 + redStrength * 0.3));
                }
                
                float greenStrength = greenAdj * 0.5;
                if (greenStrength > 0.01)
                {
                    adjusted.g = saturate(adjusted.g + greenStrength * 0.4);
                    adjusted.g = saturate(adjusted.g * (1.0 + greenStrength * 0.3));
                }
                
                return adjusted;
            }

            float3 ApplyColorBlindnessFilter(float3 inputColor)
            {
                float filterType = _GlobalColorBlindnessFilterType;
                float intensity = _GlobalColorBlindnessIntensity;
                float redAdjustment = _GlobalColorBlindnessRedAdjustment;
                float greenAdjustment = _GlobalColorBlindnessGreenAdjustment;
                float useCorrectionMode = _GlobalColorBlindnessUseCorrectionMode;
                
                // Skip for normal vision
                if (filterType < 0.5)
                {
                    return inputColor;
                }
                
                float3 finalColor = inputColor;
                
                float remappedRed = redAdjustment + 1.0;
                float remappedGreen = greenAdjustment + 1.0;
                
                bool hasPersonalAdjustments = remappedRed > 0.01 || remappedGreen > 0.01;
                
                if (hasPersonalAdjustments)
                {
                    finalColor = ApplyPersonalAdjustments(finalColor, remappedRed, remappedGreen);
                }
                
                if (filterType >= 0.5 && filterType < 1.5)
                {
                    if (useCorrectionMode > 0.5)
                    {
                        float3 corrected = ApplyRedBlindCorrection(finalColor);
                        finalColor = lerp(finalColor, corrected, intensity);
                    }
                    else
                    {
                        float3 simulated = ApplyProtanopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulated, intensity);
                    }
                }
                else if (filterType >= 1.5 && filterType < 2.5)
                {
                    if (useCorrectionMode > 0.5)
                    {
                        float3 corrected = ApplyGreenBlindCorrection(finalColor);
                        finalColor = lerp(finalColor, corrected, intensity);
                    }
                    else
                    {
                        float3 simulated = ApplyDeuteranopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulated, intensity);
                    }
                }
                else if (filterType >= 2.5 && filterType < 3.5)
                {
                    if (useCorrectionMode > 0.5)
                    {
                        float3 corrected = ApplyBlueBlindCorrection(finalColor);
                        finalColor = lerp(finalColor, corrected, intensity);
                    }
                    else
                    {
                        float3 simulated = ApplyTritanopiaSimulation(finalColor);
                        finalColor = lerp(finalColor, simulated, intensity);
                    }
                }
                else if (filterType >= 3.5 && filterType < 4.5)
                {
                    float3 grayscale = ApplyAchromatopsiaSimulation(finalColor);
                    finalColor = lerp(finalColor, grayscale, intensity);
                }
                
                return finalColor;
            }

            Varyings LitPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.normalWS = normalInput.normalWS;
                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);
                output.positionWS = vertexInput.positionWS;
                output.positionCS = vertexInput.positionCS;
                output.viewDirWS = GetWorldSpaceViewDir(vertexInput.positionWS);

                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
                half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);

                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(output.normalWS.xyz, output.vertexSH);

                output.shadowCoord = GetShadowCoord(vertexInput);

                return output;
            }

            half4 LitPassFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample textures with linear filtering for smooth lines
                half4 albedoAlpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                albedoAlpha *= _BaseColor;

                // Handle transparent/black pixels as white
                if (albedoAlpha.a < 0.01 || (albedoAlpha.r < 0.01 && albedoAlpha.g < 0.01 && albedoAlpha.b < 0.01))
                {
                    albedoAlpha = half4(1.0, 1.0, 1.0, 1.0);
                }

                half3 albedo = albedoAlpha.rgb;
                half alpha = albedoAlpha.a;

                // Normal mapping
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                float sgn = input.tangentWS.w;
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                half3 normalWS = TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS.xyz));
                normalWS = NormalizeNormalPerPixel(normalWS);

                // Occlusion
                half occlusion = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).g;
                occlusion = lerp(1.0, occlusion, _OcclusionStrength);

                // Emission
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;

                // Setup lighting data
                InputData inputData;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = SafeNormalize(input.viewDirWS);
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactorAndVertexLight.x;
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);

                // Setup surface data
                SurfaceData surfaceData;
                surfaceData.albedo = albedo;
                surfaceData.metallic = _Metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.emission = emission;
                surfaceData.occlusion = occlusion;
                surfaceData.alpha = alpha;
                surfaceData.clearCoatMask = 0.0h;
                surfaceData.clearCoatSmoothness = 0.0h;

                // Calculate lighting using URP's PBR lighting
                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                // Apply colorblindness filter to the lit result
                if (_ApplyColorBlindness > 0.5)
                {
                    color.rgb = ApplyColorBlindnessFilter(color.rgb);
                }

                // Apply fog
                color.rgb = MixFog(color.rgb, inputData.fogCoord);

                return color;
            }

            ENDHLSL
        }

        // Shadow Caster Pass
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
            };

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return positionCS;
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = GetShadowPositionHClip(input);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        // DepthOnly Pass
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 position     : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.position.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}


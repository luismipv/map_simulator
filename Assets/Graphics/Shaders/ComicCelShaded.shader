Shader "Custom/ComicCelShaded"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _SpecularMask("Specular Mask", Range(0, 1)) = 0.85
        _ShadowReceiveStrength("Shadow Receive Strength", Range(0, 1)) = 0.85
        _RimMask("Rim Mask", Range(0, 1)) = 1.0
        _HalftoneMask("Halftone Mask", Range(0, 1)) = 1.0
        _TopCapBlend("Diorama Top Cap Blend", Range(0, 1)) = 0.0
        _TopCapColor("Diorama Top Cap Color", Color) = (0.243, 0.196, 0.337, 1)
        _RedToSlateBlend("Red Upholstery To Slate Blend", Range(0, 1)) = 0.0
        _SlateReplaceColor("Slate Replace Color", Color) = (0.455, 0.545, 0.651, 1)
        _OutlineGroup("Outline Weight (0=Mueble suave, 1=Alumno negro)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 200

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SpecularMask;
                half _ShadowReceiveStrength;
                half _RimMask;
                half _HalftoneMask;
                half _TopCapBlend;
                half4 _TopCapColor;
                half _RedToSlateBlend;
                half4 _SlateReplaceColor;
                half _OutlineGroup;
            CBUFFER_END

            // Global comic style parameters pushed by ComicStyleSettings
            float _GlobalComicInitialized;
            float _GlobalComicShadowThreshold;
            float _GlobalComicShadowSmoothness;
            half4 _GlobalComicShadowTint;
            float _GlobalComicShadowIntensity;
            float _GlobalComicMidtoneThreshold;
            float _GlobalComicMidtoneStrength;
            float _GlobalComicShadowReceive;
            float _GlobalComicHalftoneStrength;
            float _GlobalComicHalftoneScale;
            float _GlobalComicRimIntensity;
            float _GlobalComicRimThreshold;
            half4 _GlobalComicRimColor;
            float _GlobalComicSpecularIntensity;
            float _GlobalComicSpecularSize;
            float _GlobalComicSaturation;
            float _GlobalComicBrightness;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS   = NormalizeNormalPerVertex(normalInputs.normalWS);
                output.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                bool useGlobals = _GlobalComicInitialized > 0.5;

                float shadowThresh        = useGlobals ? _GlobalComicShadowThreshold  : 0.06;
                float shadowSmooth        = max(0.001, useGlobals ? _GlobalComicShadowSmoothness : 0.015);
                half3 shadowTint          = useGlobals ? _GlobalComicShadowTint.rgb   : half3(0.43, 0.36, 0.58);
                float shadowIntensity     = useGlobals ? _GlobalComicShadowIntensity  : 0.58;
                float midThresh           = useGlobals ? _GlobalComicMidtoneThreshold : 0.38;
                float midtoneStrength     = useGlobals ? _GlobalComicMidtoneStrength  : 0.12;
                float globalShadowReceive = useGlobals ? _GlobalComicShadowReceive    : 0.85;
                float halftoneStrength    = useGlobals ? _GlobalComicHalftoneStrength : 0.16;
                float halftoneScale       = useGlobals ? _GlobalComicHalftoneScale    : 170.0;
                float rimIntensity        = useGlobals ? _GlobalComicRimIntensity     : 0.18;
                float rimThresh           = useGlobals ? _GlobalComicRimThreshold     : 0.74;
                half3 rimColor            = useGlobals ? _GlobalComicRimColor.rgb     : half3(1.0, 0.965, 0.88);
                float specIntensity       = useGlobals ? _GlobalComicSpecularIntensity : 0.16;
                float specSize            = useGlobals ? _GlobalComicSpecularSize     : 0.045;
                float saturation          = useGlobals ? _GlobalComicSaturation       : 1.16;
                float brightness          = useGlobals ? _GlobalComicBrightness       : 1.06;

                // Base albedo with optional red-to-slate upholstery remap (keeps black/silver hardware untouched)
                half3 rawAlbedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                if (_RedToSlateBlend > 0.001)
                {
                    float redness = rawAlbedo.r - max(rawAlbedo.g, rawAlbedo.b);
                    float redMask = smoothstep(0.14, 0.28, redness) * _RedToSlateBlend;
                    float rLum = dot(rawAlbedo, float3(0.299, 0.587, 0.114));
                    half3 slateCol = _SlateReplaceColor.rgb * lerp(0.75, 1.25, saturate(rLum * 1.4));
                    rawAlbedo = lerp(rawAlbedo, slateCol, redMask);
                }

                // Vibrant comic saturation & brightness boost
                float luma = dot(rawAlbedo, float3(0.299, 0.587, 0.114));
                half3 albedo = saturate(lerp(half3(luma, luma, luma), rawAlbedo, saturation) * brightness);

                float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Main directional light with shadow
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float NdotL = dot(normalWS, mainLight.direction);
                float shadowAtten = lerp(1.0, mainLight.shadowAttenuation, _ShadowReceiveStrength * globalShadowReceive);
                float lightTerm = NdotL * shadowAtten;

                // 3-Tone Comic Cel Ramp (Shadow / Midtone / Lit)
                float shadowBand = smoothstep(shadowThresh - shadowSmooth, shadowThresh + shadowSmooth, lightTerm);
                float midBand    = smoothstep(midThresh - shadowSmooth, midThresh + shadowSmooth, lightTerm);

                half3 shadowCol = albedo * lerp(half3(1.0, 1.0, 1.0), shadowTint, shadowIntensity);
                half3 midCol    = albedo * (1.0 - midtoneStrength);
                half3 litCol    = albedo;

                half3 celColor = lerp(shadowCol, lerp(midCol, litCol, midBand), shadowBand);

                // Screen-space rotated Ben-Day halftone dots in shadow & transition bands
                halftoneStrength *= _HalftoneMask;
                if (halftoneStrength > 0.001)
                {
                    float2 screenUV = input.positionCS.xy / max(_ScreenParams.y, 1.0);
                    const float cos45 = 0.70710678;
                    const float sin45 = 0.70710678;
                    float2 rotUV = float2(
                        screenUV.x * cos45 - screenUV.y * sin45,
                        screenUV.x * sin45 + screenUV.y * cos45);
                    float2 cell = frac(rotUV * halftoneScale) - 0.5;
                    float dist = length(cell);

                    float shadowMask = (1.0 - shadowBand) * 0.7 + (1.0 - midBand) * shadowBand * 0.45;
                    float dotRadius = 0.34 * saturate(shadowMask);
                    float dotMask = 1.0 - smoothstep(dotRadius - 0.06, dotRadius + 0.06, dist);
                    dotMask *= step(0.05, shadowMask);

                    half3 dotTint = shadowCol * lerp(half3(1.0, 1.0, 1.0), shadowTint * 0.55, 0.85);
                    celColor = lerp(celColor, dotTint, dotMask * halftoneStrength);
                }

                // Apply subtle light color tint while keeping cel readability bright
                half3 mainLightTint = lerp(half3(1.0, 1.0, 1.0), min(mainLight.color, half3(1.35, 1.35, 1.35)), 0.35);
                half3 finalColor = celColor * mainLightTint;

                // Stepped comic specular highlight (tinted with albedo to avoid harsh white polygons on dark hair)
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfDir));
                float specStep = smoothstep(1.0 - specSize, 1.0 - specSize + 0.015, NdotH) * shadowBand * _SpecularMask;
                half3 specCol = lerp(albedo, mainLight.color, 0.55);
                finalColor += specStep * specIntensity * specCol;

                // Stepped comic rim light (blended with albedo for clean illustrated highlights)
                float rimRaw = (1.0 - saturate(dot(normalWS, viewDirWS))) * pow(saturate(NdotL + 0.35), 0.5);
                float rimStep = smoothstep(rimThresh - 0.03, rimThresh + 0.03, rimRaw) * _RimMask * shadowAtten;
                half3 rimTint = lerp(albedo, rimColor, 0.55);
                finalColor += rimStep * rimIntensity * rimTint;

                // Cel-stepped additional lights
                #ifdef _ADDITIONAL_LIGHTS
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                {
                    Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                    float NdotLAdd = dot(normalWS, addLight.direction);
                    float addStep = smoothstep(0.05, 0.12, NdotLAdd);
                    finalColor += addStep * addLight.distanceAttenuation * addLight.color * albedo * 0.5;
                }
                #endif

                // Gentle ambient SH lift so shadows keep cool comic purple tone without crushing to black
                half3 ambientSH = max(SampleSH(normalWS), half3(0.12, 0.10, 0.18));
                finalColor += ambientSH * albedo * 0.22;

                // Architectural diorama top-cap rim on horizontal upward-facing wall tops
                if (_TopCapBlend > 0.001)
                {
                    float topMask = smoothstep(0.82, 0.90, normalWS.y) * _TopCapBlend;
                    finalColor = lerp(finalColor, _TopCapColor.rgb, topMask);
                }

                finalColor = MixFog(finalColor, input.fogFactor);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SpecularMask;
                half _ShadowReceiveStrength;
                half _RimMask;
                half _HalftoneMask;
                half _TopCapBlend;
                half4 _TopCapColor;
                half _RedToSlateBlend;
                half4 _SlateReplaceColor;
                half _OutlineGroup;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                positionCS = ApplyShadowClamping(positionCS);
                return positionCS;
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = GetShadowPositionHClip(input);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SpecularMask;
                half _ShadowReceiveStrength;
                half _RimMask;
                half _HalftoneMask;
                half _TopCapBlend;
                half4 _TopCapColor;
                half _RedToSlateBlend;
                half4 _SlateReplaceColor;
                half _OutlineGroup;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_RENDERING_LAYERS
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SpecularMask;
                half _ShadowReceiveStrength;
                half _RimMask;
                half _HalftoneMask;
                half _TopCapBlend;
                half4 _TopCapColor;
                half _RedToSlateBlend;
                half4 _SlateReplaceColor;
                half _OutlineGroup;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 tangentOS  : TANGENT;
                float3 normal     : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normal, input.tangentOS);
                output.normalWS = NormalizeNormalPerVertex(normalInput.normalWS);
                return output;
            }

            void DepthNormalsFragment(
                Varyings input,
                out half4 outNormalWS : SV_Target0
                #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
                #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(input.normalWS);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    outNormalWS = half4(packedNormalWS, _OutlineGroup);
                #else
                    float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                    outNormalWS = half4(normalWS, _OutlineGroup);
                #endif

                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

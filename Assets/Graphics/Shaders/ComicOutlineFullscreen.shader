Shader "Custom/ComicOutlineFullscreen"
{
    Properties
    {
        _OutlineThickness("Outline Thickness (px)", Range(0, 8)) = 2.0
        _OutlineCornerRoundness("Outline Corner Roundness (0=Recto, 1=Redondo)", Range(0, 1)) = 0.0
        _OutlineColor("Outline Color", Color) = (0.118, 0.086, 0.188, 1)
        _OutlineOpacity("Outline Opacity", Range(0, 1)) = 0.92
        _FurnitureOutlineColor("Furniture Outline Color", Color) = (0.29, 0.23, 0.24, 1)
        _FurnitureOutlineOpacity("Furniture Outline Opacity", Range(0, 1)) = 0.52
        _FurnitureOutlineScale("Furniture Outline Thickness Scale", Range(0.2, 1.2)) = 0.68
        _DepthThreshold("Depth Threshold", Range(0.05, 2.5)) = 0.22
        _NormalThreshold("Normal Threshold", Range(0.05, 1.5)) = 0.85
        _CreaseStrength("Interior Crease Strength", Range(0, 1)) = 0.0
        _DepthNormalThreshold("Grazing Angle Threshold", Range(0.1, 0.95)) = 0.5
        _DepthNormalThresholdScale("Grazing Angle Scale", Range(0, 12)) = 6.0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ComicOutlinePass"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _OutlineThickness;
                float _OutlineCornerRoundness;
                half4 _OutlineColor;
                float _OutlineOpacity;
                half4 _FurnitureOutlineColor;
                float _FurnitureOutlineOpacity;
                float _FurnitureOutlineScale;
                float _DepthThreshold;
                float _NormalThreshold;
                float _CreaseStrength;
                float _DepthNormalThreshold;
                float _DepthNormalThresholdScale;
            CBUFFER_END

            // Global comic outline parameters pushed by ComicStyleSettings
            float _GlobalComicInitialized;
            float _GlobalComicOutlineEnabled;
            float _GlobalComicOutlineThickness;
            float _GlobalComicOutlineCornerRoundness;
            half4 _GlobalComicOutlineColor;
            float _GlobalComicOutlineOpacity;
            half4 _GlobalComicFurnitureOutlineColor;
            float _GlobalComicFurnitureOutlineOpacity;
            float _GlobalComicFurnitureOutlineScale;
            float _GlobalComicOutlineDepthThreshold;
            float _GlobalComicOutlineNormalThreshold;
            float _GlobalComicOutlineCreaseStrength;
            float _GlobalComicOutlineGrazingThreshold;
            float _GlobalComicOutlineGrazingScale;

            float GetDepth01(float rawDepth)
            {
                float persp01 = Linear01Depth(rawDepth, _ZBufferParams);
                #if UNITY_REVERSED_Z
                    float ortho01 = 1.0 - rawDepth;
                #else
                    float ortho01 = rawDepth;
                #endif
                return lerp(persp01, ortho01, unity_OrthoParams.w);
            }

            float GetEyeDepth(float rawDepth)
            {
                float persp = LinearEyeDepth(rawDepth, _ZBufferParams);
                #if UNITY_REVERSED_Z
                    float ortho01 = 1.0 - rawDepth;
                #else
                    float ortho01 = rawDepth;
                #endif
                float ortho = lerp(_ProjectionParams.y, _ProjectionParams.z, ortho01);
                return lerp(persp, ortho, unity_OrthoParams.w);
            }

            float SampleOutlineGroup(float2 uv)
            {
                float2 clampedUV = ClampAndScaleUVForBilinear(UnityStereoTransformScreenSpaceTex(uv), _CameraNormalsTexture_TexelSize.xy);
                return SAMPLE_TEXTURE2D_X(_CameraNormalsTexture, sampler_PointClamp, clampedUV).a;
            }

            float SampleOuterPair(float2 uv, float2 dir, float2 texel, float radius, float centerD, out float pairGroup)
            {
                float2 uvA = saturate(uv + dir * texel * radius);
                float2 uvB = saturate(uv - dir * texel * radius);
                float dA = min(GetEyeDepth(SampleSceneDepth(uvA)), 500.0);
                float dB = min(GetEyeDepth(SampleSceneDepth(uvB)), 500.0);

                // Second-order outer jump: cancels flat-plane slope on floors/walls
                // and triggers ONLY on background pixels immediately outside a closer silhouette.
                float rawJumpA = max(0.0, (centerD - dA) - max(0.0, dB - centerD));
                float rawJumpB = max(0.0, (centerD - dB) - max(0.0, dA - centerD));

                float perspJumpA = (rawJumpA / max(dA, 0.1)) * 10.0;
                float perspJumpB = (rawJumpB / max(dB, 0.1)) * 10.0;
                float jumpA = lerp(perspJumpA, rawJumpA, unity_OrthoParams.w);
                float jumpB = lerp(perspJumpB, rawJumpB, unity_OrthoParams.w);

                float maxJump = max(jumpA, jumpB);
                pairGroup = 0.0;
                if (jumpA > 0.05) pairGroup = max(pairGroup, SampleOutlineGroup(uvA));
                if (jumpB > 0.05) pairGroup = max(pairGroup, SampleOutlineGroup(uvB));

                return maxJump;
            }

            float SampleOuterSilhouette(float2 uv, float2 texel, float radius, float centerD, float diagScale, out float hitGroup)
            {
                float maxJump = 0.0;
                float g;
                hitGroup = 0.0;

                float j0 = SampleOuterPair(uv, float2(1.0, 0.0), texel, radius, centerD, g);
                maxJump = max(maxJump, j0);
                if (j0 > 0.05) hitGroup = max(hitGroup, g);

                float j1 = SampleOuterPair(uv, float2(0.0, 1.0), texel, radius, centerD, g);
                maxJump = max(maxJump, j1);
                if (j1 > 0.05) hitGroup = max(hitGroup, g);

                float j2 = SampleOuterPair(uv, float2(diagScale, diagScale), texel, radius, centerD, g);
                maxJump = max(maxJump, j2);
                if (j2 > 0.05) hitGroup = max(hitGroup, g);

                float j3 = SampleOuterPair(uv, float2(diagScale, -diagScale), texel, radius, centerD, g);
                maxJump = max(maxJump, j3);
                if (j3 > 0.05) hitGroup = max(hitGroup, g);

                return maxJump;
            }

            float EvaluateMultiRingSilhouette(float2 uv, float2 texel, float thickness, float centerD, float diagScale, out float hitGroup)
            {
                hitGroup = 0.0;
                if (thickness < 0.02) return 0.0;

                float g;
                float r1 = clamp(thickness, 0.75, 1.5);
                float edgeDepth = SampleOuterSilhouette(uv, texel, r1, centerD, diagScale, g);
                if (edgeDepth > 0.05) hitGroup = max(hitGroup, g);

                if (thickness > 1.5)
                {
                    float e2 = SampleOuterSilhouette(uv, texel, thickness, centerD, diagScale, g);
                    edgeDepth = max(edgeDepth, e2);
                    if (e2 > 0.05) hitGroup = max(hitGroup, g);
                }
                if (thickness > 3.0)
                {
                    float e3 = SampleOuterSilhouette(uv, texel, thickness * 0.6, centerD, diagScale, g);
                    edgeDepth = max(edgeDepth, e3);
                    if (e3 > 0.05) hitGroup = max(hitGroup, g);
                }
                if (thickness > 5.0)
                {
                    float e4 = SampleOuterSilhouette(uv, texel, thickness * 0.8, centerD, diagScale, g);
                    edgeDepth = max(edgeDepth, e4);
                    if (e4 > 0.05) hitGroup = max(hitGroup, g);
                }

                return edgeDepth;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                bool useGlobals = _GlobalComicInitialized > 0.5;
                float enabled = useGlobals ? _GlobalComicOutlineEnabled : 1.0;
                float thickness = useGlobals ? _GlobalComicOutlineThickness : _OutlineThickness;

                if (enabled < 0.5 || thickness < 0.02)
                {
                    discard;
                }

                half4 charColor = useGlobals ? _GlobalComicOutlineColor : _OutlineColor;
                float charOpacity = useGlobals ? _GlobalComicOutlineOpacity : _OutlineOpacity;
                half4 furnColor = useGlobals ? _GlobalComicFurnitureOutlineColor : _FurnitureOutlineColor;
                float furnOpacity = useGlobals ? _GlobalComicFurnitureOutlineOpacity : _FurnitureOutlineOpacity;
                float furnScale = useGlobals ? _GlobalComicFurnitureOutlineScale : _FurnitureOutlineScale;

                float depthThresh = useGlobals ? _GlobalComicOutlineDepthThreshold : _DepthThreshold;
                float normalThresh = useGlobals ? _GlobalComicOutlineNormalThreshold : _NormalThreshold;
                float creaseStrength = useGlobals ? _GlobalComicOutlineCreaseStrength : _CreaseStrength;
                float grazingThresh = useGlobals ? _GlobalComicOutlineGrazingThreshold : _DepthNormalThreshold;
                float grazingScale = useGlobals ? _GlobalComicOutlineGrazingScale : _DepthNormalThresholdScale;
                float cornerRoundness = useGlobals ? _GlobalComicOutlineCornerRoundness : _OutlineCornerRoundness;
                float diagScale = lerp(1.0, 0.70710678, saturate(cornerRoundness));

                float2 uv = input.texcoord;
                float2 texel = _CameraDepthTexture_TexelSize.xy;
                float rawDepthC = SampleSceneDepth(uv);
                float rawDepth01 = GetDepth01(rawDepthC);
                float centerD = min(GetEyeDepth(rawDepthC), 500.0);

                // Gentle grazing-angle protection on non-sky pixels (supports Ortho & Perspective)
                float modDepthThresh = depthThresh;
                bool isSurface = rawDepth01 < 0.998;
                if (isSurface)
                {
                    float3 posWS = ComputeWorldSpacePosition(uv, rawDepthC, UNITY_MATRIX_I_VP);
                    float3 perspViewDir = normalize(_WorldSpaceCameraPos.xyz - posWS);
                    float3 orthoViewDir = normalize(UNITY_MATRIX_V[2].xyz);
                    float3 viewDirWS = lerp(perspViewDir, orthoViewDir, unity_OrthoParams.w);

                    float3 normalC = SampleSceneNormals(uv);
                    float normalLen = length(normalC);
                    normalC = normalLen > 0.0001 ? (normalC / normalLen) : float3(0.0, 1.0, 0.0);

                    float NdotV = 1.0 - saturate(dot(normalC, viewDirWS));
                    float grazingFactor = saturate((NdotV - grazingThresh) / max(1.0 - grazingThresh, 0.001));
                    modDepthThresh = depthThresh * (1.0 + grazingFactor * grazingScale * 0.25);
                }

                // Pass A: Characters (full thickness, crisp dark ink)
                float charHitGroup;
                float charDepthJump = EvaluateMultiRingSilhouette(uv, texel, thickness, centerD, diagScale, charHitGroup);
                float charEdge = (charHitGroup > 0.5)
                    ? smoothstep(modDepthThresh, modDepthThresh + 0.08, charDepthJump) * saturate(thickness)
                    : 0.0;

                // Pass B: Furniture & Environment (thinner, softer warm brown-purple ink)
                float furnThickness = thickness * clamp(furnScale, 0.2, 1.2);
                float furnHitGroup;
                float furnDepthJump = EvaluateMultiRingSilhouette(uv, texel, furnThickness, centerD, diagScale, furnHitGroup);
                float furnEdge = smoothstep(modDepthThresh, modDepthThresh + 0.08, furnDepthJump) * saturate(furnThickness);

                // Optional interior creases (off by default when creaseStrength == 0)
                float normalEdge = 0.0;
                float centerGroup = 0.0;
                if (creaseStrength > 0.001 && isSurface)
                {
                    centerGroup = SampleOutlineGroup(uv);
                    float halfScaleFloor = floor(thickness * 0.5);
                    float halfScaleCeil = max(1.0, ceil(thickness * 0.5));

                    float2 uvBL = saturate(uv - texel * halfScaleFloor);
                    float2 uvTR = saturate(uv + texel * halfScaleCeil);
                    float2 uvBR = saturate(uv + float2(texel.x * halfScaleCeil, -texel.y * halfScaleFloor));
                    float2 uvTL = saturate(uv + float2(-texel.x * halfScaleFloor, texel.y * halfScaleCeil));

                    float3 n0 = SampleSceneNormals(uvBL);
                    float3 n1 = SampleSceneNormals(uvTR);
                    float3 n2 = SampleSceneNormals(uvBR);
                    float3 n3 = SampleSceneNormals(uvTL);

                    float3 normalDiff0 = n1 - n0;
                    float3 normalDiff1 = n3 - n2;
                    float edgeNormal = sqrt(dot(normalDiff0, normalDiff0) + dot(normalDiff1, normalDiff1));
                    normalEdge = smoothstep(normalThresh, normalThresh + 0.12, edgeNormal) * creaseStrength;
                }

                // Character ink strictly wins priority over furniture ink for clear visual hierarchy
                if (charEdge > 0.01)
                {
                    return half4(charColor.rgb, charEdge * charColor.a * charOpacity);
                }

                if (normalEdge > 0.01 && centerGroup > 0.5)
                {
                    return half4(charColor.rgb, normalEdge * charColor.a * charOpacity);
                }

                float finalFurnEdge = max(furnEdge, normalEdge);
                if (finalFurnEdge > 0.001)
                {
                    return half4(furnColor.rgb, finalFurnEdge * furnColor.a * (charOpacity * furnOpacity));
                }

                discard;
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}

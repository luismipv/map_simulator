using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class ComicStyleSetup
{
    private const string SettingsPath = "Assets/Resources/ComicStyleSettings.asset";
    private const string OutlineMatPath = "Assets/Graphics/Renderer/ComicOutline.mat";
    private const string Renderer3DPath = "Assets/Graphics/Renderer/Renderer3D.asset";
    private const string CelShaderName = "Custom/ComicCelShaded";
    private const string OutlineShaderName = "Custom/ComicOutlineFullscreen";
    private const string FeatureName = "ComicOutlinePass";
    private const string MigrationV2Key = "MAP_ComicStyle_FixMagenta_V1";
    private const string MigrationV3Key = "MAP_ComicStyle_OuterSilhouette_V2";
    private const string MigrationArtPassKey = "MAP_ComicStyle_ArtPass_V2";
    private const string MigrationHierarchyAOKey = "MAP_ComicStyle_HierarchyAO_V1";
    private const string MigrationPopupIconsKey = "MAP_ComicStyle_PopupIcons_V1";
    private const string ComicIconsDir = "Assets/Resources/ComicIcons";
    private const string DeskWoodTexturePath = "Assets/Graphics/Textures/ComicDeskWood.png";
    private const string ChairSlateMatPath = "Assets/Graphics/Materials/Chair_SchoolSlate.mat";
    private const string ContactShadowTexPath = "Assets/Graphics/Textures/SoftContactShadow.png";
    private const string ContactShadowMatPath = "Assets/Graphics/Materials/ContactShadowAO.mat";

    private static readonly string[] PrefabsToClean =
    {
        "Assets/PreFabs/Silla.prefab",
        "Assets/PreFabs/Layouts/Layout_Alone.prefab",
        "Assets/PreFabs/Alumno 3D.prefab",
        "Assets/PreFabs/Alumno 3D Tutorial.prefab",
    };

    private struct MaterialSpec
    {
        public string path;
        public float specMask;
        public float rimMask;

        public MaterialSpec(string path, float specMask, float rimMask)
        {
            this.path = path;
            this.specMask = specMask;
            this.rimMask = rimMask;
        }
    }

    private static readonly MaterialSpec[] ClassroomMaterials =
    {
        new MaterialSpec("Assets/Graphics/Materials/ToonShader_Students.mat", 0.30f, 0.55f),
        new MaterialSpec("Assets/Graphics/Materials/ToonShader_Office.mat", 0.85f, 0.90f),
        new MaterialSpec("Assets/Graphics/Materials/ToonShader_Brown.mat", 0.55f, 0.75f),
        new MaterialSpec("Assets/Graphics/Materials/Officetexture.mat", 0.85f, 0.90f),
        new MaterialSpec("Assets/Graphics/Materials/StudentsTexture.mat", 0.30f, 0.55f),
        new MaterialSpec("Assets/Graphics/Materials/DeskTable.mat", 0.45f, 0.70f),
        new MaterialSpec("Assets/Graphics/Materials/DeskMetal.mat", 1.00f, 0.95f),
        new MaterialSpec("Assets/Graphics/Materials/Sofa.mat", 0.35f, 0.75f),
        new MaterialSpec("Assets/Graphics/Materials/Wall.mat", 0.08f, 0.25f),
        new MaterialSpec("Assets/Graphics/Materials/Wall_socket.mat", 0.15f, 0.35f),
        new MaterialSpec("Assets/Graphics/Materials/Walls/WallSocket.mat", 0.15f, 0.35f),
        new MaterialSpec("Assets/Graphics/Materials/Walls/WallSocket_LEFT.mat", 0.15f, 0.35f),
        new MaterialSpec("Assets/Graphics/Materials/Walls/Wall_5_LEFT.mat", 0.08f, 0.25f),
        new MaterialSpec("Assets/Graphics/Materials/BottomWall.mat", 0.15f, 0.35f),
        new MaterialSpec("Assets/Graphics/Materials/Floor.mat", 0.10f, 0.15f),
        new MaterialSpec("Assets/Graphics/Materials/SubFloor.mat", 0.10f, 0.15f),
    };

    private static int autoInitAttempts = 0;
    private const int MaxAutoInitAttempts = 5;

    static ComicStyleSetup()
    {
        EditorApplication.delayCall += AutoInitializeOnce;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall += AutoInitializeOnce;
        }
    }

    private static void AutoInitializeOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Shader celShader = Shader.Find(CelShaderName);
        Shader outlineShader = Shader.Find(OutlineShaderName);
        if (celShader == null || outlineShader == null)
        {
            if (autoInitAttempts < MaxAutoInitAttempts)
            {
                autoInitAttempts++;
                EditorApplication.delayCall += AutoInitializeOnce;
            }
            return;
        }

        ComicStyleSettings settings = EnsureSettingsAsset();
        bool settingsUpdated = false;
        bool runV2Migration = !EditorPrefs.GetBool(MigrationV2Key, false);

        Material outlineMat = EnsureOutlineMaterial(outlineShader);
        bool rendererChanged = WireRenderer3D(outlineMat);
        int upgradedCount = UpgradeClassroomMaterials(celShader, runV2Migration);
        int cleanedRenderers = 0;

        if (runV2Migration)
        {
            cleanedRenderers = CleanMissingMaterialSlots();

            if (Mathf.Approximately(settings.rimIntensity, 0.38f) &&
                Mathf.Approximately(settings.specularIntensity, 0.42f))
            {
                settings.outlineThickness = 1.8f;
                settings.depthThreshold = 0.24f;
                settings.rimIntensity = 0.18f;
                settings.rimThreshold = 0.74f;
                settings.specularIntensity = 0.16f;
                settings.specularSize = 0.045f;
                EditorUtility.SetDirty(settings);
                settingsUpdated = true;
            }

            EditorPrefs.SetBool(MigrationV2Key, true);
        }

        if (!EditorPrefs.GetBool(MigrationV3Key, false))
        {
            settings.outlineThickness = 2.0f;
            settings.depthThreshold = 0.22f;
            settings.normalThreshold = 0.85f;
            settings.creaseStrength = 0.0f;
            EditorUtility.SetDirty(settings);
            settingsUpdated = true;
            EditorPrefs.SetBool(MigrationV3Key, true);
        }

        int artPassChanges = 0;
        if (!EditorPrefs.GetBool(MigrationArtPassKey, false))
        {
            artPassChanges = ApplyIllustratedClassroomPalette(celShader);
            EditorPrefs.SetBool(MigrationArtPassKey, true);
        }

        if (!EditorPrefs.GetBool(MigrationHierarchyAOKey, false))
        {
            artPassChanges += ApplyHierarchyAOAndStorytelling(celShader);
            EditorPrefs.SetBool(MigrationHierarchyAOKey, true);
        }

        if (!EditorPrefs.GetBool(MigrationPopupIconsKey, false) || !AllComicPopupIconsExist())
        {
            artPassChanges += EnsureComicPopupIcons();
            EditorPrefs.SetBool(MigrationPopupIconsKey, true);
        }

        settings.ApplyToGlobals();

        if (rendererChanged || upgradedCount > 0 || settingsUpdated || cleanedRenderers > 0 || artPassChanges > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ComicStyleSetup] Listo: Outline '{FeatureName}' en Renderer3D, {upgradedCount} materiales actualizados, {cleanedRenderers} renderers limpiados, {artPassChanges} cambios de paleta ilustrada / AO / jerarquía.");
        }
    }

    [MenuItem("MAP Simulator/Comic Style/Regenerate Popup Icons")]
    public static void RegeneratePopupIconsMenu()
    {
        int count = EnsureComicPopupIcons(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorPrefs.SetBool(MigrationPopupIconsKey, true);
        Debug.Log($"[ComicStyleSetup] Íconos cómic de popups regenerados ({count} archivos en {ComicIconsDir}).");
    }

    [MenuItem("MAP Simulator/Comic Style/Aplicar Jerarquía, Sombras AO y Storytelling")]
    public static void ApplyHierarchyAOAndStorytellingMenu()
    {
        Shader celShader = Shader.Find(CelShaderName);
        if (celShader == null)
        {
            Debug.LogError($"[ComicStyleSetup] No se encontró el shader '{CelShaderName}'.");
            return;
        }

        int changes = ApplyHierarchyAOAndStorytelling(celShader);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ComicStyleSettings.ApplyActiveSettings();
        Debug.Log($"[ComicStyleSetup] Jerarquía de outlines, sombras AO y storytelling aplicados ({changes} ajustes).");
    }

    [MenuItem("MAP Simulator/Comic Style/Aplicar Paleta Ilustrada del Salón")]
    public static void ApplyArtPassMenu()
    {
        Shader celShader = Shader.Find(CelShaderName);
        if (celShader == null)
        {
            Debug.LogError($"[ComicStyleSetup] No se encontró el shader '{CelShaderName}'.");
            return;
        }

        int changes = ApplyIllustratedClassroomPalette(celShader);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ComicStyleSettings.ApplyActiveSettings();
        Debug.Log($"[ComicStyleSetup] Paleta ilustrada del salón aplicada ({changes} ajustes).");
    }

    [MenuItem("MAP Simulator/Comic Style/Editar Grosor Outline y Cel Shading")]
    public static void EditSettingsMenu()
    {
        Shader celShader = Shader.Find(CelShaderName);
        Shader outlineShader = Shader.Find(OutlineShaderName);
        ComicStyleSettings settings = EnsureSettingsAsset();
        settings.ApplyToGlobals();

        if (outlineShader != null)
        {
            Material outlineMat = EnsureOutlineMaterial(outlineShader);
            WireRenderer3D(outlineMat);
        }
        if (celShader != null)
        {
            UpgradeClassroomMaterials(celShader, true);
        }

        AssetDatabase.SaveAssets();
        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }

    [MenuItem("MAP Simulator/Comic Style/Aplicar Cel-Shaded y Outlines al Salón")]
    public static void ApplyAllMenu()
    {
        Shader celShader = Shader.Find(CelShaderName);
        Shader outlineShader = Shader.Find(OutlineShaderName);
        if (celShader == null || outlineShader == null)
        {
            Debug.LogError($"[ComicStyleSetup] No se encontraron los shaders '{CelShaderName}' o '{OutlineShaderName}'. Verifica la consola de Unity por errores de compilación.");
            return;
        }

        ComicStyleSettings settings = EnsureSettingsAsset();
        settings.ApplyToGlobals();

        Material outlineMat = EnsureOutlineMaterial(outlineShader);
        bool rendererChanged = WireRenderer3D(outlineMat);
        int upgradedCount = UpgradeClassroomMaterials(celShader, true);
        int cleanedRenderers = CleanMissingMaterialSlots();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[ComicStyleSetup] Aplicado correctamente. Renderer actualizado: {rendererChanged}. Materiales actualizados: {upgradedCount}. Slots magenta limpiados: {cleanedRenderers}.");
    }

    [MenuItem("MAP Simulator/Comic Style/Alternar Outlines ON-OFF")]
    public static void ToggleOutlinesMenu()
    {
        ComicStyleSettings settings = EnsureSettingsAsset();
        settings.enableOutlines = !settings.enableOutlines;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        settings.ApplyToGlobals();
        Debug.Log($"[ComicStyleSetup] Outlines tipo cómic: {(settings.enableOutlines ? "ACTIVADOS" : "DESACTIVADOS")}.");
    }

    private static ComicStyleSettings EnsureSettingsAsset()
    {
        ComicStyleSettings settings = AssetDatabase.LoadAssetAtPath<ComicStyleSettings>(SettingsPath);
        if (settings != null) return settings;

        string dir = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        settings = ScriptableObject.CreateInstance<ComicStyleSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        AssetDatabase.SaveAssets();
        return settings;
    }

    private static Material EnsureOutlineMaterial(Shader outlineShader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (mat == null)
        {
            string dir = Path.GetDirectoryName(OutlineMatPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                AssetDatabase.Refresh();
            }

            mat = new Material(outlineShader)
            {
                name = "ComicOutline"
            };
            AssetDatabase.CreateAsset(mat, OutlineMatPath);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        if (mat.shader != outlineShader)
        {
            mat.shader = outlineShader;
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static bool WireRenderer3D(Material outlineMat)
    {
        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
        if (rendererData == null)
        {
            Debug.LogWarning($"[ComicStyleSetup] No se encontró '{Renderer3DPath}'.");
            return false;
        }

        bool changed = false;
        FullScreenPassRendererFeature comicFeature = null;

        foreach (ScriptableRendererFeature existing in rendererData.rendererFeatures)
        {
            if (existing == null) continue;

            // Non-destructively disable the two old Layer-7 OutlineBlack RenderObjects passes
            if (existing is RenderObjects || existing.name == "RenderObjects")
            {
                if (existing.isActive)
                {
                    existing.SetActive(false);
                    EditorUtility.SetDirty(existing);
                    changed = true;
                }
                continue;
            }

            if (existing is FullScreenPassRendererFeature fs && fs.name == FeatureName)
            {
                comicFeature = fs;
            }
        }

        if (comicFeature != null)
        {
            bool needsUpdate =
                comicFeature.passMaterial != outlineMat ||
                comicFeature.injectionPoint != FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents ||
                comicFeature.fetchColorBuffer ||
                comicFeature.requirements != (ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal) ||
                comicFeature.bindDepthStencilAttachment ||
                comicFeature.passIndex != 0 ||
                !comicFeature.isActive;

            if (needsUpdate)
            {
                comicFeature.passMaterial = outlineMat;
                comicFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
                comicFeature.fetchColorBuffer = false;
                comicFeature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
                comicFeature.bindDepthStencilAttachment = false;
                comicFeature.passIndex = 0;
                comicFeature.SetActive(true);
                EditorUtility.SetDirty(comicFeature);
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                changed = true;
            }

            return changed;
        }

        comicFeature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
        comicFeature.name = FeatureName;
        comicFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
        comicFeature.fetchColorBuffer = false;
        comicFeature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
        comicFeature.bindDepthStencilAttachment = false;
        comicFeature.passMaterial = outlineMat;
        comicFeature.passIndex = 0;

        AssetDatabase.AddObjectToAsset(comicFeature, rendererData);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(comicFeature, out _, out long localId);

        SerializedObject so = new SerializedObject(rendererData);
        so.Update();

        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

        if (featuresProp != null && mapProp != null)
        {
            int newIndex = featuresProp.arraySize;
            featuresProp.arraySize = newIndex + 1;
            featuresProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = comicFeature;

            mapProp.arraySize = newIndex + 1;
            mapProp.GetArrayElementAtIndex(newIndex).longValue = localId;

            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[ComicStyleSetup] No se encontraron 'm_RendererFeatures' o 'm_RendererFeatureMap' en Renderer3D.");
        }

        rendererData.SetDirty();
        EditorUtility.SetDirty(rendererData);
        return true;
    }

    private static int UpgradeClassroomMaterials(Shader celShader, bool refreshStudentMasks = false)
    {
        int upgraded = 0;

        foreach (MaterialSpec spec in ClassroomMaterials)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(spec.path);
            if (mat == null) continue;

            bool isStudentMat = spec.path.Contains("Students");
            if (mat.shader == celShader)
            {
                if (refreshStudentMasks && isStudentMat)
                {
                    bool maskChanged = false;
                    if (mat.HasProperty("_SpecularMask") && !Mathf.Approximately(mat.GetFloat("_SpecularMask"), spec.specMask))
                    {
                        mat.SetFloat("_SpecularMask", spec.specMask);
                        maskChanged = true;
                    }
                    if (mat.HasProperty("_RimMask") && !Mathf.Approximately(mat.GetFloat("_RimMask"), spec.rimMask))
                    {
                        mat.SetFloat("_RimMask", spec.rimMask);
                        maskChanged = true;
                    }
                    if (maskChanged)
                    {
                        EditorUtility.SetDirty(mat);
                        upgraded++;
                    }
                }
                continue;
            }

            // Preserve existing texture, tiling/offset, and tint before swapping shader
            Texture tex = null;
            Vector2 scale = Vector2.one;
            Vector2 offset = Vector2.zero;

            if (TryGetTexture(mat, "_BaseMap", out tex, out scale, out offset) ||
                TryGetTexture(mat, "_Texture", out tex, out scale, out offset) ||
                TryGetTexture(mat, "_MainTex", out tex, out scale, out offset))
            {
                // Found valid texture
            }

            Color col = Color.white;
            if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Base_Color")) col = mat.GetColor("_Base_Color");
            else if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");

            mat.shader = celShader;

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", scale);
                mat.SetTextureOffset("_BaseMap", offset);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_SpecularMask")) mat.SetFloat("_SpecularMask", spec.specMask);
            if (mat.HasProperty("_RimMask")) mat.SetFloat("_RimMask", spec.rimMask);
            if (mat.HasProperty("_ShadowReceiveStrength")) mat.SetFloat("_ShadowReceiveStrength", 0.85f);

            EditorUtility.SetDirty(mat);
            upgraded++;
        }

        return upgraded;
    }

    public static int CleanMissingMaterialSlots()
    {
        int totalCleaned = 0;

        foreach (string prefabPath in PrefabsToClean)
        {
            if (!File.Exists(prefabPath)) continue;

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(prefabPath);
                if (root == null) continue;

                int prefabCleaned = StripNullMaterialSlotsOnHierarchy(root, false);
                if (prefabCleaned > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    totalCleaned += prefabCleaned;
                    Debug.Log($"[ComicStyleSetup] Prefab limpiado de slots magenta: {prefabPath} ({prefabCleaned} renderers).");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ComicStyleSetup] No se pudo limpiar prefab '{prefabPath}': {ex.Message}");
            }
            finally
            {
                if (root != null)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        // Also clean any renderer overrides in the currently open Editor scene (without forcing scene save)
        Renderer[] sceneRenderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<Material> validMats = new List<Material>(4);
        int sceneCleaned = 0;

        foreach (Renderer r in sceneRenderers)
        {
            if (r == null) continue;
            if (StripNullMaterialSlotsOnRenderer(r, validMats))
            {
                EditorUtility.SetDirty(r);
                sceneCleaned++;
            }
        }

        if (sceneCleaned > 0)
        {
            totalCleaned += sceneCleaned;
            Debug.Log($"[ComicStyleSetup] Escena abierta limpiada de {sceneCleaned} renderers con slots magenta (guarda la escena cuando gustes).");
        }

        return totalCleaned;
    }

    private static int StripNullMaterialSlotsOnHierarchy(GameObject root, bool markDirty)
    {
        int count = 0;
        List<Material> validMats = new List<Material>(4);
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (StripNullMaterialSlotsOnRenderer(r, validMats))
            {
                if (markDirty) EditorUtility.SetDirty(r);
                count++;
            }
        }

        return count;
    }

    private static bool StripNullMaterialSlotsOnRenderer(Renderer r, List<Material> validMats)
    {
        Material[] mats = r.sharedMaterials;
        if (mats == null || mats.Length <= 1) return false;

        bool hasNull = false;
        validMats.Clear();
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null) hasNull = true;
            else validMats.Add(mats[i]);
        }

        if (!hasNull || validMats.Count == 0) return false;

        r.sharedMaterials = validMats.ToArray();
        return true;
    }

    public static int ApplyIllustratedClassroomPalette(Shader celShader)
    {
        int changes = 0;

        // 1. Stylized light-birch desk wood texture (zero photographic noise)
        Texture2D deskWoodTex = EnsureComicDeskWoodTexture();
        Material deskMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/ToonShader_Brown.mat");
        if (deskMat != null)
        {
            if (deskMat.shader != celShader) deskMat.shader = celShader;
            if (deskWoodTex != null && deskMat.HasProperty("_BaseMap"))
            {
                deskMat.SetTexture("_BaseMap", deskWoodTex);
                deskMat.SetTextureScale("_BaseMap", Vector2.one);
                deskMat.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            SetMatColor(deskMat, "_BaseColor", Color.white);
            SetMatFloat(deskMat, "_SpecularMask", 0.28f);
            SetMatFloat(deskMat, "_RimMask", 0.50f);
            SetMatFloat(deskMat, "_HalftoneMask", 0.25f);
            SetMatFloat(deskMat, "_ShadowReceiveStrength", 0.65f);
            EditorUtility.SetDirty(deskMat);
            changes++;
        }

        // 2. Calm school slate-blue chairs (preserving black armrests/wheels & silver hardware)
        Material officeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/ToonShader_Office.mat");
        Material chairSlateMat = EnsureChairSlateMaterial(celShader, officeMat);
        if (chairSlateMat != null)
        {
            changes += AssignChairMaterialInPrefab("Assets/PreFabs/Silla.prefab", chairSlateMat);
            changes += AssignChairMaterialInPrefab("Assets/PreFabs/Layouts/Layout_Alone.prefab", chairSlateMat);
            changes += AssignChairMaterialInOpenScene(chairSlateMat);
        }

        // 3. Soft cream-honey Floor & SubFloor (zero dirty halftone dots on cast shadows)
        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/Floor.mat");
        if (floorMat != null)
        {
            if (floorMat.shader != celShader) floorMat.shader = celShader;
            SetMatColor(floorMat, "_BaseColor", new Color(0.95f, 0.92f, 0.87f, 1f));
            SetMatFloat(floorMat, "_HalftoneMask", 0.0f);
            SetMatFloat(floorMat, "_ShadowReceiveStrength", 0.42f);
            SetMatFloat(floorMat, "_SpecularMask", 0.04f);
            SetMatFloat(floorMat, "_RimMask", 0.0f);
            EditorUtility.SetDirty(floorMat);
            changes++;
        }

        Material subFloorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/Materials/SubFloor.mat");
        if (subFloorMat != null)
        {
            if (subFloorMat.shader != celShader) subFloorMat.shader = celShader;
            SetMatFloat(subFloorMat, "_HalftoneMask", 0.0f);
            SetMatFloat(subFloorMat, "_ShadowReceiveStrength", 0.42f);
            SetMatFloat(subFloorMat, "_SpecularMask", 0.04f);
            SetMatFloat(subFloorMat, "_RimMask", 0.0f);
            EditorUtility.SetDirty(subFloorMat);
            changes++;
        }

        // 4. Walls: zero halftone + architectural dark-ink diorama top-cap rim + warm light baseboards
        string[] wallMatPaths =
        {
            "Assets/Graphics/Materials/Walls/Wall_5_LEFT.mat",
            "Assets/Graphics/Materials/Wall.mat",
            "Assets/Graphics/Materials/Walls/WallSocket.mat",
            "Assets/Graphics/Materials/Walls/WallSocket_LEFT.mat",
            "Assets/Graphics/Materials/Wall_socket.mat",
            "Assets/Graphics/Materials/BottomWall.mat",
        };

        Color dioramaRimColor = new Color(0.243f, 0.196f, 0.337f, 1f); // #3E3256
        Color warmWallColor = new Color(0.96f, 0.84f, 0.74f, 1f);
        Color warmBaseboardColor = new Color(0.77f, 0.62f, 0.46f, 1f); // #C49E76

        foreach (string path in wallMatPaths)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            if (mat.shader != celShader) mat.shader = celShader;

            SetMatFloat(mat, "_HalftoneMask", 0.0f);
            SetMatFloat(mat, "_SpecularMask", 0.05f);
            SetMatFloat(mat, "_RimMask", 0.15f);
            SetMatFloat(mat, "_ShadowReceiveStrength", 0.55f);

            if (path.EndsWith("Wall_5_LEFT.mat"))
            {
                SetMatFloat(mat, "_TopCapBlend", 1.0f);
                SetMatColor(mat, "_TopCapColor", dioramaRimColor);
                SetMatColor(mat, "_BaseColor", warmWallColor);
            }
            else if (path.EndsWith("WallSocket.mat") || path.EndsWith("WallSocket_LEFT.mat"))
            {
                SetMatColor(mat, "_BaseColor", warmBaseboardColor);
            }

            EditorUtility.SetDirty(mat);
            changes++;
        }

        // 5. Ensure Students keep crisp halftone & matte illustrated highlights
        string[] studentMatPaths =
        {
            "Assets/Graphics/Materials/ToonShader_Students.mat",
            "Assets/Graphics/Materials/StudentsTexture.mat",
        };
        foreach (string path in studentMatPaths)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            if (mat.shader != celShader) mat.shader = celShader;
            SetMatFloat(mat, "_HalftoneMask", 1.0f);
            SetMatFloat(mat, "_SpecularMask", 0.30f);
            SetMatFloat(mat, "_RimMask", 0.55f);
            SetMatFloat(mat, "_OutlineGroup", 1.0f);
            EditorUtility.SetDirty(mat);
            changes++;
        }

        return changes;
    }

    public static int ApplyHierarchyAOAndStorytelling(Shader celShader)
    {
        int changes = 0;

        // 1. Differentiate _OutlineGroup: Students = 1.0 (bold black), Furniture/Walls/Floor = 0.0 (soft warm ink)
        foreach (MaterialSpec spec in ClassroomMaterials)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(spec.path);
            if (mat == null || mat.shader != celShader) continue;
            bool isStudent = spec.path.Contains("Students");
            SetMatFloat(mat, "_OutlineGroup", isStudent ? 1.0f : 0.0f);
            EditorUtility.SetDirty(mat);
            changes++;
        }

        Material chairSlateMat = AssetDatabase.LoadAssetAtPath<Material>(ChairSlateMatPath);
        if (chairSlateMat != null && chairSlateMat.shader == celShader)
        {
            SetMatFloat(chairSlateMat, "_OutlineGroup", 0.0f);
            EditorUtility.SetDirty(chairSlateMat);
            changes++;
        }

        // 2. Generate SoftContactShadow.png & shared ContactShadowAO.mat (Q=2960, ZWrite Off)
        Material aoMat = EnsureContactShadowMaterial();
        if (aoMat != null)
        {
            // Propagate soft contact AO shadows across ALL instances via prefabs
            changes += InjectPrefabAOShadows("Assets/PreFabs/Silla.prefab", aoMat, new[]
            {
                ("AO_DeskShadow",  new Vector3(0f, 0.012f, 0f),    new Vector2(4.5f, 2.45f)),
                ("AO_ChairShadow", new Vector3(0f, 0.012f, -2.0f), new Vector2(1.7f, 1.7f)),
                ("AO_PCShadow",    new Vector3(1.5f, 0.012f, 0f),  new Vector2(1.1f, 1.35f)),
            });

            changes += InjectPrefabAOShadows("Assets/PreFabs/Layouts/Layout_Alone.prefab", aoMat, new[]
            {
                ("AO_DeskShadow",  new Vector3(0f, 0.012f, 0f),    new Vector2(4.5f, 2.45f)),
                ("AO_ChairShadow", new Vector3(0f, 0.012f, -2.0f), new Vector2(1.7f, 1.7f)),
                ("AO_PCShadow",    new Vector3(1.5f, 0.012f, 0f),  new Vector2(1.1f, 1.35f)),
            });

            changes += InjectPrefabAOShadows("Assets/PreFabs/Classroom/MasterDesk.prefab", aoMat, new[]
            {
                ("AO_MasterDeskShadow", new Vector3(0f, 0.012f, 0f), new Vector2(5.2f, 2.8f)),
            });
        }

        // 3. Ensure storytelling props & wall-floor AO seam exist in open Edit Mode scene
        ClassroomStorytellingProps props = ClassroomStorytellingProps.EnsureExists();
        props.BuildIfNeeded(true);
        changes++;

        return changes;
    }

    private static Material EnsureContactShadowMaterial()
    {
        Texture2D shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ContactShadowTexPath);
        if (shadowTex == null)
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x + 0.5f) / sz * 2f - 1f;
                    float dy = (y + 0.5f) / sz * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    px[y * sz + x] = new Color(0.18f, 0.13f, 0.20f, a * 0.22f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();

            string dir = Path.GetDirectoryName(ContactShadowTexPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(ContactShadowTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(ContactShadowTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(ContactShadowTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ContactShadowTexPath);
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ContactShadowMatPath);
        if (mat == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            mat = new Material(sh)
            {
                name = "ContactShadowAO",
                renderQueue = 2960
            };
            AssetDatabase.CreateAsset(mat, ContactShadowMatPath);
        }

        mat.renderQueue = 2960;
        if (shadowTex != null)
        {
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", shadowTex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", shadowTex);
        }
        mat.color = Color.white;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static int InjectPrefabAOShadows(string prefabPath, Material aoMat, (string name, Vector3 pos, Vector2 sizeXZ)[] shadows)
    {
        if (!File.Exists(prefabPath)) return 0;

        int updated = 0;
        GameObject root = null;
        try
        {
            root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return 0;

            int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreRaycastLayer < 0) ignoreRaycastLayer = 0;

            foreach (var spec in shadows)
            {
                Transform existing = root.transform.Find(spec.name);
                GameObject quad;
                if (existing != null)
                {
                    quad = existing.gameObject;
                }
                else
                {
                    quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = spec.name;
                    quad.transform.SetParent(root.transform, false);
                    Collider col = quad.GetComponent<Collider>();
                    if (col != null) Object.DestroyImmediate(col);
                }

                quad.layer = ignoreRaycastLayer;
                quad.transform.localPosition = spec.pos;
                quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                quad.transform.localScale = new Vector3(spec.sizeXZ.x, spec.sizeXZ.y, 1f);

                MeshRenderer mr = quad.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = aoMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                }
                updated++;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"[ComicStyleSetup] Sombras AO inyectadas en {prefabPath} ({updated} quads).");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ComicStyleSetup] No se pudo inyectar AO en '{prefabPath}': {ex.Message}");
        }
        finally
        {
            if (root != null) PrefabUtility.UnloadPrefabContents(root);
        }

        return updated;
    }

    private static Texture2D EnsureComicDeskWoodTexture()
    {
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(DeskWoodTexturePath);
        if (existing != null) return existing;

        const int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color baseA = new Color32(223, 193, 152, 255); // #DFC198
        Color baseB = new Color32(216, 183, 140, 255); // #D8B78C
        Color grainDark = new Color32(206, 166, 120, 255); // #CEA678
        Color grainLight = new Color32(233, 207, 169, 255); // #E9CFA9

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            int plankIdx = y / 128;
            float plankOffset = plankIdx * 17.3f;
            float plankLerp = (plankIdx % 2 == 0) ? 0.25f : 0.75f;
            Color plankBase = Color.Lerp(baseA, baseB, plankLerp);

            // Subtle plank seam line every 128 px
            bool isSeam = (y % 128) < 2;

            for (int x = 0; x < size; x++)
            {
                if (isSeam)
                {
                    pixels[y * size + x] = Color.Lerp(grainDark, new Color32(170, 132, 92, 255), 0.35f);
                    continue;
                }

                float u = x / (float)size;
                float v = y / (float)size;
                float wave = Mathf.Sin((u * 2f * Mathf.PI) + plankOffset) * 0.015f
                           + Mathf.Sin((u * 4f * Mathf.PI) + plankOffset * 0.6f) * 0.008f;
                float grainVal = Mathf.Sin(((v + wave) * 26f + plankOffset) * Mathf.PI);

                Color col = plankBase;
                if (grainVal > 0.72f)
                {
                    col = Color.Lerp(plankBase, grainLight, 0.55f);
                }
                else if (grainVal < -0.78f)
                {
                    col = Color.Lerp(plankBase, grainDark, 0.50f);
                }
                pixels[y * size + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        string dir = Path.GetDirectoryName(DeskWoodTexturePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllBytes(DeskWoodTexturePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(DeskWoodTexturePath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(DeskWoodTexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(DeskWoodTexturePath);
    }

    private static Material EnsureChairSlateMaterial(Shader celShader, Material officeMat)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ChairSlateMatPath);
        if (mat == null)
        {
            mat = new Material(celShader) { name = "Chair_SchoolSlate" };
            AssetDatabase.CreateAsset(mat, ChairSlateMatPath);
        }
        else if (mat.shader != celShader)
        {
            mat.shader = celShader;
        }

        if (officeMat != null && officeMat.HasProperty("_BaseMap") && mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", officeMat.GetTexture("_BaseMap"));
            mat.SetTextureScale("_BaseMap", officeMat.GetTextureScale("_BaseMap"));
            mat.SetTextureOffset("_BaseMap", officeMat.GetTextureOffset("_BaseMap"));
        }

        SetMatColor(mat, "_BaseColor", Color.white);
        SetMatFloat(mat, "_RedToSlateBlend", 1.0f);
        SetMatColor(mat, "_SlateReplaceColor", new Color(0.455f, 0.545f, 0.651f, 1f)); // #748BA6
        SetMatFloat(mat, "_SpecularMask", 0.35f);
        SetMatFloat(mat, "_RimMask", 0.45f);
        SetMatFloat(mat, "_HalftoneMask", 0.30f);
        SetMatFloat(mat, "_ShadowReceiveStrength", 0.68f);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static int AssignChairMaterialInPrefab(string prefabPath, Material chairMat)
    {
        if (!File.Exists(prefabPath)) return 0;

        int updated = 0;
        GameObject root = null;
        try
        {
            root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return 0;

            updated = AssignChairMaterialOnHierarchy(root, chairMat, false);
            if (updated > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[ComicStyleSetup] Sillas actualizadas a azul-gris escolar en: {prefabPath} ({updated} renderers).");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ComicStyleSetup] No se pudo actualizar sillas en '{prefabPath}': {ex.Message}");
        }
        finally
        {
            if (root != null) PrefabUtility.UnloadPrefabContents(root);
        }
        return updated;
    }

    private static int AssignChairMaterialInOpenScene(Material chairMat)
    {
        int updated = 0;
        Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform tf in allTransforms)
        {
            if (tf == null || tf.name != "Chair") continue;
            updated += AssignChairMaterialOnHierarchy(tf.gameObject, chairMat, true);
        }
        return updated;
    }

    private static int AssignChairMaterialOnHierarchy(GameObject root, Material chairMat, bool markDirty)
    {
        int count = 0;
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (!IsUnderNamedAncestor(r.transform, "Chair")) continue;

            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i] != chairMat && mats[i].name.Contains("Office"))
                {
                    mats[i] = chairMat;
                    changed = true;
                }
            }

            if (changed)
            {
                r.sharedMaterials = mats;
                if (markDirty) EditorUtility.SetDirty(r);
                count++;
            }
        }
        return count;
    }

    private static bool IsUnderNamedAncestor(Transform t, string ancestorName)
    {
        Transform cur = t;
        while (cur != null)
        {
            if (cur.name == ancestorName) return true;
            cur = cur.parent;
        }
        return false;
    }

    private static void SetMatFloat(Material mat, string prop, float val)
    {
        if (mat != null && mat.HasProperty(prop)) mat.SetFloat(prop, val);
    }

    private static void SetMatColor(Material mat, string prop, Color col)
    {
        if (mat != null && mat.HasProperty(prop)) mat.SetColor(prop, col);
    }

    private static bool TryGetTexture(Material mat, string propName, out Texture tex, out Vector2 scale, out Vector2 offset)
    {
        tex = null;
        scale = Vector2.one;
        offset = Vector2.zero;

        if (!mat.HasProperty(propName)) return false;
        Texture candidate = mat.GetTexture(propName);
        if (candidate == null) return false;

        tex = candidate;
        scale = mat.GetTextureScale(propName);
        offset = mat.GetTextureOffset(propName);
        return true;
    }

    // ---------------------------------------------------------
    // COMIC POPUP ICONS (128x128 RGBA Sprites in Resources)
    // ---------------------------------------------------------
    private static readonly string[] PopupIconFiles =
    {
        "icon_learn.png",
        "icon_stress.png",
        "icon_energy.png",
        "icon_shield.png"
    };

    private static bool AllComicPopupIconsExist()
    {
        for (int i = 0; i < PopupIconFiles.Length; i++)
        {
            if (!File.Exists(Path.Combine(ComicIconsDir, PopupIconFiles[i])))
                return false;
        }
        return true;
    }

    private static int EnsureComicPopupIcons(bool forceOverwrite = false)
    {
        if (!Directory.Exists(ComicIconsDir))
        {
            Directory.CreateDirectory(ComicIconsDir);
        }

        int generated = 0;
        generated += WriteComicIconIfNeeded("icon_learn.png", forceOverwrite, SampleLearnBulbIcon);
        generated += WriteComicIconIfNeeded("icon_stress.png", forceOverwrite, SampleStressBurstIcon);
        generated += WriteComicIconIfNeeded("icon_energy.png", forceOverwrite, SampleEnergyBoltIcon);
        generated += WriteComicIconIfNeeded("icon_shield.png", forceOverwrite, SampleShieldIcon);

        if (generated > 0)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            for (int i = 0; i < PopupIconFiles.Length; i++)
            {
                ConfigureSpriteImporter(ComicIconsDir + "/" + PopupIconFiles[i]);
            }
        }
        else
        {
            for (int i = 0; i < PopupIconFiles.Length; i++)
            {
                ConfigureSpriteImporter(ComicIconsDir + "/" + PopupIconFiles[i]);
            }
        }

        return generated;
    }

    private static int WriteComicIconIfNeeded(string fileName, bool forceOverwrite, System.Func<float, float, Color> sampler)
    {
        string fullPath = Path.Combine(ComicIconsDir, fileName);
        if (!forceOverwrite && File.Exists(fullPath)) return 0;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        // 2x2 supersampling for crisp anti-aliased comic ink edges
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color acc = Color.clear;
                float sumA = 0f;
                Vector3 sumRGB = Vector3.zero;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float u = ((x + (sx + 0.5f) * 0.5f) / size) * 2f - 1f;
                        float v = ((y + (sy + 0.5f) * 0.5f) / size) * 2f - 1f;
                        Color c = sampler(u, v);
                        sumA += c.a;
                        sumRGB += new Vector3(c.r, c.g, c.b) * c.a;
                    }
                }

                float avgA = sumA * 0.25f;
                if (sumA > 0.0001f)
                {
                    acc = new Color(sumRGB.x / sumA, sumRGB.y / sumA, sumRGB.z / sumA, avgA);
                }
                pixels[y * size + x] = acc;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);
        File.WriteAllBytes(fullPath, png);
        return 1;
    }

    private static void ConfigureSpriteImporter(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        bool dirty = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
        if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
        if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }

        if (dirty) importer.SaveAndReimport();
    }

    private static readonly Color ComicIconInk = new Color32(30, 22, 48, 255); // #1E1630

    private static Color BlendOverOutline(float sdf, float outlineThickness, Color fillColor)
    {
        float outerEdge = outlineThickness;
        float aa = 0.018f;
        float outerAlpha = Mathf.Clamp01(1f - (sdf - outerEdge) / aa);
        if (outerAlpha <= 0f) return Color.clear;

        float innerMask = Mathf.Clamp01(1f - sdf / aa);
        Color col = Color.Lerp(ComicIconInk, fillColor, innerMask);
        col.a = outerAlpha;
        return col;
    }

    private static float SdBox(Vector2 p, Vector2 b, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
        return Mathf.Max(Mathf.Max(q.x, 0f), 0f) == 0f && q.y <= 0f
            ? Mathf.Max(q.x, q.y) - r
            : new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    private static float SdPolygon(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
            d = Mathf.Min(d, Vector2.Dot(b, b));

            bool c1 = p.y >= v[i].y;
            bool c2 = p.y < v[j].y;
            bool c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }

    // 1. Emerald/mint comic lightbulb (Learning)
    private static Color SampleLearnBulbIcon(float u, float v)
    {
        Vector2 p = new Vector2(u, v);

        // Bulb head (circle blended with slight taper)
        float dHead = (p - new Vector2(0f, 0.22f)).magnitude - 0.50f;
        float dNeck = SdBox(p - new Vector2(0f, -0.22f), new Vector2(0.24f, 0.24f), 0.08f);
        float dBulb = Mathf.Min(dHead, dNeck);

        // Screw base
        float dBase = SdBox(p - new Vector2(0f, -0.56f), new Vector2(0.21f, 0.16f), 0.07f);
        float dCap = (p - new Vector2(0f, -0.73f)).magnitude - 0.11f;
        float dMetal = Mathf.Min(dBase, dCap);

        float dAll = Mathf.Min(dBulb, dMetal);
        float outline = 0.11f;

        Color fill;
        if (dMetal < dBulb)
        {
            // Slate metal screw base with crisp cel band & dark stripe
            fill = new Color32(148, 163, 184, 255); // #94A3B8
            if (p.x > 0.04f) fill = new Color32(100, 116, 139, 255);
            if (Mathf.Abs(p.y + 0.52f) < 0.032f || Mathf.Abs(p.y + 0.62f) < 0.028f)
                fill = ComicIconInk;
        }
        else
        {
            // Emerald bulb with warm yellow core glow + cel shade
            Color lightGreen = new Color32(74, 222, 128, 255);   // #4ADE80
            Color baseGreen = new Color32(34, 197, 94, 255);     // #22C55E
            Color shadowGreen = new Color32(21, 128, 61, 255);   // #15803D
            Color yellowCore = new Color32(254, 240, 138, 255);  // #FEF08A

            fill = baseGreen;
            if (p.x + p.y * 0.4f > 0.22f) fill = shadowGreen;
            else if (p.x - p.y * 0.3f < -0.10f) fill = lightGreen;

            float coreDist = (p - new Vector2(-0.02f, 0.20f)).magnitude;
            if (coreDist < 0.26f) fill = yellowCore;

            // Top-left white comic gloss dot
            float glossMain = (p - new Vector2(-0.22f, 0.44f)).magnitude;
            float glossDot = (p - new Vector2(-0.30f, 0.28f)).magnitude;
            if (glossMain < 0.105f || glossDot < 0.048f) fill = Color.white;
        }

        // Crisp inner ink separator between bulb and screw base
        if (dBulb > -0.02f && dMetal > -0.02f && Mathf.Abs(p.y + 0.40f) < 0.045f && Mathf.Abs(p.x) < 0.25f)
            fill = ComicIconInk;

        return BlendOverOutline(dAll, outline, fill);
    }

    // 2. Crimson/orange spiky tension burst (Stress)
    private static Color SampleStressBurstIcon(float u, float v)
    {
        Vector2 p = new Vector2(u, v);
        const int spikes = 9;
        Vector2[] verts = new Vector2[spikes * 2];
        for (int i = 0; i < spikes * 2; i++)
        {
            float angle = (i / (float)(spikes * 2)) * Mathf.PI * 2f - Mathf.PI * 0.5f;
            float r = (i % 2 == 0) ? 0.78f : 0.42f;
            if (i == 0 || i == 6 || i == 12) r += 0.06f; // slight comic asymmetry
            verts[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }

        float dStar = SdPolygon(p, verts);
        float rCenter = p.magnitude;

        Color outerRed = new Color32(239, 68, 68, 255);   // #EF4444
        Color shadeRed = new Color32(185, 28, 28, 255);   // #B91C1C
        Color innerOrange = new Color32(251, 146, 60, 255); // #FB923C
        Color hotCore = new Color32(254, 240, 138, 255);  // #FEF08A

        Color fill = outerRed;
        if (p.x - p.y > 0.26f) fill = shadeRed;
        if (rCenter < 0.34f) fill = innerOrange;
        if (rCenter < 0.16f) fill = hotCore;

        // Crisp white comic exclamation dot/bar inside burst
        float dBar = SdSegment(p, new Vector2(0f, 0.22f), new Vector2(0f, -0.04f)) - 0.075f;
        float dDot = (p - new Vector2(0f, -0.22f)).magnitude - 0.08f;
        if (dBar < 0f || dDot < 0f)
        {
            fill = ComicIconInk;
        }
        else if (dBar < 0.032f || dDot < 0.032f)
        {
            fill = Color.white;
        }

        // Specular dot top-left
        if ((p - new Vector2(-0.24f, 0.24f)).magnitude < 0.06f) fill = Color.white;

        return BlendOverOutline(dStar, 0.105f, fill);
    }

    // 3. Bold golden comic lightning bolt (Energy)
    private static Color SampleEnergyBoltIcon(float u, float v)
    {
        Vector2 p = new Vector2(u, v);
        Vector2[] bolt = new Vector2[]
        {
            new Vector2(-0.08f,  0.80f),
            new Vector2( 0.36f,  0.80f),
            new Vector2( 0.10f,  0.14f),
            new Vector2( 0.50f,  0.14f),
            new Vector2(-0.26f, -0.82f),
            new Vector2(-0.06f, -0.10f),
            new Vector2(-0.46f, -0.10f)
        };

        float dBolt = SdPolygon(p, bolt);

        Color brightGold = new Color32(250, 204, 21, 255); // #FACC15
        Color deepAmber = new Color32(245, 158, 11, 255);  // #F59E0B
        Color paleFlash = new Color32(254, 249, 195, 255); // #FEF9C3

        Color fill = (p.y < 0.02f || p.x > 0.18f) ? deepAmber : brightGold;
        if (p.y > 0.30f && p.x < 0.12f) fill = paleFlash;

        // Sharp white gloss streak along left-upper edge
        float dGloss = SdSegment(p, new Vector2(-0.06f, 0.62f), new Vector2(-0.26f, 0.06f));
        if (dGloss < 0.055f) fill = Color.white;

        return BlendOverOutline(dBolt, 0.105f, fill);
    }

    // 4. Crisp sky-blue comic shield (Rest / Block Shield)
    private static Color SampleShieldIcon(float u, float v)
    {
        Vector2 p = new Vector2(u, v);
        Vector2[] shield = new Vector2[]
        {
            new Vector2( 0.00f,  0.76f),
            new Vector2( 0.62f,  0.54f),
            new Vector2( 0.56f, -0.02f),
            new Vector2( 0.36f, -0.44f),
            new Vector2( 0.00f, -0.78f),
            new Vector2(-0.36f, -0.44f),
            new Vector2(-0.56f, -0.02f),
            new Vector2(-0.62f,  0.54f)
        };

        float dShield = SdPolygon(p, shield);

        Color skyLeft = new Color32(56, 189, 248, 255);  // #38BDF8
        Color deepRight = new Color32(2, 132, 199, 255); // #0284C7
        Color rimLight = new Color32(186, 230, 253, 255);// #BAE6FD

        Color fill = (p.x < 0f) ? skyLeft : deepRight;
        if (dShield > -0.11f) fill = (p.x < 0f) ? rimLight : skyLeft;

        // Diagonal glossy sheen on left half
        float sheen = SdSegment(p, new Vector2(-0.36f, 0.34f), new Vector2(-0.14f, -0.22f));
        if (sheen < 0.068f && p.x < -0.05f) fill = Color.white;

        return BlendOverOutline(dShield, 0.105f, fill);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class ClassroomStorytellingProps : MonoBehaviour
{
    public static ClassroomStorytellingProps Instance { get; private set; }

    private static Material sharedWallAOGradMat;
    private static Material sharedRadialShadowMat;
    private static Material sharedSunlightMat;
    private static Texture2D sharedRadialShadowTex;

    private readonly List<Mesh> generatedMeshes = new List<Mesh>();
    private readonly List<Material> generatedMaterials = new List<Material>();
    private bool isBuilt = false;

    public static ClassroomStorytellingProps EnsureExists()
    {
        if (Instance != null) return Instance;
        ClassroomStorytellingProps existing = FindAnyObjectByType<ClassroomStorytellingProps>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("ClassroomStorytellingProps");
        return go.AddComponent<ClassroomStorytellingProps>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying) Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        BuildIfNeeded();
    }

    public void BuildIfNeeded(bool forceRebuild = false)
    {
        if (isBuilt && !forceRebuild) return;
        if (transform.Find("AO_WallSeams") != null && !forceRebuild)
        {
            isBuilt = true;
            return;
        }

        ClearChildren();
        BuildWallBaseAOGradients();
        BuildWhiteboardAndExtraAO();
        BuildLeftWallWindowsAndSunlight();
        BuildLeftWallCorkboard();
        BuildFrontWallClock();
        BuildFrontWallRulesPoster();
        BuildTeacherTrashBin();

        isBuilt = true;
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        for (int i = 0; i < generatedMeshes.Count; i++)
        {
            if (generatedMeshes[i] != null)
            {
                if (Application.isPlaying) Destroy(generatedMeshes[i]);
                else DestroyImmediate(generatedMeshes[i]);
            }
        }
        generatedMeshes.Clear();

        for (int i = 0; i < generatedMaterials.Count; i++)
        {
            if (generatedMaterials[i] != null)
            {
                if (Application.isPlaying) Destroy(generatedMaterials[i]);
                else DestroyImmediate(generatedMaterials[i]);
            }
        }
        generatedMaterials.Clear();
    }

    // ---------------------------------------------------------
    // 1. LINEAR WALL-TO-FLOOR CONTACT AO GRADIENTS (y=0.014, Q=2960)
    // ---------------------------------------------------------
    private void BuildWallBaseAOGradients()
    {
        GameObject aoGroup = new GameObject("AO_WallSeams");
        aoGroup.transform.SetParent(transform, false);

        Material aoMat = GetOrCreateWallAOGradMaterial();
        Color darkColor = new Color(0.18f, 0.13f, 0.20f, 0.24f);
        Color clearColor = new Color(0.18f, 0.13f, 0.20f, 0f);

        // Left wall interior seam: x = 0.0 -> 1.85, z = -12.0 -> 16.0
        Mesh leftMesh = CreateGradientQuadMesh(
            new Vector3(0.0f, 0.014f, -12.0f),
            new Vector3(0.0f, 0.014f, 16.0f),
            new Vector3(1.85f, 0.014f, 16.0f),
            new Vector3(1.85f, 0.014f, -12.0f),
            darkColor, darkColor, clearColor, clearColor,
            "AO_LeftWall_Mesh");
        CreateMeshObject("AO_LeftWall_Strip", aoGroup.transform, leftMesh, aoMat);

        // Front wall interior seam: z = 16.0 -> 14.15, x = 0.0 -> 24.0
        Mesh frontMesh = CreateGradientQuadMesh(
            new Vector3(0.0f, 0.014f, 16.0f),
            new Vector3(24.0f, 0.014f, 16.0f),
            new Vector3(24.0f, 0.014f, 14.15f),
            new Vector3(0.0f, 0.014f, 14.15f),
            darkColor, darkColor, clearColor, clearColor,
            "AO_FrontWall_Mesh");
        CreateMeshObject("AO_FrontWall_Strip", aoGroup.transform, frontMesh, aoMat);
    }

    // ---------------------------------------------------------
    // 2. WHITEBOARD CONTACT AO SHADOW (y=0.012, Q=2960)
    // ---------------------------------------------------------
    private void BuildWhiteboardAndExtraAO()
    {
        Material shadowMat = GetOrCreateRadialShadowMaterial();
        CreateFloorShadowQuad("AO_WhiteboardShadow", transform, new Vector3(12.12f, 0.012f, 15.0f), new Vector2(5.6f, 1.5f), shadowMat);
    }

    // ---------------------------------------------------------
    // 3. LEFT WALL (x=0, facing +X): 2 ISOMETRIC WINDOWS + FLOOR SUNLIGHT
    // ---------------------------------------------------------
    private void BuildLeftWallWindowsAndSunlight()
    {
        GameObject winGroup = new GameObject("Decor_Windows");
        winGroup.transform.SetParent(transform, false);

        Material frameMat = CreateComicPropMat("Prop_WindowFrame", new Color(0.84f, 0.73f, 0.59f, 1f), 0.12f);
        Material sillMat = CreateComicPropMat("Prop_WindowSill", new Color(0.90f, 0.82f, 0.71f, 1f), 0.10f);
        Material skyMat = CreateComicPropMat("Prop_WindowSky", new Color(0.76f, 0.87f, 0.90f, 1f), 0.05f);
        Material gardenMat = CreateComicPropMat("Prop_WindowGarden", new Color(0.67f, 0.79f, 0.65f, 1f), 0.05f);
        Material sunlightMat = GetOrCreateSunlightMaterial();

        float[] windowZs = { -4.2f, 3.6f };
        for (int i = 0; i < windowZs.Length; i++)
        {
            float wz = windowZs[i];
            GameObject w = new GameObject("Window_" + i);
            w.transform.SetParent(winGroup.transform, false);
            w.transform.position = new Vector3(0.06f, 3.85f, wz);

            const float winW = 4.4f;
            const float winH = 2.7f;
            const float frameT = 0.20f;

            // Back glass: upper soft sky + lower soft garden band
            CreateSolidPart(PrimitiveType.Cube, "GlassSky", w.transform, new Vector3(0.02f, winH * 0.16f, 0f), new Vector3(0.06f, winH * 0.58f, winW - frameT * 1.4f), skyMat);
            CreateSolidPart(PrimitiveType.Cube, "GlassGarden", w.transform, new Vector3(0.02f, -winH * 0.27f, 0f), new Vector3(0.06f, winH * 0.36f, winW - frameT * 1.4f), gardenMat);

            // Soft birch outer frame
            CreateSolidPart(PrimitiveType.Cube, "FrameTop", w.transform, new Vector3(0.08f, winH * 0.5f - frameT * 0.5f, 0f), new Vector3(0.16f, frameT, winW), frameMat);
            CreateSolidPart(PrimitiveType.Cube, "FrameBot", w.transform, new Vector3(0.08f, -winH * 0.5f + frameT * 0.5f, 0f), new Vector3(0.16f, frameT, winW), frameMat);
            CreateSolidPart(PrimitiveType.Cube, "FrameL", w.transform, new Vector3(0.08f, 0f, -winW * 0.5f + frameT * 0.5f), new Vector3(0.16f, winH, frameT), frameMat);
            CreateSolidPart(PrimitiveType.Cube, "FrameR", w.transform, new Vector3(0.08f, 0f, winW * 0.5f - frameT * 0.5f), new Vector3(0.16f, winH, frameT), frameMat);

            // Subtle cross mullions
            CreateSolidPart(PrimitiveType.Cube, "MullionV", w.transform, new Vector3(0.07f, 0f, 0f), new Vector3(0.10f, winH - frameT, 0.11f), frameMat);
            CreateSolidPart(PrimitiveType.Cube, "MullionH", w.transform, new Vector3(0.07f, -0.15f, 0f), new Vector3(0.10f, 0.11f, winW - frameT), frameMat);

            // Windowsill
            CreateSolidPart(PrimitiveType.Cube, "Sill", w.transform, new Vector3(0.18f, -winH * 0.5f - 0.08f, 0f), new Vector3(0.36f, 0.16f, winW + 0.36f), sillMat);

            // Subtle warm floor sunlight patch (y = 0.016, Q = 2965)
            Mesh sunMesh = CreateGradientQuadMesh(
                new Vector3(0.2f, 0.016f, wz - 1.9f),
                new Vector3(0.2f, 0.016f, wz + 1.9f),
                new Vector3(4.5f, 0.016f, wz + 1.0f),
                new Vector3(4.5f, 0.016f, wz - 2.8f),
                new Color(1f, 0.96f, 0.80f, 0.085f),
                new Color(1f, 0.96f, 0.80f, 0.085f),
                new Color(1f, 0.96f, 0.80f, 0.0f),
                new Color(1f, 0.96f, 0.80f, 0.0f),
                "SunlightPatch_" + i);
            CreateMeshObject("FloorSunlight_" + i, winGroup.transform, sunMesh, sunlightMat);
        }
    }

    // ---------------------------------------------------------
    // 4. LEFT WALL (x=0, z=10.8): DESATURATED CORKBOARD
    // ---------------------------------------------------------
    private void BuildLeftWallCorkboard()
    {
        GameObject cb = new GameObject("Decor_Corkboard");
        cb.transform.SetParent(transform, false);
        cb.transform.position = new Vector3(0.06f, 3.80f, 10.8f);

        Material frameMat = CreateComicPropMat("Prop_CorkFrame", new Color(0.80f, 0.67f, 0.52f, 1f), 0.10f);
        Material corkMat = CreateComicPropMat("Prop_CorkBack", new Color(0.78f, 0.62f, 0.47f, 1f), 0.05f);
        Material noteCream = CreateComicPropMat("Prop_NoteCream", new Color(0.95f, 0.93f, 0.86f, 1f), 0.05f);
        Material noteSage = CreateComicPropMat("Prop_NoteSage", new Color(0.79f, 0.86f, 0.77f, 1f), 0.05f);
        Material noteSky = CreateComicPropMat("Prop_NoteSky", new Color(0.78f, 0.85f, 0.91f, 1f), 0.05f);
        Material noteButter = CreateComicPropMat("Prop_NoteButter", new Color(0.95f, 0.90f, 0.72f, 1f), 0.05f);
        Material pinMat = CreateComicPropMat("Prop_PinDark", new Color(0.45f, 0.36f, 0.40f, 1f), 0.10f);

        const float w = 3.6f;
        const float h = 2.2f;
        const float ft = 0.15f;

        CreateSolidPart(PrimitiveType.Cube, "CorkBack", cb.transform, new Vector3(0.02f, 0f, 0f), new Vector3(0.06f, h - ft, w - ft), corkMat);
        CreateSolidPart(PrimitiveType.Cube, "FrameTop", cb.transform, new Vector3(0.07f, h * 0.5f - ft * 0.5f, 0f), new Vector3(0.14f, ft, w), frameMat);
        CreateSolidPart(PrimitiveType.Cube, "FrameBot", cb.transform, new Vector3(0.07f, -h * 0.5f + ft * 0.5f, 0f), new Vector3(0.14f, ft, w), frameMat);
        CreateSolidPart(PrimitiveType.Cube, "FrameL", cb.transform, new Vector3(0.07f, 0f, -w * 0.5f + ft * 0.5f), new Vector3(0.14f, h, ft), frameMat);
        CreateSolidPart(PrimitiveType.Cube, "FrameR", cb.transform, new Vector3(0.07f, 0f, w * 0.5f - ft * 0.5f), new Vector3(0.14f, h, ft), frameMat);

        // 5 low-contrast pinned notes
        Vector3[] noteOffsets =
        {
            new Vector3(0.07f, 0.36f, -1.05f),
            new Vector3(0.07f, 0.30f, -0.05f),
            new Vector3(0.07f, 0.38f, 0.98f),
            new Vector3(0.07f, -0.40f, -0.62f),
            new Vector3(0.07f, -0.36f, 0.55f),
        };
        Vector2[] noteSizes =
        {
            new Vector2(0.76f, 0.72f),
            new Vector2(0.86f, 0.68f),
            new Vector2(0.72f, 0.74f),
            new Vector2(0.82f, 0.62f),
            new Vector2(0.90f, 0.66f),
        };
        float[] noteTilts = { -4f, 3f, -5f, 5f, -3f };
        Material[] noteMats = { noteCream, noteButter, noteSky, noteSage, noteCream };

        for (int i = 0; i < noteOffsets.Length; i++)
        {
            GameObject n = CreateSolidPart(
                PrimitiveType.Cube, "Note_" + i, cb.transform,
                noteOffsets[i], new Vector3(0.03f, noteSizes[i].y, noteSizes[i].x), noteMats[i]);
            n.transform.localEulerAngles = new Vector3(noteTilts[i], 0f, 0f);

            CreateSolidPart(
                PrimitiveType.Sphere, "Pin_" + i, cb.transform,
                noteOffsets[i] + new Vector3(0.03f, noteSizes[i].y * 0.38f, 0f),
                Vector3.one * 0.09f, pinMat);
        }
    }

    // ---------------------------------------------------------
    // 5. FRONT WALL (z=16, facing -Z): QUIET SCHOOL CLOCK
    // ---------------------------------------------------------
    private void BuildFrontWallClock()
    {
        GameObject clock = new GameObject("Decor_WallClock");
        clock.transform.SetParent(transform, false);
        clock.transform.position = new Vector3(5.2f, 4.70f, 15.92f);

        Material bezelMat = CreateComicPropMat("Prop_ClockBezel", new Color(0.43f, 0.37f, 0.38f, 1f), 0.12f);
        Material faceMat = CreateComicPropMat("Prop_ClockFace", new Color(0.98f, 0.96f, 0.90f, 1f), 0.05f);
        Material inkMat = CreateComicPropMat("Prop_ClockInk", new Color(0.28f, 0.22f, 0.26f, 1f), 0.05f);

        GameObject rim = CreateSolidPart(PrimitiveType.Cylinder, "ClockRim", clock.transform, Vector3.zero, new Vector3(1.18f, 0.07f, 1.18f), bezelMat);
        rim.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

        GameObject face = CreateSolidPart(PrimitiveType.Cylinder, "ClockFace", clock.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.98f, 0.04f, 0.98f), faceMat);
        face.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

        // 4 subtle hour ticks
        CreateSolidPart(PrimitiveType.Cube, "Tick12", clock.transform, new Vector3(0f, 0.39f, -0.09f), new Vector3(0.05f, 0.12f, 0.03f), inkMat);
        CreateSolidPart(PrimitiveType.Cube, "Tick6", clock.transform, new Vector3(0f, -0.39f, -0.09f), new Vector3(0.05f, 0.12f, 0.03f), inkMat);
        CreateSolidPart(PrimitiveType.Cube, "Tick3", clock.transform, new Vector3(0.39f, 0f, -0.09f), new Vector3(0.12f, 0.05f, 0.03f), inkMat);
        CreateSolidPart(PrimitiveType.Cube, "Tick9", clock.transform, new Vector3(-0.39f, 0f, -0.09f), new Vector3(0.12f, 0.05f, 0.03f), inkMat);

        // Clock hands (~10:10 cheerful classic school clock)
        GameObject hHand = CreateSolidPart(PrimitiveType.Cube, "HourHand", clock.transform, new Vector3(-0.10f, 0.09f, -0.10f), new Vector3(0.055f, 0.28f, 0.03f), inkMat);
        hHand.transform.localEulerAngles = new Vector3(0f, 0f, 48f);

        GameObject mHand = CreateSolidPart(PrimitiveType.Cube, "MinuteHand", clock.transform, new Vector3(0.13f, 0.14f, -0.11f), new Vector3(0.04f, 0.38f, 0.03f), inkMat);
        mHand.transform.localEulerAngles = new Vector3(0f, 0f, -40f);
    }

    // ---------------------------------------------------------
    // 6. FRONT WALL (z=16, facing -Z): DISCREET RULES POSTER
    // ---------------------------------------------------------
    private void BuildFrontWallRulesPoster()
    {
        GameObject poster = new GameObject("Decor_RulesPoster");
        poster.transform.SetParent(transform, false);
        poster.transform.position = new Vector3(5.2f, 2.65f, 15.94f);

        Material cardMat = CreateComicPropMat("Prop_PosterCard", new Color(0.95f, 0.94f, 0.89f, 1f), 0.05f);
        Material headerMat = CreateComicPropMat("Prop_PosterHeader", new Color(0.55f, 0.67f, 0.66f, 1f), 0.05f);
        Material lineMat = CreateComicPropMat("Prop_PosterLine", new Color(0.62f, 0.58f, 0.56f, 1f), 0.05f);

        CreateSolidPart(PrimitiveType.Cube, "PosterBg", poster.transform, Vector3.zero, new Vector3(2.0f, 1.65f, 0.05f), cardMat);
        CreateSolidPart(PrimitiveType.Cube, "PosterHeader", poster.transform, new Vector3(0f, 0.56f, -0.02f), new Vector3(1.76f, 0.28f, 0.03f), headerMat);

        for (int i = 0; i < 4; i++)
        {
            float ly = 0.22f - i * 0.26f;
            float lw = (i % 2 == 0) ? 1.56f : 1.32f;
            CreateSolidPart(PrimitiveType.Cube, "RuleLine_" + i, poster.transform, new Vector3(-(1.56f - lw) * 0.5f, ly, -0.02f), new Vector3(lw, 0.07f, 0.025f), lineMat);
        }
    }

    // ---------------------------------------------------------
    // 7. SMALL SCHOOL TRASH BIN NEXT TO TEACHER DESK
    // ---------------------------------------------------------
    private void BuildTeacherTrashBin()
    {
        GameObject bin = new GameObject("Decor_TrashBin");
        bin.transform.SetParent(transform, false);
        bin.transform.position = new Vector3(16.2f, 0.0f, 12.5f);

        Material binMat = CreateComicPropMat("Prop_TrashBin", new Color(0.49f, 0.54f, 0.60f, 1f), 0.14f);
        Material innerMat = CreateComicPropMat("Prop_TrashInner", new Color(0.24f, 0.21f, 0.26f, 1f), 0.05f);
        Material paperMat = CreateComicPropMat("Prop_CrumpledPaper", new Color(0.95f, 0.92f, 0.84f, 1f), 0.08f);

        CreateSolidPart(PrimitiveType.Cylinder, "BinBody", bin.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.42f, 0.72f), binMat);
        CreateSolidPart(PrimitiveType.Cylinder, "BinRim", bin.transform, new Vector3(0f, 0.83f, 0f), new Vector3(0.80f, 0.05f, 0.80f), binMat);
        CreateSolidPart(PrimitiveType.Cylinder, "BinInterior", bin.transform, new Vector3(0f, 0.855f, 0f), new Vector3(0.64f, 0.02f, 0.64f), innerMat);
        CreateSolidPart(PrimitiveType.Sphere, "PaperBall", bin.transform, new Vector3(0.08f, 0.88f, -0.05f), Vector3.one * 0.20f, paperMat);

        CreateFloorShadowQuad("AO_TrashBinShadow", bin.transform, new Vector3(0f, 0.012f, 0f), new Vector2(1.25f, 1.25f), GetOrCreateRadialShadowMaterial());
    }

    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------
    private Material CreateComicPropMat(string matName, Color col, float specMask)
    {
        Shader sh = Shader.Find("Custom/ComicCelShaded");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = new Material(sh) { name = matName };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_SpecularMask")) mat.SetFloat("_SpecularMask", specMask);
        if (mat.HasProperty("_RimMask")) mat.SetFloat("_RimMask", 0.15f);
        if (mat.HasProperty("_HalftoneMask")) mat.SetFloat("_HalftoneMask", 0.0f);
        if (mat.HasProperty("_ShadowReceiveStrength")) mat.SetFloat("_ShadowReceiveStrength", 0.45f);
        if (mat.HasProperty("_OutlineGroup")) mat.SetFloat("_OutlineGroup", 0.0f);
        generatedMaterials.Add(mat);
        return mat;
    }

    private static GameObject CreateSolidPart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        if (go.layer < 0) go.layer = 0;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private static void CreateFloorShadowQuad(string name, Transform parent, Vector3 localPos, Vector2 sizeXZ, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        if (go.layer < 0) go.layer = 0;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(sizeXZ.x, sizeXZ.y, 1f);

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private Mesh CreateGradientQuadMesh(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Color c0, Color c1, Color c2, Color c3, string meshName)
    {
        Mesh m = new Mesh { name = meshName };
        m.SetVertices(new List<Vector3> { v0, v1, v2, v3 });
        m.SetColors(new List<Color> { c0, c1, c2, c3 });
        m.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
        m.RecalculateBounds();
        generatedMeshes.Add(m);
        return m;
    }

    private static void CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        if (go.layer < 0) go.layer = 0;
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static Material GetOrCreateWallAOGradMaterial()
    {
        if (sharedWallAOGradMat != null) return sharedWallAOGradMat;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        sharedWallAOGradMat = new Material(sh) { name = "WallAOGrad_SharedMat", renderQueue = 2960 };
        return sharedWallAOGradMat;
    }

    private static Material GetOrCreateSunlightMaterial()
    {
        if (sharedSunlightMat != null) return sharedSunlightMat;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        sharedSunlightMat = new Material(sh) { name = "WindowSunlight_SharedMat", renderQueue = 2965 };
        return sharedSunlightMat;
    }

    private static Material GetOrCreateRadialShadowMaterial()
    {
        if (sharedRadialShadowMat != null) return sharedRadialShadowMat;

        if (sharedRadialShadowTex == null)
        {
            const int sz = 128;
            sharedRadialShadowTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x + 0.5f) / sz * 2f - 1f;
                    float dy = (y + 0.5f) / sz * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a); // smoothstep falloff
                    px[y * sz + x] = new Color(0.18f, 0.13f, 0.20f, a * 0.22f);
                }
            }
            sharedRadialShadowTex.SetPixels(px);
            sharedRadialShadowTex.Apply();
        }

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        sharedRadialShadowMat = new Material(sh) { name = "RadialContactAO_SharedMat", renderQueue = 2960 };
        if (sharedRadialShadowMat.HasProperty("_MainTex")) sharedRadialShadowMat.SetTexture("_MainTex", sharedRadialShadowTex);
        if (sharedRadialShadowMat.HasProperty("_BaseMap")) sharedRadialShadowMat.SetTexture("_BaseMap", sharedRadialShadowTex);
        sharedRadialShadowMat.color = Color.white;
        return sharedRadialShadowMat;
    }

    private void OnDestroy()
    {
        ClearChildren();
    }
}

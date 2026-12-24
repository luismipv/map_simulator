using UnityEngine;
using UnityEngine.Rendering;

public class ComicLaughingSkullVFX : MonoBehaviour
{
    private static Material boneMat;
    private static Material inkMat;
    private static Material redGlowMat;

    private Transform skullPivot;
    private Transform jawPivot;
    private Transform[] sparks;
    private Vector3[] sparkDirs;

    private Vector3 baseLocalPos;
    private float elapsed = 0f;
    private float duration = 2.25f;
    private bool initialized = false;

    public static GameObject Spawn(Transform parent, Vector3 localOffset, float lifetime = 2.25f)
    {
        GameObject root = new GameObject("ComicLaughingSkullVFX");
        if (parent != null)
        {
            root.transform.SetParent(parent, false);
        }
        root.transform.localPosition = localOffset;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        root.layer = 0;

        ComicLaughingSkullVFX vfx = root.AddComponent<ComicLaughingSkullVFX>();
        vfx.Initialize(lifetime);
        return root;
    }

    private void Initialize(float lifetime)
    {
        baseLocalPos = transform.localPosition;
        duration = Mathf.Max(0.5f, lifetime);
        elapsed = 0f;

        EnsureSharedMaterials();
        BuildSkullHierarchy();

        initialized = true;
        Destroy(gameObject, duration + 0.05f);
    }

    private static void EnsureSharedMaterials()
    {
        if (boneMat == null)
        {
            Shader boneShader = Shader.Find("Custom/ComicCelShaded");
            if (boneShader == null) boneShader = Shader.Find("Universal Render Pipeline/Lit");
            if (boneShader == null) boneShader = Shader.Find("Universal Render Pipeline/Unlit");

            boneMat = new Material(boneShader) { name = "ComicSkull_BoneMat" };
            Color boneColor = new Color(1f, 0.985f, 0.94f, 1f);
            if (boneMat.HasProperty("_BaseColor")) boneMat.SetColor("_BaseColor", boneColor);
            if (boneMat.HasProperty("_Color")) boneMat.SetColor("_Color", boneColor);
            if (boneMat.HasProperty("_SpecularMask")) boneMat.SetFloat("_SpecularMask", 0.35f);
            if (boneMat.HasProperty("_RimMask")) boneMat.SetFloat("_RimMask", 0.70f);
            if (boneMat.HasProperty("_ShadowReceiveStrength")) boneMat.SetFloat("_ShadowReceiveStrength", 0f);
        }

        if (inkMat == null)
        {
            Shader inkShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (inkShader == null) inkShader = Shader.Find("Sprites/Default");

            inkMat = new Material(inkShader) { name = "ComicSkull_InkMat" };
            Color inkColor = new Color32(30, 22, 48, 255); // #1E1630
            if (inkMat.HasProperty("_BaseColor")) inkMat.SetColor("_BaseColor", inkColor);
            if (inkMat.HasProperty("_Color")) inkMat.SetColor("_Color", inkColor);
        }

        if (redGlowMat == null)
        {
            Shader glowShader = Shader.Find("Universal Render Pipeline/Lit");
            if (glowShader == null) glowShader = Shader.Find("Universal Render Pipeline/Unlit");

            redGlowMat = new Material(glowShader) { name = "ComicSkull_RedGlowMat" };
            Color redCol = new Color32(255, 46, 59, 255); // #FF2E3B
            if (redGlowMat.HasProperty("_BaseColor")) redGlowMat.SetColor("_BaseColor", redCol);
            if (redGlowMat.HasProperty("_Color")) redGlowMat.SetColor("_Color", redCol);
            if (redGlowMat.HasProperty("_EmissionColor"))
            {
                redGlowMat.EnableKeyword("_EMISSION");
                redGlowMat.SetColor("_EmissionColor", new Color(1.1f, 0.16f, 0.22f, 1f));
            }
            if (redGlowMat.HasProperty("_Smoothness")) redGlowMat.SetFloat("_Smoothness", 0.65f);
        }
    }

    private void BuildSkullHierarchy()
    {
        GameObject pivotGo = new GameObject("SkullPivot");
        pivotGo.transform.SetParent(transform, false);
        skullPivot = pivotGo.transform;

        // Main cranium & cheeks
        CreatePart(PrimitiveType.Sphere, "Cranium", skullPivot, new Vector3(0f, 0.08f, 0f), new Vector3(0.94f, 0.84f, 0.80f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Sphere, "CheekL", skullPivot, new Vector3(-0.31f, -0.17f, 0.14f), new Vector3(0.36f, 0.28f, 0.28f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Sphere, "CheekR", skullPivot, new Vector3(0.31f, -0.17f, 0.14f), new Vector3(0.36f, 0.28f, 0.28f), Vector3.zero, boneMat);

        // Upper teeth
        CreatePart(PrimitiveType.Cube, "UpperToothL", skullPivot, new Vector3(-0.15f, -0.31f, 0.28f), new Vector3(0.11f, 0.12f, 0.10f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Cube, "UpperToothC", skullPivot, new Vector3(0f, -0.31f, 0.29f), new Vector3(0.11f, 0.12f, 0.10f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Cube, "UpperToothR", skullPivot, new Vector3(0.15f, -0.31f, 0.28f), new Vector3(0.11f, 0.12f, 0.10f), Vector3.zero, boneMat);

        // Mischievous tilted eye sockets & glowing red pupils
        CreatePart(PrimitiveType.Sphere, "EyeSocketL", skullPivot, new Vector3(-0.21f, 0.05f, 0.34f), new Vector3(0.26f, 0.21f, 0.14f), new Vector3(0f, 0f, 16f), inkMat);
        CreatePart(PrimitiveType.Sphere, "EyeSocketR", skullPivot, new Vector3(0.21f, 0.05f, 0.34f), new Vector3(0.26f, 0.21f, 0.14f), new Vector3(0f, 0f, -16f), inkMat);
        CreatePart(PrimitiveType.Sphere, "PupilL", skullPivot, new Vector3(-0.20f, 0.04f, 0.41f), new Vector3(0.09f, 0.09f, 0.08f), Vector3.zero, redGlowMat);
        CreatePart(PrimitiveType.Sphere, "PupilR", skullPivot, new Vector3(0.20f, 0.04f, 0.41f), new Vector3(0.09f, 0.09f, 0.08f), Vector3.zero, redGlowMat);

        // Diamond nose & dark mouth cavity
        CreatePart(PrimitiveType.Cube, "Nose", skullPivot, new Vector3(0f, -0.13f, 0.37f), new Vector3(0.10f, 0.12f, 0.08f), new Vector3(0f, 0f, 45f), inkMat);
        CreatePart(PrimitiveType.Sphere, "MouthBack", skullPivot, new Vector3(0f, -0.30f, 0.16f), new Vector3(0.42f, 0.24f, 0.20f), Vector3.zero, inkMat);

        // Articulated laughing jaw pivot (+X rotation opens +Z-facing jaw downward)
        GameObject jawGo = new GameObject("JawPivot");
        jawGo.transform.SetParent(skullPivot, false);
        jawGo.transform.localPosition = new Vector3(0f, -0.25f, 0.02f);
        jawPivot = jawGo.transform;

        CreatePart(PrimitiveType.Sphere, "LowerJaw", jawPivot, new Vector3(0f, -0.16f, 0.20f), new Vector3(0.54f, 0.22f, 0.34f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Cube, "LowerToothL", jawPivot, new Vector3(-0.13f, -0.06f, 0.28f), new Vector3(0.10f, 0.10f, 0.09f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Cube, "LowerToothC", jawPivot, new Vector3(0f, -0.06f, 0.29f), new Vector3(0.10f, 0.10f, 0.09f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Cube, "LowerToothR", jawPivot, new Vector3(0.13f, -0.06f, 0.28f), new Vector3(0.10f, 0.10f, 0.09f), Vector3.zero, boneMat);
        CreatePart(PrimitiveType.Sphere, "Tongue", jawPivot, new Vector3(0f, -0.09f, 0.18f), new Vector3(0.24f, 0.08f, 0.20f), Vector3.zero, redGlowMat);

        // 6 red diamond sparks bursting around the laughing skull
        const int sparkCount = 6;
        sparks = new Transform[sparkCount];
        sparkDirs = new Vector3[sparkCount];
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = Mathf.Lerp(-65f, 245f, i / (float)(sparkCount - 1)) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.85f + 0.25f, 0.08f).normalized;
            sparkDirs[i] = d;
            GameObject sp = CreatePart(PrimitiveType.Cube, "Spark_" + i, transform, d * 0.45f, Vector3.one * 0.10f, new Vector3(0f, 0f, 45f), redGlowMat);
            sparks[i] = sp.transform;
        }
    }

    private static GameObject CreatePart(
        PrimitiveType type,
        string partName,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Vector3 localEuler,
        Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;
        go.layer = 0;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    private void Update()
    {
        if (!initialized || skullPivot == null) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        elapsed += dt;
        float t = Mathf.Clamp01(elapsed / duration);

        float scaleBase = 1f;
        float laugh = Mathf.Abs(Mathf.Sin(elapsed * 16f));

        if (t < 0.16f)
        {
            float pt = t / 0.16f;
            if (pt < 0.6f)
            {
                float u = pt / 0.6f;
                scaleBase = Mathf.Lerp(0.05f, 1.45f, 1f - (1f - u) * (1f - u));
            }
            else
            {
                scaleBase = Mathf.Lerp(1.45f, 1.05f, (pt - 0.6f) / 0.4f);
            }
        }
        else if (t < 0.84f)
        {
            scaleBase = 1.05f;
        }
        else
        {
            float ot = (t - 0.84f) / 0.16f;
            scaleBase = ot < 0.25f
                ? Mathf.Lerp(1.05f, 1.18f, ot / 0.25f)
                : Mathf.Lerp(1.18f, 0f, Mathf.Pow((ot - 0.25f) / 0.75f, 2f));
        }

        // Chattering hinged jaw
        if (jawPivot != null)
        {
            jawPivot.localEulerAngles = new Vector3(4f + laugh * 40f, 0f, 0f);
        }

        // Head throws back on every laugh beat with mischievous roll & wobble
        skullPivot.localEulerAngles = new Vector3(
            -14f * laugh,
            Mathf.Sin(elapsed * 9f) * 10f,
            Mathf.Sin(elapsed * 11f) * 16f);

        float sx = scaleBase * (1f - 0.08f * laugh);
        float sy = scaleBase * (1f + 0.14f * laugh);
        skullPivot.localScale = new Vector3(sx, sy, sx);

        float xOff = Mathf.Sin(elapsed * 11f) * 0.10f;
        float yOff = Mathf.SmoothStep(0f, 0.70f, t) + laugh * 0.14f;
        transform.localPosition = baseLocalPos + new Vector3(xOff, yOff, 0f);

        // Animate outward red sparks
        if (sparks != null)
        {
            float burst = Mathf.Clamp01(t / 0.8f);
            float dist = Mathf.Lerp(0.45f, 1.45f, 1f - (1f - burst) * (1f - burst));
            float sparkScale = Mathf.Lerp(0.14f, 0f, Mathf.Clamp01((t - 0.15f) / 0.85f));
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] == null) continue;
                sparks[i].localPosition = sparkDirs[i] * dist;
                sparks[i].localEulerAngles = new Vector3(0f, 0f, 45f + elapsed * 180f * (i % 2 == 0 ? 1f : -1f));
                sparks[i].localScale = Vector3.one * sparkScale;
            }
        }
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            // Local +Z of skull faces the camera directly
            transform.rotation = Quaternion.LookRotation(-cam.transform.forward, cam.transform.up);
        }
    }
}

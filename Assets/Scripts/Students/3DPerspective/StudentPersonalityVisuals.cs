using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class StudentPersonalityVisuals : MonoBehaviour
{
    private static readonly Color ComicInkColor = new Color(0.118f, 0.086f, 0.188f, 0.94f);
    private static readonly Color DarkInkTextBase = new Color(0.12f, 0.09f, 0.19f, 1f);
    private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int PropColor = Shader.PropertyToID("_Color");

    private static Material sharedRingMaterial;

    private Student3D student3D;
    private StudentUI studentUI;
    private MaterialPropertyBlock propBlock;
    private StudentPersonalitySO lastAppliedPersonality;

    private GameObject floorRingObj;
    private Mesh floorRingMesh;
    private MeshRenderer floorRingRenderer;
    private Image cardAccentStrip;

    private float groundedFloorY = 0f;
    private bool hasGroundedY = false;
    private float phaseOffset = 0f;

    public static Color GetPersonalityColor(StudentPersonality type)
    {
        switch (type)
        {
            case StudentPersonality.Nerd:    return new Color(0.06f, 0.42f, 1.00f, 1f); // #0F6BFF
            case StudentPersonality.Bully:   return new Color(1.00f, 0.12f, 0.20f, 1f); // #FF1E32
            case StudentPersonality.Slacker: return new Color(0.00f, 0.77f, 0.31f, 1f); // #00C44F
            case StudentPersonality.Anxious: return new Color(1.00f, 0.48f, 0.00f, 1f); // #FF7A00
            case StudentPersonality.Cool:    return new Color(0.62f, 0.17f, 1.00f, 1f); // #9D2BFF
            default:                         return new Color(0.00f, 0.60f, 0.72f, 1f); // #0099B8
        }
    }

    public static Color GetPersonalityTextColor(StudentPersonality type)
    {
        if (type == StudentPersonality.Anxious)
        {
            return new Color32(214, 90, 0, 255); // #D65A00 high-contrast tangerine on cream paper
        }
        return Color.Lerp(GetPersonalityColor(type), DarkInkTextBase, 0.14f);
    }

    private void Awake()
    {
        student3D = GetComponent<Student3D>();
        studentUI = GetComponent<StudentUI>();
        propBlock = new MaterialPropertyBlock();
        phaseOffset = Random.Range(0f, 50f);
        groundedFloorY = transform.position.y;
        hasGroundedY = true;
    }

    private void Start()
    {
        EnsureFloorRing();
        EnsureCardAccentStrip();
        RefreshPersonalityVisuals();
    }

    private void Update()
    {
        if (student3D == null) return;

        if (!student3D.IsDragged)
        {
            groundedFloorY = transform.position.y;
            hasGroundedY = true;
        }

        if (student3D.personalityData != lastAppliedPersonality)
        {
            RefreshPersonalityVisuals();
        }
    }

    private void LateUpdate()
    {
        if (floorRingObj == null || student3D == null) return;

        if (student3D.currentState == StudentState.DroppedOut)
        {
            if (floorRingObj.activeSelf) floorRingObj.SetActive(false);
            return;
        }

        if (!floorRingObj.activeSelf) floorRingObj.SetActive(true);

        if (hasGroundedY)
        {
            Vector3 p = transform.position;
            floorRingObj.transform.position = new Vector3(p.x, groundedFloorY + 0.05f, p.z);
            floorRingObj.transform.rotation = Quaternion.identity;
        }

        float t = Time.unscaledTime + phaseOffset;
        float ringScale = 1.0f;

        if (student3D.IsDragged)
        {
            ringScale = Mathf.Lerp(0.92f, 1.02f, 0.5f + 0.5f * Mathf.Sin(t * 7.5f));
        }
        else if (student3D.currentState == StudentState.Burnout)
        {
            ringScale = Mathf.Lerp(1.00f, 1.18f, 0.5f + 0.5f * Mathf.Sin(t * 11f));
        }
        else if (student3D.hasActiveQuestion)
        {
            ringScale = Mathf.Lerp(1.05f, 1.18f, 0.5f + 0.5f * Mathf.Sin(t * 7f));
        }
        else if (student3D.currentState == StudentState.Flow)
        {
            ringScale = Mathf.Lerp(1.04f, 1.16f, 0.5f + 0.5f * Mathf.Sin(t * 6f));
        }

        Vector3 parentLossy = transform.lossyScale;
        float invX = Mathf.Abs(parentLossy.x) > 0.001f ? 1f / parentLossy.x : 1f;
        float invZ = Mathf.Abs(parentLossy.z) > 0.001f ? 1f / parentLossy.z : 1f;
        floorRingObj.transform.localScale = new Vector3(ringScale * invX, 1f, ringScale * invZ);
    }

    public void RefreshPersonalityVisuals()
    {
        if (student3D == null) return;
        lastAppliedPersonality = student3D.personalityData;

        StudentPersonality type = lastAppliedPersonality != null
            ? lastAppliedPersonality.personalityType
            : StudentPersonality.Normal;

        Color archetypeColor = GetPersonalityColor(type);
        Color textColor = GetPersonalityTextColor(type);

        // 1. Update procedural comic floor ring colors
        EnsureFloorRing();
        if (floorRingMesh != null)
        {
            RebuildFloorRingMesh(floorRingMesh, archetypeColor);
        }

        // 2. Update overhead card accent strip and personality label ink
        EnsureCardAccentStrip();
        if (cardAccentStrip != null)
        {
            cardAccentStrip.color = archetypeColor;
        }

        if (studentUI != null && studentUI.personalityText != null)
        {
            string rawLabel = lastAppliedPersonality != null
                ? lastAppliedPersonality.personalityNameEs
                : type.ToString();
            studentUI.personalityText.text = rawLabel.ToUpperInvariant();
            studentUI.personalityText.color = textColor;
            studentUI.personalityText.fontStyle |= FontStyles.Bold;
        }

        // 3. Subtle 12% outfit harmony tint via MaterialPropertyBlock (SRP-friendly, no material cloning)
        if (student3D.bodyMesh != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            student3D.bodyMesh.GetPropertyBlock(propBlock);
            Color subtleTint = Color.Lerp(Color.white, archetypeColor, 0.12f);
            propBlock.SetColor(PropBaseColor, subtleTint);
            propBlock.SetColor(PropColor, subtleTint);
            student3D.bodyMesh.SetPropertyBlock(propBlock);
        }
    }

    private void EnsureFloorRing()
    {
        if (floorRingObj != null) return;

        floorRingObj = new GameObject("PersonalityFloorRing");
        floorRingObj.transform.SetParent(transform, false);
        floorRingObj.layer = LayerMask.NameToLayer("Ignore Raycast");
        if (floorRingObj.layer < 0) floorRingObj.layer = 0;

        MeshFilter mf = floorRingObj.AddComponent<MeshFilter>();
        floorRingMesh = new Mesh { name = "PersonalityFloorRingMesh" };
        mf.sharedMesh = floorRingMesh;

        floorRingRenderer = floorRingObj.AddComponent<MeshRenderer>();
        floorRingRenderer.sharedMaterial = GetOrCreateRingMaterial();
        floorRingRenderer.shadowCastingMode = ShadowCastingMode.Off;
        floorRingRenderer.receiveShadows = false;
        floorRingRenderer.lightProbeUsage = LightProbeUsage.Off;
        floorRingRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

        StudentPersonality initialType = (student3D != null && student3D.personalityData != null)
            ? student3D.personalityData.personalityType
            : StudentPersonality.Normal;
        RebuildFloorRingMesh(floorRingMesh, GetPersonalityColor(initialType));
    }

    private void EnsureCardAccentStrip()
    {
        if (cardAccentStrip != null || studentUI == null || studentUI.nameText == null) return;

        Transform parentTf = studentUI.nameText.transform.parent;
        if (parentTf == null) return;

        Transform existing = parentTf.Find("PersonalityAccentStrip");
        if (existing != null)
        {
            cardAccentStrip = existing.GetComponent<Image>();
            LayoutElement existingLe = existing.GetComponent<LayoutElement>();
            if (existingLe == null) existingLe = existing.gameObject.AddComponent<LayoutElement>();
            existingLe.ignoreLayout = true;
            return;
        }

        RectTransform parentRect = parentTf as RectTransform;
        if (parentRect == null) return;

        GameObject stripGo = new GameObject("PersonalityAccentStrip", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        stripGo.transform.SetParent(parentTf, false);
        stripGo.transform.SetAsLastSibling();

        LayoutElement le = stripGo.GetComponent<LayoutElement>();
        le.ignoreLayout = true;

        RectTransform rt = stripGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 8f);

        cardAccentStrip = stripGo.GetComponent<Image>();
        cardAccentStrip.raycastTarget = false;
    }

    private static Material GetOrCreateRingMaterial()
    {
        if (sharedRingMaterial != null) return sharedRingMaterial;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        sharedRingMaterial = new Material(sh)
        {
            name = "PersonalityFloorRing_SharedMat",
            renderQueue = 2990
        };
        return sharedRingMaterial;
    }

    private static void RebuildFloorRingMesh(Mesh mesh, Color archetypeColor)
    {
        const int segments = 32;
        const float rInner = 0.76f;
        const float rMid = 1.06f;
        const float rOuter = 1.18f;

        Color diskColor = new Color(archetypeColor.r, archetypeColor.g, archetypeColor.b, 0.30f);
        Color ringColor = new Color(archetypeColor.r, archetypeColor.g, archetypeColor.b, 0.98f);

        List<Vector3> verts = new List<Vector3>(1 + (segments + 1) * 5);
        List<Color> cols = new List<Color>(1 + (segments + 1) * 5);
        List<int> tris = new List<int>(segments * 15);

        // 1. Inner translucent disk (0 -> rInner)
        int centerIdx = 0;
        verts.Add(Vector3.zero);
        cols.Add(diskColor);

        int diskRingStart = verts.Count;
        for (int i = 0; i <= segments; i++)
        {
            float a = (i / (float)segments) * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * rInner, 0f, Mathf.Sin(a) * rInner));
            cols.Add(diskColor);
        }
        for (int i = 0; i < segments; i++)
        {
            tris.Add(centerIdx);
            tris.Add(diskRingStart + i + 1);
            tris.Add(diskRingStart + i);
        }

        // 2. Main archetype color ring (rInner -> rMid)
        AppendAnnulus(verts, cols, tris, segments, rInner, rMid, ringColor);

        // 3. Outer comic ink border (rMid -> rOuter)
        AppendAnnulus(verts, cols, tris, segments, rMid, rOuter, ComicInkColor);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    private static void AppendAnnulus(List<Vector3> verts, List<Color> cols, List<int> tris, int segments, float r0, float r1, Color col)
    {
        int start = verts.Count;
        for (int i = 0; i <= segments; i++)
        {
            float a = (i / (float)segments) * Mathf.PI * 2f;
            float cx = Mathf.Cos(a);
            float sz = Mathf.Sin(a);

            verts.Add(new Vector3(cx * r0, 0f, sz * r0));
            cols.Add(col);
            verts.Add(new Vector3(cx * r1, 0f, sz * r1));
            cols.Add(col);
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = start + i * 2;
            int i1 = i0 + 1;
            int i2 = i0 + 2;
            int i3 = i0 + 3;

            tris.Add(i0);
            tris.Add(i2);
            tris.Add(i1);

            tris.Add(i1);
            tris.Add(i2);
            tris.Add(i3);
        }
    }

    private void OnDestroy()
    {
        if (floorRingMesh != null)
        {
            Destroy(floorRingMesh);
            floorRingMesh = null;
        }
    }
}

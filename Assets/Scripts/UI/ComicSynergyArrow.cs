using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ComicSynergyArrow : MonoBehaviour
{
    private static readonly Color ComicInkColor = new Color32(30, 22, 48, 255);      // #1E1630
    private static readonly Color PositiveFillColor = new Color32(30, 215, 119, 255);// #1ED777
    private static readonly Color NegativeFillColor = new Color32(255, 46, 59, 255); // #FF2E3B

    private static Material sharedArrowMaterial;

    private Mesh mesh;
    private MeshRenderer meshRenderer;

    private readonly List<Vector3> curvePoints = new List<Vector3>(20);
    private readonly List<Vector3> shaftPoints = new List<Vector3>(20);
    private readonly List<Vector3> verts = new List<Vector3>(256);
    private readonly List<Color> cols = new List<Color>(256);
    private readonly List<int> tris = new List<int>(512);

    private void Awake()
    {
        EnsureComponents();
    }

    private void EnsureComponents()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mesh == null)
        {
            mesh = new Mesh { name = "ComicSynergyArrowMesh" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
        }

        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = GetOrCreateMaterial();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

    private static Material GetOrCreateMaterial()
    {
        if (sharedArrowMaterial != null) return sharedArrowMaterial;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        sharedArrowMaterial = new Material(sh)
        {
            name = "ComicSynergyArrow_SharedMat",
            renderQueue = 3010
        };
        return sharedArrowMaterial;
    }

    public void SetArrow(
        Vector3 from,
        Vector3 to,
        bool isPositive,
        bool arrowAtStart,
        bool arrowAtEnd,
        float archHeight,
        float widthScale,
        float alpha)
    {
        EnsureComponents();
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;

        Vector3 a = from + Vector3.up * 1.35f;
        Vector3 b = to + Vector3.up * 1.35f;
        Vector3 delta = b - a;
        float fullLen = delta.magnitude;

        if (fullLen < 0.25f)
        {
            mesh.Clear();
            return;
        }

        // Inset slightly so arrowheads sit cleanly next to students instead of burying inside torsos
        Vector3 dir = delta / fullLen;
        float inset = Mathf.Min(0.45f, fullLen * 0.18f);
        a += dir * inset;
        b -= dir * inset;

        Camera cam = Camera.main;
        Vector3 camToward = cam != null ? -cam.transform.forward : -Vector3.forward;

        float halfW = 0.10f * widthScale;
        float outlinePad = 0.065f * widthScale;
        float headLen = Mathf.Min(0.50f * widthScale, (b - a).magnitude * 0.36f);
        float headHalfW = 0.26f * widthScale;

        // 1. Build curve points (smooth arch for positive, jagged comic lightning for negative)
        curvePoints.Clear();
        float time = Time.unscaledTime;

        if (isPositive)
        {
            const int segments = 16;
            float breath = Mathf.Sin(time * 5f) * 0.08f * widthScale;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y += Mathf.Sin(t * Mathf.PI) * (archHeight + breath);
                curvePoints.Add(p);
            }
        }
        else
        {
            const int segments = 14;
            Vector3 perp = Vector3.Cross(dir, camToward);
            if (perp.sqrMagnitude < 0.0001f) perp = Vector3.right;
            perp.Normalize();

            float jitter = Mathf.Sin(time * 28f) * 0.025f * widthScale;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y += Mathf.Sin(t * Mathf.PI) * archHeight;

                if (i > 1 && i < segments - 1)
                {
                    float sign = (i % 2 == 0) ? 1f : -1f;
                    float envelope = Mathf.Sin(t * Mathf.PI);
                    p += perp * (sign * 0.16f * widthScale * envelope + jitter);
                }
                curvePoints.Add(p);
            }
        }

        // Compute arrowhead positions & directions
        Vector3 startTip = curvePoints[0];
        Vector3 startFwd = (curvePoints[0] - curvePoints[1]).normalized;
        Vector3 startBase = startTip - startFwd * headLen;

        int last = curvePoints.Count - 1;
        Vector3 endTip = curvePoints[last];
        Vector3 endFwd = (curvePoints[last] - curvePoints[last - 1]).normalized;
        Vector3 endBase = endTip - endFwd * headLen;

        // 2. Trim shaft endpoints where arrowheads are present so shaft doesn't poke through tips
        shaftPoints.Clear();
        for (int i = 0; i < curvePoints.Count; i++)
        {
            shaftPoints.Add(curvePoints[i]);
        }
        if (arrowAtStart && shaftPoints.Count >= 2)
        {
            shaftPoints[0] = startBase + startFwd * (headLen * 0.15f);
        }
        if (arrowAtEnd && shaftPoints.Count >= 2)
        {
            shaftPoints[shaftPoints.Count - 1] = endBase + endFwd * (headLen * 0.15f);
        }

        // 3. Build 3 layered comic passes (Outline -> Fill -> Gloss highlight)
        verts.Clear();
        cols.Clear();
        tris.Clear();

        Color outlineCol = new Color(ComicInkColor.r, ComicInkColor.g, ComicInkColor.b, alpha);
        Color baseFill = isPositive ? PositiveFillColor : NegativeFillColor;
        Color fillCol = new Color(baseFill.r, baseFill.g, baseFill.b, alpha);
        Color glossBase = Color.Lerp(baseFill, Color.white, 0.55f);
        Color glossCol = new Color(glossBase.r, glossBase.g, glossBase.b, alpha * 0.92f);

        // Layer 1: Dark comic ink outline
        AppendRibbon(shaftPoints, halfW + outlinePad, camToward, Vector3.zero, outlineCol);
        if (arrowAtStart) AppendArrowHead(startTip, startBase, startFwd, headHalfW + outlinePad * 1.35f, outlinePad, camToward, Vector3.zero, outlineCol);
        if (arrowAtEnd) AppendArrowHead(endTip, endBase, endFwd, headHalfW + outlinePad * 1.35f, outlinePad, camToward, Vector3.zero, outlineCol);

        // Layer 2: Vivid emerald / crimson fill
        Vector3 midOffset = camToward * 0.035f;
        AppendRibbon(shaftPoints, halfW, camToward, midOffset, fillCol);
        if (arrowAtStart) AppendArrowHead(startTip, startBase, startFwd, headHalfW, 0f, camToward, midOffset, fillCol);
        if (arrowAtEnd) AppendArrowHead(endTip, endBase, endFwd, headHalfW, 0f, camToward, midOffset, fillCol);

        // Layer 3: Slim glossy comic highlight stripe
        Vector3 frontOffset = camToward * 0.055f;
        AppendRibbon(shaftPoints, halfW * 0.28f, camToward, frontOffset, glossCol);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    private void AppendRibbon(List<Vector3> pts, float halfWidth, Vector3 camToward, Vector3 layerOffset, Color col)
    {
        if (pts.Count < 2) return;
        int startIdx = verts.Count;

        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 tangent;
            if (i == 0) tangent = pts[1] - pts[0];
            else if (i == pts.Count - 1) tangent = pts[i] - pts[i - 1];
            else tangent = pts[i + 1] - pts[i - 1];

            Vector3 side = Vector3.Cross(tangent, camToward);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.right;
            side.Normalize();

            Vector3 center = pts[i] + layerOffset;
            verts.Add(center - side * halfWidth);
            verts.Add(center + side * halfWidth);
            cols.Add(col);
            cols.Add(col);
        }

        for (int i = 0; i < pts.Count - 1; i++)
        {
            int i0 = startIdx + i * 2;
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

    private void AppendArrowHead(
        Vector3 tip,
        Vector3 baseCenter,
        Vector3 fwd,
        float halfWidth,
        float padLen,
        Vector3 camToward,
        Vector3 layerOffset,
        Color col)
    {
        Vector3 side = Vector3.Cross(fwd, camToward);
        if (side.sqrMagnitude < 0.0001f) side = Vector3.right;
        side.Normalize();

        Vector3 vTip = tip + fwd * (padLen * 1.5f) + layerOffset;
        Vector3 vBase = baseCenter - fwd * padLen + layerOffset;
        Vector3 vLeft = vBase - side * halfWidth;
        Vector3 vRight = vBase + side * halfWidth;

        int i0 = verts.Count;
        verts.Add(vTip);
        verts.Add(vLeft);
        verts.Add(vRight);
        cols.Add(col);
        cols.Add(col);
        cols.Add(col);

        tris.Add(i0);
        tris.Add(i0 + 1);
        tris.Add(i0 + 2);
    }

    private void OnDestroy()
    {
        if (mesh != null)
        {
            Destroy(mesh);
            mesh = null;
        }
    }
}

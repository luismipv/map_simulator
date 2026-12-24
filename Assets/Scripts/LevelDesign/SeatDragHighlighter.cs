using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class SeatDragHighlighter : MonoBehaviour
{
    public static SeatDragHighlighter Instance { get; private set; }

    private static readonly Color GoodColor = new Color32(34, 212, 126, 255);    // #22D47E
    private static readonly Color BadColor = new Color32(255, 46, 59, 255);      // #FF2E3B
    private static readonly Color NeutralColor = new Color32(155, 164, 178, 255);// #9BA4B2
    private static readonly Color ComicInkColor = new Color32(30, 22, 48, 224);  // #1E1630

    private const float PadWidth = 4.35f;
    private const float PadDepth = 3.20f;
    private const float HoverSnapRadius = 3.0f;

    private static Material sharedPadMaterial;

    private class PadEntry
    {
        public GameObject obj;
        public Mesh mesh;
        public float netScore;
        public bool isHovered;
    }

    private readonly Dictionary<Seat, PadEntry> seatPads = new Dictionary<Seat, PadEntry>();
    private Student draggedStudent;
    private Seat currentHoveredSeat;

    public static SeatDragHighlighter EnsureExists()
    {
        if (Instance != null) return Instance;

        SeatDragHighlighter existing = FindAnyObjectByType<SeatDragHighlighter>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("SeatDragHighlighter");
        return go.AddComponent<SeatDragHighlighter>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private static Material GetOrCreatePadMaterial()
    {
        if (sharedPadMaterial != null) return sharedPadMaterial;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        sharedPadMaterial = new Material(sh)
        {
            name = "SeatDragHighlight_SharedMat",
            renderQueue = 2980
        };
        return sharedPadMaterial;
    }

    public void StartHighlighting(Student student)
    {
        draggedStudent = student;
        currentHoveredSeat = null;

        if (draggedStudent == null)
        {
            StopHighlighting();
            return;
        }

        RefreshAllSeatPads();
    }

    public void StopHighlighting()
    {
        draggedStudent = null;
        currentHoveredSeat = null;

        foreach (var kv in seatPads)
        {
            if (kv.Value != null && kv.Value.obj != null)
            {
                kv.Value.obj.SetActive(false);
            }
        }
    }

    private void RefreshAllSeatPads()
    {
        if (draggedStudent == null) return;

        foreach (Seat seat in Seat.AllSeats)
        {
            if (seat == null) continue;

            PadEntry entry = GetOrCreatePad(seat);
            entry.netScore = EvaluateSeatNetScore(draggedStudent, seat);
            entry.isHovered = false;

            Transform tableTf = seat.transform.Find("Table");
            Vector3 flatFwd = (tableTf != null ? tableTf.forward : seat.transform.forward);
            flatFwd.y = 0f;
            if (flatFwd.sqrMagnitude < 0.001f)
            {
                flatFwd = (tableTf != null ? tableTf.up : seat.transform.up);
                flatFwd.y = 0f;
            }
            Quaternion flatRot = flatFwd.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(flatFwd.normalized, Vector3.up)
                : Quaternion.identity;

            Vector3 anchorPos = tableTf != null ? tableTf.position : seat.transform.position;
            float floorY = seat.transform.position.y + 0.03f;
            entry.obj.transform.position = new Vector3(anchorPos.x, floorY, anchorPos.z);
            entry.obj.transform.rotation = flatRot;
            entry.obj.transform.localScale = Vector3.one;
            entry.obj.SetActive(true);

            Color padColor = ScoreToColor(entry.netScore);
            RebuildPadMesh(entry.mesh, padColor, false);
        }
    }

    private void Update()
    {
        if (draggedStudent == null) return;

        if (draggedStudent is Student3D s3d && !s3d.IsDragged)
        {
            StopHighlighting();
            return;
        }

        // Find closest seat under the dragged student (matches Student3D snapRadius = 3.0f)
        Vector3 flatDrag = new Vector3(draggedStudent.transform.position.x, 0f, draggedStudent.transform.position.z);
        Seat closest = null;
        float minDist = float.MaxValue;

        foreach (Seat seat in Seat.AllSeats)
        {
            if (seat == null) continue;
            Vector3 flatSeat = new Vector3(seat.transform.position.x, 0f, seat.transform.position.z);
            float d = Vector3.Distance(flatDrag, flatSeat);
            if (d < minDist && d <= HoverSnapRadius)
            {
                minDist = d;
                closest = seat;
            }
        }

        if (closest != currentHoveredSeat)
        {
            if (currentHoveredSeat != null && seatPads.TryGetValue(currentHoveredSeat, out PadEntry prevEntry))
            {
                prevEntry.isHovered = false;
                prevEntry.obj.transform.localScale = Vector3.one;
                RebuildPadMesh(prevEntry.mesh, ScoreToColor(prevEntry.netScore), false);
            }

            currentHoveredSeat = closest;

            if (currentHoveredSeat != null && seatPads.TryGetValue(currentHoveredSeat, out PadEntry nextEntry))
            {
                nextEntry.isHovered = true;
                RebuildPadMesh(nextEntry.mesh, ScoreToColor(nextEntry.netScore), true);
            }
        }

        if (currentHoveredSeat != null && seatPads.TryGetValue(currentHoveredSeat, out PadEntry hoverEntry))
        {
            float pulse = Mathf.Lerp(1.03f, 1.07f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));
            hoverEntry.obj.transform.localScale = new Vector3(pulse, 1f, pulse);
        }
    }

    private PadEntry GetOrCreatePad(Seat seat)
    {
        if (seatPads.TryGetValue(seat, out PadEntry existing) && existing.obj != null)
        {
            return existing;
        }

        GameObject go = new GameObject("DeskHighlightPad");
        go.transform.SetParent(transform, false);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");
        if (go.layer < 0) go.layer = 0;

        MeshFilter mf = go.AddComponent<MeshFilter>();
        Mesh mesh = new Mesh { name = "DeskHighlightPadMesh" };
        mf.sharedMesh = mesh;

        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GetOrCreatePadMaterial();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        PadEntry entry = new PadEntry
        {
            obj = go,
            mesh = mesh,
            netScore = 0f,
            isHovered = false
        };
        seatPads[seat] = entry;
        return entry;
    }

    private static Color ScoreToColor(float score)
    {
        if (score > 0.05f) return GoodColor;
        if (score < -0.05f) return BadColor;
        return NeutralColor;
    }

    private float EvaluateSeatNetScore(Student dragged, Seat targetSeat)
    {
        if (dragged == null || targetSeat == null || dragged.personalityData == null) return 0f;
        if (SpatialManager.Instance == null) return 0f;

        bool spatialEnabled = true;
        bool synergiesEnabled = true;
        if (Logic.Instance != null && Logic.Instance.currentLevel != null)
        {
            spatialEnabled = Logic.Instance.currentLevel.enableSpatialEffects;
            synergiesEnabled = Logic.Instance.currentLevel.enableSynergies;
        }

        StudentPersonality myType = dragged.personalityData.personalityType;
        Vector3 seatPos = targetSeat.transform.position;
        float targetZ = seatPos.z;
        float netScore = 0f;

        // 1. Zone effect (front / back)
        if (spatialEnabled)
        {
            if (targetZ >= SpatialManager.Instance.zFilaFrente)
            {
                if (myType == StudentPersonality.Nerd) netScore += 0.50f;
                else if (myType == StudentPersonality.Bully) netScore += 0.60f;
                else if (myType == StudentPersonality.Slacker || myType == StudentPersonality.Anxious) netScore -= 0.25f;
            }
            else if (targetZ <= SpatialManager.Instance.zFilaAtras)
            {
                if (myType == StudentPersonality.Slacker) netScore += 0.25f;
                else if (myType == StudentPersonality.Nerd) netScore -= 0.25f;
            }
        }

        // 2. Neighbor synergies (skipping dragged and targetSeat.currentStudent since dropping swaps them)
        IList<Student> allStudents = (Logic.Instance != null && Logic.Instance.allStudents != null && Logic.Instance.allStudents.Count > 0)
            ? (IList<Student>)Logic.Instance.allStudents
            : FindObjectsByType<Student>(FindObjectsSortMode.None);

        float radius = SpatialManager.Instance.radioVecinos;
        bool draggedBullySupervised = SpatialManager.Instance.IsBullySupervised(dragged, targetZ);

        for (int i = 0; i < allStudents.Count; i++)
        {
            Student nb = allStudents[i];
            if (nb == null || nb == dragged || nb == targetSeat.currentStudent) continue;
            if (nb.currentState != StudentState.Working &&
                nb.currentState != StudentState.Flow &&
                nb.currentState != StudentState.Finished) continue;
            if (nb.personalityData == null) continue;

            float dx = seatPos.x - nb.transform.position.x;
            float dz = seatPos.z - nb.transform.position.z;
            if (dx * dx + dz * dz > radius * radius) continue;

            // Tutor aura
            if (nb.currentState == StudentState.Finished)
            {
                netScore += nb.personalityData.personalityType == StudentPersonality.Nerd ? 1.0f : 0.5f;
                continue;
            }
            if (dragged.currentState == StudentState.Finished)
            {
                netScore += myType == StudentPersonality.Nerd ? 1.0f : 0.5f;
                continue;
            }

            if (!synergiesEnabled) continue;
            if (draggedBullySupervised || SpatialManager.Instance.IsBullySupervised(nb)) continue;

            StudentPersonality nbType = nb.personalityData.personalityType;
            bool matchedNonNeutral = false;

            if (SpatialManager.Instance.reglasDeSinergia != null)
            {
                foreach (SynergyRuleSO regla in SpatialManager.Instance.reglasDeSinergia)
                {
                    if (regla == null || !regla.Matches(myType, nbType)) continue;
                    if (SpatialManager.IsRuleNeutral(regla)) break;

                    float lMe, sMe, lNb, sNb;
                    if (regla.personalityA == myType && regla.personalityB == nbType)
                    {
                        lMe = regla.learningMultA; sMe = regla.stressMultA;
                        lNb = regla.learningMultB; sNb = regla.stressMultB;
                    }
                    else
                    {
                        lMe = regla.learningMultB; sMe = regla.stressMultB;
                        lNb = regla.learningMultA; sNb = regla.stressMultA;
                    }

                    netScore += (lMe - 1f) + (1f - sMe) + (lNb - 1f) + (1f - sNb);
                    matchedNonNeutral = true;
                    break;
                }
            }

            if (!matchedNonNeutral && myType == StudentPersonality.Slacker && nbType == StudentPersonality.Slacker)
            {
                netScore -= 0.5f;
            }
        }

        return netScore;
    }

    private static void RebuildPadMesh(Mesh mesh, Color baseColor, bool hovered)
    {
        float halfW = PadWidth * 0.5f;
        float halfD = PadDepth * 0.5f;
        const float borderW = 0.16f;
        const float inkW = 0.09f;

        Color fillCol = new Color(baseColor.r, baseColor.g, baseColor.b, hovered ? 0.56f : 0.34f);
        Color frameCol = new Color(baseColor.r, baseColor.g, baseColor.b, 0.92f);

        List<Vector3> verts = new List<Vector3>(32);
        List<Color> cols = new List<Color>(32);
        List<int> tris = new List<int>(64);

        // 1. Inner translucent fill
        AppendRect(verts, cols, tris, halfW - borderW, halfD - borderW, fillCol);

        // 2. Crisp colored inner frame
        AppendRectFrame(verts, cols, tris, halfW - borderW, halfD - borderW, halfW, halfD, frameCol);

        // 3. Outer dark comic ink frame
        AppendRectFrame(verts, cols, tris, halfW, halfD, halfW + inkW, halfD + inkW, ComicInkColor);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    private static void AppendRect(List<Vector3> verts, List<Color> cols, List<int> tris, float hw, float hd, Color col)
    {
        int i = verts.Count;
        verts.Add(new Vector3(-hw, 0f, -hd));
        verts.Add(new Vector3(-hw, 0f, hd));
        verts.Add(new Vector3(hw, 0f, hd));
        verts.Add(new Vector3(hw, 0f, -hd));
        cols.Add(col);
        cols.Add(col);
        cols.Add(col);
        cols.Add(col);

        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);
        tris.Add(i);
        tris.Add(i + 2);
        tris.Add(i + 3);
    }

    private static void AppendRectFrame(List<Vector3> verts, List<Color> cols, List<int> tris, float ihw, float ihd, float ohw, float ohd, Color col)
    {
        int i = verts.Count;
        // Inner 4 (0..3)
        verts.Add(new Vector3(-ihw, 0f, -ihd));
        verts.Add(new Vector3(-ihw, 0f, ihd));
        verts.Add(new Vector3(ihw, 0f, ihd));
        verts.Add(new Vector3(ihw, 0f, -ihd));
        // Outer 4 (4..7)
        verts.Add(new Vector3(-ohw, 0f, -ohd));
        verts.Add(new Vector3(-ohw, 0f, ohd));
        verts.Add(new Vector3(ohw, 0f, ohd));
        verts.Add(new Vector3(ohw, 0f, -ohd));

        for (int k = 0; k < 8; k++) cols.Add(col);

        for (int side = 0; side < 4; side++)
        {
            int next = (side + 1) % 4;
            int inA = i + side;
            int inB = i + next;
            int outA = i + 4 + side;
            int outB = i + 4 + next;

            tris.Add(inA);
            tris.Add(outA);
            tris.Add(outB);

            tris.Add(inA);
            tris.Add(outB);
            tris.Add(inB);
        }
    }

    private void OnDestroy()
    {
        foreach (var kv in seatPads)
        {
            if (kv.Value != null && kv.Value.mesh != null)
            {
                Destroy(kv.Value.mesh);
            }
        }
        seatPads.Clear();
    }
}

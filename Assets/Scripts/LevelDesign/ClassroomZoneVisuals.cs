using UnityEngine;

public class ClassroomZoneVisuals : MonoBehaviour
{
    public static ClassroomZoneVisuals Instance { get; private set; }

    private GameObject frontStrip;
    private GameObject backStrip;
    private Material frontMat;
    private Material backMat;
    private Student draggedStudent;

    private readonly Color frontBaseColor = new Color(0.24f, 0.78f, 0.62f, 0.18f);
    private readonly Color backBaseColor = new Color(0.68f, 0.50f, 0.88f, 0.16f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static ClassroomZoneVisuals EnsureExists()
    {
        if (Instance != null) return Instance;
        ClassroomZoneVisuals existing = FindAnyObjectByType<ClassroomZoneVisuals>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject obj = new GameObject("ClassroomZoneVisuals", typeof(ClassroomZoneVisuals));
        return obj.GetComponent<ClassroomZoneVisuals>();
    }

    private void OnEnable()
    {
        Logic.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
    }

    public void SetDraggedStudent(Student s)
    {
        draggedStudent = s;
        UpdateAlphas();
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        if (phase == PartialPhase.Preparation)
        {
            RebuildStrips();
        }
        UpdateAlphas();
    }

    public void RebuildStrips()
    {
        if (SpatialManager.Instance == null) return;

        float minX = -10f, maxX = 10f;
        float minZ = -10f, maxZ = 10f;
        bool hasSeats = false;

        foreach (Seat seat in Seat.AllSeats)
        {
            if (seat == null) continue;
            Vector3 p = seat.transform.position;
            if (!hasSeats)
            {
                minX = maxX = p.x;
                minZ = maxZ = p.z;
                hasSeats = true;
            }
            else
            {
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
        }

        float width = Mathf.Max(12f, (maxX - minX) + 5f);
        float centerX = (minX + maxX) * 0.5f;
        float zFront = SpatialManager.Instance.zFilaFrente;
        float zBack = SpatialManager.Instance.zFilaAtras;

        float frontDepth = Mathf.Max(3.5f, (maxZ + 2f) - zFront);
        float frontCenterZ = zFront + frontDepth * 0.5f;

        float backDepth = Mathf.Max(3.5f, zBack - (minZ - 2f));
        float backCenterZ = zBack - backDepth * 0.5f;

        frontStrip = EnsureStrip(frontStrip, "Zone_Front_Strip", out frontMat, frontBaseColor);
        frontStrip.transform.position = new Vector3(centerX, 0.04f, frontCenterZ);
        frontStrip.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        frontStrip.transform.localScale = new Vector3(width, frontDepth, 1f);

        backStrip = EnsureStrip(backStrip, "Zone_Back_Strip", out backMat, backBaseColor);
        backStrip.transform.position = new Vector3(centerX, 0.04f, backCenterZ);
        backStrip.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        backStrip.transform.localScale = new Vector3(width, backDepth, 1f);

        UpdateAlphas();
    }

    private GameObject EnsureStrip(GameObject existing, string name, out Material mat, Color baseColor)
    {
        if (existing == null)
        {
            existing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            existing.name = name;
            existing.transform.SetParent(transform, false);
            Collider col = existing.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = existing.GetComponent<Renderer>();
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            mat = new Material(sh) { renderQueue = 2985 };
            mat.color = baseColor;
            rend.material = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }
        else
        {
            mat = existing.GetComponent<Renderer>().material;
        }
        return existing;
    }

    private void UpdateAlphas()
    {
        bool inPrep = Logic.Instance == null || Logic.Instance.currentPhase == PartialPhase.Preparation;
        bool inClass = Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass;
        bool visible = inPrep || inClass;

        if (frontStrip != null) frontStrip.SetActive(visible);
        if (backStrip != null) backStrip.SetActive(visible);
        if (!visible) return;

        float frontAlpha = inPrep ? 0.18f : 0.06f;
        float backAlpha = inPrep ? 0.16f : 0.05f;

        if (draggedStudent != null)
        {
            // Keep broad zone strips very subtle while per-desk Green/Red/Gray highlights are active
            frontAlpha = 0.04f;
            backAlpha = 0.04f;
        }

        if (frontMat != null)
            frontMat.color = new Color(frontBaseColor.r, frontBaseColor.g, frontBaseColor.b, frontAlpha);
        if (backMat != null)
            backMat.color = new Color(backBaseColor.r, backBaseColor.g, backBaseColor.b, backAlpha);
    }
}

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DragSynergyWeb : MonoBehaviour
{
    [Header("Configuración")]
    public float synergyRadius = 3.5f;
    public Color colorPositivo = new Color32(42, 196, 118, 255);
    public Color colorNegativo = new Color32(226, 68, 76, 255);
    public Color colorNeutral = new Color32(245, 238, 220, 255);
    public Material materialLinea;

    private Student currentDraggedStudent;
    private List<ComicSynergyArrow> flechasActivas = new List<ComicSynergyArrow>();
    private Transform arrowsWorldRoot;

    // Sticker flotante de preview en pantalla (estilo papel crema)
    private GameObject previewCanvasObj;
    private RectTransform previewCardRect;
    private Image previewCardBg;
    private TextMeshProUGUI previewTitleText;
    private TextMeshProUGUI previewBodyText;
    private readonly StringBuilder sb = new StringBuilder();

    private void Start()
    {
    }

    private float EffectiveRadius => SpatialManager.Instance != null ? SpatialManager.Instance.radioVecinos : synergyRadius;

    private void Update()
    {
        if (currentDraggedStudent != null)
        {
            DrawWebFromDraggedStudent();
            UpdatePreviewSticker();
        }
        else if (Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.Preparation)
        {
            HidePreviewSticker();
            DrawPreparationNetwork();
        }
        else
        {
            HidePreviewSticker();
            ClearArrows();
        }
    }

    public void StartDragging(Student student)
    {
        currentDraggedStudent = student;
        EnsurePreviewSticker();
        ClassroomZoneVisuals.Instance?.SetDraggedStudent(student);
        SeatDragHighlighter.EnsureExists().StartHighlighting(student);
    }

    public void StopDragging()
    {
        currentDraggedStudent = null;
        HidePreviewSticker();
        ClearArrows();
        ClassroomZoneVisuals.Instance?.SetDraggedStudent(null);
        SeatDragHighlighter.Instance?.StopHighlighting();
    }

    private void ClearArrows()
    {
        for (int i = 0; i < flechasActivas.Count; i++)
        {
            if (flechasActivas[i] != null) flechasActivas[i].gameObject.SetActive(false);
        }
    }

    private Transform EnsureArrowsWorldRoot()
    {
        if (arrowsWorldRoot != null) return arrowsWorldRoot;

        GameObject rootObj = new GameObject("ComicSynergyArrows_Root");
        rootObj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        rootObj.transform.localScale = Vector3.one;
        rootObj.layer = 0;
        arrowsWorldRoot = rootObj.transform;
        return arrowsWorldRoot;
    }

    private ComicSynergyArrow GetOrCreateArrow(int index)
    {
        if (index < flechasActivas.Count && flechasActivas[index] != null)
        {
            flechasActivas[index].gameObject.SetActive(true);
            return flechasActivas[index];
        }

        GameObject arrowObj = new GameObject("Flecha Sinergia Comic " + index);
        arrowObj.transform.SetParent(EnsureArrowsWorldRoot(), false);
        arrowObj.layer = 0;
        ComicSynergyArrow arrow = arrowObj.AddComponent<ComicSynergyArrow>();
        flechasActivas.Add(arrow);
        return arrow;
    }

    private void OnDestroy()
    {
        if (arrowsWorldRoot != null)
        {
            Destroy(arrowsWorldRoot.gameObject);
            arrowsWorldRoot = null;
        }
    }

    private static void ComputeArrowHeads(float scoreA, float scoreB, out bool isPositive, out bool arrowAtStart, out bool arrowAtEnd)
    {
        bool aActive = Mathf.Abs(scoreA) > 0.01f;
        bool bActive = Mathf.Abs(scoreB) > 0.01f;

        if (aActive && bActive)
        {
            if (Mathf.Sign(scoreA) == Mathf.Sign(scoreB))
            {
                isPositive = (scoreA + scoreB) > 0f;
                arrowAtStart = true;
                arrowAtEnd = true;
            }
            else if (Mathf.Abs(scoreA) >= Mathf.Abs(scoreB))
            {
                isPositive = scoreA > 0f;
                arrowAtStart = true;
                arrowAtEnd = false;
            }
            else
            {
                isPositive = scoreB > 0f;
                arrowAtStart = false;
                arrowAtEnd = true;
            }
        }
        else if (bActive)
        {
            isPositive = scoreB > 0f;
            arrowAtStart = false;
            arrowAtEnd = true;
        }
        else
        {
            isPositive = scoreA > 0f;
            arrowAtStart = true;
            arrowAtEnd = false;
        }
    }

    private void DrawPreparationNetwork()
    {
        if (SpatialManager.Instance == null || Logic.Instance == null) { ClearArrows(); return; }
        IList<Student> students = Logic.Instance.allStudents;
        if (students == null || students.Count == 0) { ClearArrows(); return; }

        float radius = EffectiveRadius;
        int arrowIndex = 0;

        for (int i = 0; i < students.Count; i++)
        {
            Student a = students[i];
            if (a == null || a.currentState == StudentState.DroppedOut || a.currentState == StudentState.Graduated) continue;
            if (a.personalityData == null) continue;

            for (int j = i + 1; j < students.Count; j++)
            {
                Student b = students[j];
                if (b == null || b.currentState == StudentState.DroppedOut || b.currentState == StudentState.Graduated) continue;
                if (b.personalityData == null) continue;

                float dist = FlatDistance(a.transform.position, b.transform.position);
                if (dist > radius) continue;

                if (!EvaluatePairImpact(a, b, a.transform.position.z, out float scoreA, out float scoreB, out float totalScore, out _)) continue;
                if (Mathf.Approximately(totalScore, 0f)) continue;

                ComputeArrowHeads(scoreA, scoreB, out bool isPos, out bool headStart, out bool headEnd);
                ComicSynergyArrow arrow = GetOrCreateArrow(arrowIndex++);
                arrow.SetArrow(a.transform.position, b.transform.position, isPos, headStart, headEnd, 0.65f, 0.72f, 0.88f);
            }
        }

        for (int i = arrowIndex; i < flechasActivas.Count; i++)
        {
            if (flechasActivas[i] != null) flechasActivas[i].gameObject.SetActive(false);
        }
    }

    private void DrawWebFromDraggedStudent()
    {
        IList<Student> allStudents = (Logic.Instance != null && Logic.Instance.allStudents != null && Logic.Instance.allStudents.Count > 0)
            ? (IList<Student>)Logic.Instance.allStudents
            : FindObjectsByType<Student>(FindObjectsSortMode.None);

        float radius = EffectiveRadius;
        int arrowIndex = 0;

        foreach (Student other in allStudents)
        {
            if (other == null || other == currentDraggedStudent || other.currentState == StudentState.DroppedOut || other.currentState == StudentState.Graduated) continue;
            if (other.personalityData == null || currentDraggedStudent.personalityData == null) continue;

            if (FlatDistance(currentDraggedStudent.transform.position, other.transform.position) > radius) continue;

            if (!EvaluatePairImpact(currentDraggedStudent, other, currentDraggedStudent.transform.position.z, out float scoreA, out float scoreB, out float totalScore, out _))
                continue;
            if (Mathf.Approximately(totalScore, 0f)) continue;

            ComputeArrowHeads(scoreA, scoreB, out bool isPos, out bool headStart, out bool headEnd);
            ComicSynergyArrow arrow = GetOrCreateArrow(arrowIndex++);
            arrow.SetArrow(currentDraggedStudent.transform.position, other.transform.position, isPos, headStart, headEnd, 0.95f, 1.15f, 1.0f);
        }

        for (int i = arrowIndex; i < flechasActivas.Count; i++)
        {
            if (flechasActivas[i] != null) flechasActivas[i].gameObject.SetActive(false);
        }
    }

    private bool EvaluatePairImpact(Student a, Student b, float aZ, out float scoreA, out float scoreB, out float combinedScore, out string shortLabel)
    {
        scoreA = 0f;
        scoreB = 0f;
        combinedScore = 0f;
        shortLabel = "";

        // Aura de Tutor (Finished)
        if (b.currentState == StudentState.Finished)
        {
            bool nerdTutor = b.personalityData != null && b.personalityData.personalityType == StudentPersonality.Nerd;
            scoreA = nerdTutor ? 1.0f : 0.5f;
            combinedScore = scoreA;
            shortLabel = nerdTutor ? "+ Tutor Nerd x2.0" : "+ Tutor x1.5";
            return true;
        }
        if (a.currentState == StudentState.Finished)
        {
            bool nerdTutor = a.personalityData != null && a.personalityData.personalityType == StudentPersonality.Nerd;
            scoreB = nerdTutor ? 1.0f : 0.5f;
            combinedScore = scoreB;
            shortLabel = nerdTutor ? "+ Ayuda a " + b.studentName + " x2.0" : "+ Ayuda a " + b.studentName + " x1.5";
            return true;
        }

        if (SpatialManager.Instance == null) return false;

        // Bully vigilado en fila delantera: se anula la sinergia tóxica
        if (SpatialManager.Instance.IsBullySupervised(a, aZ) ||
            SpatialManager.Instance.IsBullySupervised(b))
        {
            return false;
        }

        StudentPersonality myType = a.personalityData.personalityType;
        StudentPersonality nbType = b.personalityData.personalityType;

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

                scoreA = (lMe - 1f) + (1f - sMe);
                scoreB = (lNb - 1f) + (1f - sNb);
                combinedScore = scoreA + scoreB;

                string nbName = b.personalityData != null ? b.personalityData.personalityNameEs : nbType.ToString();
                if (!Mathf.Approximately(lMe, 1f))
                    shortLabel = (lMe > 1f ? "+ " : "- ") + nbName + $": x{lMe:F1} aprender";
                else if (!Mathf.Approximately(sMe, 1f))
                    shortLabel = (sMe < 1f ? "+ " : "! ") + nbName + $": x{sMe:F1} estres";
                else if (!Mathf.Approximately(lNb, 1f))
                    shortLabel = (lNb > 1f ? "+ " : "- ") + nbName + $" recibe x{lNb:F1}";
                else if (!Mathf.Approximately(sNb, 1f))
                    shortLabel = (sNb < 1f ? "+ " : "! ") + nbName + $" estres x{sNb:F1}";

                return true;
            }
        }

        // Slacker + Slacker contagion risk even if rule asset is neutral
        if (myType == StudentPersonality.Slacker && nbType == StudentPersonality.Slacker)
        {
            scoreA = -0.35f;
            scoreB = -0.35f;
            combinedScore = -0.7f;
            shortLabel = "! Flojo: 80% distraccion";
            return true;
        }

        return false;
    }

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ==========================================
    // --- STICKER DE PREVIEW EN VIVO ---
    // ==========================================
    private void EnsurePreviewSticker()
    {
        if (previewCanvasObj != null) return;

        UIThemeSO theme = UIThemeSO.Load();
        Color inkDark = theme != null ? theme.inkDark : new Color32(50, 40, 74, 255);

        previewCanvasObj = new GameObject("DragPreview_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas c = previewCanvasObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 26;
        CanvasScaler cs = previewCanvasObj.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        GameObject card = new GameObject("PreviewCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        card.transform.SetParent(previewCanvasObj.transform, false);
        previewCardRect = card.GetComponent<RectTransform>();
        previewCardRect.pivot = new Vector2(0.5f, 0f);
        previewCardRect.sizeDelta = new Vector2(270f, 70f);

        previewCardBg = card.GetComponent<Image>();
        UIThemeSO.ApplySprite(previewCardBg, theme != null ? theme.cardPaper : null, new Color32(255, 249, 236, 255));
        previewCardBg.raycastTarget = false;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 12);
        vlg.spacing = 2f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = card.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(card.transform, false);
        previewTitleText = titleObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(previewTitleText, true);
        previewTitleText.fontSize = 18;
        previewTitleText.color = inkDark;
        previewTitleText.alignment = TextAlignmentOptions.Center;
        previewTitleText.raycastTarget = false;

        GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyObj.transform.SetParent(card.transform, false);
        previewBodyText = bodyObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(previewBodyText, false);
        previewBodyText.fontSize = 15;
        previewBodyText.fontStyle = FontStyles.Bold;
        previewBodyText.color = inkDark;
        previewBodyText.alignment = TextAlignmentOptions.Center;
        previewBodyText.raycastTarget = false;

        previewCanvasObj.SetActive(false);
    }

    private void UpdatePreviewSticker()
    {
        if (currentDraggedStudent == null || SpatialManager.Instance == null) { HidePreviewSticker(); return; }
        EnsurePreviewSticker();
        if (previewCanvasObj == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        previewCanvasObj.SetActive(true);
        Vector3 screenPos = cam.WorldToScreenPoint(currentDraggedStudent.transform.position + Vector3.up * 3.1f);
        previewCardRect.position = screenPos;

        UIThemeSO theme = UIThemeSO.Load();
        Color goodColor = theme != null ? theme.inkGreen : new Color32(31, 122, 77, 255);
        Color badColor = theme != null ? theme.inkRed : new Color32(184, 51, 58, 255);
        Color neutralColor = theme != null ? theme.inkDark : new Color32(50, 40, 74, 255);

        StudentPersonality pType = currentDraggedStudent.personalityData != null ? currentDraggedStudent.personalityData.personalityType : StudentPersonality.Normal;
        string pName = currentDraggedStudent.personalityData != null ? currentDraggedStudent.personalityData.personalityNameEs : pType.ToString();
        float z = currentDraggedStudent.transform.position.z;

        sb.Clear();
        float netScore = 0f;

        // Efecto de zona
        if (z >= SpatialManager.Instance.zFilaFrente)
        {
            if (pType == StudentPersonality.Nerd) { sb.AppendLine("<color=#1F7A4D>Frente: Nerd x1.5 aprender!</color>"); netScore += 0.5f; }
            else if (pType == StudentPersonality.Bully) { sb.AppendLine("<color=#1F7A4D>Frente: Bully vigilado!</color>"); netScore += 0.6f; }
            else if (pType == StudentPersonality.Slacker || pType == StudentPersonality.Anxious) { sb.AppendLine("<color=#B8333A>Frente: x0.8 aprender</color>"); netScore -= 0.2f; }
            else sb.AppendLine("Zona Frente (neutra)");
        }
        else if (z <= SpatialManager.Instance.zFilaAtras)
        {
            if (pType == StudentPersonality.Slacker) { sb.AppendLine("<color=#1F7A4D>Atras: Flojo x1.2 aprender!</color>"); netScore += 0.2f; }
            else if (pType == StudentPersonality.Nerd) { sb.AppendLine("<color=#B8333A>Atras: Nerd x0.8 aprender</color>"); netScore -= 0.2f; }
            else sb.AppendLine("Zona Atras (neutra)");
        }

        // Sinergias con vecinos cercanos
        if (Logic.Instance != null && Logic.Instance.allStudents != null)
        {
            float radius = EffectiveRadius;
            int shown = 0;
            for (int i = 0; i < Logic.Instance.allStudents.Count; i++)
            {
                Student nb = Logic.Instance.allStudents[i];
                if (nb == null || nb == currentDraggedStudent || nb.currentState == StudentState.DroppedOut || nb.currentState == StudentState.Graduated) continue;
                if (FlatDistance(currentDraggedStudent.transform.position, nb.transform.position) > radius) continue;

                if (EvaluatePairImpact(currentDraggedStudent, nb, z, out _, out _, out float pairScore, out string label) && !string.IsNullOrEmpty(label))
                {
                    netScore += pairScore;
                    if (shown < 3)
                    {
                        string hex = pairScore > 0f ? "#1F7A4D" : (pairScore < 0f ? "#B8333A" : "#32284A");
                        sb.AppendLine($"<color={hex}>{label}</color>");
                        shown++;
                    }
                }
            }
        }

        if (sb.Length == 0)
            sb.Append("Sin sinergias aqui");

        previewTitleText.text = netScore > 0.1f ? $"{pName}  [BIEN!]" : (netScore < -0.1f ? $"{pName}  [CUIDADO]" : pName);
        previewTitleText.color = netScore > 0.1f ? goodColor : (netScore < -0.1f ? badColor : neutralColor);
        previewBodyText.text = sb.ToString().TrimEnd();
    }

    private void HidePreviewSticker()
    {
        if (previewCanvasObj != null && previewCanvasObj.activeSelf)
        {
            previewCanvasObj.SetActive(false);
        }
    }
}

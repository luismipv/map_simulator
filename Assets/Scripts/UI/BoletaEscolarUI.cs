using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoletaEscolarUI : MonoBehaviour
{
    public static BoletaEscolarUI Instance { get; private set; }

    private static readonly Color InkDark = new Color32(50, 40, 74, 255);        // #32284A
    private static readonly Color InkMuted = new Color32(92, 82, 117, 255);      // #5C5275
    private static readonly Color InkGreen = new Color32(31, 122, 77, 255);      // #1F7A4D
    private static readonly Color InkRed = new Color32(184, 51, 58, 255);        // #B8333A
    private static readonly Color InkOrange = new Color32(184, 92, 20, 255);     // #B85C14
    private static readonly Color CreamFallback = new Color32(252, 248, 236, 255);
    private static readonly Color FolderFallback = new Color32(226, 198, 148, 255);
    private static readonly Color TrackBgColor = new Color32(230, 223, 206, 255);
    private static readonly Color LearnGreenCol = new Color32(46, 184, 114, 255);
    private static readonly Color LearnGoldCol = new Color32(244, 185, 66, 255);
    private static readonly Color PanicRedCol = new Color32(230, 57, 70, 255);

    private Canvas rootCanvas;
    private GameObject panelRoot;
    private TMP_Text subtitleText;
    private TMP_Text passedValueText;
    private TMP_Text failedValueText;
    private TMP_Text budgetValueText;
    private TMP_Text budgetSubText;
    private Transform rowsContainer;
    private Image ctaButtonImg;
    private TMP_Text ctaButtonText;

    private readonly List<Coroutine> activeRowCoroutines = new List<Coroutine>();

    public static BoletaEscolarUI EnsureExists()
    {
        if (Instance != null) return Instance;

        BoletaEscolarUI existing = FindAnyObjectByType<BoletaEscolarUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("BoletaEscolarUI_Canvas");
        DontDestroyOnLoad(go);
        return go.AddComponent<BoletaEscolarUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildUI();
        panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        Logic.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        if (phase != PartialPhase.Evaluation && panelRoot != null && panelRoot.activeSelf)
        {
            StopRowAnimations();
            panelRoot.SetActive(false);
        }
    }

    private void BuildUI()
    {
        UIThemeSO theme = UIThemeSO.Load();

        rootCanvas = gameObject.GetComponent<Canvas>();
        if (rootCanvas == null) rootCanvas = gameObject.AddComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 28;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (gameObject.GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        // Fullscreen Dim Blocker
        panelRoot = new GameObject("BoletaRoot", typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(transform, false);
        RectTransform rootRt = panelRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        Image dimImg = panelRoot.GetComponent<Image>();
        dimImg.color = new Color32(22, 18, 36, 188);

        // Centered Manila Folder (920 x 680)
        GameObject folderGo = new GameObject("FolderFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
        folderGo.transform.SetParent(panelRoot.transform, false);
        RectTransform folderRt = folderGo.GetComponent<RectTransform>();
        folderRt.anchorMin = new Vector2(0.5f, 0.5f);
        folderRt.anchorMax = new Vector2(0.5f, 0.5f);
        folderRt.pivot = new Vector2(0.5f, 0.5f);
        folderRt.sizeDelta = new Vector2(920f, 680f);
        folderRt.anchoredPosition = Vector2.zero;
        UIThemeSO.ApplySprite(folderGo.GetComponent<Image>(), theme != null ? theme.folderBody : null, FolderFallback, true);
        Outline folderOutline = folderGo.GetComponent<Outline>();
        folderOutline.effectColor = new Color(InkDark.r, InkDark.g, InkDark.b, 0.7f);
        folderOutline.effectDistance = new Vector2(3f, -3f);

        // Cream Notebook Paper (inset 18px)
        GameObject paperGo = new GameObject("NotebookPaper", typeof(RectTransform), typeof(Image));
        paperGo.transform.SetParent(folderGo.transform, false);
        RectTransform paperRt = paperGo.GetComponent<RectTransform>();
        paperRt.anchorMin = Vector2.zero;
        paperRt.anchorMax = Vector2.one;
        paperRt.offsetMin = new Vector2(18f, 18f);
        paperRt.offsetMax = new Vector2(-18f, -18f);
        UIThemeSO.ApplySprite(paperGo.GetComponent<Image>(), theme != null ? theme.cardPaper : null, CreamFallback, true);

        // Decorations (2 pushpins + 1 paperclip)
        if (theme != null && theme.decorPushpin != null)
        {
            CreateDecorIcon(paperGo.transform, "PinLeft", theme.decorPushpin, new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(36f, 36f), -12f);
            CreateDecorIcon(paperGo.transform, "PinRight", theme.decorPushpin, new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(36f, 36f), 14f);
        }
        if (theme != null && theme.decorPaperclip != null)
        {
            CreateDecorIcon(paperGo.transform, "TopPaperclip", theme.decorPaperclip, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(40f, 64f), 6f);
        }

        // Header
        TMP_Text titleText = CreateTMP(paperGo.transform, "Title", "BOLETA DEL PARCIAL", 34f, true, theme != null ? theme.inkDark : InkDark, TextAlignmentOptions.Center);
        RectTransform titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -26f);
        titleRt.sizeDelta = new Vector2(-80f, 44f);

        subtitleText = CreateTMP(paperGo.transform, "Subtitle", "", 16f, false, theme != null ? theme.inkMuted : InkMuted, TextAlignmentOptions.Center);
        subtitleText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform subRt = subtitleText.rectTransform;
        subRt.anchorMin = new Vector2(0f, 1f);
        subRt.anchorMax = new Vector2(1f, 1f);
        subRt.pivot = new Vector2(0.5f, 1f);
        subRt.anchoredPosition = new Vector2(0f, -68f);
        subRt.sizeDelta = new Vector2(-72f, 44f);

        // 3 Post-it Summary Cards
        GameObject summaryRow = new GameObject("SummaryRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        summaryRow.transform.SetParent(paperGo.transform, false);
        RectTransform sumRt = summaryRow.GetComponent<RectTransform>();
        sumRt.anchorMin = new Vector2(0.5f, 1f);
        sumRt.anchorMax = new Vector2(0.5f, 1f);
        sumRt.pivot = new Vector2(0.5f, 1f);
        sumRt.anchoredPosition = new Vector2(0f, -116f);
        sumRt.sizeDelta = new Vector2(812f, 92f);

        HorizontalLayoutGroup shlg = summaryRow.GetComponent<HorizontalLayoutGroup>();
        shlg.spacing = 24f;
        shlg.childAlignment = TextAnchor.MiddleCenter;
        shlg.childControlWidth = true;
        shlg.childControlHeight = true;
        shlg.childForceExpandWidth = true;
        shlg.childForceExpandHeight = true;

        passedValueText = CreateSummaryPostIt(summaryRow.transform, "PostItPassed", theme != null ? theme.postitMint : null, new Color32(194, 240, 212, 255), "APROBADOS", "0", theme != null ? theme.inkGreen : InkGreen, "", -1.5f);
        failedValueText = CreateSummaryPostIt(summaryRow.transform, "PostItFailed", theme != null ? theme.postitPink : null, new Color32(252, 200, 204, 255), "REPROBADOS", "0", theme != null ? theme.inkRed : InkRed, "", 1.5f);
        budgetValueText = CreateSummaryPostItWithSub(summaryRow.transform, "PostItBudget", theme != null ? theme.postitYellow : null, new Color32(255, 240, 178, 255), "PRESUPUESTO", "+$0", theme != null ? theme.inkDark : InkDark, out budgetSubText, -1f);

        // Scrollable Student Table (height = 340px)
        GameObject scrollGo = new GameObject("StudentsScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D), typeof(Outline));
        scrollGo.transform.SetParent(paperGo.transform, false);
        RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.5f, 1f);
        scrollRt.anchorMax = new Vector2(0.5f, 1f);
        scrollRt.pivot = new Vector2(0.5f, 1f);
        scrollRt.anchoredPosition = new Vector2(0f, -220f);
        scrollRt.sizeDelta = new Vector2(820f, 336f);

        Image scrollBg = scrollGo.GetComponent<Image>();
        scrollBg.color = new Color32(244, 238, 224, 230);
        Outline scrollOutline = scrollGo.GetComponent<Outline>();
        scrollOutline.effectColor = new Color(InkDark.r, InkDark.g, InkDark.b, 0.35f);
        scrollOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(scrollGo.transform, false);
        RectTransform contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup cvlg = contentGo.GetComponent<VerticalLayoutGroup>();
        cvlg.padding = new RectOffset(10, 10, 8, 8);
        cvlg.spacing = 6f;
        cvlg.childControlWidth = true;
        cvlg.childControlHeight = false;
        cvlg.childForceExpandWidth = true;
        cvlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
        sr.content = contentRt;
        sr.viewport = scrollRt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 28f;

        rowsContainer = contentGo.transform;

        // Footer CTA Button
        GameObject btnGo = new GameObject("CTAButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGo.transform.SetParent(paperGo.transform, false);
        RectTransform btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 20f);
        btnRt.sizeDelta = new Vector2(360f, 56f);

        ctaButtonImg = btnGo.GetComponent<Image>();
        UIThemeSO.ApplySprite(ctaButtonImg, theme != null ? theme.btnMint : null, new Color32(142, 226, 180, 255), true);
        Outline btnOutline = btnGo.GetComponent<Outline>();
        btnOutline.effectColor = InkDark;
        btnOutline.effectDistance = new Vector2(2f, -2f);

        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = ctaButtonImg;
        btn.onClick.AddListener(OnContinueClicked);

        ctaButtonText = CreateTMP(btnGo.transform, "CTALabel", "SIGUIENTE PARCIAL", 22f, true, theme != null ? theme.inkDark : InkDark, TextAlignmentOptions.Center);
        RectTransform ctaTxtRt = ctaButtonText.rectTransform;
        ctaTxtRt.anchorMin = Vector2.zero;
        ctaTxtRt.anchorMax = Vector2.one;
        ctaTxtRt.offsetMin = new Vector2(12f, 4f);
        ctaTxtRt.offsetMax = new Vector2(-12f, -4f);
    }

    public void Show(int passed, int failed, int moneyEarned, int totalMoney, ExamPenaltyMode mode, string detailsLog, List<StudentEvalData> evalData, int passingQuota, bool classFailed)
    {
        if (panelRoot == null) BuildUI();
        UIThemeSO theme = UIThemeSO.Load();

        StopRowAnimations();
        panelRoot.SetActive(true);

        string modeDesc = mode switch
        {
            ExamPenaltyMode.PanicAttack => "Penalización: Bloqueo Mental (-25% con estrés >= 80%)",
            ExamPenaltyMode.MoneyFine => "Penalización: Multas al Maestro",
            _ => "Penalización: Estrés Heredado"
        };

        string cleanDetails = string.IsNullOrEmpty(detailsLog) ? "" : detailsLog.Trim().Replace("\n", " • ");
        subtitleText.text = string.IsNullOrEmpty(cleanDetails)
            ? $"Meta del Parcial: {passingQuota} pts • {modeDesc}"
            : $"{cleanDetails}\nMeta: {passingQuota} pts • {modeDesc}";

        passedValueText.text = passed.ToString();
        failedValueText.text = failed.ToString();
        budgetValueText.text = moneyEarned >= 0 ? $"+${moneyEarned}" : $"-${Mathf.Abs(moneyEarned)}";
        if (budgetSubText != null) budgetSubText.text = $"Total: ${totalMoney}";

        // Determine CTA label and style
        bool maxDropoutsReached = Logic.Instance != null &&
                                  Logic.Instance.currentLevel != null &&
                                  Logic.Instance.CurrentDropouts >= Logic.Instance.currentLevel.maxDropouts;
        bool isGameOverNext = classFailed || maxDropoutsReached;
        bool isRoguelike = Logic.Instance != null && Logic.Instance.IsRoguelikeActive;

        if (isGameOverNext)
        {
            ctaButtonText.text = "VER RESULTADO FINAL";
            UIThemeSO.ApplySprite(ctaButtonImg, theme != null ? theme.btnPink : null, new Color32(244, 152, 156, 255), true);
        }
        else if (isRoguelike)
        {
            ctaButtonText.text = "IR A LA TIENDA ESCOLAR";
            UIThemeSO.ApplySprite(ctaButtonImg, theme != null ? theme.btnMint : null, new Color32(142, 226, 180, 255), true);
        }
        else
        {
            ctaButtonText.text = "SIGUIENTE PARCIAL";
            UIThemeSO.ApplySprite(ctaButtonImg, theme != null ? theme.btnMint : null, new Color32(142, 226, 180, 255), true);
        }

        // Clear old rows
        for (int i = rowsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(rowsContainer.GetChild(i).gameObject);
        }

        if (evalData == null) return;

        for (int i = 0; i < evalData.Count; i++)
        {
            Coroutine co = StartCoroutine(SpawnAndAnimateRow(evalData[i], passingQuota, i * 0.12f));
            activeRowCoroutines.Add(co);
        }
    }

    private IEnumerator SpawnAndAnimateRow(StudentEvalData data, int passingQuota, float startDelay)
    {
        float safeQuota = Mathf.Max(1f, passingQuota);

        GameObject rowGo = new GameObject("BoletaRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        rowGo.transform.SetParent(rowsContainer, false);

        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.sizeDelta = new Vector2(0f, 60f);

        LayoutElement le = rowGo.GetComponent<LayoutElement>();
        le.preferredHeight = 60f;
        le.minHeight = 60f;

        Image rowBg = rowGo.GetComponent<Image>();
        rowBg.color = new Color32(252, 248, 236, 255);

        // Archetype Color Dot (14x14)
        GameObject dotGo = new GameObject("ArchetypeDot", typeof(RectTransform), typeof(Image), typeof(Outline));
        dotGo.transform.SetParent(rowGo.transform, false);
        RectTransform dotRt = dotGo.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0.5f);
        dotRt.anchorMax = new Vector2(0f, 0.5f);
        dotRt.pivot = new Vector2(0.5f, 0.5f);
        dotRt.anchoredPosition = new Vector2(22f, 0f);
        dotRt.sizeDelta = new Vector2(14f, 14f);
        dotGo.GetComponent<Image>().color = StudentPersonalityVisuals.GetPersonalityColor(data.personalityType);
        Outline dotOutline = dotGo.GetComponent<Outline>();
        dotOutline.effectColor = InkDark;
        dotOutline.effectDistance = new Vector2(1f, -1f);

        // Student Name
        TMP_Text nameTmp = CreateTMP(rowGo.transform, "Name", data.studentName, 19f, true, InkDark, TextAlignmentOptions.MidlineLeft);
        nameTmp.enableAutoSizing = true;
        nameTmp.fontSizeMin = 13f;
        nameTmp.fontSizeMax = 19f;
        nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
        nameTmp.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform nameRt = nameTmp.rectTransform;
        nameRt.anchorMin = new Vector2(0f, 0f);
        nameRt.anchorMax = new Vector2(0f, 1f);
        nameRt.pivot = new Vector2(0f, 0.5f);
        nameRt.anchoredPosition = new Vector2(38f, 0f);
        nameRt.sizeDelta = new Vector2(180f, 0f);

        // Horizontal Learning Bar Track
        GameObject barTrack = new GameObject("LearnBarTrack", typeof(RectTransform), typeof(Image), typeof(Outline));
        barTrack.transform.SetParent(rowGo.transform, false);
        RectTransform trackRt = barTrack.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0.5f);
        trackRt.anchorMax = new Vector2(0f, 0.5f);
        trackRt.pivot = new Vector2(0f, 0.5f);
        trackRt.anchoredPosition = new Vector2(228f, 0f);
        trackRt.sizeDelta = new Vector2(220f, 22f);
        barTrack.GetComponent<Image>().color = TrackBgColor;
        Outline trackOut = barTrack.GetComponent<Outline>();
        trackOut.effectColor = new Color(InkDark.r, InkDark.g, InkDark.b, 0.65f);
        trackOut.effectDistance = new Vector2(1.2f, -1.2f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(barTrack.transform, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.color = LearnGreenCol;

        // Score Text inside/right of bar
        TMP_Text scoreTmp = CreateTMP(barTrack.transform, "ScoreText", "0 / " + passingQuota, 13f, true, InkDark, TextAlignmentOptions.Center);
        scoreTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform scoreRt = scoreTmp.rectTransform;
        scoreRt.anchorMin = Vector2.zero;
        scoreRt.anchorMax = Vector2.one;
        scoreRt.offsetMin = new Vector2(6f, 0f);
        scoreRt.offsetMax = new Vector2(-6f, 0f);

        // Stress Badge
        int stressInt = Mathf.RoundToInt(data.rawStress);
        Color stressCol = stressInt >= 80 ? InkRed : (stressInt >= 55 ? InkOrange : InkGreen);
        TMP_Text stressTmp = CreateTMP(rowGo.transform, "StressBadge", $"Est: {stressInt}%", 16f, true, stressCol, TextAlignmentOptions.Center);
        stressTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform stRt = stressTmp.rectTransform;
        stRt.anchorMin = new Vector2(0f, 0f);
        stRt.anchorMax = new Vector2(0f, 1f);
        stRt.pivot = new Vector2(0f, 0.5f);
        stRt.anchoredPosition = new Vector2(458f, 0f);
        stRt.sizeDelta = new Vector2(106f, 0f);

        // Tilted Verdict Stamp (hidden until animation finishes)
        GameObject stampGo = new GameObject("VerdictStamp", typeof(RectTransform), typeof(Image), typeof(Outline));
        stampGo.transform.SetParent(rowGo.transform, false);
        RectTransform stampRt = stampGo.GetComponent<RectTransform>();
        stampRt.anchorMin = new Vector2(1f, 0.5f);
        stampRt.anchorMax = new Vector2(1f, 0.5f);
        stampRt.pivot = new Vector2(1f, 0.5f);
        stampRt.anchoredPosition = new Vector2(-14f, 0f);
        stampRt.sizeDelta = new Vector2(198f, 36f);
        stampRt.localEulerAngles = new Vector3(0f, 0f, -4f);
        stampRt.localScale = Vector3.zero;

        Image stampBg = stampGo.GetComponent<Image>();
        Outline stampOut = stampGo.GetComponent<Outline>();
        stampOut.effectDistance = new Vector2(1.5f, -1.5f);

        TMP_Text stampTmp = CreateTMP(stampGo.transform, "StampText", "", 15f, true, Color.white, TextAlignmentOptions.Center);
        stampTmp.enableAutoSizing = true;
        stampTmp.fontSizeMin = 11f;
        stampTmp.fontSizeMax = 16f;
        stampTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform stxtRt = stampTmp.rectTransform;
        stxtRt.anchorMin = Vector2.zero;
        stxtRt.anchorMax = Vector2.one;
        stxtRt.offsetMin = new Vector2(6f, 2f);
        stxtRt.offsetMax = new Vector2(-6f, -2f);

        if (startDelay > 0f) yield return new WaitForSecondsRealtime(startDelay);

        // 1. Animate Learning Bar up to rawLearning
        float rawVal = Mathf.Max(0f, data.rawLearning);
        float finalVal = Mathf.Max(0f, data.finalLearning);
        float animDur = 0.45f;
        float t = 0f;
        while (t < animDur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / animDur);
            float ease = 1f - (1f - u) * (1f - u);
            float curr = Mathf.Lerp(0f, rawVal, ease);
            float norm = Mathf.Clamp01(curr / safeQuota);
            fillRt.anchorMax = new Vector2(norm, 1f);
            fillImg.color = norm >= 1f ? LearnGoldCol : LearnGreenCol;
            scoreTmp.text = $"{Mathf.RoundToInt(curr)} / {passingQuota}";
            yield return null;
        }

        fillRt.anchorMax = new Vector2(Mathf.Clamp01(rawVal / safeQuota), 1f);
        scoreTmp.text = $"{Mathf.RoundToInt(rawVal)} / {passingQuota}";

        // 2. If Panic Attack occurred, animate red drop to finalLearning
        if (data.rawStress >= 80f && data.penaltyMode == ExamPenaltyMode.PanicAttack && finalVal < rawVal - 0.5f)
        {
            yield return new WaitForSecondsRealtime(0.18f);
            fillImg.color = PanicRedCol;
            scoreTmp.color = InkRed;
            float dropDur = 0.35f;
            t = 0f;
            while (t < dropDur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dropDur);
                float curr = Mathf.Lerp(rawVal, finalVal, u);
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(curr / safeQuota), 1f);
                scoreTmp.text = $"{Mathf.RoundToInt(curr)} / {passingQuota} (Pánico)";
                yield return null;
            }
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(finalVal / safeQuota), 1f);
            scoreTmp.text = $"{Mathf.RoundToInt(finalVal)} / {passingQuota} (-{Mathf.RoundToInt(rawVal - finalVal)})";
        }
        else if (data.extraPoints >= 1f)
        {
            scoreTmp.text = $"{Mathf.RoundToInt(finalVal)} / {passingQuota} (+{Mathf.FloorToInt(data.extraPoints)})";
        }

        // 3. Verdict Stamp pop-in
        string verdictLabel;
        Color stampBgCol;
        Color stampTxtCol = Color.white;
        Color stampBorderCol;

        if (data.isGraduated)
        {
            verdictLabel = "GRADUADO";
            stampBgCol = LearnGoldCol;
            stampTxtCol = InkDark;
            stampBorderCol = InkDark;
        }
        else if (data.droppedOutThisRound)
        {
            verdictLabel = "BAJA";
            stampBgCol = InkRed;
            stampBorderCol = InkDark;
        }
        else if (finalVal >= passingQuota)
        {
            verdictLabel = data.extraPoints >= 1f
                ? $"APROBADO +{Mathf.FloorToInt(data.extraPoints)}"
                : "APROBADO";
            stampBgCol = InkGreen;
            stampBorderCol = InkDark;
        }
        else
        {
            verdictLabel = data.isAtRisk ? "EN RIESGO" : "REPROBADO";
            stampBgCol = data.isAtRisk ? InkOrange : InkRed;
            stampBorderCol = InkDark;
        }

        stampTmp.text = verdictLabel;
        stampTmp.color = stampTxtCol;
        stampBg.color = stampBgCol;
        stampOut.effectColor = stampBorderCol;

        float popDur = 0.22f;
        t = 0f;
        while (t < popDur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / popDur);
            float scale = u < 0.65f
                ? Mathf.Lerp(2.2f, 0.92f, u / 0.65f)
                : Mathf.Lerp(0.92f, 1.0f, (u - 0.65f) / 0.35f);
            stampRt.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        stampRt.localScale = Vector3.one;
    }

    private void OnContinueClicked()
    {
        StopRowAnimations();
        if (panelRoot != null) panelRoot.SetActive(false);
        Logic.Instance?.StartNextPartial();
    }

    private void StopRowAnimations()
    {
        for (int i = 0; i < activeRowCoroutines.Count; i++)
        {
            if (activeRowCoroutines[i] != null) StopCoroutine(activeRowCoroutines[i]);
        }
        activeRowCoroutines.Clear();
    }

    private TMP_Text CreateSummaryPostIt(Transform parent, string name, Sprite sprite, Color fallback, string title, string value, Color valueColor, string sub, float rotZ)
    {
        TMP_Text val = CreateSummaryPostItWithSub(parent, name, sprite, fallback, title, value, valueColor, out TMP_Text subOut, rotZ);
        if (subOut != null) subOut.text = sub;
        return val;
    }

    private TMP_Text CreateSummaryPostItWithSub(Transform parent, string name, Sprite sprite, Color fallback, string title, string value, Color valueColor, out TMP_Text subOut, float rotZ)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(parent, false);
        card.GetComponent<RectTransform>().localEulerAngles = new Vector3(0f, 0f, rotZ);
        UIThemeSO.ApplySprite(card.GetComponent<Image>(), sprite, fallback, true);
        Outline co = card.GetComponent<Outline>();
        co.effectColor = new Color(InkDark.r, InkDark.g, InkDark.b, 0.35f);
        co.effectDistance = new Vector2(2f, -2f);

        TMP_Text tLbl = CreateTMP(card.transform, "Title", title, 14f, true, InkMuted, TextAlignmentOptions.Center);
        RectTransform trt = tLbl.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -8f);
        trt.sizeDelta = new Vector2(-12f, 20f);

        TMP_Text vLbl = CreateTMP(card.transform, "Value", value, 30f, true, valueColor, TextAlignmentOptions.Center);
        RectTransform vrt = vLbl.rectTransform;
        vrt.anchorMin = new Vector2(0f, 0.5f);
        vrt.anchorMax = new Vector2(1f, 0.5f);
        vrt.pivot = new Vector2(0.5f, 0.5f);
        vrt.anchoredPosition = new Vector2(0f, -2f);
        vrt.sizeDelta = new Vector2(-12f, 38f);

        subOut = CreateTMP(card.transform, "Sub", "", 13f, false, InkMuted, TextAlignmentOptions.Center);
        RectTransform srt = subOut.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 6f);
        srt.sizeDelta = new Vector2(-12f, 18f);

        return vLbl;
    }

    private static void CreateDecorIcon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, float rotZ)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localEulerAngles = new Vector3(0f, 0f, rotZ);

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    private static TMP_Text CreateTMP(Transform parent, string name, string text, float fontSize, bool isTitle, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(tmp, isTitle);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}

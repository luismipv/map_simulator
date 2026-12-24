using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TacticalHUD : MonoBehaviour
{
    public static TacticalHUD Instance { get; private set; }

    [Header("Barra Superior Táctica")]
    public GameObject topBarRoot;
    public TextMeshProUGUI phaseAndQuotaText;
    public Slider energySlider;
    public TextMeshProUGUI energyText;
    public Button speedToggleButton;
    public TextMeshProUGUI speedButtonText;

    [Header("Panel de Preparación")]
    public GameObject preparationOverlay;
    public Button startClassButton;

    [Header("Banner de Oleadas")]
    public GameObject waveBannerRoot;
    public Image waveBannerBg;
    public TextMeshProUGUI waveBannerText;

    [Header("Consumible Café Doble")]
    public Button coffeeButton;
    public TextMeshProUGUI coffeeButtonText;

    private Color normalWaveColor = new Color32(248, 236, 200, 255);
    private Color urgentWaveColor = new Color32(255, 204, 148, 255);
    private Color activeWaveColor = new Color32(255, 168, 168, 255);
    private Color bossWaveColor = new Color32(236, 204, 255, 255);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        Logic.OnPhaseChanged += HandlePhaseChanged;
        Logic.OnEnergyChanged += HandleEnergyChanged;
        Logic.OnGameSpeedChanged += HandleGameSpeedChanged;
        WaveManager.OnWavesScheduled += HandleWavesScheduled;
        WaveManager.OnWaveAlertUpdated += HandleWaveAlertUpdated;
        RoguelikeManager.OnConsumablesChanged += RefreshCoffeeButton;
        RoguelikeManager.OnPoliciesChanged += RefreshHeaderText;
        RefreshAll();
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
        Logic.OnEnergyChanged -= HandleEnergyChanged;
        Logic.OnGameSpeedChanged -= HandleGameSpeedChanged;
        WaveManager.OnWavesScheduled -= HandleWavesScheduled;
        WaveManager.OnWaveAlertUpdated -= HandleWaveAlertUpdated;
        RoguelikeManager.OnConsumablesChanged -= RefreshCoffeeButton;
        RoguelikeManager.OnPoliciesChanged -= RefreshHeaderText;
    }

    public static TacticalHUD EnsureExists(Transform parentCanvasTransform)
    {
        if (Instance != null) return Instance;

        TacticalHUD existing = FindAnyObjectByType<TacticalHUD>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject canvasObj = new GameObject("TacticalHUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject hudObj = new GameObject("TacticalHUD", typeof(RectTransform), typeof(TacticalHUD));
        hudObj.transform.SetParent(canvasObj.transform, false);

        RectTransform hudRect = hudObj.GetComponent<RectTransform>();
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        TacticalHUD hud = hudObj.GetComponent<TacticalHUD>();
        hud.BuildRuntimeUI();
        return hud;
    }

    private void BuildRuntimeUI()
    {
        UIThemeSO theme = UIThemeSO.Load();
        Color inkDark = theme != null ? theme.inkDark : new Color32(50, 40, 74, 255);
        Color inkOrange = theme != null ? theme.inkOrange : new Color32(184, 92, 20, 255);
        Color creamFallback = new Color32(255, 249, 236, 255);

        // --- 1. Barra Superior Compacta (740px para no chocar con ACTIONS ni TIEMPO) ---
        topBarRoot = new GameObject("TopTacticalBar", typeof(RectTransform), typeof(Image));
        topBarRoot.transform.SetParent(transform, false);

        RectTransform topRect = topBarRoot.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0.5f, 1f);
        topRect.anchorMax = new Vector2(0.5f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.sizeDelta = new Vector2(780f, 64f);
        topRect.anchoredPosition = new Vector2(-10f, -12f);

        Image topBg = topBarRoot.GetComponent<Image>();
        UIThemeSO.ApplySprite(topBg, theme != null ? theme.cardPaper : null, creamFallback);
        topBg.raycastTarget = false;

        // Texto de Fase / Parcial / Meta / Dinero
        GameObject infoObj = new GameObject("PhaseQuotaText", typeof(RectTransform), typeof(TextMeshProUGUI));
        infoObj.transform.SetParent(topBarRoot.transform, false);
        RectTransform infoRect = infoObj.GetComponent<RectTransform>();
        infoRect.anchorMin = new Vector2(0f, 0f);
        infoRect.anchorMax = new Vector2(0f, 1f);
        infoRect.pivot = new Vector2(0f, 0.5f);
        infoRect.sizeDelta = new Vector2(400f, 0f);
        infoRect.anchoredPosition = new Vector2(20f, 2f);

        phaseAndQuotaText = infoObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(phaseAndQuotaText, false);
        phaseAndQuotaText.fontSize = 17;
        phaseAndQuotaText.enableAutoSizing = true;
        phaseAndQuotaText.fontSizeMin = 12f;
        phaseAndQuotaText.fontSizeMax = 17f;
        phaseAndQuotaText.textWrappingMode = TextWrappingModes.NoWrap;
        phaseAndQuotaText.fontStyle = FontStyles.Bold;
        phaseAndQuotaText.alignment = TextAlignmentOptions.MidlineLeft;
        phaseAndQuotaText.color = inkDark;
        phaseAndQuotaText.raycastTarget = false;

        // Barra de Energía del Maestro
        GameObject sliderObj = new GameObject("EnergySlider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(topBarRoot.transform, false);
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0f, 0.5f);
        sliderRect.sizeDelta = new Vector2(120f, 18f);
        sliderRect.anchoredPosition = new Vector2(42f, 2f);

        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color32(224, 214, 196, 255);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillObj.GetComponent<Image>().color = new Color32(242, 180, 40, 255);

        energySlider = sliderObj.GetComponent<Slider>();
        energySlider.fillRect = fillRect;
        energySlider.interactable = false;
        energySlider.minValue = 0f;
        energySlider.maxValue = 1f;

        GameObject energyTextObj = new GameObject("EnergyText", typeof(RectTransform), typeof(TextMeshProUGUI));
        energyTextObj.transform.SetParent(topBarRoot.transform, false);
        RectTransform eTextRect = energyTextObj.GetComponent<RectTransform>();
        eTextRect.anchorMin = new Vector2(0.5f, 0.5f);
        eTextRect.anchorMax = new Vector2(0.5f, 0.5f);
        eTextRect.pivot = new Vector2(0f, 0.5f);
        eTextRect.sizeDelta = new Vector2(78f, 30f);
        eTextRect.anchoredPosition = new Vector2(170f, 2f);

        energyText = energyTextObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(energyText, true);
        energyText.fontSize = 20;
        energyText.alignment = TextAlignmentOptions.MidlineLeft;
        energyText.color = inkOrange;
        energyText.raycastTarget = false;

        // Botón Velocidad 1x / 2x
        GameObject speedObj = new GameObject("SpeedToggleButton", typeof(RectTransform), typeof(Image), typeof(Button));
        speedObj.transform.SetParent(topBarRoot.transform, false);
        RectTransform speedRect = speedObj.GetComponent<RectTransform>();
        speedRect.anchorMin = new Vector2(1f, 0.5f);
        speedRect.anchorMax = new Vector2(1f, 0.5f);
        speedRect.pivot = new Vector2(1f, 0.5f);
        speedRect.sizeDelta = new Vector2(68f, 40f);
        speedRect.anchoredPosition = new Vector2(-18f, 2f);

        Image speedBtnImg = speedObj.GetComponent<Image>();
        UIThemeSO.ApplySprite(speedBtnImg, theme != null ? theme.btnSky : null, new Color32(130, 195, 240, 255));
        speedBtnImg.raycastTarget = true;

        speedToggleButton = speedObj.GetComponent<Button>();
        speedToggleButton.targetGraphic = speedBtnImg;
        speedToggleButton.onClick.AddListener(() => Logic.Instance?.ToggleGameSpeed());

        GameObject speedLabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        speedLabelObj.transform.SetParent(speedObj.transform, false);
        RectTransform sLabelRect = speedLabelObj.GetComponent<RectTransform>();
        sLabelRect.anchorMin = Vector2.zero;
        sLabelRect.anchorMax = Vector2.one;
        sLabelRect.offsetMin = Vector2.zero;
        sLabelRect.offsetMax = new Vector2(0f, 2f);

        speedButtonText = speedLabelObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(speedButtonText, true);
        speedButtonText.text = "1x";
        speedButtonText.fontSize = 20;
        speedButtonText.alignment = TextAlignmentOptions.Center;
        speedButtonText.color = inkDark;
        speedButtonText.raycastTarget = false;

        // Botón rápido de consumible Café Doble
        GameObject coffeeObj = new GameObject("CoffeeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        coffeeObj.transform.SetParent(topBarRoot.transform, false);
        RectTransform coffeeRect = coffeeObj.GetComponent<RectTransform>();
        coffeeRect.anchorMin = new Vector2(1f, 0.5f);
        coffeeRect.anchorMax = new Vector2(1f, 0.5f);
        coffeeRect.pivot = new Vector2(1f, 0.5f);
        coffeeRect.sizeDelta = new Vector2(90f, 40f);
        coffeeRect.anchoredPosition = new Vector2(-92f, 2f);
        Image coffeeImg = coffeeObj.GetComponent<Image>();
        UIThemeSO.ApplySprite(coffeeImg, theme != null ? theme.btnLemon : null, new Color32(252, 224, 120, 255));
        coffeeImg.raycastTarget = true;
        coffeeButton = coffeeObj.GetComponent<Button>();
        coffeeButton.targetGraphic = coffeeImg;
        coffeeButton.onClick.AddListener(() => RoguelikeManager.Instance?.UseDoubleCoffee());

        GameObject cLabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        cLabelObj.transform.SetParent(coffeeObj.transform, false);
        RectTransform cLabelRect = cLabelObj.GetComponent<RectTransform>();
        cLabelRect.anchorMin = Vector2.zero;
        cLabelRect.anchorMax = Vector2.one;
        cLabelRect.offsetMin = Vector2.zero;
        cLabelRect.offsetMax = new Vector2(0f, 2f);
        coffeeButtonText = cLabelObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(coffeeButtonText, true);
        coffeeButtonText.text = "Cafe x0";
        coffeeButtonText.fontSize = 16;
        coffeeButtonText.alignment = TextAlignmentOptions.Center;
        coffeeButtonText.color = inkDark;
        coffeeButtonText.raycastTarget = false;
        coffeeObj.SetActive(false);

        // --- 1.5 Banner de Oleadas (estilo tarjeta manila compacta debajo de la barra) ---
        waveBannerRoot = new GameObject("WaveBanner", typeof(RectTransform), typeof(Image));
        waveBannerRoot.transform.SetParent(transform, false);
        RectTransform waveRect = waveBannerRoot.GetComponent<RectTransform>();
        waveRect.anchorMin = new Vector2(0.5f, 1f);
        waveRect.anchorMax = new Vector2(0.5f, 1f);
        waveRect.pivot = new Vector2(0.5f, 1f);
        waveRect.sizeDelta = new Vector2(780f, 44f);
        waveRect.anchoredPosition = new Vector2(-10f, -80f);

        waveBannerBg = waveBannerRoot.GetComponent<Image>();
        UIThemeSO.ApplySprite(waveBannerBg, theme != null ? theme.cardManila : null, normalWaveColor);
        waveBannerBg.color = normalWaveColor;
        waveBannerBg.raycastTarget = false;

        GameObject waveTextObj = new GameObject("WaveText", typeof(RectTransform), typeof(TextMeshProUGUI));
        waveTextObj.transform.SetParent(waveBannerRoot.transform, false);
        RectTransform wtRect = waveTextObj.GetComponent<RectTransform>();
        wtRect.anchorMin = Vector2.zero;
        wtRect.anchorMax = Vector2.one;
        wtRect.offsetMin = new Vector2(16f, 3f);
        wtRect.offsetMax = new Vector2(-16f, -2f);

        waveBannerText = waveTextObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(waveBannerText, false);
        waveBannerText.fontSize = 16;
        waveBannerText.fontStyle = FontStyles.Bold;
        waveBannerText.alignment = TextAlignmentOptions.Center;
        waveBannerText.color = inkDark;
        waveBannerText.raycastTarget = false;

        // --- 2. Panel Inferior de Preparación (estilo tarjeta crema con botón menta) ---
        preparationOverlay = new GameObject("PreparationBanner", typeof(RectTransform), typeof(Image));
        preparationOverlay.transform.SetParent(transform, false);
        RectTransform prepRect = preparationOverlay.GetComponent<RectTransform>();
        prepRect.anchorMin = new Vector2(0.5f, 0f);
        prepRect.anchorMax = new Vector2(0.5f, 0f);
        prepRect.pivot = new Vector2(0.5f, 0f);
        prepRect.sizeDelta = new Vector2(560f, 88f);
        prepRect.anchoredPosition = new Vector2(0f, 10f);
        Image prepBg = preparationOverlay.GetComponent<Image>();
        UIThemeSO.ApplySprite(prepBg, theme != null ? theme.cardPaper : null, creamFallback);
        prepBg.raycastTarget = false;

        GameObject hintObj = new GameObject("PrepHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        hintObj.transform.SetParent(preparationOverlay.transform, false);
        RectTransform hintRect = hintObj.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0f, 1f);
        hintRect.anchorMax = new Vector2(1f, 1f);
        hintRect.pivot = new Vector2(0.5f, 1f);
        hintRect.sizeDelta = new Vector2(-24f, 24f);
        hintRect.anchoredPosition = new Vector2(0f, -6f);

        TextMeshProUGUI hintTMP = hintObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(hintTMP, false);
        hintTMP.text = "Acomoda asientos gratis  •  Clic derecho inspecciona  •  Al 50% surgen dudas";
        hintTMP.fontSize = 14;
        hintTMP.fontStyle = FontStyles.Bold;
        hintTMP.alignment = TextAlignmentOptions.Center;
        hintTMP.color = inkDark;
        hintTMP.raycastTarget = false;

        GameObject startBtnObj = new GameObject("StartClassButton", typeof(RectTransform), typeof(Image), typeof(Button));
        startBtnObj.transform.SetParent(preparationOverlay.transform, false);
        RectTransform startBtnRect = startBtnObj.GetComponent<RectTransform>();
        startBtnRect.anchorMin = new Vector2(0.5f, 0f);
        startBtnRect.anchorMax = new Vector2(0.5f, 0f);
        startBtnRect.pivot = new Vector2(0.5f, 0f);
        startBtnRect.sizeDelta = new Vector2(250f, 44f);
        startBtnRect.anchoredPosition = new Vector2(0f, 10f);
        Image startBtnImg = startBtnObj.GetComponent<Image>();
        UIThemeSO.ApplySprite(startBtnImg, theme != null ? theme.btnMint : null, new Color32(120, 224, 170, 255));
        startBtnImg.raycastTarget = true;

        startClassButton = startBtnObj.GetComponent<Button>();
        startClassButton.targetGraphic = startBtnImg;
        startClassButton.onClick.AddListener(() => Logic.Instance?.BeginClassPhase());

        GameObject startLabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        startLabelObj.transform.SetParent(startBtnObj.transform, false);
        RectTransform stLabelRect = startLabelObj.GetComponent<RectTransform>();
        stLabelRect.anchorMin = Vector2.zero;
        stLabelRect.anchorMax = Vector2.one;
        stLabelRect.offsetMin = Vector2.zero;
        stLabelRect.offsetMax = new Vector2(0f, 2f);

        TextMeshProUGUI startTMP = startLabelObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(startTMP, true);
        startTMP.text = "INICIAR CLASE";
        startTMP.fontSize = 22;
        startTMP.alignment = TextAlignmentOptions.Center;
        startTMP.color = inkDark;
        startTMP.raycastTarget = false;

        RefreshAll();
    }

    public void RefreshAll()
    {
        if (Logic.Instance == null)
        {
            if (topBarRoot != null) topBarRoot.SetActive(false);
            if (waveBannerRoot != null) waveBannerRoot.SetActive(false);
            if (preparationOverlay != null) preparationOverlay.SetActive(false);
            return;
        }

        HandlePhaseChanged(Logic.Instance.currentPhase);
        HandleEnergyChanged(Logic.Instance.currentTeacherEnergy, Logic.Instance.EffectiveMaxEnergy);
        HandleGameSpeedChanged(Logic.Instance.currentGameSpeed);
        RefreshCoffeeButton();
        if (WaveManager.Instance != null && WaveManager.Instance.scheduledWaves.Count > 0 && Logic.Instance.currentPhase == PartialPhase.Preparation)
        {
            HandleWavesScheduled(WaveManager.Instance.scheduledWaves);
        }
    }

    private void RefreshCoffeeButton()
    {
        if (coffeeButton == null) return;
        int charges = RoguelikeManager.Instance != null ? RoguelikeManager.Instance.doubleCoffeeCharges : 0;
        bool inClass = Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass;
        coffeeButton.gameObject.SetActive(inClass && charges > 0);
        if (coffeeButtonText != null) coffeeButtonText.text = $"Cafe x{charges}";
    }

    private void RefreshHeaderText()
    {
        if (phaseAndQuotaText == null || Logic.Instance == null) return;
        int quota = Mathf.RoundToInt(Logic.Instance.CurrentPartialQuota);
        string phaseLabel = Logic.Instance.currentPhase == PartialPhase.Preparation ? "PREP" : "CLASE";

        if (Logic.Instance.IsRoguelikeActive && RoguelikeManager.Instance != null)
        {
            SemesterConfig sem = RunProgressData.GetSemester(RoguelikeManager.Instance.currentSemester);
            string bossMark = RoguelikeManager.Instance.currentPartialInSemester == 3 ? " [BOSS]" : "";
            phaseAndQuotaText.text = $"{phaseLabel} • S{sem.semesterNumber} {sem.gradeName} • P{RoguelikeManager.Instance.currentPartialInSemester}/3{bossMark} • Meta {quota} • ${Logic.Instance.currentMoney}";
        }
        else
        {
            int totalPartials = Logic.Instance.currentLevel != null ? Logic.Instance.currentLevel.totalPartials : 3;
            phaseAndQuotaText.text = $"{phaseLabel} • P{Logic.Instance.currentPartial}/{totalPartials} • Meta {quota}";
        }
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        bool showTop = phase == PartialPhase.Preparation || phase == PartialPhase.InClass;
        if (topBarRoot != null)
        {
            topBarRoot.SetActive(showTop);
            if (showTop) topBarRoot.transform.SetAsLastSibling();
        }
        if (waveBannerRoot != null)
        {
            bool showWave = showTop && (Logic.Instance == null || Logic.Instance.currentLevel == null || !Logic.Instance.currentLevel.isTutorialLevel);
            waveBannerRoot.SetActive(showWave);
            if (showWave) waveBannerRoot.transform.SetAsLastSibling();
        }
        if (preparationOverlay != null)
        {
            preparationOverlay.SetActive(phase == PartialPhase.Preparation);
            if (phase == PartialPhase.Preparation) preparationOverlay.transform.SetAsLastSibling();
        }
        if (startClassButton != null) startClassButton.interactable = (phase == PartialPhase.Preparation);
        if (speedToggleButton != null) speedToggleButton.interactable = (phase == PartialPhase.InClass);

        RefreshHeaderText();
        RefreshCoffeeButton();

        if (phase == PartialPhase.Preparation && WaveManager.Instance != null && WaveManager.Instance.scheduledWaves.Count > 0)
        {
            HandleWavesScheduled(WaveManager.Instance.scheduledWaves);
        }
    }

    private void HandleWavesScheduled(System.Collections.Generic.List<ScheduledWave> waves)
    {
        if (waveBannerText == null || waves == null || waves.Count == 0) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        bool isBoss = RoguelikeManager.Instance != null && RoguelikeManager.Instance.activeBossRule != BossRuleType.None;
        if (isBoss)
        {
            var boss = RunProgressData.GetBossInfo(RoguelikeManager.Instance.activeBossRule);
            sb.Append($"BOSS: {boss.title} ({boss.description})  |  ");
        }
        sb.Append("Oleadas: ");
        for (int i = 0; i < waves.Count; i++)
        {
            if (i > 0) sb.Append("  >  ");
            sb.Append($"{Mathf.RoundToInt(waves[i].triggerTime)}s {waves[i].shortLabel}");
        }

        waveBannerText.text = sb.ToString();
        if (waveBannerBg != null)
            waveBannerBg.color = isBoss ? bossWaveColor : normalWaveColor;
    }

    private void HandleWaveAlertUpdated(string bannerText, bool isUrgent, bool isActiveThreat)
    {
        if (waveBannerText == null) return;
        waveBannerText.text = bannerText;
        if (waveBannerBg != null)
        {
            if (isActiveThreat)
                waveBannerBg.color = activeWaveColor;
            else if (isUrgent)
                waveBannerBg.color = urgentWaveColor;
            else
                waveBannerBg.color = normalWaveColor;
        }
    }

    private void HandleEnergyChanged(float current, int max)
    {
        if (energySlider != null)
        {
            energySlider.value = max > 0 ? Mathf.Clamp01(current / max) : 0f;
        }
        if (energyText != null)
        {
            energyText.text = $"E: {Mathf.FloorToInt(current)}/{max}";
        }
    }

    private void HandleGameSpeedChanged(float speed)
    {
        if (speedButtonText != null)
        {
            speedButtonText.text = Mathf.Approximately(speed, 2f) ? "2x" : "1x";
        }
    }
}

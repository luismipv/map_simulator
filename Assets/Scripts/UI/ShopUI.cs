using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }

    private GameObject rootPanel;
    private TextMeshProUGUI headerText;
    private TextMeshProUGUI moneyText;
    private TextMeshProUGUI feedbackText;
    private TextMeshProUGUI activePoliciesHeaderText;
    private Transform activePoliciesRow;
    private Transform policyOffersRow;
    private Transform manualOffersRow;
    private Transform consumableOffersRow;
    private GameObject recruitSection;
    private Transform recruitRow;
    private Button rerollButton;
    private Button nextPartialButton;

    private List<SchoolPolicyDef> currentPolicyOffers = new List<SchoolPolicyDef>();
    private List<StudyManualDef> currentManualOffers = new List<StudyManualDef>();
    private List<ConsumableDef> currentConsumableOffers = new List<ConsumableDef>();
    private List<StudentPersonalitySO> currentRecruitChoices = new List<StudentPersonalitySO>();

    private UIThemeSO theme;
    private Color inkDark = new Color32(50, 40, 74, 255);
    private Color inkMuted = new Color32(92, 82, 117, 255);
    private Color inkGreen = new Color32(31, 122, 77, 255);
    private Color inkOrange = new Color32(184, 92, 20, 255);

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
        RoguelikeManager.OnPoliciesChanged += RefreshAll;
        RoguelikeManager.OnConsumablesChanged += RefreshAll;
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
        RoguelikeManager.OnPoliciesChanged -= RefreshAll;
        RoguelikeManager.OnConsumablesChanged -= RefreshAll;
    }

    public static ShopUI EnsureExists()
    {
        if (Instance != null) return Instance;
        ShopUI existing = FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject canvasObj = new GameObject("ShopUI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject shopObj = new GameObject("ShopUI", typeof(RectTransform), typeof(ShopUI));
        shopObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rt = shopObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        ShopUI shop = shopObj.GetComponent<ShopUI>();
        shop.BuildUI();
        return shop;
    }

    private void BuildUI()
    {
        theme = UIThemeSO.Load();
        if (theme != null)
        {
            inkDark = theme.inkDark;
            inkMuted = theme.inkMuted;
            inkGreen = theme.inkGreen;
            inkOrange = theme.inkOrange;
        }

        // Fondo cálido semitransparente
        rootPanel = new GameObject("ShopRoot", typeof(RectTransform), typeof(Image));
        rootPanel.transform.SetParent(transform, false);
        RectTransform rootRect = rootPanel.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        Image backdrop = rootPanel.GetComponent<Image>();
        backdrop.color = new Color32(50, 40, 74, 215);
        backdrop.raycastTarget = true;

        // Carpeta / hoja principal de la tienda
        GameObject folder = new GameObject("ShopFolder", typeof(RectTransform), typeof(Image));
        folder.transform.SetParent(rootPanel.transform, false);
        RectTransform folderRect = folder.GetComponent<RectTransform>();
        folderRect.anchorMin = new Vector2(0.05f, 0.04f);
        folderRect.anchorMax = new Vector2(0.95f, 0.96f);
        folderRect.offsetMin = Vector2.zero;
        folderRect.offsetMax = Vector2.zero;
        Image folderImg = folder.GetComponent<Image>();
        UIThemeSO.ApplySprite(folderImg, theme != null ? theme.folderBody : null, new Color32(255, 249, 236, 255));
        folderImg.raycastTarget = false;

        GameObject content = new GameObject("ShopContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
        content.transform.SetParent(folder.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = new Vector2(36f, 24f);
        contentRect.offsetMax = new Vector2(-36f, -24f);

        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // --- CABECERA ---
        GameObject headerRow = CreateRow(content.transform, "HeaderRow", 68f, 16f);
        headerText = CreateText(headerRow.transform, "HeaderText", "TIENDA ESCOLAR", 28, true, inkDark, TextAlignmentOptions.MidlineLeft, 1f);
        moneyText = CreateText(headerRow.transform, "MoneyText", "$0", 28, true, inkGreen, TextAlignmentOptions.MidlineRight, 0.35f);

        rerollButton = CreateButton(headerRow.transform, "RerollBtn", "Reroll ($20)", theme != null ? theme.btnSky : null, new Color32(130, 195, 240, 255), 190f, 54f, () =>
        {
            if (Logic.Instance == null || RoguelikeManager.Instance == null) return;
            int cost = RoguelikeManager.Instance.shopRerollCost;
            if (Logic.Instance.currentMoney < cost)
            {
                SetFeedback("No alcanza para reroll.");
                return;
            }
            Logic.Instance.currentMoney -= cost;
            RollOffers();
            SetFeedback("Ofertas renovadas.");
            RefreshAll();
        });

        nextPartialButton = CreateButton(headerRow.transform, "NextBtn", "SIGUIENTE PARCIAL", theme != null ? theme.btnMint : null, new Color32(120, 224, 170, 255), 280f, 54f, () =>
        {
            Logic.Instance?.ContinueFromShop();
        });

        feedbackText = CreateText(content.transform, "FeedbackText", "", 18, false, inkOrange, TextAlignmentOptions.Center, 0f, 26f);

        // --- POLÍTICAS ACTIVAS ---
        activePoliciesHeaderText = CreateText(content.transform, "ActiveHeader", "POLITICAS ACTIVAS (0/5) - clic para vender (+50%)", 19, true, inkDark, TextAlignmentOptions.MidlineLeft, 0f, 28f);
        activePoliciesRow = CreateRow(content.transform, "ActivePoliciesRow", 110f, 14f).transform;

        // --- OFERTAS: POLÍTICAS ---
        CreateText(content.transform, "PolTitle", "POLITICAS ESCOLARES (Pasivas)", 19, true, inkDark, TextAlignmentOptions.MidlineLeft, 0f, 28f);
        policyOffersRow = CreateRow(content.transform, "PolicyOffersRow", 180f, 16f).transform;

        // --- OFERTAS: MANUALES + ÚTILES ---
        GameObject lowerSplit = CreateRow(content.transform, "LowerSplit", 206f, 24f);
        GameObject manualsBox = CreateColumnBox(lowerSplit.transform, "ManualsBox", 0.5f);
        CreateText(manualsBox.transform, "ManTitle", "MANUALES DE ESTUDIO (+Base permanente)", 19, true, inkDark, TextAlignmentOptions.MidlineLeft, 0f, 28f);
        manualOffersRow = CreateRow(manualsBox.transform, "ManualOffersRow", 168f, 14f).transform;

        GameObject consumablesBox = CreateColumnBox(lowerSplit.transform, "ConsumablesBox", 0.5f);
        CreateText(consumablesBox.transform, "ConTitle", "UTILES Y CONSUMIBLES", 19, true, inkDark, TextAlignmentOptions.MidlineLeft, 0f, 28f);
        consumableOffersRow = CreateRow(consumablesBox.transform, "ConsumableOffersRow", 168f, 14f).transform;

        // --- RECLUTAMIENTO POST-BOSS ---
        recruitSection = new GameObject("RecruitSection", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        recruitSection.transform.SetParent(content.transform, false);
        VerticalLayoutGroup rVlg = recruitSection.GetComponent<VerticalLayoutGroup>();
        rVlg.spacing = 8f;
        rVlg.childControlWidth = true;
        rVlg.childControlHeight = true;
        rVlg.childForceExpandWidth = true;
        rVlg.childForceExpandHeight = false;
        recruitSection.GetComponent<LayoutElement>().preferredHeight = 138f;

        CreateText(recruitSection.transform, "RecruitTitle", "EXAMEN FINAL SUPERADO - Recluta GRATIS 1 alumno nuevo:", 19, true, inkGreen, TextAlignmentOptions.MidlineLeft, 0f, 28f);
        recruitRow = CreateRow(recruitSection.transform, "RecruitRow", 96f, 14f).transform;

        rootPanel.SetActive(false);
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        if (rootPanel == null) return;

        bool isShop = phase == PartialPhase.Shop;
        rootPanel.SetActive(isShop);

        if (isShop)
        {
            RollOffers();
            SetFeedback("");
            RefreshAll();
        }
    }

    private void RollOffers()
    {
        if (RoguelikeManager.Instance == null) return;
        RoguelikeManager.Instance.GenerateShopOffers(out currentPolicyOffers, out currentManualOffers, out currentConsumableOffers);

        currentRecruitChoices.Clear();
        if (RoguelikeManager.Instance.pendingBossRecruit && Logic.Instance != null && Logic.Instance.spawner != null && Logic.Instance.spawner.HasFreeSeat())
        {
            currentRecruitChoices = Logic.Instance.spawner.GetRandomRecruitChoices(3);
        }
    }

    private void SetFeedback(string msg)
    {
        if (feedbackText != null) feedbackText.text = msg;
    }

    public void RefreshAll()
    {
        if (rootPanel == null || !rootPanel.activeSelf || Logic.Instance == null || RoguelikeManager.Instance == null) return;

        int nextSem = RoguelikeManager.Instance.currentSemester;
        int nextPar = RoguelikeManager.Instance.currentPartialInSemester + 1;
        if (nextPar > 3) { nextSem++; nextPar = 1; }
        SemesterConfig semCfg = RunProgressData.GetSemester(nextSem);
        float nextQuota = RunProgressData.GetQuota(nextSem, nextPar);
        string bossTag = nextPar == 3 ? " [BOSS]" : "";

        if (headerText != null)
            headerText.text = $"TIENDA  |  Sigue: S{nextSem} {semCfg.gradeName} • P{nextPar}/3 (Meta {nextQuota:F0}){bossTag}";
        if (moneyText != null)
            moneyText.text = $"${Logic.Instance.currentMoney}";

        if (rerollButton != null)
            rerollButton.interactable = Logic.Instance.currentMoney >= RoguelikeManager.Instance.shopRerollCost;

        if (activePoliciesHeaderText != null)
            activePoliciesHeaderText.text = $"POLITICAS ACTIVAS ({RoguelikeManager.Instance.activePolicies.Count}/{RoguelikeManager.MaxPolicies}) - clic para vender (+50%)";

        // 1. Políticas Activas
        ClearChildren(activePoliciesRow);
        foreach (var p in RoguelikeManager.Instance.activePolicies)
        {
            SchoolPolicyDef captured = p;
            CreateCard(
                activePoliciesRow,
                CleanTitle(p.displayName),
                p.description,
                $"Vender +${p.SellValue}",
                theme != null ? theme.cardPaper : null,
                new Color32(255, 249, 236, 255),
                theme != null ? theme.btnPink : null,
                new Color32(246, 160, 170, 255),
                true,
                () =>
                {
                    RoguelikeManager.Instance.SellPolicy(captured);
                    SetFeedback($"Vendida: {CleanTitle(captured.displayName)} (+${captured.SellValue})");
                    RefreshAll();
                }
            );
        }

        // 2. Ofertas de Políticas
        ClearChildren(policyOffersRow);
        bool hasPolicySlot = RoguelikeManager.Instance.activePolicies.Count < RoguelikeManager.MaxPolicies;
        foreach (var p in currentPolicyOffers)
        {
            SchoolPolicyDef captured = p;
            bool owned = RoguelikeManager.Instance.HasPolicy(p.id);
            bool canBuy = hasPolicySlot && !owned && Logic.Instance.currentMoney >= p.price;
            string btnLabel = owned ? "ACTIVA" : (!hasPolicySlot ? "LLENO" : $"${p.price}");

            CreateCard(
                policyOffersRow,
                CleanTitle(p.displayName),
                p.description,
                btnLabel,
                theme != null ? theme.postitYellow : null,
                new Color32(255, 240, 165, 255),
                theme != null ? theme.btnLemon : null,
                new Color32(248, 224, 108, 255),
                canBuy,
                () =>
                {
                    if (RoguelikeManager.Instance.TryBuyPolicy(captured))
                    {
                        currentPolicyOffers.Remove(captured);
                        SetFeedback($"Activada: {CleanTitle(captured.displayName)}");
                        RefreshAll();
                    }
                }
            );
        }

        // 3. Manuales
        ClearChildren(manualOffersRow);
        foreach (var m in currentManualOffers)
        {
            StudyManualDef captured = m;
            bool canBuy = Logic.Instance.currentMoney >= m.price;
            CreateCard(
                manualOffersRow,
                CleanTitle(m.displayName),
                m.description,
                $"${m.price}",
                theme != null ? theme.postitSky : null,
                new Color32(198, 232, 252, 255),
                theme != null ? theme.btnSky : null,
                new Color32(130, 195, 240, 255),
                canBuy,
                () =>
                {
                    if (RoguelikeManager.Instance.TryBuyManual(captured))
                    {
                        currentManualOffers.Remove(captured);
                        SetFeedback($"Aplicado: {CleanTitle(captured.displayName)}");
                        RefreshAll();
                    }
                }
            );
        }

        // 4. Consumibles
        ClearChildren(consumableOffersRow);
        foreach (var c in currentConsumableOffers)
        {
            ConsumableDef captured = c;
            bool canBuy = Logic.Instance.currentMoney >= c.price;
            CreateCard(
                consumableOffersRow,
                CleanTitle(c.displayName),
                c.description,
                $"${c.price}",
                theme != null ? theme.postitPurple : null,
                new Color32(230, 210, 252, 255),
                theme != null ? theme.btnPaper : null,
                new Color32(245, 238, 225, 255),
                canBuy,
                () =>
                {
                    if (RoguelikeManager.Instance.TryBuyConsumable(captured, out string msg))
                    {
                        currentConsumableOffers.Remove(captured);
                        SetFeedback(msg);
                        RefreshAll();
                    }
                    else
                    {
                        SetFeedback(msg);
                    }
                }
            );
        }

        // 5. Reclutamiento post-Boss
        bool showRecruit = RoguelikeManager.Instance.pendingBossRecruit && currentRecruitChoices.Count > 0 && Logic.Instance.spawner != null && Logic.Instance.spawner.HasFreeSeat();
        if (recruitSection != null) recruitSection.SetActive(showRecruit);
        if (showRecruit)
        {
            ClearChildren(recruitRow);
            foreach (var pers in currentRecruitChoices)
            {
                StudentPersonalitySO captured = pers;
                CreateCard(
                    recruitRow,
                    $"+ {pers.personalityNameEs}",
                    "Se sienta en una banca libre del salon.",
                    "Reclutar GRATIS",
                    theme != null ? theme.postitMint : null,
                    new Color32(198, 244, 218, 255),
                    theme != null ? theme.btnMint : null,
                    new Color32(120, 224, 170, 255),
                    true,
                    () =>
                    {
                        if (RoguelikeManager.Instance.TryRecruitStudent(captured))
                        {
                            SetFeedback($"Se unio un nuevo alumno {captured.personalityNameEs}");
                            currentRecruitChoices.Clear();
                            RefreshAll();
                        }
                    }
                );
            }
        }
    }

    // Quitar emojis iniciales no soportados por la fuente TMP SDF
    private string CleanTitle(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        int spaceIdx = raw.IndexOf(' ');
        if (spaceIdx > 0 && spaceIdx <= 3 && !char.IsLetterOrDigit(raw[0]))
        {
            return raw.Substring(spaceIdx + 1).Trim();
        }
        return raw;
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private GameObject CreateRow(Transform parent, string name, float height, float spacing)
    {
        GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        LayoutElement le = row.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        return row;
    }

    private GameObject CreateColumnBox(Transform parent, string name, float flexWidth)
    {
        GameObject col = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        col.transform.SetParent(parent, false);
        VerticalLayoutGroup vlg = col.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        LayoutElement le = col.GetComponent<LayoutElement>();
        le.flexibleWidth = flexWidth;
        return col;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, bool isTitle, Color color, TextAlignmentOptions align, float flexWidth = 0f, float prefHeight = 0f)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(tmp, isTitle);
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;

        LayoutElement le = obj.GetComponent<LayoutElement>();
        if (flexWidth > 0f) le.flexibleWidth = flexWidth;
        if (prefHeight > 0f) { le.preferredHeight = prefHeight; le.minHeight = prefHeight; }
        return tmp;
    }

    private Button CreateButton(Transform parent, string name, string label, Sprite sprite, Color fallbackColor, float width, float height, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        UIThemeSO.ApplySprite(img, sprite, fallbackColor);
        img.raycastTarget = true;

        Button btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        LayoutElement le = obj.GetComponent<LayoutElement>();
        le.preferredWidth = width;
        le.minWidth = width;
        le.preferredHeight = height;

        GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        lblObj.transform.SetParent(obj.transform, false);
        RectTransform lrt = lblObj.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(8f, 2f);
        lrt.offsetMax = new Vector2(-8f, -2f);

        TextMeshProUGUI tmp = lblObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(tmp, true);
        tmp.text = label;
        tmp.fontSize = 19;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = inkDark;
        tmp.raycastTarget = false;
        return btn;
    }

    private void CreateCard(Transform parent, string title, string description, string buttonLabel, Sprite cardSprite, Color cardFallback, Sprite btnSprite, Color btnFallback, bool interactable, UnityEngine.Events.UnityAction onClick)
    {
        GameObject card = new GameObject("Card_" + title, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        card.transform.SetParent(parent, false);
        Image bg = card.GetComponent<Image>();
        UIThemeSO.ApplySprite(bg, cardSprite, cardFallback);
        bg.raycastTarget = false;

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(16, 16, 14, 16);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        LayoutElement cle = card.GetComponent<LayoutElement>();
        cle.flexibleWidth = 1f;

        CreateText(card.transform, "Title", title, 19, true, inkDark, TextAlignmentOptions.TopLeft, 0f, 26f);
        TextMeshProUGUI desc = CreateText(card.transform, "Desc", description, 15, false, inkMuted, TextAlignmentOptions.TopLeft, 0f, 0f);
        desc.GetComponent<LayoutElement>().flexibleHeight = 1f;

        Button btn = CreateButton(card.transform, "BuyBtn", buttonLabel, btnSprite, btnFallback, 0f, 40f, onClick);
        btn.interactable = interactable;
        if (!interactable)
        {
            Image bi = btn.GetComponent<Image>();
            if (bi != null) bi.color = new Color(0.8f, 0.78f, 0.75f, 0.65f);
        }
        LayoutElement ble = btn.GetComponent<LayoutElement>();
        ble.minWidth = 0f;
        ble.preferredWidth = -1f;
        ble.flexibleWidth = 1f;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StudentOverheadCard : MonoBehaviour
{
    private static readonly Color InkDark = new Color32(50, 40, 74, 255);          // #32284A
    private static readonly Color CreamFallback = new Color32(252, 248, 236, 250);
    private static readonly Color LearnNormalCol = new Color32(46, 184, 114, 255); // #2EB872
    private static readonly Color LearnGoldCol = new Color32(244, 185, 66, 255);   // #F4B942
    private static readonly Color StressDangerCol = new Color32(230, 57, 70, 255); // #E63946
    private static readonly Color BadgeMintCol = new Color32(142, 226, 180, 255);
    private static readonly Color BadgeCoralCol = new Color32(244, 152, 156, 255);
    private static readonly Color BadgeSkyCol = new Color32(168, 214, 245, 255);
    private static readonly Color BadgeAmberCol = new Color32(255, 209, 102, 255);
    private static readonly Color BadgeOrangeCol = new Color32(247, 147, 30, 255);
    private static readonly Color MetricsFlowTint = new Color32(255, 230, 145, 255);
    private static readonly Color MetricsDoubtTint = new Color32(255, 190, 120, 255);
    private static readonly Color MetricsBurnoutTint = new Color32(255, 150, 155, 255);

    private StudentUI studentUI;
    private Student studentCore;
    private bool initialized = false;

    private Transform metricsCanvas;
    private Vector3 metricsBaseScale = Vector3.one;
    private Image metricsBgImage;

    private RectTransform stampBadgeRect;
    private Image stampBadgeBg;
    private TMP_Text stampBadgeText;

    private void Awake()
    {
        studentUI = GetComponent<StudentUI>();
        studentCore = GetComponent<Student>();
    }

    private void Start()
    {
        BuildCardUI();
        UpdateCardVisuals();
    }

    private void LateUpdate()
    {
        if (!initialized || studentCore == null) return;
        UpdateCardVisuals();
    }

    private void BuildCardUI()
    {
        if (initialized || studentUI == null || studentCore == null) return;

        // 1. Restore iconic circular Stress & Learning meter above the student's head
        metricsCanvas = transform.Find("MetricsCanvas");
        if (metricsCanvas != null)
        {
            metricsCanvas.gameObject.SetActive(true);
            metricsBaseScale = metricsCanvas.localScale;
            Transform bgTf = metricsCanvas.Find("MetricsBG");
            if (bgTf != null) metricsBgImage = bgTf.GetComponent<Image>();
        }

        // Keep cluttered multi-circle multiplier grid hidden (full breakdown stays on Right-Click Inspect)
        if (studentUI.multipliersContainer != null)
            studentUI.multipliersContainer.SetActive(false);
        if (studentUI.multipliersText != null)
            studentUI.multipliersText.gameObject.SetActive(false);

        if (studentUI.nameText == null) return;
        Transform panelTf = studentUI.nameText.transform.parent;
        if (panelTf == null) return;

        // Remove legacy bottom horizontal bars if present
        Transform oldBars = panelTf.Find("CardBarsSection");
        if (oldBars != null) Destroy(oldBars.gameObject);

        UIThemeSO theme = UIThemeSO.Load();

        // 2. Restyle Panel into a bold, clean Name + Personality nameplate
        Image panelImg = panelTf.GetComponent<Image>();
        if (panelImg != null)
        {
            UIThemeSO.ApplySprite(panelImg, theme != null ? theme.cardPaper : null, CreamFallback, true);
        }

        RectTransform panelRect = panelTf as RectTransform;
        if (panelRect != null)
        {
            // Canvas width = 200; sizeDelta.x = 145 => total 345px; lift slightly to avoid clipping bottom HUD
            panelRect.sizeDelta = new Vector2(145f, panelRect.sizeDelta.y);
            panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, -100f);
        }

        VerticalLayoutGroup vlg = panelTf.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.padding = new RectOffset(16, 16, 14, 10);
            vlg.spacing = 4f;
            vlg.childControlWidth = false;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
        }

        // Prominent Student Name
        UIThemeSO.ApplyFont(studentUI.nameText, true);
        studentUI.nameText.color = theme != null ? theme.inkDark : InkDark;
        studentUI.nameText.alignment = TextAlignmentOptions.Left;
        studentUI.nameText.fontSize = 26f;
        studentUI.nameText.enableAutoSizing = true;
        studentUI.nameText.fontSizeMin = 17f;
        studentUI.nameText.fontSizeMax = 26f;
        studentUI.nameText.textWrappingMode = TextWrappingModes.NoWrap;
        studentUI.nameText.overflowMode = TextOverflowModes.Ellipsis;
        if (studentUI.nameText.rectTransform != null)
        {
            studentUI.nameText.rectTransform.sizeDelta = new Vector2(212f, 32f);
        }

        // Prominent UPPERCASE Personality Type
        if (studentUI.personalityText != null)
        {
            UIThemeSO.ApplyFont(studentUI.personalityText, true);
            studentUI.personalityText.alignment = TextAlignmentOptions.Left;
            studentUI.personalityText.fontSize = 20f;
            studentUI.personalityText.enableAutoSizing = true;
            studentUI.personalityText.fontSizeMin = 14f;
            studentUI.personalityText.fontSizeMax = 20f;
            studentUI.personalityText.textWrappingMode = TextWrappingModes.NoWrap;
            studentUI.personalityText.fontStyle |= FontStyles.Bold;
            if (studentCore.personalityData != null)
            {
                studentUI.personalityText.text = studentCore.personalityData.personalityNameEs.ToUpperInvariant();
            }
            if (studentUI.personalityText.rectTransform != null)
            {
                studentUI.personalityText.rectTransform.sizeDelta = new Vector2(212f, 26f);
            }
        }

        // 3. Single Top-Right Comic Multiplier / Status Stamp Badge
        Transform existingBadge = panelTf.Find("TotalMultBadge");
        if (existingBadge == null)
        {
            GameObject badgeGo = new GameObject("TotalMultBadge", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
            badgeGo.transform.SetParent(panelTf, false);
            badgeGo.transform.SetAsLastSibling();

            LayoutElement ble = badgeGo.GetComponent<LayoutElement>();
            ble.ignoreLayout = true;

            stampBadgeRect = badgeGo.GetComponent<RectTransform>();
            stampBadgeRect.anchorMin = new Vector2(1f, 1f);
            stampBadgeRect.anchorMax = new Vector2(1f, 1f);
            stampBadgeRect.pivot = new Vector2(1f, 1f);
            stampBadgeRect.anchoredPosition = new Vector2(-10f, -12f);
            stampBadgeRect.sizeDelta = new Vector2(114f, 40f);
            stampBadgeRect.localEulerAngles = new Vector3(0f, 0f, -4f);

            stampBadgeBg = badgeGo.GetComponent<Image>();
            stampBadgeBg.raycastTarget = false;
            if (theme != null && theme.postitYellow != null)
            {
                stampBadgeBg.sprite = theme.postitYellow;
                stampBadgeBg.type = theme.postitYellow.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            stampBadgeBg.color = CreamFallback;

            Outline badgeOutline = badgeGo.GetComponent<Outline>();
            badgeOutline.effectColor = new Color(InkDark.r, InkDark.g, InkDark.b, 0.85f);
            badgeOutline.effectDistance = new Vector2(1.4f, -1.4f);

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(badgeGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4f, 2f);
            trt.offsetMax = new Vector2(-4f, -2f);

            stampBadgeText = txtGo.GetComponent<TextMeshProUGUI>();
            UIThemeSO.ApplyFont(stampBadgeText, true);
            stampBadgeText.alignment = TextAlignmentOptions.Center;
            stampBadgeText.fontSize = 19f;
            stampBadgeText.enableAutoSizing = true;
            stampBadgeText.fontSizeMin = 12f;
            stampBadgeText.fontSizeMax = 21f;
            stampBadgeText.fontStyle = FontStyles.Bold;
            stampBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            stampBadgeText.raycastTarget = false;
            stampBadgeText.color = InkDark;
        }
        else
        {
            stampBadgeRect = existingBadge.GetComponent<RectTransform>();
            stampBadgeBg = existingBadge.GetComponent<Image>();
            stampBadgeText = existingBadge.GetComponentInChildren<TMP_Text>();
        }

        initialized = true;
    }

    private void UpdateCardVisuals()
    {
        StudentState state = studentCore.currentState;
        bool hideMetrics = (state == StudentState.Graduated || state == StudentState.DroppedOut);

        // Update overhead circular Stress & Learning meter visibility & live state highlight
        if (metricsCanvas != null)
        {
            if (metricsCanvas.gameObject.activeSelf == hideMetrics)
            {
                metricsCanvas.gameObject.SetActive(!hideMetrics);
            }

            if (!hideMetrics)
            {
                float t = Time.unscaledTime;
                if (studentCore.hasActiveQuestion)
                {
                    float s = Mathf.Lerp(1.05f, 1.15f, 0.5f + 0.5f * Mathf.Sin(t * 7.5f));
                    metricsCanvas.localScale = metricsBaseScale * s;
                    if (metricsBgImage != null) metricsBgImage.color = MetricsDoubtTint;
                }
                else if (state == StudentState.Burnout)
                {
                    float s = Mathf.Lerp(1.02f, 1.12f, 0.5f + 0.5f * Mathf.Sin(t * 11f));
                    metricsCanvas.localScale = metricsBaseScale * s;
                    if (metricsBgImage != null) metricsBgImage.color = MetricsBurnoutTint;
                }
                else if (state == StudentState.Flow)
                {
                    float s = Mathf.Lerp(1.04f, 1.12f, 0.5f + 0.5f * Mathf.Sin(t * 6f));
                    metricsCanvas.localScale = metricsBaseScale * s;
                    if (metricsBgImage != null) metricsBgImage.color = MetricsFlowTint;
                }
                else
                {
                    metricsCanvas.localScale = metricsBaseScale;
                    if (metricsBgImage != null) metricsBgImage.color = Color.white;
                }
            }
        }

        // Single Top-Right Stamp Badge
        if (stampBadgeBg == null || stampBadgeText == null || stampBadgeRect == null) return;

        float totalLearn = studentCore.GetEffectiveTotalLearningMultiplier();
        int extraPts = Mathf.FloorToInt(studentCore.extraLearningPoints);
        bool pulse = false;
        string text;
        Color bgCol;
        Color txtCol;

        if (state == StudentState.DroppedOut)
        {
            text = "BAJA";
            bgCol = StressDangerCol;
            txtCol = Color.white;
        }
        else if (state == StudentState.Graduated)
        {
            text = "GRAD!";
            bgCol = LearnGoldCol;
            txtCol = InkDark;
        }
        else if (studentCore.hasActiveQuestion)
        {
            text = "DUDA 50%";
            bgCol = BadgeOrangeCol;
            txtCol = Color.white;
            pulse = true;
        }
        else if (state == StudentState.Burnout)
        {
            text = "BURNOUT";
            bgCol = StressDangerCol;
            txtCol = Color.white;
            pulse = true;
        }
        else if (state == StudentState.Distracted)
        {
            text = "DISTRAIDO";
            bgCol = BadgeAmberCol;
            txtCol = InkDark;
        }
        else if (state == StudentState.Resting)
        {
            text = "DESCANSO";
            bgCol = BadgeSkyCol;
            txtCol = InkDark;
        }
        else if (state == StudentState.Finished)
        {
            bool isNerd = studentCore.personalityData != null &&
                          studentCore.personalityData.personalityType == StudentPersonality.Nerd;
            if (extraPts >= 1)
                text = isNerd ? $"TUTOR +{extraPts}" : $"+{extraPts} PTS";
            else
                text = isNerd ? "TUTOR x2" : "LISTO!";
            bgCol = LearnNormalCol;
            txtCol = Color.white;
        }
        else if (state == StudentState.Flow)
        {
            text = extraPts >= 1 ? $"FLOW +{extraPts}" : $"FLOW x{totalLearn:F1}";
            bgCol = LearnGoldCol;
            txtCol = InkDark;
        }
        else
        {
            text = extraPts >= 1 ? $"x{totalLearn:F1} +{extraPts}" : $"x{totalLearn:F1}";
            if (totalLearn >= 1.15f)
            {
                bgCol = BadgeMintCol;
                txtCol = InkDark;
            }
            else if (totalLearn <= 0.90f)
            {
                bgCol = BadgeCoralCol;
                txtCol = InkDark;
            }
            else
            {
                bgCol = CreamFallback;
                txtCol = InkDark;
            }
        }

        stampBadgeText.text = text;
        stampBadgeText.color = txtCol;
        stampBadgeBg.color = bgCol;

        if (pulse)
        {
            float s = Mathf.Lerp(1.0f, 1.10f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
            stampBadgeRect.localScale = new Vector3(s, s, 1f);
        }
        else
        {
            stampBadgeRect.localScale = Vector3.one;
        }
    }
}

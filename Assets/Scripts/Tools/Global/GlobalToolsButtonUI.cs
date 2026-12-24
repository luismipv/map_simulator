using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro; // Para usar TextMeshProUGUI

public class GlobalToolsButtonUI: MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Asigna la herramienta aquí")]
    public GlobalTool assignedTool; // ¡Aquí arrastras tu Scriptable Object!

    [Header("Referencias Visuales")] // ¡NUEVO!
    public TextMeshProUGUI buttonText;
    public float alturaExtra = 10f; // Altura extra para el efecto de hover
    private Vector3 posicionBase;
    private bool estaElevado = false;

    public Color colorNormal = Color.white;
    public Color colorActivo = Color.yellow;

    private Image buttonImage;
    private Button buttonComponent;
    private Logic gameLogic;
    
    private bool isRunningEffect = false;
    private TextMeshProUGUI costBadgeText;

    void OnEnable()
    {
        Logic.OnEnergyChanged += HandleEnergyChanged;
        Logic.OnPhaseChanged += HandlePhaseChanged;
        RefreshInteractable();
    }

    void OnDisable()
    {
        Logic.OnEnergyChanged -= HandleEnergyChanged;
        Logic.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandleEnergyChanged(float current, int max) => RefreshInteractable();
    private void HandlePhaseChanged(PartialPhase phase) => RefreshInteractable();

    private void RefreshInteractable()
    {
        if (buttonComponent == null || assignedTool == null) return;
        bool inClass = Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass;
        bool canAfford = Logic.Instance != null && Logic.Instance.CanSpendEnergy(assignedTool.energyCost);
        bool blockedByBoss = RoguelikeManager.Instance != null && RoguelikeManager.Instance.IsGlobalToolBlockedByBoss(assignedTool);
        buttonComponent.interactable = !isRunningEffect && inClass && canAfford && !blockedByBoss;
    }

    void Start()
    {
        gameLogic = Object.FindAnyObjectByType<Logic>();
        buttonImage = GetComponent<Image>();
        buttonComponent = GetComponent<Button>();

        if (assignedTool != null)
        {
            if (buttonImage != null && assignedTool.globalToolIcon != null)
            {
                buttonImage.sprite = assignedTool.globalToolIcon;
            }

            if (buttonText != null && assignedTool.globalToolName != null)
            {
                buttonText.text = assignedTool.globalToolName;
                buttonText.margin = new Vector4(0f, 0f, 14f, 0f);
            }
            EnsureCostBadge(assignedTool.energyCost);

            if (buttonComponent != null)
            {
                buttonComponent.onClick.AddListener(SelectThisTool);
            }
        }
        RefreshInteractable();
    }

    private void SelectThisTool()
    {
        if (gameLogic == null || assignedTool == null) return;
        if (gameLogic.currentPhase != PartialPhase.InClass) return;
        if (ToolManager.Instance != null && ToolManager.Instance.isTeacherBusy) return;
        if (RoguelikeManager.Instance != null && RoguelikeManager.Instance.IsGlobalToolBlockedByBoss(assignedTool)) return;
        if (!gameLogic.TrySpendEnergy(assignedTool.energyCost)) return;

        isRunningEffect = true;
        if (buttonImage != null) buttonImage.color = colorActivo;
        if (buttonComponent != null) buttonComponent.interactable = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Button_Press", this.gameObject);

        assignedTool.ApplyGlobalToolEffect(gameLogic, OnEffectFinished);
    }

    private void OnEffectFinished()
    {
        isRunningEffect = false;
        if (buttonImage != null) buttonImage.color = colorNormal;
        RefreshInteractable();
    }

    // ==================================================
    // --- DETECCIÓN DE MOUSE (HOVER / TOOLTIP) ---
    // ==================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Solo lo subimos si no está ya arriba
        if (estaElevado == false) 
        {
            // Leemos dónde lo acomodó el Layout Group exactamente en este momento
            posicionBase = transform.localPosition;
            
            // Lo empujamos hacia arriba
            transform.localPosition = new Vector3(posicionBase.x, posicionBase.y + alturaExtra, posicionBase.z);
            estaElevado = true;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (estaElevado == true)
        {
            // Lo regresamos a su posición base
            transform.localPosition = posicionBase;
            estaElevado = false;
        }
    }

        // ==================================================
    // --- ACTUALIZACIÓN VISUAL DEL BOTÓN ---
    // ==================================================
    public void UpdateVisualState(GlobalTool activeTool, Color normalColor, Color selectedColor)
    {
        if (buttonImage != null)
        {
            // Si la herramienta de este botón es la que está activa, se pinta verde. Si no, blanco.
            buttonImage.color = (assignedTool == activeTool) ? selectedColor : normalColor;
        }
    }

      // ==================================================
    // --- MAGIA DEL EDITOR (SE EJECUTA SIN DARLE PLAY) ---
    // ==================================================
    private void OnValidate()
    {
        // Solo hacemos esto si ya le asignaste una herramienta en el Inspector
        if (assignedTool != null)
        {
            // 1. Cambia el nombre del GameObject en tu Hierarchy
            gameObject.name =  assignedTool.globalToolName; 

            // 2. ¡Bono extra! Cambia el texto visual en la escena inmediatamente
            if (buttonText != null)
            {
                buttonText.text = assignedTool.globalToolName;
            }
        }
    }

    private void EnsureCostBadge(int cost)
    {
        if (costBadgeText != null)
        {
            costBadgeText.text = cost.ToString();
            return;
        }

        UIThemeSO theme = UIThemeSO.Load();
        Color inkDark = theme != null ? theme.inkDark : new Color32(50, 40, 74, 255);

        Transform existing = transform.Find("CostBadge");
        GameObject badgeObj = existing != null ? existing.gameObject : new GameObject("CostBadge", typeof(RectTransform), typeof(Image));
        if (existing == null) badgeObj.transform.SetParent(transform, false);

        RectTransform rt = badgeObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(38f, 34f);
        rt.anchoredPosition = new Vector2(18f, -6f);
        rt.localRotation = Quaternion.Euler(0f, 0f, -6f);

        Image bg = badgeObj.GetComponent<Image>();
        UIThemeSO.ApplySprite(bg, theme != null ? theme.postitYellow : null, new Color32(255, 232, 118, 255), true);
        bg.raycastTarget = false;

        if (theme != null && theme.decorPaperclip != null && badgeObj.transform.Find("Clip") == null)
        {
            GameObject clipObj = new GameObject("Clip", typeof(RectTransform), typeof(Image));
            clipObj.transform.SetParent(badgeObj.transform, false);
            RectTransform crt = clipObj.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 1f);
            crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(14f, 22f);
            crt.anchoredPosition = new Vector2(0f, 2f);
            Image cImg = clipObj.GetComponent<Image>();
            cImg.sprite = theme.decorPaperclip;
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
        }

        Transform lblTr = badgeObj.transform.Find("CostText");
        GameObject lblObj = lblTr != null ? lblTr.gameObject : new GameObject("CostText", typeof(RectTransform), typeof(TextMeshProUGUI));
        if (lblTr == null) lblObj.transform.SetParent(badgeObj.transform, false);

        RectTransform lrt = lblObj.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        costBadgeText = lblObj.GetComponent<TextMeshProUGUI>();
        UIThemeSO.ApplyFont(costBadgeText, true);
        costBadgeText.text = cost.ToString();
        costBadgeText.fontSize = 19;
        costBadgeText.alignment = TextAlignmentOptions.Center;
        costBadgeText.color = inkDark;
        costBadgeText.raycastTarget = false;
    }
    
}

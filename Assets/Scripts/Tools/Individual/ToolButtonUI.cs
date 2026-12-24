using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro; // Para usar TextMeshProUGUI

public class ToolButtonUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Asigna la herramienta aquí")]
    public TeacherTool assignedTool; // ¡Aquí arrastras tu Scriptable Object!

    [Header("Referencias Visuales")] 
    public TextMeshProUGUI buttonText;

    [Header("Configuración de Color")]
    [Tooltip("El color normal de este botón específico")]
    public Color baseColor = Color.white; 
    
    [Tooltip("Qué tanto aumentará la saturación al seleccionarse (0 a 1)")]
    [Range(0f, 1f)] public float saturationBoost = 0.5f;
    
    [Tooltip("Qué tanto se oscurecerá al seleccionarse (0 a 1)")]
    [Range(0f, 1f)] public float darknessBoost = 0.7f;

    private Image buttonImage;
    [SerializeField]private Image marker;
    private Button buttonComponent;
    private Color selectedColor;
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
        bool blockedByBoss = RoguelikeManager.Instance != null && RoguelikeManager.Instance.IsToolBlockedByBoss(assignedTool);
        buttonComponent.interactable = inClass && canAfford && !blockedByBoss;
    }

    void Start()
    {
        buttonImage = GetComponent<Image>();
        buttonComponent = GetComponent<Button>();

        // --- MAGIA MATEMÁTICA PARA EL COLOR SELECCIONADO ---
        Color.RGBToHSV(baseColor, out float hue, out float saturation, out float value);
        
        float newSaturation = Mathf.Clamp01(saturation + saturationBoost);
        float newValue = Mathf.Clamp01(value - darknessBoost);
        selectedColor = Color.HSVToRGB(hue, newSaturation, newValue);

        if (assignedTool != null)
        {
            if (buttonImage != null && assignedTool.toolIcon != null)
            {
                buttonImage.sprite = assignedTool.toolIcon;
            }

            if (buttonText != null && assignedTool.toolName != null)
            {
                buttonText.text = assignedTool.toolName;
                buttonText.margin = new Vector4(0f, 0f, 14f, 0f);
            }
            EnsureCostBadge(assignedTool.energyCost);

            if (buttonComponent != null)
            {
                buttonComponent.onClick.AddListener(SelectThisTool);
            }
        }

        if (buttonImage != null)
        {
            buttonImage.color = baseColor;
        }
        RefreshInteractable();
    }

    private void SelectThisTool()
    {
        // Ahora nos comunicamos directamente con el nuevo jefe: ToolManager
        if (ToolManager.Instance != null && assignedTool != null)
        {
            ToolManager.Instance.SelectTool(assignedTool);
            
            if (AudioManager.Instance != null) 
            {
                AudioManager.Instance.PostEvent("UI_Button_Press", this.gameObject); //SONIDO
            }
        }
    }

    // ==================================================
    // --- DETECCIÓN DE MOUSE (HOVER / TOOLTIP) ---
    // ==================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (assignedTool != null)
        {
            // AQUÍ: Más adelante llamaremos a tu panel de Tooltip UI para mostrar la descripción
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // AQUÍ: Más adelante ocultaremos el panel de Tooltip UI
    }

    // ==================================================
    // --- ACTUALIZACIÓN VISUAL DEL BOTÓN ---
    // ==================================================
    
    // ¡NUEVO! Ya no recibe colores del Manager, el botón sabe exactamente de qué color pintarse
    public void UpdateVisualState(TeacherTool activeTool)
    {
        if (buttonImage != null)
        {
            // Si la herramienta de este botón es la que está activa, usa la versión saturada y oscura
            buttonImage.color = (assignedTool == activeTool) ? selectedColor : baseColor;
            buttonImage.transform.localScale = (assignedTool != activeTool) ? Vector3.one : Vector3.one * 0.975f;
        }
        if (marker != null)
        {
            marker.gameObject.SetActive(assignedTool == activeTool);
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
            gameObject.name =  assignedTool.toolName; 

            // 2. ¡Bono extra! Cambia el texto visual en la escena inmediatamente
            if (buttonText != null)
            {
                buttonText.text = assignedTool.toolName;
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
        GameObject badgeObj;
        if (existing != null)
        {
            badgeObj = existing.gameObject;
        }
        else
        {
            badgeObj = new GameObject("CostBadge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(transform, false);
        }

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

        // Clip decorativo chiquito arriba del post-it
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
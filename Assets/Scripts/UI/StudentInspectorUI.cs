using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StudentInspectorUI : MonoBehaviour
{
    public static StudentInspectorUI Instance { get; private set; }

    [Header("Panel Principal")]
    public RectTransform inspectorPanelRect;
    public Button closeButton;

    [Header("Cabecera del Alumno")]
    public TextMeshProUGUI studentNameText;
    public TextMeshProUGUI personalityText;
    public Image personalityIcon;
    public TextMeshProUGUI stateBadgeText;
    public Image stateBadgeBackground;

    [Header("Métricas Rápidas")]
    public Slider stressSlider;
    public TextMeshProUGUI stressText;
    public Slider learningSlider;
    public TextMeshProUGUI learningText;

    [Header("Lista de Efectos (ScrollView)")]
    public Transform effectRowsContainer;
    public GameObject effectRowPrefab;
    public TextMeshProUGUI emptyEffectsText;

    [Header("Ajustes de Transición (Hoja Lateral)")]
    public float hiddenPositionX = 400f;
    public float visiblePositionX = 0f;
    public float transitionDuration = 0.15f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private Student currentStudent;
    private bool isVisible = false;
    private Coroutine transitionCoroutine;

    private List<StudentEffectRowUI> spawnedRows = new List<StudentEffectRowUI>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePanel);
        }

        // Ocultar de inmediato para que no salga el panel oscuro en Start
        ApplyNotebookTheme();
        if (inspectorPanelRect != null)
        {
            inspectorPanelRect.anchoredPosition = new Vector2(hiddenPositionX, inspectorPanelRect.anchoredPosition.y);
            inspectorPanelRect.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        ApplyNotebookTheme();
        if (!isVisible && inspectorPanelRect != null)
        {
            inspectorPanelRect.anchoredPosition = new Vector2(hiddenPositionX, inspectorPanelRect.anchoredPosition.y);
            inspectorPanelRect.gameObject.SetActive(false);
        }
        if (emptyEffectsText != null) emptyEffectsText.gameObject.SetActive(false);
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
        // Ocultar al salir de Preparación / entrar a Clase, Tienda o Menú para despejar el salón
        if (phase != PartialPhase.Preparation && isVisible)
        {
            ClosePanel();
        }
        else if (phase == PartialPhase.Menu && inspectorPanelRect != null)
        {
            inspectorPanelRect.gameObject.SetActive(false);
        }
    }

    private void ApplyNotebookTheme()
    {
        UIThemeSO theme = UIThemeSO.Load();
        if (theme == null || inspectorPanelRect == null) return;

        Image panelBg = inspectorPanelRect.GetComponent<Image>();
        if (panelBg != null) UIThemeSO.ApplySprite(panelBg, theme.cardPaper, new Color32(255, 249, 236, 255));

        if (studentNameText != null) { UIThemeSO.ApplyFont(studentNameText, true); studentNameText.color = theme.inkDark; }
        if (personalityText != null) { UIThemeSO.ApplyFont(personalityText, false); personalityText.color = theme.inkMuted; }
        if (stateBadgeText != null) { UIThemeSO.ApplyFont(stateBadgeText, false); stateBadgeText.color = theme.inkGreen; }
        if (stressText != null) { UIThemeSO.ApplyFont(stressText, false); stressText.color = theme.inkRed; }
        if (learningText != null) { UIThemeSO.ApplyFont(learningText, false); learningText.color = theme.inkGreen; }
        if (emptyEffectsText != null) { UIThemeSO.ApplyFont(emptyEffectsText, false); emptyEffectsText.color = theme.inkMuted; }
    }

    private void OnDestroy()
    {
        UnsubscribeFromCurrentStudent();
    }

    public void OpenForStudent(Student student)
    {
        if (student == null) return;

        // Forzamos actualización instantánea de efectos espaciales en el Manager
        if (SpatialManager.Instance != null)
        {
            SpatialManager.Instance.UpdateSpatialEffects(false);
        }

        // Si es el mismo alumno y ya está visible, simplemente refrescamos datos
        if (currentStudent == student && isVisible)
        {
            RefreshUI();
            return;
        }

        UnsubscribeFromCurrentStudent();

        currentStudent = student;
        SubscribeToCurrentStudent();

        if (Logic.Instance != null) Logic.Instance.selectedStudent = student;

        RefreshUI();

        if (!isVisible)
        {
            isVisible = true;
            if (inspectorPanelRect != null) inspectorPanelRect.gameObject.SetActive(true);
            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(TransitionRoutine(true));
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("UI_Select", gameObject);
        }
    }

    public void ClosePanel()
    {
        if (!isVisible) return;

        isVisible = false;
        UnsubscribeFromCurrentStudent();

        if (Logic.Instance != null && Logic.Instance.selectedStudent == currentStudent)
        {
            Logic.Instance.selectedStudent = null;
        }

        currentStudent = null;

        if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
        transitionCoroutine = StartCoroutine(TransitionRoutine(false));

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("UI_Button_Press", gameObject);
        }
    }

    private void SubscribeToCurrentStudent()
    {
        if (currentStudent == null) return;
        currentStudent.OnStatsUpdated += HandleStatsUpdated;
        currentStudent.OnStateChanged += HandleStateChanged;
        currentStudent.OnModifiersChanged += HandleModifiersChanged;
    }

    private void UnsubscribeFromCurrentStudent()
    {
        if (currentStudent == null) return;
        currentStudent.OnStatsUpdated -= HandleStatsUpdated;
        currentStudent.OnStateChanged -= HandleStateChanged;
        currentStudent.OnModifiersChanged -= HandleModifiersChanged;
    }

    private void HandleStatsUpdated(float stress, float learning) 
    { 
        UpdateMetricsOnly(stress, learning); 
    }

    private void HandleStateChanged(StudentState newState) { RefreshUI(); }
    private void HandleModifiersChanged() { RefreshUI(); }

    private void UpdateMetricsOnly(float stress, float learning)
    {
        if (currentStudent == null) return;
        if (stressSlider != null) stressSlider.value = stress / currentStudent.maxStress;
        if (stressText != null) stressText.text = $"Estrés: {Mathf.RoundToInt(stress / currentStudent.maxStress * 100)}%";

        if (learningSlider != null) learningSlider.value = currentStudent.LearningProgressNormalized;
        if (learningText != null)
        {
            float quota = currentStudent.CurrentTargetQuota;
            float rate = currentStudent.GetEffectiveLearningPerSecond();
            learningText.text = $"Aprendizaje: {learning:F0}/{quota:F0} (+{rate:F1}/s)";
        }
    }

    public void RefreshUI()
    {
        if (currentStudent == null) return;

        // 1. Datos Básicos
        if (studentNameText != null) studentNameText.text = currentStudent.studentName;
        
        if (personalityText != null)
        {
            string pName = currentStudent.personalityData != null ? currentStudent.personalityData.personalityNameEs : "Normal";
            personalityText.text = $"Personalidad: <b>{pName}</b>";
        }

        // 2. Estado Actual Badge
        if (stateBadgeText != null)
        {
            string riskSuffix = currentStudent.IsAtRisk ? " • <color=#B8333A>En Riesgo</color>" : "";
            stateBadgeText.text = GetStateDisplayName(currentStudent.currentState) + riskSuffix;
        }

        // 3. Métricas
        UpdateMetricsOnly(currentStudent.stressLevel, currentStudent.learningLevel);

        // 4. Lista de Efectos con Frases
        PopulateEffectRows();
    }

    private string GetStateDisplayName(StudentState state)
    {
        switch (state)
        {
            case StudentState.Working: return "Trabajando";
            case StudentState.Flow: return "EN FLOW!";
            case StudentState.Distracted: return "Distraido";
            case StudentState.Burnout: return "Burnout!";
            case StudentState.Resting: return "Descansando";
            case StudentState.Finished: return "Terminado (Tutor)";
            case StudentState.DroppedOut: return "Baja";
            case StudentState.Graduated: return "Graduado";
            default: return state.ToString();
        }
    }

    private void PopulateEffectRows()
    {
        if (effectRowsContainer == null || effectRowPrefab == null) return;

        // Limpiar filas viejas
        foreach (Transform child in effectRowsContainer)
        {
            Destroy(child.gameObject);
        }
        spawnedRows.Clear();

        int effectCount = 0;

        // 0. BONOS +BASE (Capa 1) y +MULT (Capa 2)
        foreach (var bonus in currentStudent.activeBaseLearningBonuses)
        {
            if (Mathf.Approximately(bonus.Value, 0f)) continue;
            bool isPositive = bonus.Value > 0f;
            string sign = isPositive ? "+" : "";
            CreateRow(GetModifierTitle(bonus.Key), $"{sign}{bonus.Value:F1} Base", GetFlavorPhrase(bonus.Key, bonus.Value, isPositive, true), isPositive, bonus.Key, GetModifierIcon(bonus.Key));
            effectCount++;
        }

        foreach (var addMult in currentStudent.activeAdditiveLearningMults)
        {
            if (Mathf.Approximately(addMult.Value, 0f)) continue;
            bool isPositive = addMult.Value > 0f;
            string sign = isPositive ? "+" : "";
            CreateRow(GetModifierTitle(addMult.Key), $"{sign}{addMult.Value:F1} Mult", GetFlavorPhrase(addMult.Key, addMult.Value, isPositive, true), isPositive, addMult.Key, GetModifierIcon(addMult.Key));
            effectCount++;
        }

        // 1. DIBUJAR BUFFS/DEBUFFS DE APRENDIZAJE (Exactamente igual que Multiplier / StudentUI)
        foreach (var buff in currentStudent.activeLearningBuffs)
        {
            if (Mathf.Approximately(buff.Value, 1f)) continue;

            // En Aprendizaje: mayor a 1 es Positivo (Verde), menor a 1 es Negativo (Rojo)
            bool isPositive = buff.Value > 1f;
            string badge = $"x{buff.Value:F1} (Aprendizaje)";
            string title = GetModifierTitle(buff.Key);
            string phrase = GetFlavorPhrase(buff.Key, buff.Value, isPositive, true);

            Sprite icon = GetModifierIcon(buff.Key);
            CreateRow(title, badge, phrase, isPositive, buff.Key, icon);
            effectCount++;
        }

        // 2. DIBUJAR BUFFS/DEBUFFS DE ESTRÉS (Exactamente igual que Multiplier / StudentUI)
        foreach (var buff in currentStudent.activeStressBuffs)
        {
            if (Mathf.Approximately(buff.Value, 1f)) continue;
            
            // Regla de filtrado especial para FaltaPoco
            if (buff.Key == ModifierID.FaltaPoco && buff.Value < 1.15f) continue;

            // En Estrés: mayor a 1 es Negativo (Rojo), menor a 1 es Positivo (Verde)
            bool isPositive = buff.Value < 1f;
            string badge = $"x{buff.Value:F1} (Estrés)";
            string title = GetModifierTitle(buff.Key);
            string phrase = GetFlavorPhrase(buff.Key, buff.Value, isPositive, false);

            Sprite icon = GetModifierIcon(buff.Key);
            CreateRow(title, badge, phrase, isPositive, buff.Key, icon);
            effectCount++;
        }

        // 3. ESTADOS ESPECIALES DE ALUMNO (Flow, Distracción, Burnout)
        if (currentStudent.currentState == StudentState.Flow)
        {
            CreateRow("Estado de Flow", $"x{currentStudent.flowLearningMultiplier:F1} (Aprendizaje)", $"¡Imparable! {currentStudent.studentName} alcanzó la máxima concentración.", true, ModifierID.Sinergia);
            effectCount++;
        }
        else if (currentStudent.currentState == StudentState.Distracted)
        {
            CreateRow("Distracción", "Sin Concentración", $"{currentStudent.studentName} perdió el hilo de la clase y se distrajo.", false, ModifierID.Tool_Nag);
            effectCount++;
        }
        else if (currentStudent.currentState == StudentState.Burnout)
        {
            CreateRow("Burnout", "Colapso por Estrés", $"{currentStudent.studentName} colapsó por exceso de estrés.", false, ModifierID.Panico);
            effectCount++;
        }

        if (emptyEffectsText != null)
        {
            emptyEffectsText.gameObject.SetActive(effectCount == 0);
        }
    }

    private void CreateRow(string title, string badge, string phrase, bool isPositive, ModifierID modifierID, Sprite overrideIcon = null)
    {
        GameObject newRowObj = Instantiate(effectRowPrefab, effectRowsContainer);
        StudentEffectRowUI rowUI = newRowObj.GetComponent<StudentEffectRowUI>();
        if (rowUI != null)
        {
            Sprite icon = overrideIcon != null ? overrideIcon : GetModifierIcon(modifierID);
            rowUI.SetupEffect(title, badge, phrase, isPositive, icon);
            spawnedRows.Add(rowUI);
        }
    }

    private Sprite GetModifierIcon(ModifierID id)
    {
        try
        {
            return MultiplierIcons.GetIcon(id);
        }
        catch
        {
            return null;
        }
    }

    private string GetModifierTitle(ModifierID id)
    {
        switch (id)
        {
            case ModifierID.Entorno: return "Ubicación en el Salón";
            case ModifierID.Sinergia: return "Sinergia con Compañeros";
            case ModifierID.Tutor: return "Compañero Tutor";
            case ModifierID.Tool_Tutoring: return "Asesoría del Profesor";
            case ModifierID.Tool_Nag: return "Llamada de Atención";
            case ModifierID.Panico: return "Bloqueo por Estrés";
            case ModifierID.FaltaPoco: return "Cierre del Parcial";
            case ModifierID.GlobalTool_Exam: return "Examen Sorpresa";
            case ModifierID.BullyAura: return "Intimidación del Bully";
            case ModifierID.WaveThreat: return "Amenaza de Clase";
            case ModifierID.ConceptualBlock: return "Bloqueo de Tema";
            case ModifierID.PolicyBase: return "Manual / Política (+Base)";
            case ModifierID.PolicyAdd: return "Política Activa (+Mult)";
            case ModifierID.PolicyMult: return "Política Activa (xMult)";
            case ModifierID.BossRule: return "Regla de Examen / Manual";
            default: return id.ToString();
        }
    }

    private string GetFlavorPhrase(ModifierID id, float value, bool isPositive, bool isLearning)
    {
        string name = currentStudent != null ? currentStudent.studentName : "El alumno";
        StudentPersonality pType = currentStudent?.personalityData != null ? currentStudent.personalityData.personalityType : StudentPersonality.Normal;

        switch (id)
        {
            case ModifierID.Entorno:
                if (SpatialManager.Instance != null)
                {
                    if (currentStudent.transform.position.z >= SpatialManager.Instance.zFilaFrente)
                    {
                        return isPositive
                            ? $"A {name} le encanta estar hasta adelante. Su concentración aumenta."
                            : $"A {name} le estresa estar hasta adelante frente al profesor.";
                    }
                    else if (currentStudent.transform.position.z <= SpatialManager.Instance.zFilaAtras)
                    {
                        return isPositive
                            ? $"A {name} le fascina la fila de atrás. Se siente relajado en su zona."
                            : $"{name} siente que pierde visibilidad del pizarrón estando hasta atrás.";
                    }
                }
                return isPositive
                    ? $"{name} se siente cómodo con su posición actual en el salón."
                    : $"{name} se encuentra incómodo con su asiento actual.";

            case ModifierID.Sinergia:
                return isPositive
                    ? $"¡Buena química! {name} tiene una excelente relación y sinergia con sus vecinos."
                    : $"Mala influencia: {name} choca o se distrae con la cercanía de sus vecinos.";

            case ModifierID.Tutor:
                return $"¡Aprendizaje acelerado! {name} está aprendiendo gracias a un compañero tutor cercano.";

            case ModifierID.Tool_Tutoring:
                return $"{name} está recibiendo asesoría directa y atención personalizada del maestro.";

            case ModifierID.Tool_Nag:
                return $"{name} siente la presión tras la llamada de atención recibida.";

            case ModifierID.Panico:
                return $"{name} está sufriendo un bloqueo mental repentino debido al alto estrés.";

            case ModifierID.FaltaPoco:
                return $"¡El tiempo vuela! {name} siente la tensión por el cierre inminente del parcial.";

            case ModifierID.GlobalTool_Exam:
                return $"{name} está respondiendo bajo presión el examen sorpresa.";

            case ModifierID.BullyAura:
                return $"Un Bully sin vigilancia molesta a {name} y eleva su estrés.";

            case ModifierID.WaveThreat:
                return $"Una oleada escolar está afectando al salón en este momento.";

            case ModifierID.ConceptualBlock:
                return $"Se atoró al 50%. Acerca a un Nerd/Tutor o usa Tarea/Asesoría para Golpe Crítico (+⚡).";

            case ModifierID.PolicyBase:
                return $"Tus Manuales de Estudio o Políticas están sumando aprendizaje base a {name}.";

            case ModifierID.PolicyAdd:
                return $"Una Política Escolar está sumando multiplicador aditivo al grupo.";

            case ModifierID.PolicyMult:
                return $"¡Combo multiplicativo activo por tus Políticas Escolares!";

            case ModifierID.BossRule:
                return isPositive
                    ? $"Reducción de estrés activa gracias a tus Manuales o Políticas."
                    : $"Presión extra de estrés provocada por la Regla del Jefe (Mesa Redonda).";

            default:
                return isPositive
                    ? $"{name} cuenta con un efecto favorable en este momento."
                    : $"{name} experimenta una penalización momentánea.";
        }
    }

    private IEnumerator TransitionRoutine(bool show)
    {
        if (inspectorPanelRect == null) yield break;

        Vector2 startPos = inspectorPanelRect.anchoredPosition;
        Vector2 targetPos = new Vector2(show ? visiblePositionX : hiddenPositionX, startPos.y);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float curveT = transitionCurve != null ? transitionCurve.Evaluate(t) : t;
            inspectorPanelRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, curveT);
            yield return null;
        }

        inspectorPanelRect.anchoredPosition = targetPos;
        if (!show)
        {
            inspectorPanelRect.gameObject.SetActive(false);
        }
    }
}

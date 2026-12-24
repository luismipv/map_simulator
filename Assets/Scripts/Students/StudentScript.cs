using UnityEngine;
using UnityEngine.EventSystems;
using System; 
using System.Collections.Generic; 

public enum StudentState { Working, Flow, Burnout, Resting, DroppedOut, Distracted, Finished, Graduated }
public enum StudentPersonality { Normal, Nerd, Slacker, Anxious, Bully, Cool }

// Catálogo oficial de identificadores para modificadores (Inmune a errores de dedo y localización)
public enum ModifierID 
{ 
    Personalidad, 
    Entorno, 
    Sinergia, 
    Panico, 
    Tutor, 
    FaltaPoco,
    Tool_Tutoring,
    GlobalTool_Exam,
    Tool_Nag,
    BullyAura,
    WaveThreat,
    ConceptualBlock,
    PolicyBase,
    PolicyAdd,
    PolicyMult,
    BossRule
}

public class Student : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IEndDragHandler, IDragHandler, IPointerClickHandler
{
    [Header("Datos del Estudiante")]
    public string studentName = "Juan Perez"; 
    public StudentState currentState = StudentState.Working; 
    public StudentPersonalitySO personalityData;

    [Header("Sistema de Asientos")]
    public Seat currentSeat;
    protected Vector3 originalPosition; 

    [Header("Estadísticas: Estrés")]
    public float stressLevel = 0f; 
    public float maxStress = 100f;
    public float workingStressRate = 1.9f;     
    public float flowStressRate = 4.2f;       
    public float restingRecoveryRate = 12f;  

    [Header("Estadísticas: Aprendizaje")]
    public float learningLevel = 0f;
    public float maxLearning = 100f;
    public float workingLearningRate = 3f;   
    public float flowLearningRate = 6f; 

    [Header("Configuración de Flow (A1)")]
    public float flowStressMin = 55f;
    public float flowStressMax = 80f;
    public float flowLearningMultiplier = 2.5f;
    public float flowReentryCooldownDuration = 3f;

    [Header("Tiempos")]
    public float flowDuration = 6f; 
    private float currentFlowTimer = 0f; 
    private float flowReentryCooldown = 0f;
    public float mandatoryRestDuration = 5f; 
    private float currentRestTimer = 0f;
    public float burnoutTimeLimit = 10f; 
    private float currentBurnoutTimer = 0f;
    public float contagionInterval = 12f; 
    private float contagionTimer = 0f;
    public float restCooldownDuration = 3f; 
    [HideInInspector] public float currentRestCooldown = 0f;
    [HideInInspector] public bool isExamMode = false;

    [Header("Bloqueo de Tema (50%)")]
    public bool hasActiveQuestion { get; private set; }
    private float questionTimer = 0f;
    private bool hasTriggeredMidpointBlock = false;

    [Header("Progresión entre Parciales (A1)")]
    [HideInInspector] public float extraLearningPoints = 0f;
    [HideInInspector] public int failedPartialsCount = 0;
    [HideInInspector] public float pendingInheritedStress = 0f;

    public bool IsAtRisk => failedPartialsCount >= 1;
    public float CurrentTargetQuota => (logicManager != null && logicManager.CurrentPartialQuota > 0f) ? logicManager.CurrentPartialQuota : maxLearning;
    public float LearningProgressNormalized => Mathf.Clamp01(learningLevel / Mathf.Max(1f, CurrentTargetQuota));

    [Header("Efectos Visuales")]
    public GameObject graduationVFXPrefab;
    protected Logic logicManager; 

    // --- VARIABLES DE CACHÉ Y OPTIMIZACIÓN ---
    private float _cachedBaseLearningBonus = 0f;
    private float _cachedAdditiveLearningMult = 0f;
    private float _cachedLearningMultiplier = 1f;
    private float _cachedStressMultiplier = 1f;
    private Camera _mainCamera;
    private float _lastReportedStress = -1f;
    private float _lastReportedLearning = -1f;
    private float _lastSemesterMultiplier = -1f;
    private int _lastClickFrame = -1;
    private bool _isHovered = false;
    private bool _wasAboveDiamondStress = false;

    // --- SISTEMA DE 3 CAPAS (Base + Bonos) * (1 + Suma(+Mult)) * Producto(xMult) ---
    public Dictionary<ModifierID, float> activeBaseLearningBonuses = new Dictionary<ModifierID, float>();
    public Dictionary<ModifierID, float> activeAdditiveLearningMults = new Dictionary<ModifierID, float>();
    public Dictionary<ModifierID, float> activeLearningBuffs = new Dictionary<ModifierID, float>();
    public Dictionary<ModifierID, float> activeStressBuffs = new Dictionary<ModifierID, float>();

    // ==========================================
    // --- EVENTOS (MEGÁFONOS) ---
    // ==========================================
    public event Action<float, float> OnStatsUpdated; 
    public event Action<StudentState> OnStateChanged; 
    public event Action<string, Color> OnFloatingTextRequested;    
    public event Action<string, Color> OnBubbleTextRequested;
    public event Action<bool> OnHoverChanged; 
    public event Action<bool> OnJokeFeedbackEvent; 
    public event Action OnModifiersChanged;

    protected virtual void Awake()
    {
        _mainCamera = Camera.main;
    }

    void Start()
    {
        logicManager = Logic.Instance != null ? Logic.Instance : FindAnyObjectByType<Logic>();

        // Registramos los rasgos nativos en los diccionarios usando el Enum seguro
        ApplyPersonalityModifiers();

        // Variabilidad individual de cada alumno
        float stressVariance = UnityEngine.Random.Range(0.90f, 1.10f);
        float learningVariance = UnityEngine.Random.Range(0.90f, 1.10f);
        workingStressRate *= stressVariance;
        workingLearningRate *= learningVariance;

        RecalculateMultipliers();
        ChangeState(currentState); 

        _lastReportedStress = stressLevel;
        _lastReportedLearning = learningLevel;
        OnStatsUpdated?.Invoke(stressLevel, learningLevel); 
    }

    private void ApplyPersonalityModifiers()
    {
        if (personalityData != null)
        {
            AddLearningModifier(ModifierID.Personalidad, personalityData.learningRateMod);
            AddStressModifier(ModifierID.Personalidad, personalityData.stressRateMod);
            restingRecoveryRate = Mathf.Max(1f, restingRecoveryRate * personalityData.recoveryRateMod);
        }
    }

    void Update()
    {
        // Soporte de clic derecho sobre hover en 3D (compatible con el nuevo Input System)
        bool rightClicked = false;
#if ENABLE_INPUT_SYSTEM
        rightClicked = UnityEngine.InputSystem.Mouse.current != null &&
                       UnityEngine.InputSystem.Mouse.current.rightButton.wasPressedThisFrame;
#else
        rightClicked = Input.GetMouseButtonDown(1);
#endif
        if (_isHovered && rightClicked)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                OpenInspector();
            }
        }

        // En fase de Preparación / Menú / Evaluación el reloj del alumno no avanza
        if (logicManager != null && logicManager.currentPhase != PartialPhase.InClass) return;

        if (currentRestCooldown > 0f) currentRestCooldown -= Time.deltaTime;
        if (flowReentryCooldown > 0f) flowReentryCooldown -= Time.deltaTime;

        if (hasActiveQuestion)
        {
            questionTimer -= Time.deltaTime;
            if (questionTimer <= 0f)
            {
                ClearConceptualBlock();
                ModifyStressInstant(10f);
                ShowBubble("No entendí bien... 😓", Color.red);
            }
        }

        HandleStateLogic();
        CheckAutomaticTransitions();

        // Actualizar Política "Presión de Diamante" al cruzar el umbral del 70% de estrés
        bool aboveDiamond = stressLevel >= 70f;
        if (aboveDiamond != _wasAboveDiamondStress)
        {
            _wasAboveDiamondStress = aboveDiamond;
            if (RoguelikeManager.Instance != null && RoguelikeManager.Instance.HasPolicy(PolicyEffectId.DiamondPressure))
            {
                RoguelikeManager.Instance.RefreshDynamicPoliciesForStudent(this);
            }
        }

        // Solo notificar a la UI cuando los valores hayan cambiado sensiblemente (> 0.05f)
        if (Mathf.Abs(stressLevel - _lastReportedStress) > 0.05f || Mathf.Abs(learningLevel - _lastReportedLearning) > 0.05f)
        {
            _lastReportedStress = stressLevel;
            _lastReportedLearning = learningLevel;
            OnStatsUpdated?.Invoke(stressLevel, learningLevel);
        }
    }

    public virtual void ChangeState(StudentState newState)
    {
        if (currentState == StudentState.DroppedOut || currentState == StudentState.Graduated) return;
        if (currentState == StudentState.Finished && newState != StudentState.Graduated && newState != StudentState.DroppedOut && newState != StudentState.Working) return;
        
        currentState = newState;
        
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
        
        // EFECTO CONTAGIO DEL COOL
        if (currentState == StudentState.Flow && personalityData != null && personalityData.personalityType == StudentPersonality.Cool)
        {
            if (SpatialManager.Instance != null && SpatialManager.Instance.neighborGraph.ContainsKey(this))
            {
                foreach (Student neighbor in SpatialManager.Instance.neighborGraph[this])
                {
                    if (neighbor != null && neighbor.currentState == StudentState.Working)
                    {
                        neighbor.ChangeState(StudentState.Flow);
                        neighbor.ShowFloatingText("¡Contagiado!", Color.cyan);
                    }
                }
            }
        }

        // CONTROL DE ESTADOS AL CAMBIAR
        if (currentState == StudentState.Graduated)
        {
            ShowBubble("¡Se logró!", Color.yellow);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEvent("Student_Flow", this.gameObject);
                AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
            }
            TriggerGraduation();
        }
        else if (currentState == StudentState.Finished)
        {
            ClearConceptualBlock();
            ShowBubble("¡Listo! ¿Quién necesita ayuda?", Color.yellow);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PostEvent("Student_Finished", this.gameObject);
                AudioManager.Instance.StopEvent("Student_Flow", this.gameObject);
                AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
            }
            TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentTutor);

            // NO sobrescribimos learningLevel: mantenemos su progreso real >= cuota para Puntos Extra
            extraLearningPoints = Mathf.Max(0f, learningLevel - CurrentTargetQuota);
            RemoveLearningModifier(ModifierID.Panico);
        }
        else if (currentState == StudentState.Flow) 
        {
            currentFlowTimer = flowDuration;
            TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentFlow);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PostEvent("Student_Flow", this.gameObject);
            RoguelikeManager.Instance?.OnStudentEnteredFlow(this);
        }
        else if (currentState == StudentState.Burnout)
        {
            ClearConceptualBlock();
            currentBurnoutTimer = burnoutTimeLimit;
            ModifyLearningInstant(-Mathf.Round(CurrentTargetQuota * 0.2f)); 
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEvent("Student_Flow", this.gameObject);
                AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
                AudioManager.Instance.PostEvent("Student_BurnedOut", this.gameObject);
            }
            TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentBurnout);
            personalityData?.OnBurnoutTriggered(this);
        }
        else if (currentState == StudentState.Distracted) 
        {
            ClearConceptualBlock();
            contagionTimer = contagionInterval;
            if (AudioManager.Instance != null)
                AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
            RemoveLearningModifier(ModifierID.Panico);
            TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentDistracted);
        }
        else if (currentState == StudentState.Resting) 
        {
            ClearConceptualBlock();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEvent("Student_Flow", this.gameObject);
                AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
                AudioManager.Instance.PostEvent("Student_Resting", this.gameObject);
            }
            currentRestTimer = mandatoryRestDuration;
            currentRestCooldown = mandatoryRestDuration + restCooldownDuration;
            RemoveLearningModifier(ModifierID.Panico);
        }
        else if (currentState == StudentState.DroppedOut)
        {
            ClearConceptualBlock();
        }

        OnStateChanged?.Invoke(currentState); 
        OnModifiersChanged?.Invoke();
        if (currentState != StudentState.Flow)
        {
            RoguelikeManager.Instance?.RefreshFlowResonance();
        }
    }

    public virtual void ResetForNextPartial(float inheritedStress)
    {
        if (currentState == StudentState.DroppedOut || currentState == StudentState.Graduated) return;

        isExamMode = false;
        ClearConceptualBlock();
        hasTriggeredMidpointBlock = false;
        learningLevel = 0f;
        extraLearningPoints = 0f;
        stressLevel = Mathf.Clamp(inheritedStress, 0f, maxStress * 0.85f);
        pendingInheritedStress = 0f;
        currentRestCooldown = 0f;
        flowReentryCooldown = 0f;
        currentFlowTimer = 0f;
        currentRestTimer = 0f;
        currentBurnoutTimer = 0f;
        _lastSemesterMultiplier = -1f;
        _wasAboveDiamondStress = stressLevel >= 70f;

        activeBaseLearningBonuses.Clear();
        activeAdditiveLearningMults.Clear();
        activeLearningBuffs.Clear();
        activeStressBuffs.Clear();

        if (personalityData != null)
        {
            activeLearningBuffs[ModifierID.Personalidad] = personalityData.learningRateMod;
            activeStressBuffs[ModifierID.Personalidad] = personalityData.stressRateMod;
        }

        currentState = StudentState.Working;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopEvent("Student_Flow", this.gameObject);
            AudioManager.Instance.StopEvent("Student_About_To_BurnOut", this.gameObject);
        }

        RecalculateMultipliers();
        _lastReportedStress = stressLevel;
        _lastReportedLearning = learningLevel;
        OnStateChanged?.Invoke(currentState);
        OnStatsUpdated?.Invoke(stressLevel, learningLevel);
    }

    private void TriggerGraduation()
    {
        if (graduationVFXPrefab != null)
        {
            Instantiate(graduationVFXPrefab, transform.position, Quaternion.identity);
            ShowFloatingText("¡Graduado!", Color.gold);
        }

        if (currentSeat != null) currentSeat.currentStudent = null;

        if (logicManager != null)
        {
            if (logicManager.allStudents.Contains(this)) logicManager.allStudents.Remove(this);
        }

        Destroy(gameObject);
    }

    protected virtual void HandleStateLogic()
    {
        if (isExamMode) return;

        // Inyección del multiplicador de fin de semestre directo al Enum seguro (Solo si cambió)
        if (logicManager != null && !Mathf.Approximately(_lastSemesterMultiplier, logicManager.currentSemesterMultiplier))
        {
            _lastSemesterMultiplier = logicManager.currentSemesterMultiplier;
            AddStressModifier(ModifierID.FaltaPoco, _lastSemesterMultiplier);
        }

        float pacingMultiplier = 1f;
        if (logicManager != null && logicManager.currentLevel != null)
        {
            pacingMultiplier = logicManager.currentLevel.learningSpeedMultiplier;
        }

        switch (currentState)
        {
            case StudentState.Resting:
                stressLevel -= restingRecoveryRate * pacingMultiplier * Time.deltaTime;
                learningLevel -= (restingRecoveryRate * 0.05f) * Time.deltaTime;
                currentRestTimer -= Time.deltaTime;
                if (currentRestTimer <= 0f || stressLevel <= 0f) ChangeState(StudentState.Working);
                break;
            
            case StudentState.Working:
                stressLevel += (workingStressRate * GetTotalStressMultiplier() * pacingMultiplier) * Time.deltaTime;
                learningLevel += GetEffectiveLearningPerSecond() * pacingMultiplier * Time.deltaTime; 
                break;

            case StudentState.Flow:
                stressLevel += (flowStressRate * GetTotalStressMultiplier() * pacingMultiplier) * Time.deltaTime;
                learningLevel += GetEffectiveLearningPerSecond() * pacingMultiplier * Time.deltaTime;
                currentFlowTimer -= Time.deltaTime;
                if (currentFlowTimer <= 0f)
                {
                    flowReentryCooldown = flowReentryCooldownDuration;
                    ChangeState(StudentState.Working);
                }
                break;

            case StudentState.Burnout:
                learningLevel -= (flowLearningRate * 0.5f) * pacingMultiplier * Time.deltaTime; 
                currentBurnoutTimer -= Time.deltaTime;
                if (currentBurnoutTimer <= 0f) ChangeState(StudentState.DroppedOut);
                break;
                
            case StudentState.DroppedOut:
                learningLevel = 0f;
                stressLevel = maxStress;
                break;

            case StudentState.Distracted:
                stressLevel -= (restingRecoveryRate * 0.1f) * pacingMultiplier * Time.deltaTime; 
                contagionTimer -= Time.deltaTime;
                if (contagionTimer <= 0f)
                {
                    if (DistractionManager.Instance != null) DistractionManager.Instance.TryInfectStudent(this);
                    contagionTimer = contagionInterval; 
                }
                break;

            case StudentState.Graduated:
                stressLevel = 0f;
                break;

            case StudentState.Finished:
                // Sigue acumulando Puntos Extra (Overdrive) convertibles a $ al cerrar el parcial
                learningLevel += (GetEffectiveLearningPerSecond() * 0.5f * pacingMultiplier) * Time.deltaTime;
                extraLearningPoints = Mathf.Max(0f, learningLevel - CurrentTargetQuota);
                stressLevel -= (restingRecoveryRate * 0.35f) * Time.deltaTime;
                break;
        }

        stressLevel = Mathf.Clamp(stressLevel, 0f, maxStress);
        learningLevel = Mathf.Max(0f, learningLevel);
        if (learningLevel >= CurrentTargetQuota)
        {
            extraLearningPoints = Mathf.Max(0f, learningLevel - CurrentTargetQuota);
        }
    }

    protected virtual void CheckAutomaticTransitions()
    {
        if (learningLevel >= CurrentTargetQuota && currentState != StudentState.Finished && currentState != StudentState.Graduated) 
        { 
            ChangeState(StudentState.Finished); 
            return; 
        }
        if (stressLevel >= maxStress && currentState != StudentState.Burnout)
        {
            ChangeState(StudentState.Burnout);
            return;
        }
        
        bool distraccionesPermitidas = true;
        if (logicManager != null && logicManager.currentLevel != null)
        {
            distraccionesPermitidas = logicManager.currentLevel.enableDistractions;
        }

        if (personalityData != null)
        {
            personalityData.EvaluateSpecialBehaviors(this, distraccionesPermitidas);
        }

        if (currentState == StudentState.Resting && stressLevel <= 5f && distraccionesPermitidas)
        {
            float chanceBase = (personalityData != null) ? personalityData.distractionProbability : 5f;
            float probabilidadConvertida = chanceBase / 100f; 

            if (UnityEngine.Random.value < probabilidadConvertida * Time.deltaTime)
            {
                ChangeState(StudentState.Distracted);
                if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Distracted", this.gameObject); 
                ShowBubble("Ya me aburrí...", Color.orange);
            } 
        }

        // Bloqueo de Tema al cruzar el 50% del temario (una vez por alumno y parcial)
        if (!hasTriggeredMidpointBlock && !hasActiveQuestion &&
            (currentState == StudentState.Working || currentState == StudentState.Flow) &&
            learningLevel >= CurrentTargetQuota * 0.5f && learningLevel < CurrentTargetQuota)
        {
            hasTriggeredMidpointBlock = true;
            if (!TryResolveQuestionByNeighbor(true))
            {
                TriggerClassroomQuestion(7.0f);
            }
        }

        // Zona de Flow (riesgo/recompensa): estrés entre 55% y 80%
        if (currentState == StudentState.Working && flowReentryCooldown <= 0f && stressLevel >= flowStressMin && stressLevel <= flowStressMax) 
        {
            ChangeState(StudentState.Flow);
        }
    }

    // --- INTERFAZ PÚBLICA OPTIMIZADA PARA FÓRMULA DE 3 CAPAS ---
    private void RecalculateMultipliers()
    {
        float baseBonus = 0f;
        foreach (float val in activeBaseLearningBonuses.Values) baseBonus += val;
        _cachedBaseLearningBonus = baseBonus;

        float addMult = 0f;
        foreach (float val in activeAdditiveLearningMults.Values) addMult += val;
        _cachedAdditiveLearningMult = addMult;

        float learningMult = 1f;
        foreach (float val in activeLearningBuffs.Values) learningMult *= val;
        _cachedLearningMultiplier = learningMult;

        float stressMult = 1f;
        foreach (float val in activeStressBuffs.Values) stressMult *= val;
        _cachedStressMultiplier = stressMult;

        OnModifiersChanged?.Invoke();
    }

    public void AddBaseLearningBonus(ModifierID id, float bonus)
    {
        if (activeBaseLearningBonuses.TryGetValue(id, out float existingValue) && Mathf.Approximately(existingValue, bonus))
            return;
        activeBaseLearningBonuses[id] = bonus;
        RecalculateMultipliers();
    }

    public void RemoveBaseLearningBonus(ModifierID id)
    {
        if (activeBaseLearningBonuses.Remove(id))
            RecalculateMultipliers();
    }

    public void AddAdditiveLearningModifier(ModifierID id, float additiveValue)
    {
        if (activeAdditiveLearningMults.TryGetValue(id, out float existingValue) && Mathf.Approximately(existingValue, additiveValue))
            return;
        activeAdditiveLearningMults[id] = additiveValue;
        RecalculateMultipliers();
    }

    public void RemoveAdditiveLearningModifier(ModifierID id)
    {
        if (activeAdditiveLearningMults.Remove(id))
            RecalculateMultipliers();
    }

    public void AddLearningModifier(ModifierID id, float multiplier)
    {
        if (activeLearningBuffs.TryGetValue(id, out float existingValue) && Mathf.Approximately(existingValue, multiplier))
            return; 

        activeLearningBuffs[id] = multiplier;
        RecalculateMultipliers(); 
    }

    public void RemoveLearningModifier(ModifierID id)
    {
        if (activeLearningBuffs.Remove(id)) 
        {
            RecalculateMultipliers(); 
        }
    }

    public void AddStressModifier(ModifierID id, float multiplier)
    {
        if (activeStressBuffs.TryGetValue(id, out float existingValue) && Mathf.Approximately(existingValue, multiplier))
            return; 

        activeStressBuffs[id] = multiplier;
        RecalculateMultipliers(); 
    }

    public void RemoveStressModifier(ModifierID id)
    {
        if (activeStressBuffs.Remove(id)) 
        {
            RecalculateMultipliers(); 
        }
    }

    public float GetEffectiveLearningPerSecond()
    {
        float basePart = Mathf.Max(0.1f, workingLearningRate + _cachedBaseLearningBonus);
        float addPart = Mathf.Max(0.1f, 1f + _cachedAdditiveLearningMult);
        float flowPart = (currentState == StudentState.Flow) ? flowLearningMultiplier : 1f;
        return basePart * addPart * _cachedLearningMultiplier * flowPart;
    }

    public float GetEffectiveTotalLearningMultiplier()
    {
        float addPart = Mathf.Max(0.1f, 1f + _cachedAdditiveLearningMult);
        float flowPart = (currentState == StudentState.Flow) ? flowLearningMultiplier : 1f;
        return addPart * _cachedLearningMultiplier * flowPart;
    }

    public void ModifyStressInstant(float amount) 
    { 
        stressLevel = Mathf.Clamp(stressLevel + amount, 0f, maxStress);
        if (amount > 0) ShowFloatingText($"+{amount:F0} [STRESS]", new Color(0.96f, 0.28f, 0.28f));
        else if (amount < 0) ShowFloatingText($"{amount:F0} [STRESS]", new Color(0.20f, 0.84f, 0.48f));
    }

    public void ModifyLearningInstant(float amount) 
    { 
        learningLevel = Mathf.Max(0f, learningLevel + amount);
        if (learningLevel >= CurrentTargetQuota)
            extraLearningPoints = Mathf.Max(0f, learningLevel - CurrentTargetQuota);
        else
            extraLearningPoints = 0f;

        if (amount > 0) ShowFloatingText($"+{amount:F0} [LEARN]", new Color(0.20f, 0.86f, 0.48f)); 
        else if (amount < 0) ShowFloatingText($"{amount:F0} [LEARN]", new Color(0.96f, 0.28f, 0.28f));
    }

    public void ModifyBothStatsInstant(float stressAmount, float learningAmount)
    {
        stressLevel = Mathf.Clamp(stressLevel + stressAmount, 0f, maxStress);
        learningLevel = Mathf.Max(0f, learningLevel + learningAmount);
        if (learningLevel >= CurrentTargetQuota)
            extraLearningPoints = Mathf.Max(0f, learningLevel - CurrentTargetQuota);
        else
            extraLearningPoints = 0f;

        if (learningAmount > 0) ShowFloatingText($"+{learningAmount:F0} [LEARN]", new Color(0.20f, 0.86f, 0.48f));
        else if (learningAmount < 0) ShowFloatingText($"{learningAmount:F0} [LEARN]", new Color(0.96f, 0.28f, 0.28f));

        if (stressAmount > 0) ShowFloatingText($"+{stressAmount:F0} [STRESS]", new Color(0.96f, 0.28f, 0.28f));
        else if (stressAmount < 0) ShowFloatingText($"{stressAmount:F0} [STRESS]", new Color(0.20f, 0.84f, 0.48f));
    }

    public void RequestJokeFeedback(bool likedIt) { OnJokeFeedbackEvent?.Invoke(likedIt); }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        if (logicManager != null && logicManager.selectedStudent != null && logicManager.selectedStudent != this) return;
        OnHoverChanged?.Invoke(true);
    }

    public void ShowFloatingText(string text, Color color) { OnFloatingTextRequested?.Invoke(text, color); }
    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        OnHoverChanged?.Invoke(false);
    }
    public void ShowBubble(string message, Color color) { OnBubbleTextRequested?.Invoke(message, color); }

    public void OpenInspector()
    {
        if (StudentInspectorUI.Instance != null)
        {
            StudentInspectorUI.Instance.OpenForStudent(this);
        }
    }
    
    public virtual void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (_lastClickFrame == Time.frameCount) return;
        OnStudentClicked();
    }

    private void ClearConceptualBlock()
    {
        hasActiveQuestion = false;
        questionTimer = 0f;
        RemoveLearningModifier(ModifierID.ConceptualBlock);
    }

    public void TriggerClassroomQuestion(float duration = 7.0f)
    {
        if (hasActiveQuestion) return;
        if (currentState != StudentState.Working && currentState != StudentState.Flow) return;

        hasActiveQuestion = true;
        questionTimer = duration;
        AddLearningModifier(ModifierID.ConceptualBlock, 0.5f);
        ShowBubble("DUDA! Me atore!\n(Tutor / Tarea / Asesoria)", Color.orange);
        ShowFloatingText("BLOQUEO! x0.5", Color.yellow);
    }

    public bool TryResolveQuestionByNeighbor(bool immediatePeerAutoResolve = false)
    {
        if (!immediatePeerAutoResolve && !hasActiveQuestion) return false;
        if (SpatialManager.Instance == null ||
            !SpatialManager.Instance.neighborGraph.TryGetValue(this, out List<Student> neighbors))
            return false;

        Student helper = null;
        foreach (Student n in neighbors)
        {
            if (n == null || n == this) continue;
            bool validState = n.currentState == StudentState.Working ||
                              n.currentState == StudentState.Flow ||
                              n.currentState == StudentState.Finished;
            if (!validState) continue;

            bool isTutor = n.currentState == StudentState.Finished;
            bool isNerd = n.personalityData != null && n.personalityData.personalityType == StudentPersonality.Nerd;
            if (isTutor || isNerd)
            {
                helper = n;
                break;
            }
        }

        if (helper == null) return false;

        ClearConceptualBlock();
        if (Logic.Instance != null) Logic.Instance.GainEnergy(1f);

        float bonus = Mathf.Round(CurrentTargetQuota * 0.15f);
        ModifyLearningInstant(bonus);
        ShowFloatingText($"CRITICO! {helper.studentName} +1 [ENERGY]", Color.cyan);
        helper.ShowBubble("Asi se hace!", Color.blue);
        ShowBubble("Ya entendi!", Color.green);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PostEvent("UI_Stamp_Play", this.gameObject, 1.25f);

        if (currentState == StudentState.Working && stressLevel >= 40f)
        {
            ChangeState(StudentState.Flow);
        }
        return true;
    }

    public bool ResolveQuestionWithTool(int energyRefund, string toolLabel)
    {
        if (!hasActiveQuestion) return false;

        ClearConceptualBlock();
        if (energyRefund > 0 && Logic.Instance != null) Logic.Instance.GainEnergy(energyRefund);

        float bonus = Mathf.Round(CurrentTargetQuota * 0.15f);
        ModifyLearningInstant(bonus);
        ShowFloatingText($"CRITICO ({toolLabel})! +{energyRefund} [ENERGY]", Color.cyan);
        ShowBubble("Ahora si entendi!", Color.green);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PostEvent("UI_Stamp_Play", this.gameObject, 1.3f);

        if (currentState == StudentState.Working && stressLevel >= 40f)
        {
            ChangeState(StudentState.Flow);
        }
        return true;
    }

    public void OnStudentClicked()
    {
        if (_lastClickFrame == Time.frameCount) return;
        _lastClickFrame = Time.frameCount;

        if (currentState == StudentState.DroppedOut || currentState == StudentState.Graduated) return;

        // UX separada: en Clase con herramienta equipada, aplica herramienta SIN abrir Inspector
        if (logicManager != null && logicManager.currentPhase == PartialPhase.InClass &&
            ToolManager.Instance != null && ToolManager.Instance.currentModularTool != null)
        {
            ToolManager.Instance.ApplyToolToStudent(this);
            return;
        }

        // En Preparación o sin herramienta equipada, abre Inspector
        OpenInspector();
    }

    public virtual void OnBeginDrag(PointerEventData eventData) { originalPosition = transform.position; }

    public virtual void OnDrag(PointerEventData eventData)
    {
        RectTransform miRect = GetComponent<RectTransform>();
        if (miRect != null)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(miRect, eventData.position, eventData.pressEventCamera, out Vector3 posicionCorrecta);
            transform.position = posicionCorrecta;
        }
        else
        {
            Camera cam = _mainCamera != null ? _mainCamera : Camera.main;
            Vector3 posicionMouse = cam != null ? cam.ScreenToWorldPoint(eventData.position) : Vector3.zero;
            posicionMouse.z = 0f; 
            transform.position = posicionMouse;
        }
    }

    public virtual void OnEndDrag(PointerEventData eventData)
    {
        bool dragExitoso = false;
        float snapRadius = 3f; 
        List<Seat> todasLasSillas = Seat.AllSeats;        
        Seat sillaMasCercana = null;
        float distanciaMinima = float.MaxValue;

        foreach (Seat silla in todasLasSillas)
        {
            float distancia = Vector2.Distance(transform.position, silla.transform.position);
            if (distancia < distanciaMinima && distancia <= snapRadius)
            {
                distanciaMinima = distancia;
                sillaMasCercana = silla;
            }
        }

        if (sillaMasCercana != null)
        {
            if (sillaMasCercana.currentStudent != null && sillaMasCercana.currentStudent != this)
            {
                Seat miSillaVieja = this.currentSeat;
                Seat suSillaVieja = sillaMasCercana;
                Student elOtroAlumno = sillaMasCercana.currentStudent;

                if (miSillaVieja != null)
                {
                    suSillaVieja.AssignStudent(this);
                    miSillaVieja.AssignStudent(elOtroAlumno);
                    if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Change_Seats");
                    dragExitoso = true;
                }
            }
            else if (sillaMasCercana.currentStudent == null)
            {
                Seat miSillaVieja = this.currentSeat;
                if (miSillaVieja != null) miSillaVieja.currentStudent = null; 
                sillaMasCercana.AssignStudent(this); 
                dragExitoso = true;
            }
        }

        if (!dragExitoso)
        {
            if (currentSeat != null) transform.position = currentSeat.transform.position;
            else transform.position = originalPosition;
        }
    }

    public virtual void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            OpenInspector();
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            OnStudentClicked();
        }
    }

    // --- EVALUACIÓN DE MULTIPLICADORES TOTALES (CACHEADO O(1)) ---
    public float GetTotalLearningMultiplier()
    {
        return _cachedLearningMultiplier;
    }

    public float GetTotalStressMultiplier()
    {
        return _cachedStressMultiplier;
    }
}

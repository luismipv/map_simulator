using UnityEngine;
using System;
using System.Collections.Generic;

public enum PartialPhase { Menu, Preparation, InClass, Evaluation, Shop, GameOver }

public class Logic : MonoBehaviour 
{
    public static Logic Instance { get; private set; }

    [Header("Cerebro del Nivel")]
    public LevelData currentLevel;

    [Header("Estado Actual (Lectura)")]
    public PartialPhase currentPhase = PartialPhase.Menu;
    public int currentPartial = 1;
    public int currentMoney = 0;
    public float globalTimer;
    public float currentSemesterMultiplier = 1f;
    private float partialLearningQuota; 
    private float currentMaxTimer;
    private bool isGameActive = true;
    private int currentDropouts = 0; 
    public int CurrentDropouts => currentDropouts;
    private int _lastDisplayedSecond = -1;
    private bool lastPartialClassFailed = false;

    public float CurrentPartialQuota => partialLearningQuota;

    [Header("Energía del Maestro (A1 Rápido)")]
    public int maxTeacherEnergy = 5;
    public float startingTeacherEnergy = 3f;
    public float energyRechargeInterval = 2.2f;
    public float currentTeacherEnergy = 3f;
    public int seatMoveInClassEnergyCost = 1;

    [Header("Modo Roguelike (Bloque 2)")]
    public bool useRoguelikeRun = true;

    public int EffectiveMaxEnergy
    {
        get
        {
            int baseMax = (currentLevel != null && currentLevel.teacherMaxEnergy > 0) ? currentLevel.teacherMaxEnergy : maxTeacherEnergy;
            bool hasFast = RoguelikeManager.Instance != null && RoguelikeManager.Instance.HasPolicy(PolicyEffectId.FastCaffeine);
            return baseMax + (hasFast ? 1 : 0);
        }
    }

    public float EffectiveStartingEnergy
    {
        get
        {
            float baseStart = (currentLevel != null && currentLevel.teacherStartingEnergy > 0f) ? currentLevel.teacherStartingEnergy : startingTeacherEnergy;
            return Mathf.Clamp(baseStart, 0f, EffectiveMaxEnergy);
        }
    }

    public float EffectiveEnergyRechargeInterval
    {
        get
        {
            float baseInterval = (currentLevel != null && currentLevel.teacherEnergyRechargeSeconds > 0f) ? currentLevel.teacherEnergyRechargeSeconds : energyRechargeInterval;
            bool hasFast = RoguelikeManager.Instance != null && RoguelikeManager.Instance.HasPolicy(PolicyEffectId.FastCaffeine);
            return baseInterval * (hasFast ? 0.7f : 1f);
        }
    }

    public bool IsRoguelikeActive => useRoguelikeRun && currentLevel != null && !currentLevel.isTutorialLevel;

    [Header("Velocidad de Clase")]
    public float currentGameSpeed = 1f;

    [Header("Gestión del Salón")]
    public StudentSpawner spawner;
    public List<Student> allStudents = new List<Student>(); 
    public Student selectedStudent;
    [HideInInspector] public int totalStudentsThisRound = 0;

    public Dictionary<Student, int> homeworkStreak = new Dictionary<Student, int>(); 

    public static event Action OnGameStarted;
    public static event Action<bool> OnGameOver;
    public static event Action<PartialPhase> OnPhaseChanged;
    public static event Action<float, int> OnEnergyChanged;
    public static event Action<float> OnGameSpeedChanged;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        isGameActive = false;
        currentPhase = PartialPhase.Menu;

        if (LevelState.Instance != null && LevelState.Instance.SelectedLevelData != null)
            currentLevel = LevelState.Instance.SelectedLevelData;
        
        if (currentLevel != null)
        {
            partialLearningQuota = currentLevel.initialLearningQuota;
            currentMaxTimer = currentLevel.maxGlobalTimer;
            globalTimer = currentMaxTimer;
            currentMoney = currentLevel.startingMoney;
        }
        else Debug.LogError("¡OJO! Falta asignar el LevelData en LogicManager.");

        UIManager.Instance.startMenuPanel.SetActive(true);
        UIManager.Instance.gameplayContainer.SetActive(false);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("Background_SFX_Loop", gameObject);
        }

        OnPhaseChanged?.Invoke(currentPhase);
        WaveManager.EnsureExists();
        RoguelikeManager.EnsureExists();
    }

    private void OnDestroy()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopEvent("Background_SFX_Loop", gameObject);
        }
    }

    void Update()
    {
        if (!isGameActive || currentPhase != PartialPhase.InClass) return;

        HandleTeacherEnergyRecharge();
        HandleTimer();
        CheckClassStatus();
    }

    // ==========================================
    // --- ENERGÍA DEL MAESTRO Y VELOCIDAD ---
    // ==========================================
    public bool CanSpendEnergy(int cost)
    {
        return cost <= 0 || currentTeacherEnergy >= cost;
    }

    public bool TrySpendEnergy(int cost)
    {
        if (cost <= 0) return true;
        if (currentTeacherEnergy < cost) return false;

        int maxE = EffectiveMaxEnergy;
        currentTeacherEnergy = Mathf.Clamp(currentTeacherEnergy - cost, 0f, maxE);
        OnEnergyChanged?.Invoke(currentTeacherEnergy, maxE);
        return true;
    }

    public void GainEnergy(float amount)
    {
        if (amount <= 0f) return;
        int maxE = EffectiveMaxEnergy;
        currentTeacherEnergy = Mathf.Clamp(currentTeacherEnergy + amount, 0f, maxE);
        OnEnergyChanged?.Invoke(currentTeacherEnergy, maxE);
    }

    private void HandleTeacherEnergyRecharge()
    {
        int maxE = EffectiveMaxEnergy;
        if (currentTeacherEnergy >= maxE) return;

        float rechargeRate = 1f / Mathf.Max(0.1f, EffectiveEnergyRechargeInterval);
        currentTeacherEnergy = Mathf.Min(maxE, currentTeacherEnergy + rechargeRate * Time.deltaTime);
        OnEnergyChanged?.Invoke(currentTeacherEnergy, maxE);
    }

    public void ToggleGameSpeed()
    {
        float nextSpeed = Mathf.Approximately(currentGameSpeed, 1f) ? 2f : 1f;
        SetGameSpeed(nextSpeed);
    }

    public void SetGameSpeed(float speed)
    {
        currentGameSpeed = Mathf.Clamp(speed, 1f, 2f);
        if (currentPhase == PartialPhase.InClass)
        {
            Time.timeScale = currentGameSpeed;
        }
        OnGameSpeedChanged?.Invoke(currentGameSpeed);
    }

    // ==========================================
    // --- MÁQUINA DE FASES DEL PARCIAL ---
    // ==========================================
    public void EnterPreparationPhase()
    {
        // Respetar niveles de tutorial existentes o niveles con Preparación desactivada
        if (currentLevel != null && (!currentLevel.enablePreparationPhase || currentLevel.isTutorialLevel))
        {
            currentPhase = PartialPhase.Preparation;
            currentTeacherEnergy = EffectiveStartingEnergy;
            currentGameSpeed = 1f;
            BeginClassPhase();
            return;
        }

        currentPhase = PartialPhase.Preparation;
        isGameActive = false;
        Time.timeScale = 1f;
        currentGameSpeed = 1f;
        currentTeacherEnergy = EffectiveStartingEnergy;
        _lastDisplayedSecond = -1;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateTimer(globalTimer, currentMaxTimer);
            UIManager.Instance.UpdateDropouts(currentDropouts, currentLevel != null ? currentLevel.maxDropouts : 3);
        }

        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(false);
        if (SpatialManager.Instance != null) SpatialManager.Instance.UpdateSpatialEffects(false);

        OnEnergyChanged?.Invoke(currentTeacherEnergy, EffectiveMaxEnergy);
        OnGameSpeedChanged?.Invoke(currentGameSpeed);
        OnPhaseChanged?.Invoke(currentPhase);
    }

    public void BeginClassPhase()
    {
        if (currentPhase != PartialPhase.Preparation) return;

        currentPhase = PartialPhase.InClass;
        isGameActive = true;
        Time.timeScale = currentGameSpeed;
        _lastDisplayedSecond = -1;

        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(false);
        if (SpatialManager.Instance != null) SpatialManager.Instance.UpdateSpatialEffects(true);

        if (IsRoguelikeActive && RoguelikeManager.Instance != null)
        {
            RoguelikeManager.Instance.OnClassStarted(allStudents);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("UI_Button_Press", this.gameObject);
        }

        OnEnergyChanged?.Invoke(currentTeacherEnergy, EffectiveMaxEnergy);
        OnGameSpeedChanged?.Invoke(currentGameSpeed);
        OnPhaseChanged?.Invoke(currentPhase);
    }

    private void HandleTimer()
    {
        if (currentLevel == null || !currentLevel.enableTimer) return;

        globalTimer = Mathf.Max(0f, globalTimer - Time.deltaTime);

        // Actualización fluida de la barra en cada frame
        if (UIManager.Instance != null && UIManager.Instance.timerSlider != null)
        {
            UIManager.Instance.timerSlider.value = globalTimer / Mathf.Max(0.01f, currentMaxTimer);
        }

        // Formateo de texto (strings TMP) solo una vez por segundo
        int currentSecond = Mathf.FloorToInt(globalTimer);
        if (currentSecond != _lastDisplayedSecond)
        {
            _lastDisplayedSecond = currentSecond;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateTimer(globalTimer, currentMaxTimer);
                UIManager.Instance.UpdateExamUI(globalTimer, 15f, 0.8f);
            }
        }

        float timePercentage = 1f - (globalTimer / Mathf.Max(0.01f, currentMaxTimer));
        float lateT = Mathf.Clamp01((timePercentage - 0.60f) / 0.40f);
        float cappedEndMult = Mathf.Min(currentLevel.maxEndSemesterMultiplier, 1.30f);
        currentSemesterMultiplier = Mathf.Lerp(1f, cappedEndMult, lateT);
        
        if (globalTimer <= 0f) TriggerExamPhase();
    }

    private void CheckClassStatus()
    {
        if (!isGameActive) return;

        int dropoutCount = 0;
        int finishedOrOutCount = 0;

        for (int i = 0; i < allStudents.Count; i++)
        {
            Student s = allStudents[i];
            if (s == null) continue;

            if (s.currentState == StudentState.DroppedOut)
            {
                dropoutCount++;
                finishedOrOutCount++;
            }
            else if (s.currentState == StudentState.Finished)
            {
                finishedOrOutCount++;
            }
        }

        if (currentDropouts != dropoutCount)
        {
            currentDropouts = dropoutCount;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateDropouts(currentDropouts, currentLevel.maxDropouts);
            }

            if (currentDropouts >= currentLevel.maxDropouts)
            {
                TriggerGameOver();
                return;
            }
        }

        if (finishedOrOutCount >= totalStudentsThisRound && totalStudentsThisRound > 0)
        {
            int timeBonus = Mathf.RoundToInt(Mathf.Max(0f, globalTimer));
            currentMoney += timeBonus;
            globalTimer = 0f; 
            TriggerExamPhase(); 
        }
    }

    private void TriggerExamPhase()
    {
        currentPhase = PartialPhase.Evaluation;
        isGameActive = false; 
        Time.timeScale = 1f;
        OnPhaseChanged?.Invoke(currentPhase);
        
        // ¡DELEGAMOS EL TRABAJO PESADO AL EXAM MANAGER!
        if (ExamManager.Instance != null)
        {
            ExamManager.Instance.EvaluateClass(
                allStudents, 
                currentLevel, 
                currentPartial, 
                partialLearningQuota, 
                currentMoney, 
                OnExamFinishedCallback
            );
        }
    }

    // Callback: El ExamManager devuelve saldo final y si más de la mitad del salón reprobó
    private void OnExamFinishedCallback(int updatedMoney, bool classFailed)
    {
        currentMoney = updatedMoney;
        lastPartialClassFailed = classFailed;

        // Sincronizar bajas ocasionadas por doble parcial reprobado
        int dropoutCount = 0;
        for (int i = 0; i < allStudents.Count; i++)
        {
            if (allStudents[i] != null && allStudents[i].currentState == StudentState.DroppedOut)
                dropoutCount++;
        }
        if (currentDropouts != dropoutCount)
        {
            currentDropouts = dropoutCount;
            if (UIManager.Instance != null && currentLevel != null)
            {
                UIManager.Instance.UpdateDropouts(currentDropouts, currentLevel.maxDropouts);
            }
        }
    }

    public void StartNextPartial()
    {
        // 1. APAGAMOS EL PANEL ANTES QUE NADA PARA QUE NO ESTORBE
        if (UIManager.Instance != null && UIManager.Instance.examResultsPanel != null)
        {
            UIManager.Instance.examResultsPanel.SetActive(false);
        }

        // 1.5 Verificar Game Over post-evaluación (más de la mitad reprobó o exceso de bajas)
        if (lastPartialClassFailed || (currentLevel != null && currentDropouts >= currentLevel.maxDropouts))
        {
            TriggerGameOver();
            return;
        }

        // En modo Roguelike (8 Semestres x 3 Parciales) pasamos a la Tienda Escolar
        if (IsRoguelikeActive)
        {
            RoguelikeManager.EnsureExists();
            RoguelikeManager.Instance.pendingBossRecruit = (RoguelikeManager.Instance.currentPartialInSemester == 3);
            EnterShopPhase();
            return;
        }

        currentPartial++;

        // 2. Revisamos si ya terminamos el nivel clásico / tutorial
        if (currentPartial > currentLevel.totalPartials)
        {
            EndGame(); 
            return;
        }

        // 3. Escalar dificultad del temario
        if (currentLevel.quotaMultiplierPerPartial > 1f)
        {
            partialLearningQuota = Mathf.Round((partialLearningQuota * currentLevel.quotaMultiplierPerPartial) / 10f) * 10f;
        }
        else
        {
            partialLearningQuota += currentLevel.quotaIncreasePerPartial;
        }

        PrepareStudentsAndStartNextPartial();
    }

    public void EnterShopPhase()
    {
        currentPhase = PartialPhase.Shop;
        isGameActive = false;
        Time.timeScale = 1f;
        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(true);
        if (UIManager.Instance != null && UIManager.Instance.gameplayContainer != null)
            UIManager.Instance.gameplayContainer.SetActive(false);
        OnPhaseChanged?.Invoke(PartialPhase.Shop);
    }

    public void ContinueFromShop()
    {
        if (currentPhase != PartialPhase.Shop) return;

        RoguelikeManager.EnsureExists();
        RoguelikeManager.Instance.pendingBossRecruit = false;
        RoguelikeManager.Instance.AdvanceToNextPartial(out bool enteredNewSemester, out bool completedDoctorate);

        currentPartial = RoguelikeManager.Instance.currentPartialInSemester;
        partialLearningQuota = RunProgressData.GetQuota(
            RoguelikeManager.Instance.currentSemester,
            RoguelikeManager.Instance.currentPartialInSemester
        );

        PrepareStudentsAndStartNextPartial();
    }

    private void PrepareStudentsAndStartNextPartial()
    {
        currentMaxTimer -= currentLevel.timeReductionPerPartial; 
        if (currentMaxTimer < currentLevel.minGlobalTimer) currentMaxTimer = currentLevel.minGlobalTimer; 

        for (int i = allStudents.Count - 1; i >= 0; i--)
        {
            if (allStudents[i] != null && allStudents[i].currentState == StudentState.DroppedOut)
            {
                allStudents[i].gameObject.SetActive(false); 
                allStudents.RemoveAt(i); 
            }
        }

        homeworkStreak.Clear();

        foreach (Student s in allStudents)
        {
            if (s != null && s.currentState != StudentState.DroppedOut)
            {
                s.ResetForNextPartial(s.pendingInheritedStress);
            }
        }

        globalTimer = currentMaxTimer;
        _lastDisplayedSecond = -1;
        
        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(false);

        if (UIManager.Instance != null && UIManager.Instance.gameplayContainer != null)
            UIManager.Instance.gameplayContainer.SetActive(true);
        EnterPreparationPhase();
    }

    public void EndGame()
    {
        isGameActive = false;
        currentPhase = PartialPhase.GameOver;
        Time.timeScale = 0f; 
        OnPhaseChanged?.Invoke(currentPhase);
        
        // --- CHEQUEO DE CADENA DE TUTORIAL ---
        if (currentLevel != null && currentLevel.isTutorialLevel && currentLevel.nextLevel != null)
        {
            CargarSiguienteNivelTutorial(currentLevel.nextLevel);
            return;
        }

        int survivedStudents = totalStudentsThisRound - currentDropouts;
        bool perfectSemester = (currentDropouts == 0);
        
        OnGameOver?.Invoke(true); 
        UIManager.Instance.ShowEndScreen(false, perfectSemester, survivedStudents, currentDropouts, currentLevel.maxDropouts, totalStudentsThisRound);
    }

    // --- CARGA UNIVERSAL DE NIVELES ---
    public void LoadSpecificLevel(LevelData levelToLoad)
    {
        if (levelToLoad == null)
        {
            Debug.LogError("Intentaste cargar un nivel, pero el LevelData es null.");
            return;
        }

        currentLevel = levelToLoad;
        
        currentPartial = 1;
        partialLearningQuota = currentLevel.initialLearningQuota;
        currentMaxTimer = currentLevel.maxGlobalTimer;
        globalTimer = currentMaxTimer;
        currentMoney = currentLevel.startingMoney;
        currentDropouts = 0;
        lastPartialClassFailed = false;
        currentSemesterMultiplier = 1f;
        
        foreach (Student s in allStudents)
        {
            if (s != null) Destroy(s.gameObject);
        }
        allStudents.Clear();
        homeworkStreak.Clear();

        Time.timeScale = 1f;

        if (UIManager.Instance != null)
        {
            if (UIManager.Instance.examResultsPanel != null) UIManager.Instance.examResultsPanel.SetActive(false);
        }

        StartGameWithMode();
    }

    private void CargarSiguienteNivelTutorial(LevelData nextLevelData)
    {
        LoadSpecificLevel(nextLevelData);
    }

    private void TriggerGameOver()
    {
        isGameActive = false; 
        currentPhase = PartialPhase.GameOver;
        Time.timeScale = 0f;  
        OnPhaseChanged?.Invoke(currentPhase);

        int survivedStudents = totalStudentsThisRound - currentDropouts;
        
        OnGameOver?.Invoke(false); 
        UIManager.Instance.ShowEndScreen(true, false, survivedStudents, currentDropouts, currentLevel.maxDropouts, totalStudentsThisRound);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f; 
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void StartGameWithMode() 
    {        
        if (IsRoguelikeActive)
        {
            RoguelikeManager.EnsureExists();
            RoguelikeManager.Instance.ResetRun();
            currentPartial = 1;
            partialLearningQuota = RunProgressData.GetQuota(1, 1);
        }

        if (spawner != null) 
        {
            allStudents = spawner.SpawnStudents(currentLevel);
        }

        totalStudentsThisRound = allStudents.Count;

        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(false);

        if (UIManager.Instance != null && UIManager.Instance.timerContainer != null)
        {
            UIManager.Instance.timerContainer.SetActive(currentLevel.enableTimer);
        }
        
        UIManager.Instance.startMenuPanel.SetActive(false);
        UIManager.Instance.gameplayContainer.SetActive(true);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("UI_Button_Press", this.gameObject);
        }
        TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StartOfClass);
        _lastDisplayedSecond = -1;
        lastPartialClassFailed = false;
        
        OnGameStarted?.Invoke();
        EnterPreparationPhase();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public class RoguelikeManager : MonoBehaviour
{
    public static RoguelikeManager Instance { get; private set; }

    public const int MaxPolicies = 5;
    public const int MaxDoubleCoffeeCharges = 2;

    [Header("Estado de la Run (8 Semestres x 3 Parciales)")]
    public int currentSemester = 1;
    public int currentPartialInSemester = 1;
    public BossRuleType activeBossRule = BossRuleType.None;
    public bool pendingBossRecruit = false;

    [Header("Build del Jugador")]
    public List<SchoolPolicyDef> activePolicies = new List<SchoolPolicyDef>();
    public int doubleCoffeeCharges = 0;
    public int shopRerollCost = 20;

    public Dictionary<StudentPersonality, float> permanentBaseBonuses = new Dictionary<StudentPersonality, float>();
    public Dictionary<StudentPersonality, float> permanentStressMults = new Dictionary<StudentPersonality, float>();

    public static event Action OnPoliciesChanged;
    public static event Action OnConsumablesChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static RoguelikeManager EnsureExists()
    {
        if (Instance != null) return Instance;
        RoguelikeManager existing = FindAnyObjectByType<RoguelikeManager>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject obj = new GameObject("RoguelikeManager", typeof(RoguelikeManager));
        return obj.GetComponent<RoguelikeManager>();
    }

    public void ResetRun()
    {
        currentSemester = 1;
        currentPartialInSemester = 1;
        activeBossRule = BossRuleType.None;
        pendingBossRecruit = false;
        activePolicies.Clear();
        doubleCoffeeCharges = 0;
        permanentBaseBonuses.Clear();
        permanentStressMults.Clear();

        OnPoliciesChanged?.Invoke();
        OnConsumablesChanged?.Invoke();
    }

    public void AdvanceToNextPartial(out bool enteredNewSemester, out bool completedDoctorate)
    {
        enteredNewSemester = false;
        completedDoctorate = false;

        if (currentPartialInSemester < 3)
        {
            currentPartialInSemester++;
        }
        else
        {
            if (currentSemester == 8) completedDoctorate = true;
            currentSemester++;
            currentPartialInSemester = 1;
            enteredNewSemester = true;
        }

        activeBossRule = (currentPartialInSemester == 3)
            ? RunProgressData.GetBossRuleForSemester(currentSemester)
            : BossRuleType.None;
    }

    public bool HasPolicy(PolicyEffectId id)
    {
        for (int i = 0; i < activePolicies.Count; i++)
        {
            if (activePolicies[i] != null && activePolicies[i].id == id) return true;
        }
        return false;
    }

    // ==========================================
    // --- APLICACIÓN DE POLÍTICAS, MANUALES Y BOSS ---
    // ==========================================
    public void ApplySpatialPolicyModifiers(IList<Student> students, Dictionary<Student, List<Student>> neighborGraph, float zFilaFrente)
    {
        if (students == null) return;

        int tutorCount = 0;
        int flowCount = 0;
        for (int i = 0; i < students.Count; i++)
        {
            Student s = students[i];
            if (s == null) continue;
            if (s.currentState == StudentState.Finished) tutorCount++;
            if (s.currentState == StudentState.Flow) flowCount++;
        }

        bool hasLoneWolf = HasPolicy(PolicyEffectId.LoneWolf);
        bool hasPeerTutoring = HasPolicy(PolicyEffectId.PeerTutoring);
        bool hasDiamond = HasPolicy(PolicyEffectId.DiamondPressure);
        bool hasFrontRowHonor = HasPolicy(PolicyEffectId.FrontRowHonor);
        bool hasFlowResonance = HasPolicy(PolicyEffectId.FlowResonance);
        bool isRoundTableBoss = activeBossRule == BossRuleType.RoundTable;

        for (int i = 0; i < students.Count; i++)
        {
            Student s = students[i];
            if (s == null || s.currentState == StudentState.DroppedOut || s.currentState == StudentState.Graduated) continue;

            StudentPersonality pType = s.personalityData != null ? s.personalityData.personalityType : StudentPersonality.Normal;
            int neighborCount = 0;
            bool hasTutorNeighbor = false;

            if (neighborGraph != null && neighborGraph.TryGetValue(s, out List<Student> neighbors))
            {
                for (int n = 0; n < neighbors.Count; n++)
                {
                    Student nb = neighbors[n];
                    if (nb == null || nb.currentState == StudentState.DroppedOut || nb.currentState == StudentState.Graduated) continue;
                    neighborCount++;
                    if (nb.currentState == StudentState.Finished) hasTutorNeighbor = true;
                }
            }

            // Capa 1: +Base (Manuales + Cuadro de Honor)
            float baseBonus = 0f;
            if (permanentBaseBonuses.TryGetValue(pType, out float manualBase)) baseBonus += manualBase;
            bool inFrontRow = s.transform.position.z >= zFilaFrente;
            if (hasFrontRowHonor && inFrontRow) baseBonus += 4f;

            if (baseBonus > 0f) s.AddBaseLearningBonus(ModifierID.PolicyBase, baseBonus);
            else s.RemoveBaseLearningBonus(ModifierID.PolicyBase);

            // Capa 2: +Mult (Tutoría Solidaria + Resonancia de Flow)
            float addMult = 0f;
            if (hasPeerTutoring && tutorCount > 0) addMult += 0.5f * tutorCount;
            if (hasFlowResonance && flowCount > 0) addMult += 0.6f * flowCount;

            if (addMult > 0f) s.AddAdditiveLearningModifier(ModifierID.PolicyAdd, addMult);
            else s.RemoveAdditiveLearningModifier(ModifierID.PolicyAdd);

            // Capa 3: xMult (Lobo Solitario, Presión de Diamante, Cuadro de Honor)
            float xMult = 1f;
            if (hasLoneWolf && neighborCount == 0) xMult *= 3.0f;
            if (hasDiamond && s.stressLevel >= 70f) xMult *= 2.5f;
            if (hasFrontRowHonor && inFrontRow) xMult *= 1.5f;

            if (!Mathf.Approximately(xMult, 1f)) s.AddLearningModifier(ModifierID.PolicyMult, xMult);
            else s.RemoveLearningModifier(ModifierID.PolicyMult);

            // Modificadores de estrés por Manual, Política y Jefe
            float stressMod = 1f;
            if (permanentStressMults.TryGetValue(pType, out float manualStress)) stressMod *= manualStress;
            if (hasPeerTutoring && hasTutorNeighbor) stressMod *= 0.6f;
            if (isRoundTableBoss && neighborCount >= 2) stressMod *= 1.5f;

            if (!Mathf.Approximately(stressMod, 1f)) s.AddStressModifier(ModifierID.BossRule, stressMod);
            else s.RemoveStressModifier(ModifierID.BossRule);
        }
    }

    public void RefreshDynamicPoliciesForStudent(Student s)
    {
        if (s == null || SpatialManager.Instance == null || Logic.Instance == null) return;
        float zFront = SpatialManager.Instance.zFilaFrente;
        ApplySpatialPolicyModifiers(Logic.Instance.allStudents, SpatialManager.Instance.neighborGraph, zFront);
    }

    public void RefreshFlowResonance()
    {
        if (Logic.Instance == null || SpatialManager.Instance == null) return;
        if (!HasPolicy(PolicyEffectId.FlowResonance) && !HasPolicy(PolicyEffectId.PeerTutoring)) return;
        ApplySpatialPolicyModifiers(Logic.Instance.allStudents, SpatialManager.Instance.neighborGraph, SpatialManager.Instance.zFilaFrente);
    }

    public void OnClassStarted(List<Student> students)
    {
        if (students == null) return;

        if (HasPolicy(PolicyEffectId.CoffeeForAll))
        {
            for (int i = 0; i < students.Count; i++)
            {
                Student s = students[i];
                if (s == null || s.currentState == StudentState.DroppedOut || s.currentState == StudentState.Graduated) continue;
                s.ModifyStressInstant(40f);
                s.ShowBubble("¡Café cargado! ☕", Color.yellow);
            }
        }
    }

    public void OnStudentEnteredFlow(Student s)
    {
        if (s == null) return;

        if (HasPolicy(PolicyEffectId.DominoEffect) &&
            SpatialManager.Instance != null &&
            SpatialManager.Instance.neighborGraph.TryGetValue(s, out List<Student> neighbors))
        {
            float bonus = Mathf.Round(s.CurrentTargetQuota * 0.15f);
            for (int i = 0; i < neighbors.Count; i++)
            {
                Student n = neighbors[i];
                if (n == null || n == s || n.currentState == StudentState.DroppedOut || n.currentState == StudentState.Graduated) continue;
                n.ModifyLearningInstant(bonus);
                n.ShowFloatingText($"+{bonus:F0} [LEARN]", Color.cyan);
            }
        }

        RefreshFlowResonance();
    }

    public void OnNagDistractedStudent(Student target)
    {
        if (target == null) return;
        if (!HasPolicy(PolicyEffectId.MotivationalNag)) return;

        if (Logic.Instance != null) Logic.Instance.GainEnergy(1f);
        target.ChangeState(StudentState.Flow);
        target.ShowFloatingText("¡Motivado! +1 [ENERGY]", Color.cyan);
    }

    public void UseDoubleCoffee()
    {
        if (doubleCoffeeCharges <= 0 || Logic.Instance == null || Logic.Instance.currentPhase != PartialPhase.InClass) return;

        doubleCoffeeCharges--;
        OnConsumablesChanged?.Invoke();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.3f);

        foreach (Student s in Logic.Instance.allStudents)
        {
            if (s == null || s.currentState != StudentState.Working) continue;
            if (s.stressLevel >= 30f)
            {
                s.ChangeState(StudentState.Flow);
                s.ShowFloatingText("¡Flow Turbo!", Color.cyan);
            }
            else
            {
                s.ModifyStressInstant(25f);
            }
        }
    }

    // ==========================================
    // --- REGLAS DE JEFE (PARCIAL 3) ---
    // ==========================================
    public bool IsSeatMoveBlockedByBoss()
    {
        return activeBossRule == BossRuleType.BoltedChairs;
    }

    public bool IsToolBlockedByBoss(TeacherTool tool)
    {
        if (tool == null) return false;
        if (activeBossRule == BossRuleType.DirectorInspection && tool is ToolRelax) return true;
        return false;
    }

    public bool IsGlobalToolBlockedByBoss(GlobalTool tool)
    {
        if (tool == null) return false;
        if (activeBossRule == BossRuleType.DirectorInspection && tool is GlobalToolBreak) return true;
        return false;
    }

    // ==========================================
    // --- TIENDA ESCOLAR ---
    // ==========================================
    public void GenerateShopOffers(out List<SchoolPolicyDef> policies, out List<StudyManualDef> manuals, out List<ConsumableDef> consumables)
    {
        policies = new List<SchoolPolicyDef>();
        List<SchoolPolicyDef> availablePolicies = new List<SchoolPolicyDef>();
        foreach (var p in RoguelikeCatalog.Policies)
        {
            if (!HasPolicy(p.id)) availablePolicies.Add(p);
        }
        Shuffle(availablePolicies);
        for (int i = 0; i < Mathf.Min(3, availablePolicies.Count); i++) policies.Add(availablePolicies[i]);

        manuals = new List<StudyManualDef>();
        List<StudyManualDef> poolManuals = new List<StudyManualDef>(RoguelikeCatalog.Manuals);
        Shuffle(poolManuals);
        for (int i = 0; i < Mathf.Min(2, poolManuals.Count); i++) manuals.Add(poolManuals[i]);

        consumables = new List<ConsumableDef>();
        List<ConsumableDef> poolConsumables = new List<ConsumableDef>(RoguelikeCatalog.Consumables);
        Shuffle(poolConsumables);
        for (int i = 0; i < Mathf.Min(2, poolConsumables.Count); i++) consumables.Add(poolConsumables[i]);
    }

    public bool TryBuyPolicy(SchoolPolicyDef policy)
    {
        if (policy == null || Logic.Instance == null) return false;
        if (activePolicies.Count >= MaxPolicies || HasPolicy(policy.id)) return false;
        if (Logic.Instance.currentMoney < policy.price) return false;

        Logic.Instance.currentMoney -= policy.price;
        activePolicies.Add(policy);
        OnPoliciesChanged?.Invoke();
        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.15f);
        return true;
    }

    public void SellPolicy(SchoolPolicyDef policy)
    {
        if (policy == null || Logic.Instance == null) return;
        if (!activePolicies.Remove(policy)) return;

        Logic.Instance.currentMoney += policy.SellValue;
        OnPoliciesChanged?.Invoke();
        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Button_Press", gameObject);
    }

    public bool TryBuyManual(StudyManualDef manual)
    {
        if (manual == null || Logic.Instance == null) return false;
        if (Logic.Instance.currentMoney < manual.price) return false;

        Logic.Instance.currentMoney -= manual.price;
        if (!permanentBaseBonuses.ContainsKey(manual.targetPersonality))
            permanentBaseBonuses[manual.targetPersonality] = 0f;
        permanentBaseBonuses[manual.targetPersonality] += manual.baseBonus;

        if (!Mathf.Approximately(manual.stressMultBonus, 1f))
        {
            if (!permanentStressMults.ContainsKey(manual.targetPersonality))
                permanentStressMults[manual.targetPersonality] = 1f;
            permanentStressMults[manual.targetPersonality] *= manual.stressMultBonus;
        }

        OnPoliciesChanged?.Invoke();
        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.2f);
        return true;
    }

    public bool TryBuyConsumable(ConsumableDef item, out string feedback)
    {
        feedback = "";
        if (item == null || Logic.Instance == null) return false;
        if (Logic.Instance.currentMoney < item.price)
        {
            feedback = "Sin presupuesto suficiente.";
            return false;
        }

        switch (item.type)
        {
            case ConsumableType.DoubleCoffee:
                if (doubleCoffeeCharges >= MaxDoubleCoffeeCharges)
                {
                    feedback = "Ya tienes el máximo de cafés.";
                    return false;
                }
                Logic.Instance.currentMoney -= item.price;
                doubleCoffeeCharges++;
                OnConsumablesChanged?.Invoke();
                feedback = "¡+1 Café Doble listo para clase!";
                break;

            case ConsumableType.StressResetTea:
                Logic.Instance.currentMoney -= item.price;
                foreach (Student s in Logic.Instance.allStudents)
                {
                    if (s == null || s.currentState == StudentState.DroppedOut) continue;
                    s.pendingInheritedStress = Mathf.Max(0f, s.pendingInheritedStress - 35f);
                }
                feedback = "¡Estrés heredado reducido -35%!";
                break;

            case ConsumableType.VocationalSwitch:
                Student target = PickVocationalTarget();
                if (target == null)
                {
                    feedback = "No hay alumnos elegibles.";
                    return false;
                }
                StudentPersonalitySO newPersonality = PickNerdOrCoolPersonality();
                if (newPersonality == null)
                {
                    feedback = "Faltan SO de Nerd/Cool.";
                    return false;
                }
                Logic.Instance.currentMoney -= item.price;
                target.personalityData = newPersonality;
                feedback = $"¡{target.studentName} ahora es {newPersonality.personalityNameEs}!";
                break;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.25f);
        return true;
    }

    public bool TryRecruitStudent(StudentPersonalitySO personality)
    {
        if (!pendingBossRecruit || personality == null) return false;
        if (Logic.Instance == null || Logic.Instance.spawner == null) return false;

        Student added = Logic.Instance.spawner.SpawnSingleStudent(personality);
        if (added == null) return false;

        pendingBossRecruit = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject, 1.35f);
        return true;
    }

    private Student PickVocationalTarget()
    {
        if (Logic.Instance == null) return null;
        List<Student> candidates = new List<Student>();
        foreach (Student s in Logic.Instance.allStudents)
        {
            if (s == null || s.currentState == StudentState.DroppedOut || s.currentState == StudentState.Graduated) continue;
            if (s.personalityData != null &&
                s.personalityData.personalityType != StudentPersonality.Nerd &&
                s.personalityData.personalityType != StudentPersonality.Cool)
            {
                candidates.Add(s);
            }
        }
        if (candidates.Count == 0) return null;
        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }

    private StudentPersonalitySO PickNerdOrCoolPersonality()
    {
        if (Logic.Instance == null || Logic.Instance.spawner == null || Logic.Instance.spawner.availablePersonalities == null)
            return null;

        List<StudentPersonalitySO> options = new List<StudentPersonalitySO>();
        foreach (var p in Logic.Instance.spawner.availablePersonalities)
        {
            if (p != null && (p.personalityType == StudentPersonality.Nerd || p.personalityType == StudentPersonality.Cool))
                options.Add(p);
        }
        if (options.Count == 0) return null;
        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
}

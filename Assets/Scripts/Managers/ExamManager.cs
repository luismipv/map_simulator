using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public enum ExamPenaltyMode { PanicAttack, MoneyFine, Snowball }

public class ExamManager : MonoBehaviour
{
    public static ExamManager Instance { get; private set; }

    public static event Action OnExamPhaseStarted;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void EvaluateClass(List<Student> allStudents, LevelData currentLevel, int currentPartial, float currentQuota, int currentMoney, Action<int, bool> onExamFinished)
    {
        OnExamPhaseStarted?.Invoke();
        
        if (ToolManager.Instance != null) ToolManager.Instance.SetTeacherBusy(true);

        bool isRoguelike = Logic.Instance != null && Logic.Instance.IsRoguelikeActive;
        bool hasScholarship = RoguelikeManager.Instance != null && RoguelikeManager.Instance.HasPolicy(PolicyEffectId.ScholarshipBonus);
        bool isDepartmentalBoss = RoguelikeManager.Instance != null && RoguelikeManager.Instance.activeBossRule == BossRuleType.DepartmentalExam;

        int passedStudents = 0;
        int failedStudents = 0;
        int moneyEarnedThisRound = 0;
        int scholarshipCount = 0;
        List<StudentEvalData> studentsToAnimate = new List<StudentEvalData>();
        ExamPenaltyMode dominantMode = currentLevel.inheritedStressRatio > 0f ? ExamPenaltyMode.Snowball : ExamPenaltyMode.PanicAttack;

        for (int i = allStudents.Count - 1; i >= 0; i--)
        {
            Student s = allStudents[i];
            if (s == null || s.currentState == StudentState.DroppedOut) continue;

            float rawLearning = s.learningLevel;
            float currentStress = s.stressLevel;
            float effectiveLearning = rawLearning;
            bool isGraduatedThisRound = false;
            bool droppedOutThisRound = false;
            float extraPoints = 0f;

            // Política "Beca al Mérito": Nerds x1.4 en evaluación
            if (hasScholarship && s.personalityData != null && s.personalityData.personalityType == StudentPersonality.Nerd)
            {
                effectiveLearning *= 1.4f;
                scholarshipCount++;
            }
            
            ExamPenaltyMode modeApplied = currentLevel.inheritedStressRatio > 0f ? ExamPenaltyMode.Snowball : ExamPenaltyMode.PanicAttack;

            // ATAQUE DE PÁNICO Y MULTAS (reducción proporcional del 25%)
            if (currentStress >= 80f)
            {
                effectiveLearning *= 0.75f;
                modeApplied = ExamPenaltyMode.PanicAttack;
                dominantMode = ExamPenaltyMode.PanicAttack;
                
                if (currentLevel.enableMoneyFines) 
                {
                    moneyEarnedThisRound -= 25; 
                    modeApplied = ExamPenaltyMode.MoneyFine;
                    dominantMode = ExamPenaltyMode.MoneyFine;
                }
            }

            bool failedByBoss = isDepartmentalBoss && currentStress >= 80f;

            // EVALUACIÓN FINAL CONTRA DIFICULTAD DEL TEMARIO
            if (!failedByBoss && effectiveLearning >= currentQuota)
            {
                passedStudents++;
                moneyEarnedThisRound += currentLevel.moneyPerPass;
                if (hasScholarship) moneyEarnedThisRound += 35;

                if (effectiveLearning > currentQuota)
                {
                    extraPoints = effectiveLearning - currentQuota;
                    int extraBonus = Mathf.Min(50, Mathf.FloorToInt((extraPoints / Mathf.Max(1f, currentQuota)) * 25f));
                    moneyEarnedThisRound += extraBonus;
                }

                // En modo Roguelike NO destruimos/graduamos a los alumnos entre semestres
                if (!isRoguelike && currentPartial >= currentLevel.totalPartials)
                {
                    isGraduatedThisRound = true;
                    s.ChangeState(StudentState.Graduated);
                }
            }
            else
            {
                failedStudents++;
                s.failedPartialsCount++;

                if (s.failedPartialsCount >= 2)
                {
                    droppedOutThisRound = true;
                    s.ChangeState(StudentState.DroppedOut);
                }
            }

            // Estrés heredado (Snowball) para el siguiente parcial
            s.pendingInheritedStress = currentStress * currentLevel.inheritedStressRatio;

            studentsToAnimate.Add(new StudentEvalData {
                studentName = s.studentName,
                personalityType = s.personalityData != null ? s.personalityData.personalityType : StudentPersonality.Normal,
                rawLearning = rawLearning,
                finalLearning = effectiveLearning,
                rawStress = currentStress,
                extraPoints = extraPoints,
                penaltyMode = modeApplied,
                isGraduated = isGraduatedThisRound,
                isAtRisk = !droppedOutThisRound && s.IsAtRisk,
                droppedOutThisRound = droppedOutThisRound
            });

            s.isExamMode = true; 
        }

        string detailsLog = "";
        if (hasScholarship) detailsLog += $"Beca al Mérito: +${passedStudents * 35} ({scholarshipCount} Nerds x1.4)\n";
        if (isDepartmentalBoss) detailsLog += "Examen Departamental: estrés >= 80% reprueba directo.\n";
        if (isRoguelike && RoguelikeManager.Instance != null)
        {
            SemesterConfig sem = RunProgressData.GetSemester(RoguelikeManager.Instance.currentSemester);
            detailsLog += $"Semestre {sem.semesterNumber}: {sem.gradeName} • Parcial {RoguelikeManager.Instance.currentPartialInSemester}/3";
        }

        int finalMoney = Mathf.Max(0, currentMoney + moneyEarnedThisRound);
        int evaluatedTotal = passedStudents + failedStudents;
        bool classFailed = evaluatedTotal > 0 && failedStudents > passedStudents;

        StartCoroutine(ShowResultsWithDelay(passedStudents, failedStudents, moneyEarnedThisRound, finalMoney, dominantMode, detailsLog, studentsToAnimate, currentLevel, currentPartial, currentQuota, classFailed, onExamFinished));
    }

    private IEnumerator ShowResultsWithDelay(int passed, int failed, int moneyEarned, int totalMoney, ExamPenaltyMode mode, string detailsLog, List<StudentEvalData> evalData, LevelData level, int currentPartial, float quota, bool classFailed, Action<int, bool> onExamFinished)
    {
        float delayTime = 0.8f;
        yield return new WaitForSecondsRealtime(delayTime);
        
        UIManager.Instance.ShowExamResults(passed, failed, moneyEarned, totalMoney, mode, detailsLog, evalData, Mathf.RoundToInt(quota), classFailed);
        
        onExamFinished?.Invoke(totalMoney, classFailed);
    }
}

[System.Serializable]
public struct StudentEvalData
{
    public string studentName;
    public StudentPersonality personalityType;
    public float rawLearning;
    public float finalLearning;
    public float rawStress;
    public float extraPoints;
    public ExamPenaltyMode penaltyMode;
    public bool isGraduated;
    public bool isAtRisk;
    public bool droppedOutThisRound;
}

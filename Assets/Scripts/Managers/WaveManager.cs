using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum WaveThreatType
{
    GossipBackRow,
    HeatWave,
    SleepyWave,
    ExamPanicPulse
}

[System.Serializable]
public class ScheduledWave
{
    public float triggerTime;
    public WaveThreatType type;
    public string title;
    public string shortLabel;
    public string description;
    public float duration;
    public bool triggered;
    public bool telegraphed;
}

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    public static event Action<List<ScheduledWave>> OnWavesScheduled;
    public static event Action<string, bool, bool> OnWaveAlertUpdated;

    public List<ScheduledWave> scheduledWaves = new List<ScheduledWave>();

    private float elapsedClassTime = 0f;
    private float activeThreatBannerTimer = 0f;
    private string activeThreatBannerText = "";
    private int _lastAlertSecond = -1;
    private Coroutine activeHeatWaveCoroutine;
    private Coroutine activeSleepyWaveCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static WaveManager EnsureExists()
    {
        if (Instance != null) return Instance;
        WaveManager existing = FindAnyObjectByType<WaveManager>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject obj = new GameObject("WaveManager", typeof(WaveManager));
        return obj.GetComponent<WaveManager>();
    }

    private void OnEnable()
    {
        Logic.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        Logic.OnPhaseChanged -= HandlePhaseChanged;
        CleanupActiveThreats();
    }

    private void HandlePhaseChanged(PartialPhase phase)
    {
        switch (phase)
        {
            case PartialPhase.Preparation:
                CleanupActiveThreats();
                BuildWavesForCurrentPartial();
                break;

            case PartialPhase.InClass:
                if (scheduledWaves.Count == 0)
                    BuildWavesForCurrentPartial();
                elapsedClassTime = 0f;
                activeThreatBannerTimer = 0f;
                activeThreatBannerText = "";
                _lastAlertSecond = -1;
                PushNextWaveAlert(true);
                break;

            case PartialPhase.Evaluation:
            case PartialPhase.GameOver:
            case PartialPhase.Menu:
                CleanupActiveThreats();
                break;
        }
    }

    private void BuildWavesForCurrentPartial()
    {
        scheduledWaves.Clear();

        Logic logic = Logic.Instance;
        if (logic == null || logic.currentLevel == null) return;
        if (logic.currentLevel.isTutorialLevel) return;

        float totalTime = Mathf.Max(20f, logic.currentLevel.maxGlobalTimer);
        int partial = logic.currentPartial;

        WaveThreatType firstType = (partial % 2 == 1) ? WaveThreatType.GossipBackRow : WaveThreatType.SleepyWave;
        WaveThreatType secondType = (partial == 2) ? WaveThreatType.GossipBackRow : WaveThreatType.HeatWave;

        scheduledWaves.Add(CreateWave(totalTime * 0.22f, firstType));
        scheduledWaves.Add(CreateWave(totalTime * 0.52f, secondType));
        scheduledWaves.Add(CreateWave(totalTime * 0.80f, WaveThreatType.ExamPanicPulse));

        OnWavesScheduled?.Invoke(scheduledWaves);
    }

    private ScheduledWave CreateWave(float triggerTime, WaveThreatType type)
    {
        switch (type)
        {
            case WaveThreatType.GossipBackRow:
                return new ScheduledWave
                {
                    triggerTime = triggerTime,
                    type = type,
                    title = "Chisme Fila Trasera",
                    shortLabel = "Chisme",
                    description = "Distrae hasta 2 alumnos (prioriza flojos/fondo). Descanso protege.",
                    duration = 0f,
                    triggered = false,
                    telegraphed = false
                };
            case WaveThreatType.HeatWave:
                return new ScheduledWave
                {
                    triggerTime = triggerTime,
                    type = type,
                    title = "Sol en Ventanas (Izq.)",
                    shortLabel = "Sol Izq.",
                    description = "x1.55 estres solo en la columna junto a ventanas (5.5s). Descanso protege.",
                    duration = 5.5f,
                    triggered = false,
                    telegraphed = false
                };
            case WaveThreatType.SleepyWave:
                return new ScheduledWave
                {
                    triggerTime = triggerTime,
                    type = type,
                    title = "Hora de Sueno",
                    shortLabel = "Sueno",
                    description = "x0.6 aprendizaje por 5s. Descanso protege.",
                    duration = 5f,
                    triggered = false,
                    telegraphed = false
                };
            default:
                return new ScheduledWave
                {
                    triggerTime = triggerTime,
                    type = WaveThreatType.ExamPanicPulse,
                    title = "Panico Focalizado",
                    shortLabel = "Panico",
                    description = "+16 estres a los 2 mas tensos. Descanso bloquea, Cool reduce a +8.",
                    duration = 0f,
                    triggered = false,
                    telegraphed = false
                };
        }
    }

    private void Update()
    {
        Logic logic = Logic.Instance;
        if (logic == null || logic.currentPhase != PartialPhase.InClass) return;
        if (logic.currentLevel != null && logic.currentLevel.isTutorialLevel) return;

        elapsedClassTime += Time.deltaTime;

        if (activeThreatBannerTimer > 0f)
        {
            activeThreatBannerTimer -= Time.deltaTime;
        }

        // Telegraph (4s antes) y disparo de oleadas
        for (int i = 0; i < scheduledWaves.Count; i++)
        {
            ScheduledWave w = scheduledWaves[i];
            if (!w.triggered)
            {
                float timeUntil = w.triggerTime - elapsedClassTime;
                if (w.type == WaveThreatType.ExamPanicPulse && !w.telegraphed && timeUntil <= 4.0f && timeUntil > 0.2f)
                {
                    w.telegraphed = true;
                    TelegraphExamPanic(logic.allStudents);
                }

                if (elapsedClassTime >= w.triggerTime)
                {
                    w.triggered = true;
                    ExecuteWave(w, logic.currentPartial);
                }
            }
        }

        PushNextWaveAlert(false);
    }

    private void PushNextWaveAlert(bool force)
    {
        if (activeThreatBannerTimer > 0f && !string.IsNullOrEmpty(activeThreatBannerText))
        {
            int secLeft = Mathf.CeilToInt(activeThreatBannerTimer);
            if (force || secLeft != _lastAlertSecond)
            {
                _lastAlertSecond = secLeft;
                OnWaveAlertUpdated?.Invoke($"{activeThreatBannerText} ({secLeft}s)", true, true);
            }
            return;
        }

        ScheduledWave next = null;
        for (int i = 0; i < scheduledWaves.Count; i++)
        {
            if (!scheduledWaves[i].triggered)
            {
                next = scheduledWaves[i];
                break;
            }
        }

        if (next == null)
        {
            if (force || _lastAlertSecond != -999)
            {
                _lastAlertSecond = -999;
                OnWaveAlertUpdated?.Invoke("RECTA FINAL! Empuja combos de Flow", false, false);
            }
            return;
        }

        int secsUntil = Mathf.Max(0, Mathf.CeilToInt(next.triggerTime - elapsedClassTime));
        if (force || secsUntil != _lastAlertSecond)
        {
            _lastAlertSecond = secsUntil;
            bool urgent = secsUntil <= 4;
            string prefix = urgent ? "ATENCION en " : "Proxima en ";
            OnWaveAlertUpdated?.Invoke($"{prefix}{secsUntil}s: {next.title}", urgent, false);
        }
    }

    private void ExecuteWave(ScheduledWave wave, int partial)
    {
        Logic logic = Logic.Instance;
        if (logic == null) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent("UI_Stamp_Play", gameObject);
        }

        switch (wave.type)
        {
            case WaveThreatType.GossipBackRow:
                TriggerGossipWave(logic.allStudents);
                activeThreatBannerText = "CHISME EN FILA TRASERA!";
                activeThreatBannerTimer = 2.5f;
                break;

            case WaveThreatType.HeatWave:
                if (activeHeatWaveCoroutine != null) StopCoroutine(activeHeatWaveCoroutine);
                activeHeatWaveCoroutine = StartCoroutine(HeatWaveRoutine(logic.allStudents, wave.duration, partial));
                break;

            case WaveThreatType.SleepyWave:
                if (activeSleepyWaveCoroutine != null) StopCoroutine(activeSleepyWaveCoroutine);
                activeSleepyWaveCoroutine = StartCoroutine(SleepyWaveRoutine(logic.allStudents, wave.duration));
                activeThreatBannerText = "HORA DE SUENO! x0.6 aprender";
                activeThreatBannerTimer = wave.duration;
                break;

            case WaveThreatType.ExamPanicPulse:
                TriggerExamPanicPulse(logic.allStudents, partial);
                activeThreatBannerText = "PANICO FOCALIZADO!";
                activeThreatBannerTimer = 2.5f;
                break;
        }

        _lastAlertSecond = -1;
        PushNextWaveAlert(true);
    }

    private bool HasCoolNeighbor(Student s)
    {
        if (s == null || SpatialManager.Instance == null) return false;
        if (!SpatialManager.Instance.neighborGraph.TryGetValue(s, out List<Student> neighbors)) return false;

        foreach (Student n in neighbors)
        {
            if (n != null && n.personalityData != null && n.personalityData.personalityType == StudentPersonality.Cool)
                return true;
        }
        return false;
    }

    private void TelegraphExamPanic(List<Student> students)
    {
        List<Student> candidates = new List<Student>();
        foreach (Student s in students)
        {
            if (s == null) continue;
            if (s.currentState == StudentState.Working ||
                s.currentState == StudentState.Flow ||
                s.currentState == StudentState.Distracted)
            {
                candidates.Add(s);
            }
        }

        candidates.Sort((a, b) => b.stressLevel.CompareTo(a.stressLevel));
        int count = Mathf.Min(2, candidates.Count);
        for (int i = 0; i < count; i++)
        {
            Student s = candidates[i];
            s.ShowBubble("Me voy a estresar!", Color.red);
            s.ShowFloatingText("ALERTA PANICO 4s! [STRESS]", new Color(1f, 0.45f, 0.1f));
        }
    }

    private void TriggerGossipWave(List<Student> students)
    {
        List<Student> candidates = new List<Student>();
        foreach (Student s in students)
        {
            if (s != null && (s.currentState == StudentState.Working || s.currentState == StudentState.Flow))
                candidates.Add(s);
        }

        // Priorizar personalidad Slacker, luego fila trasera (menor Z), luego menor estrés
        candidates.Sort((a, b) =>
        {
            bool aSlacker = a.personalityData != null && a.personalityData.personalityType == StudentPersonality.Slacker;
            bool bSlacker = b.personalityData != null && b.personalityData.personalityType == StudentPersonality.Slacker;
            if (aSlacker != bSlacker) return aSlacker ? -1 : 1;

            int zCmp = a.transform.position.z.CompareTo(b.transform.position.z);
            return zCmp != 0 ? zCmp : a.stressLevel.CompareTo(b.stressLevel);
        });

        bool isPhoneCraze = RoguelikeManager.Instance != null && RoguelikeManager.Instance.activeBossRule == BossRuleType.PhoneCraze;
        int maxTargets = isPhoneCraze ? 3 : 2;
        int count = Mathf.Min(maxTargets, candidates.Count);
        for (int i = 0; i < count; i++)
        {
            Student s = candidates[i];
            s.ChangeState(StudentState.Distracted);
            s.ShowBubble("Mira este TikTok!", Color.orange);
            s.ShowFloatingText("Distraido!", Color.orange);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PostEvent("Student_Distracted", s.gameObject);
        }
    }

    private float ComputeMinClassroomX(List<Student> students)
    {
        float minX = float.MaxValue;

        Seat[] allSeats = FindObjectsByType<Seat>(FindObjectsSortMode.None);
        if (allSeats != null && allSeats.Length > 0)
        {
            for (int i = 0; i < allSeats.Length; i++)
            {
                if (allSeats[i] != null && allSeats[i].transform.position.x < minX)
                    minX = allSeats[i].transform.position.x;
            }
        }

        if (minX == float.MaxValue && students != null)
        {
            for (int i = 0; i < students.Count; i++)
            {
                if (students[i] != null && students[i].transform.position.x < minX)
                    minX = students[i].transform.position.x;
            }
        }

        return minX == float.MaxValue ? 0f : minX;
    }

    private IEnumerator HeatWaveRoutine(List<Student> students, float duration, int partial)
    {
        float minSeatX = ComputeMinClassroomX(students);
        float windowZoneMaxX = minSeatX + 4.5f;

        List<Student> affected = new List<Student>();
        int affectedCount = 0;

        foreach (Student s in students)
        {
            if (s == null ||
                s.currentState == StudentState.DroppedOut ||
                s.currentState == StudentState.Graduated ||
                s.currentState == StudentState.Finished)
                continue;

            if (s.transform.position.x > windowZoneMaxX) continue;

            if (s.currentState == StudentState.Resting)
            {
                s.ShowFloatingText("Protegido! [SHIELD]", new Color(0.22f, 0.74f, 0.97f));
                continue;
            }

            float mult = HasCoolNeighbor(s) ? 1.25f : (partial >= 3 ? 1.75f : 1.55f);
            s.AddStressModifier(ModifierID.WaveThreat, mult);
            affected.Add(s);
            affectedCount++;
            s.ShowFloatingText($"Sol Ventana! x{mult:F1} [STRESS]", new Color(1f, 0.42f, 0.16f));
        }

        if (affectedCount == 0)
        {
            activeThreatBannerText = "SOL EN VENTANAS: NADIE AFECTADO!";
            activeThreatBannerTimer = 3.0f;
            _lastAlertSecond = -1;
            PushNextWaveAlert(true);
            activeHeatWaveCoroutine = null;
            yield break;
        }

        activeThreatBannerText = "SOL EN VENTANAS (COL. IZQ.)!";
        activeThreatBannerTimer = duration;
        _lastAlertSecond = -1;
        PushNextWaveAlert(true);

        yield return new WaitForSeconds(duration);

        foreach (Student s in affected)
        {
            if (s != null) s.RemoveStressModifier(ModifierID.WaveThreat);
        }
        activeHeatWaveCoroutine = null;
    }

    private IEnumerator SleepyWaveRoutine(List<Student> students, float duration)
    {
        List<Student> affected = new List<Student>();
        foreach (Student s in students)
        {
            if (s == null ||
                s.currentState == StudentState.DroppedOut ||
                s.currentState == StudentState.Graduated ||
                s.currentState == StudentState.Finished)
                continue;

            if (s.currentState == StudentState.Resting)
            {
                s.ShowFloatingText("Protegido! [SHIELD]", new Color(0.22f, 0.74f, 0.97f));
                continue;
            }

            s.AddLearningModifier(ModifierID.WaveThreat, 0.6f);
            affected.Add(s);
            if (s.currentState == StudentState.Working && s.stressLevel < 30f)
            {
                s.ChangeState(StudentState.Distracted);
                s.ShowBubble("Que sueno...", Color.orange);
            }
            else
            {
                s.ShowFloatingText("Sueno x0.6", Color.yellow);
            }
        }

        yield return new WaitForSeconds(duration);

        foreach (Student s in affected)
        {
            if (s != null) s.RemoveLearningModifier(ModifierID.WaveThreat);
        }
        activeSleepyWaveCoroutine = null;
    }

    private void TriggerExamPanicPulse(List<Student> students, int partial)
    {
        List<Student> active = new List<Student>();
        foreach (Student s in students)
        {
            if (s == null ||
                s.currentState == StudentState.DroppedOut ||
                s.currentState == StudentState.Graduated ||
                s.currentState == StudentState.Finished)
                continue;
            active.Add(s);
        }

        active.Sort((a, b) => b.stressLevel.CompareTo(a.stressLevel));
        int count = Mathf.Min(2, active.Count);
        float baseStressHit = partial >= 3 ? 20f : 16f;

        for (int i = 0; i < count; i++)
        {
            Student s = active[i];
            if (s.currentState == StudentState.Resting)
            {
                s.ShowBubble("Respirando... bloqueado!", new Color(0.22f, 0.74f, 0.97f));
                s.ShowFloatingText("Bloqueado! [SHIELD]", new Color(0.22f, 0.74f, 0.97f));
                continue;
            }

            float hit = HasCoolNeighbor(s) ? 8f : baseStressHit;
            s.ModifyStressInstant(hit);
            s.ShowBubble(hit <= 8f ? "Tranquilo!" : "Que nervios!!", hit <= 8f ? new Color(0.22f, 0.74f, 0.97f) : Color.red);
        }
    }

    private void CleanupActiveThreats()
    {
        if (activeHeatWaveCoroutine != null)
        {
            StopCoroutine(activeHeatWaveCoroutine);
            activeHeatWaveCoroutine = null;
        }
        if (activeSleepyWaveCoroutine != null)
        {
            StopCoroutine(activeSleepyWaveCoroutine);
            activeSleepyWaveCoroutine = null;
        }
        activeThreatBannerTimer = 0f;
        activeThreatBannerText = "";

        if (Logic.Instance != null && Logic.Instance.allStudents != null)
        {
            foreach (Student s in Logic.Instance.allStudents)
            {
                if (s == null) continue;
                s.RemoveStressModifier(ModifierID.WaveThreat);
                s.RemoveLearningModifier(ModifierID.WaveThreat);
            }
        }
    }
}

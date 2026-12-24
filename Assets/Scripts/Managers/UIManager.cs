using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Menú de Inicio")]
    public GameObject startMenuPanel;
    public TextMeshProUGUI studentSelectionText;

    [Header("Métricas Globales")]
    public Slider averageStressSlider;
    public TextMeshProUGUI averageStressText;
    public Slider averageLearningSlider;
    public TextMeshProUGUI averageLearningText;
    
    [Header("Flujo del Juego")]
    public Slider timerSlider;
    public TextMeshProUGUI timerText;
    public GameObject timerContainer;
    public TextMeshProUGUI dropoutsText;
    public GameObject busyIndicatorUI;

    [Header("Inspector de Alumnos")]
    public StudentInspectorUI studentInspectorPanel;

    [Header("Evaluación Individual (Animada)")]
    // NUEVA REFERENCIA: Aquí conectaremos el script que armamos hoy
    public EvaluationScreenManager evaluationScreen; 

    [Header("Pantalla de Resultados de Examen (Resumen Final)")]
    public GameObject examResultsPanel;
    public TextMeshProUGUI examResultsText;
    public TextMeshProUGUI detailedResultsText;

    [Header("Pantalla Final")]
    public GameObject endGamePanel;
    public GameObject gameplayContainer;
    public TextMeshProUGUI resultTitleText;
    public TextMeshProUGUI statsText;

    [Header("Exámenes Parciales")]
    public GameObject partialExamWarningUI;
    public TextMeshProUGUI nextExamText;
    public CanvasGroup tensionVignette;

    private void Awake()
    {
        if (Instance != null && Instance != this) 
        {
            Destroy(gameObject); // FIX: Ahora destruye el GameObject completo
        }
        else 
        {
            Instance = this;
        }
    }

    private void Start()
    {
        TacticalHUD.EnsureExists(null);
        ShopUI.EnsureExists();
        BoletaEscolarUI.EnsureExists();
    }

    // ==========================================
    // --- MÉTODOS PARA ACTUALIZAR LA PANTALLA ---
    // ==========================================

    public void UpdateMetrics(float stress, float learning)
    {
        if (averageStressText != null) averageStressText.text = $"Estrés General: {Mathf.RoundToInt(stress)}/100";
        if (averageStressSlider != null) averageStressSlider.value = stress / 100f; 

        if (averageLearningText != null) averageLearningText.text = $"Aprendizaje General: {Mathf.RoundToInt(learning)}/100";
        if (averageLearningSlider != null) averageLearningSlider.value = learning / 100f; 
    }

    public void UpdateTimer(float currentTime, float maxTime)
    {
        float clamped = Mathf.Max(0f, currentTime);
        if (timerText != null) 
        {
            int minutes = Mathf.FloorToInt(clamped / 60f);
            int seconds = Mathf.FloorToInt(clamped % 60f);
            timerText.text = $"{minutes:D2}:{seconds:D2}";
        }
        if (timerSlider != null) timerSlider.value = maxTime > 0.01f ? Mathf.Clamp01(clamped / maxTime) : 0f; 
   
    }

    public void UpdateDropouts(int currentDropouts, int maxDropouts)
    {
        if (dropoutsText != null) dropoutsText.text = $"Bajas: {currentDropouts} / {maxDropouts}";
    }

    public void SetTeacherBusy(bool isBusy)
    {
        if (busyIndicatorUI != null) busyIndicatorUI.SetActive(isBusy);
    }

    public void UpdateExamUI(float timer, float timeToFade, float maxAlpha)
    {
        float clamped = Mathf.Max(0f, timer);
        if (nextExamText != null) 
        {
            nextExamText.gameObject.SetActive(true); 
            nextExamText.text = $"Siguiente Parcial: {Mathf.RoundToInt(clamped)}s";
        }
            
        if (tensionVignette != null)
        {
            if (clamped <= timeToFade)
            {
                float fadePercentage = 1f - (clamped / Mathf.Max(0.01f, timeToFade));
                tensionVignette.alpha = fadePercentage * maxAlpha; 
            }
            else
            {
                tensionVignette.alpha = 0f; 
            }
        }
    }

    public void UpdateStudentCountText(int count)
    {
        if(studentSelectionText != null)
        {
             studentSelectionText.text = $"Alumnos matriculados: {count}";
        }
    }

    public void ShowExamResults(int passed, int failed, int moneyEarned, int totalMoney, ExamPenaltyMode mode, string detailsLog)
    {
        if (gameplayContainer != null) gameplayContainer.SetActive(false);
        if (nextExamText != null) nextExamText.gameObject.SetActive(false);
        if (tensionVignette != null) tensionVignette.alpha = 0f;
        if (partialExamWarningUI != null) partialExamWarningUI.SetActive(false);

        if (examResultsPanel != null) examResultsPanel.SetActive(true);

        string modeDescription = "";
        switch (mode)
        {
            case ExamPenaltyMode.PanicAttack: modeDescription = "Penalización: Bloqueos Mentales"; break;
            case ExamPenaltyMode.MoneyFine: modeDescription = "Penalización: Multas por Estrés"; break;
            case ExamPenaltyMode.Snowball: modeDescription = "Penalización: Estrés Heredado"; break;
        }

        if (examResultsText != null)
        {
            examResultsText.text = $"<b>RESULTADOS DEL PARCIAL</b>\n" +
                                   $"<i>{modeDescription}</i>\n\n" +
                                   $"<color=#1F7A4D>Aprobados: {passed}</color>\n" +
                                   $"<color=#B8333A>Reprobados: {failed}</color>\n\n" +
                                   $"Bono Generado: ${moneyEarned}\n" +
                                   $"Presupuesto Total: ${totalMoney}";
        }

        if (detailedResultsText != null)
        {
            detailedResultsText.text = detailsLog;
        }
    }

    public void ShowExamResults(int passed, int failed, int moneyEarned, int totalMoney, ExamPenaltyMode mode, string detailsLog, List<StudentEvalData> evalData, int passingQuota, bool classFailed)
    {
        if (gameplayContainer != null) gameplayContainer.SetActive(false);
        if (nextExamText != null) nextExamText.gameObject.SetActive(false);
        if (tensionVignette != null) tensionVignette.alpha = 0f;
        if (partialExamWarningUI != null) partialExamWarningUI.SetActive(false);
        if (examResultsPanel != null) examResultsPanel.SetActive(false);

        BoletaEscolarUI.EnsureExists().Show(passed, failed, moneyEarned, totalMoney, mode, detailsLog, evalData, passingQuota, classFailed);
    }

    public void ShowEndScreen(bool isFired, bool perfectSemester, int grads, int dropouts, int maxDropouts, int totalStudents)
    {
        if (gameplayContainer != null) gameplayContainer.SetActive(false);
        if (examResultsPanel != null ) examResultsPanel.SetActive(false);
        
        if (endGamePanel != null) endGamePanel.SetActive(true);

        if (isFired)
        {
            if (resultTitleText != null) resultTitleText.text = "<color=#B8333A>¡DESPEDIDO!</color>";
            if (statsText != null) statsText.text = $"El sindicato te reportó.\n\nGraduados: {grads}\nBajas: {dropouts} / {maxDropouts}";
        }
        else if (perfectSemester)
        {
            if (resultTitleText != null) resultTitleText.text = "<color=#1F7A4D>¡SEMESTRE PERFECTO!</color>";
            if (statsText != null) statsText.text = "¡Increíble! Todos tus alumnos aprobaron con honores.\nTus superiores están orgullosos.";
        }
        else
        {
            if (resultTitleText != null) resultTitleText.text = "<color=#B85C14>¡SEMESTRE CONCLUIDO!</color>";
            if (statsText != null) statsText.text = $"Lograste terminar el año escolar.\n\nGraduados: {grads} / {totalStudents}\nBajas: {dropouts}";
        }
    }
}
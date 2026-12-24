using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class StudentResultRow : MonoBehaviour
{
    [Header("Textos de la Fila")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI learningText;
    public TextMeshProUGUI stressText;
    public TextMeshProUGUI penaltyText;
    public TextMeshProUGUI verdictText;

    [Header("Barras Visuales (Efecto Bloodborne)")]
    public Slider learningSlider;
    public Slider stressSlider;

    [Header("Ritmo")]
    public float countSpeed = 0.02f;

    public void Animate(StudentEvalData data, int passingQuota)
    {
        StartCoroutine(RunAnimationFlow(data, passingQuota));
    }

    private IEnumerator RunAnimationFlow(StudentEvalData data, int passingQuota)
    {
        float safeQuota = Mathf.Max(1, passingQuota);

        if (nameText != null) nameText.text = data.studentName;
        if (learningText != null) { learningText.color = Color.white; learningText.text = "0"; }
        if (stressText != null) stressText.text = "";
        if (penaltyText != null) penaltyText.text = "";
        if (verdictText != null) verdictText.text = "";
        
        if (learningSlider != null) learningSlider.value = 0f;
        if (stressSlider != null) stressSlider.value = 0f;

        yield return new WaitForSecondsRealtime(Random.Range(0f, 0.2f));

        int currentLearning = 0;
        int targetLearning = Mathf.RoundToInt(data.rawLearning);
        int finalScore = Mathf.RoundToInt(data.finalLearning > 0f || data.rawStress >= 80f ? data.finalLearning : data.rawLearning);
        int step = Mathf.Max(1, targetLearning / 35);

        // 2. SUBIDA DE PUNTOS (escalada contra passingQuota)
        while (currentLearning < targetLearning)
        {
            currentLearning = Mathf.Min(targetLearning, currentLearning + step);
            if (learningText != null) learningText.text = currentLearning.ToString();
            
            float normalized = Mathf.Clamp01(currentLearning / safeQuota);
            if (learningSlider != null) learningSlider.value = normalized;
            if (stressSlider != null) stressSlider.value = normalized;
            
            yield return new WaitForSecondsRealtime(countSpeed);
        }

        yield return new WaitForSecondsRealtime(0.35f);

        // 3. ESTRÉS Y PENALIZACIÓN
        if (stressText != null) stressText.text = $" Estrés: {Mathf.RoundToInt(data.rawStress)}%";
        
        if (data.rawStress >= 80f)
        {
            if (stressText != null) stressText.color = Color.red;

            if (data.penaltyMode == ExamPenaltyMode.PanicAttack)
            {
                int loss = Mathf.Max(0, targetLearning - finalScore);
                if (penaltyText != null)
                {
                    penaltyText.color = Color.red;
                    penaltyText.text = $"Pánico: -{loss} pts";
                }
                
                yield return new WaitForSecondsRealtime(0.35f);

                if (learningText != null) learningText.color = Color.red; 
                if (learningSlider != null) learningSlider.value = Mathf.Clamp01(finalScore / safeQuota);
                
                yield return new WaitForSecondsRealtime(0.2f);

                int downStep = Mathf.Max(1, loss / 20);
                while (currentLearning > finalScore)
                {
                    currentLearning = Mathf.Max(finalScore, currentLearning - downStep);
                    if (learningText != null) learningText.text = currentLearning.ToString();
                    if (stressSlider != null) stressSlider.value = Mathf.Clamp01(currentLearning / safeQuota);
                    
                    yield return new WaitForSecondsRealtime(countSpeed);
                }
            }
            else if (data.penaltyMode == ExamPenaltyMode.MoneyFine)
            {
                if (stressText != null) stressText.color = new Color(1f, 0.5f, 0f);
                if (penaltyText != null)
                {
                    penaltyText.color = new Color(1f, 0.5f, 0f);
                    penaltyText.text = "Multa al Mtro.";
                }
            }
        }
        else
        {
            if (stressText != null) stressText.color = Color.green;
            if (data.penaltyMode == ExamPenaltyMode.Snowball && data.rawStress > 5f && penaltyText != null)
            {
                penaltyText.color = new Color(1f, 0.75f, 0.3f);
                penaltyText.text = "Estrés heredado";
            }
        }

        yield return new WaitForSecondsRealtime(0.3f);

        // 4. VEREDICTO
        if (verdictText != null)
        {
            if (data.isGraduated)
            {
                verdictText.color = Color.yellow;
                verdictText.text = "¡GRADUADO!";
            }
            else if (data.droppedOutThisRound)
            {
                verdictText.color = Color.red;
                verdictText.text = "BAJA";
            }
            else if (finalScore >= passingQuota)
            {
                verdictText.color = Color.green;
                verdictText.text = data.extraPoints >= 1f
                    ? $"APROBADO (+{Mathf.FloorToInt(data.extraPoints)})"
                    : "APROBADO";
            }
            else
            {
                verdictText.color = new Color(1f, 0.4f, 0.2f);
                verdictText.text = data.isAtRisk ? "EN RIESGO" : "REPROBADO";
            }
        }
    }
}

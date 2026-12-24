using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "Tool_Tutoring", menuName = "TeacherTools/Tool_Tutoring")]
public class ToolTutoring : TeacherTool
{
    [Header("Impacto Base de Asesoría")]
    public float baseLearningBoost = 4f;
    public float baseStressRelief = -2f;
    public float buffDuration = 5f;
    [Tooltip("Segundos que el profesor queda ocupado al usar Asesoría normal. Si resuelve una duda del 50%, es instantáneo (0s).")]
    public float teacherBusyDuration = 1.2f;

    public override bool CanApplyTo(Student target, Logic gameLogic)
    {
        if (!base.CanApplyTo(target, gameLogic)) return false;
        if (target.currentState == StudentState.Resting)
        {
            target.ShowBubble("Déjeme descansar profe...", Color.red);
            return false;
        }
        return true;
    }

    public override void ApplyToolEffect(Student target, Logic gameLogic)
    {
        if (!CanApplyTo(target, gameLogic)) return;
            
        gameLogic.StartCoroutine(PrivateTutoringRoutine(target, gameLogic, this));
    }

    private IEnumerator PrivateTutoringRoutine(Student student, Logic gameLogic, TeacherTool toolReference)
    {
        bool resolvedQuestion = student != null && student.hasActiveQuestion;
        bool teacherLocked = false;

        // Opción B: instantáneo (0s) si resuelve una duda del 50%; si no, bloqueo corto (1.2s)
        if (!resolvedQuestion && teacherBusyDuration > 0f)
        {
            if (ToolManager.Instance != null) ToolManager.Instance.isTeacherBusy = true;
            if (UIManager.Instance != null) UIManager.Instance.SetTeacherBusy(true);
            teacherLocked = true;
        }

        ToolReaction reaction = student.personalityData != null
            ? student.personalityData.GetReactionForTool(toolReference)
            : new ToolReaction { tool = toolReference, learningMod = 1f, stressMod = 1f, successChance = 100f };
        float effectiveness = student.personalityData != null ? student.personalityData.toolEffectivenessMod : 1f;
        float finalLearningBoost = baseLearningBoost * reaction.learningMod * effectiveness;
        float finalStressRelief = baseStressRelief * reaction.stressMod;
        if (finalStressRelief < 0f) finalStressRelief *= effectiveness;

        if (resolvedQuestion)
        {
            student.ResolveQuestionWithTool(energyCost, toolName);
            finalLearningBoost *= 1.5f;
        }

        student.AddLearningModifier(ModifierID.Tool_Tutoring, Mathf.Max(0.1f, finalLearningBoost));
        student.AddStressModifier(ModifierID.Tool_Tutoring, Mathf.Clamp(Mathf.Abs(finalStressRelief) > 0f ? 0.5f : 1f, 0.2f, 2f));
        student.ChangeState(StudentState.Working);

        float timer = 0f;
        while (timer < buffDuration)
        {
            if (Logic.Instance != null && Logic.Instance.currentPhase != PartialPhase.InClass)
            {
                break;
            }
            if (student == null || student.currentState == StudentState.Graduated || student.currentState == StudentState.DroppedOut)
            {
                break;
            }

            if (teacherLocked && timer >= teacherBusyDuration)
            {
                if (ToolManager.Instance != null) ToolManager.Instance.isTeacherBusy = false;
                if (UIManager.Instance != null) UIManager.Instance.SetTeacherBusy(false);
                teacherLocked = false;
            }

            timer += Time.deltaTime;
            yield return null;
        }

        // ¡LIMPIEZA SEGURA!
        if (student != null && student.currentState != StudentState.Graduated && student.currentState != StudentState.DroppedOut)
        {
            student.RemoveLearningModifier(ModifierID.Tool_Tutoring);
            student.RemoveStressModifier(ModifierID.Tool_Tutoring);
        }

        if (teacherLocked)
        {
            if (ToolManager.Instance != null) ToolManager.Instance.isTeacherBusy = false;
            if (UIManager.Instance != null) UIManager.Instance.SetTeacherBusy(false);
        }
    }
}
using UnityEngine;

[CreateAssetMenu(fileName = "Tool_Homework", menuName = "TeacherTools/Tool_Homework")]
public class ToolHomework : TeacherTool
{
    public override bool CanApplyTo(Student target, Logic gameLogic)
    {
        if (!base.CanApplyTo(target, gameLogic)) return false;
        if (target.currentState == StudentState.Resting)
        {
            target.ShowBubble("Estoy descansando 😴", Color.cyan);
            return false;
        }
        return true;
    }

    public override void ApplyToolEffect(Student target, Logic gameLogic)
    {
        if (!CanApplyTo(target, gameLogic)) return;

        if (!gameLogic.homeworkStreak.ContainsKey(target)) 
        {
            gameLogic.homeworkStreak[target] = 0;
        }

        int streak = gameLogic.homeworkStreak[target];

        ToolReaction reaction = target.personalityData.GetReactionForTool(this);
        float effectiveness = target.personalityData != null ? target.personalityData.toolEffectivenessMod : 1f;

        float learningMultiplier = Mathf.Max(0.25f, 1f - (streak * 0.25f));
        float stressMultiplier = 1f + (streak * 0.5f);

        bool wasBlocked = target.hasActiveQuestion;
        float finalLearning = 12f * learningMultiplier * reaction.learningMod * effectiveness;
        float finalStress = 20f * stressMultiplier * reaction.stressMod;

        if (wasBlocked)
        {
            target.ResolveQuestionWithTool(energyCost, toolName);
            finalLearning *= 2f;
            finalStress *= 0.5f;
        }

        target.ModifyBothStatsInstant(finalStress, finalLearning);
        gameLogic.homeworkStreak[target]++; 
    }
}
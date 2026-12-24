using UnityEngine;

[CreateAssetMenu(fileName = "Tool_Relax", menuName = "TeacherTools/Tool_Relax")]
public class ToolRelax : TeacherTool
{
    [Header("Impacto Inmediato")]
    public float baseInstantStressRelief = -15f; // Alivio inmediato al aplicar Descanso (negativo baja el estrés)

    public override bool CanApplyTo(Student target, Logic gameLogic)
    {
        if (!base.CanApplyTo(target, gameLogic)) return false;
        if (target.currentState == StudentState.Resting)
        {
            target.ShowBubble("Ya estoy descansando", Color.cyan);
            return false;
        }
        if (target.currentRestCooldown > 0f)
        {
            target.ShowBubble($"Descansé hace poco ({Mathf.CeilToInt(target.currentRestCooldown)}s)", Color.yellow);
            return false;
        }
        return true;
    }

    public override void ApplyToolEffect(Student target, Logic gameLogic)
    {
        if (!CanApplyTo(target, gameLogic)) return;

        ToolReaction reaction = target.personalityData.GetReactionForTool(this);
        float effectiveness = target.personalityData != null ? target.personalityData.toolEffectivenessMod : 1f;
        float finalInstantStress = baseInstantStressRelief * reaction.stressMod;
        if (finalInstantStress < 0f) finalInstantStress *= effectiveness;
        
        if (finalInstantStress != 0f)
        {
            target.ModifyStressInstant(finalInstantStress);
        }

        target.ChangeState(StudentState.Resting);

        if (gameLogic.homeworkStreak.ContainsKey(target))
        {
            gameLogic.homeworkStreak[target] = 0;
        }
    }
}
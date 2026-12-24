using UnityEngine;

public abstract class TeacherTool : ScriptableObject
{
    public string toolName;
    [TextArea(2, 5)]public string toolDescription;
    public Sprite toolIcon;
    [Header("Costo de Energía (A1)")]
    public int energyCost = 1;

    public virtual bool CanApplyTo(Student student, Logic gameLogic)
    {
        return student != null && student.currentState != StudentState.DroppedOut && student.currentState != StudentState.Graduated;
    }

    public abstract void ApplyToolEffect(Student student, Logic gamelogic);
    
}

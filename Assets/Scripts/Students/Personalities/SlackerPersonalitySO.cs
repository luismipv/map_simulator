using UnityEngine;

// Fíjate en el menú: lo ponemos en una subcarpeta para tener orden
[CreateAssetMenu(fileName = "SlackerPersonality", menuName = "Scriptable Objects/Personalities/Slacker")]
public class SlackerPersonalitySO : StudentPersonalitySO 
{
    // Usamos 'override' para inyectar su lógica única de distracción y pánico
    public override void EvaluateSpecialBehaviors(Student student, bool distractionsEnabled)
    {
        if (student.currentState == StudentState.Working)
        {
            // 1. Se distrae si está muy relajado (< 30%) y el nivel lo permite
            if (student.stressLevel < 30f && distractionsEnabled)
            {
                if (Random.value < 0.08f * Time.deltaTime)
                {
                    student.ChangeState(StudentState.Distracted);
                    student.ShowBubble("Un descansito...", Color.orange);
                }
                student.RemoveLearningModifier(ModifierID.Panico);
            }
            // 2. Pánico Productivo si se estresa mucho (>= 75%)
            else if (student.stressLevel >= 75f)
            {
                student.AddLearningModifier(ModifierID.Panico, 2.5f);
            }
            // 3. Limpieza
            else
            {
                student.RemoveLearningModifier(ModifierID.Panico);
            }
        }
    }
}
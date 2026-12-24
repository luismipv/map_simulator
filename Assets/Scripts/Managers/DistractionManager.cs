using UnityEngine;
using System.Collections.Generic;

public class DistractionManager : MonoBehaviour
{
    public static DistractionManager Instance { get; private set; }

    [Header("Sistema de Distracción Espacial")]
    public float contagionRadius = 5f; // <-- ¡Te lo ajusté a 5f, 250f era gigante para 3D!

    private Logic gameLogic;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    private void Start()
    {
        gameLogic = Logic.Instance != null ? Logic.Instance : Object.FindAnyObjectByType<Logic>();
    }

    public void TryInfectStudent(Student source)
    {
        if (gameLogic == null || gameLogic.allStudents.Count == 0) return;

        List<Student> infectable = new List<Student>();
        
        float effectiveRadius = contagionRadius;
        if (RoguelikeManager.Instance != null && RoguelikeManager.Instance.activeBossRule == BossRuleType.PhoneCraze)
        {
            effectiveRadius *= 2f;
        }
        
        foreach (Student s in gameLogic.allStudents)
        {
            if (s != source && (s.currentState == StudentState.Working || s.currentState == StudentState.Resting))
            {
                Vector3 posSource = new Vector3(source.transform.position.x, 0, source.transform.position.z);
                Vector3 posS = new Vector3(s.transform.position.x, 0, s.transform.position.z);
                
                float distance = Vector3.Distance(posSource, posS);
                if (distance <= effectiveRadius) infectable.Add(s);
            }
        }
        
        if (infectable.Count > 0)
        {
            int randomIndex = Random.Range(0, infectable.Count);
            Student target = infectable[randomIndex];

            float contagionChance = 40f;
            // Flojo + Flojo: contagio de chisme/distracción acelerado
            if (source.personalityData != null && source.personalityData.personalityType == StudentPersonality.Slacker &&
                SpatialManager.Instance != null &&
                SpatialManager.Instance.neighborGraph.TryGetValue(source, out List<Student> sourceNeighbors))
            {
                foreach (Student n in sourceNeighbors)
                {
                    if (n != null && n.personalityData != null && n.personalityData.personalityType == StudentPersonality.Slacker)
                    {
                        contagionChance = 80f;
                        break;
                    }
                }
            }

            if (Random.Range(0f, 100f) <= contagionChance) 
            {
                target.ChangeState(StudentState.Distracted);
                source.ShowBubble("Te tengo chisme...", Color.orange);
                source.ShowFloatingText($"¡El chisme pegó! {source.studentName} distrajo a su vecino {target.studentName}", Color.white);
                target.ShowBubble("¡Cuenta!", Color.orange);
                if (AudioManager.Instance != null) AudioManager.Instance.PostEvent("Student_Distraction_Successful", target.gameObject);
                TutorialManager.Instance?.ReportTrigger(TutorialTrigger.StudentDistractedByOtherStudent);
            }
            else
            {
                target.ShowBubble("¡Déjame Trabajar!", Color.orange);
            }
        }
    }

    private void OnDrawGizmos()
    {
        // Encontramos a los alumnos directo en la escena para que el Gizmo funcione sin darle Play
        Student[] todosLosAlumnos = FindObjectsByType<Student>(FindObjectsSortMode.None);
        if (todosLosAlumnos == null) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f); // Naranja para el chisme
        foreach (Student student in todosLosAlumnos)
        {
            // Solo dibujamos la nube tóxica de distracción si el alumno está realmente distraído
            if (student.gameObject.activeSelf && student.currentState == StudentState.Distracted)
            {
                Vector3 pisoPos = new Vector3(student.transform.position.x, 0, student.transform.position.z);
                Gizmos.DrawWireSphere(pisoPos, contagionRadius);
            }
        }
    }
}
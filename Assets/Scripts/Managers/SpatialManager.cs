using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class SpatialManager : MonoBehaviour
{
    public static SpatialManager Instance { get; private set; }
    
    [Header("Configuración del Salón (Eje Z)")]
    public float radioVecinos = 3.5f; 
    public float zFilaFrente = 5.0f;  
    public float zFilaAtras = -5.0f;  

    public Dictionary<Student, List<Student>> neighborGraph = new Dictionary<Student, List<Student>>();

    [Header("Feedback Visual (Partículas)")]
    public GameObject positiveParticlesPrefab; 
    public GameObject negativeParticlesPrefab; 
    
    private HashSet<string> parejasMostradas = new HashSet<string>();
    public List<SynergyRuleSO> reglasDeSinergia = new List<SynergyRuleSO>();

    private readonly HashSet<string> parejasActuales = new HashSet<string>();
    private readonly Dictionary<Student, float> tempEntornoLearning = new Dictionary<Student, float>();
    private readonly Dictionary<Student, float> tempSinergiaLearning = new Dictionary<Student, float>();
    private readonly Dictionary<Student, float> tempSinergiaStress = new Dictionary<Student, float>();
    private readonly Dictionary<Student, Vector3> tempBadNeighborPosSum = new Dictionary<Student, Vector3>();
    private readonly Dictionary<Student, int> tempBadNeighborCount = new Dictionary<Student, int>();
    private readonly Dictionary<Student, bool> tempHasBadSynergy = new Dictionary<Student, bool>();
    private readonly Dictionary<Student, bool> tempHasBadZone = new Dictionary<Student, bool>();
    private readonly Dictionary<Student, float> tempExtraMoodPenalty = new Dictionary<Student, float>();

    public void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }
    
    void Start()
    {
        UpdateSpatialEffects(true);
        ClassroomZoneVisuals.EnsureExists().RebuildStrips();
        ClassroomStorytellingProps.EnsureExists().BuildIfNeeded();
    }

    public bool IsBullySupervised(Student s, float? overrideZ = null)
    {
        if (s == null || s.personalityData == null) return false;
        if (s.personalityData.personalityType != StudentPersonality.Bully) return false;
        float z = overrideZ.HasValue ? overrideZ.Value : s.transform.position.z;
        return z >= zFilaFrente;
    }

    public void UpdateSpatialEffects(bool spawnParticles = false)
    {
        IList<Student> todosLosAlumnos = (Logic.Instance != null && Logic.Instance.allStudents != null && Logic.Instance.allStudents.Count > 0) 
            ? (IList<Student>)Logic.Instance.allStudents 
            : FindObjectsByType<Student>(FindObjectsSortMode.None);
        
        bool efectosHabilitados = true;
        bool sinergiasHabilitadas = true;
        if (Logic.Instance != null && Logic.Instance.currentLevel != null)
        {
            efectosHabilitados = Logic.Instance.currentLevel.enableSpatialEffects;
            sinergiasHabilitadas = Logic.Instance.currentLevel.enableSynergies;
        }

        if (!efectosHabilitados && !sinergiasHabilitadas)
        {
            neighborGraph.Clear();
            foreach (Student s in todosLosAlumnos)
            {
                if (s != null)
                {
                    s.RemoveLearningModifier(ModifierID.Entorno);
                    s.RemoveLearningModifier(ModifierID.Sinergia);
                    s.RemoveStressModifier(ModifierID.Sinergia);
                    s.RemoveLearningModifier(ModifierID.Tutor);
                    if (s is Student3D s3dReset)
                    {
                        s3dReset.SetSpatialPosture(0f, false, false, Vector3.zero, false);
                    }
                }
            }
            return;
        }

        parejasActuales.Clear();
        tempEntornoLearning.Clear();
        tempSinergiaLearning.Clear();
        tempSinergiaStress.Clear();
        tempBadNeighborPosSum.Clear();
        tempBadNeighborCount.Clear();
        tempHasBadSynergy.Clear();
        tempHasBadZone.Clear();
        tempExtraMoodPenalty.Clear();

        foreach (Student s in todosLosAlumnos)
        {
            if (s == null) continue;
            tempEntornoLearning[s] = 1f;
            tempSinergiaLearning[s] = 1f;
            tempSinergiaStress[s] = 1f;
            tempBadNeighborPosSum[s] = Vector3.zero;
            tempBadNeighborCount[s] = 0;
            tempHasBadSynergy[s] = false;
            tempHasBadZone[s] = false;
            tempExtraMoodPenalty[s] = 0f;
        }

        neighborGraph.Clear();
        foreach (Student s in todosLosAlumnos)
        {
            if (s == null) continue;
            neighborGraph[s] = new List<Student>(); 
        }

        for (int i = 0; i < todosLosAlumnos.Count; i++)
        {
            Student s = todosLosAlumnos[i];
            if (s == null) continue;
            
            Student3D s3d = s as Student3D;
            if (s3d != null && s3d.IsDragged) continue; 

            if (s.currentState != StudentState.Working && s.currentState != StudentState.Finished && s.currentState != StudentState.Flow) continue;
            if (s.personalityData == null) continue;

            // 1. Zonas del salón (Entorno frente / atrás)
            if (efectosHabilitados)
            {
                if (s.transform.position.z >= zFilaFrente) 
                {
                    if (s.personalityData.personalityType == StudentPersonality.Nerd) tempEntornoLearning[s] *= 1.5f;
                    else if (s.personalityData.personalityType == StudentPersonality.Normal ||
                             s.personalityData.personalityType == StudentPersonality.Cool ||
                             s.personalityData.personalityType == StudentPersonality.Bully) tempEntornoLearning[s] *= 1f;
                    else tempEntornoLearning[s] *= 0.8f;
                }
                else if (s.transform.position.z <= zFilaAtras) 
                {
                    if (s.personalityData.personalityType == StudentPersonality.Slacker) tempEntornoLearning[s] *= 1.2f;
                    else if (s.personalityData.personalityType == StudentPersonality.Nerd) tempEntornoLearning[s] *= 0.8f;
                    else tempEntornoLearning[s] *= 1f;
                }

                if (tempEntornoLearning[s] < 0.99f)
                {
                    tempHasBadZone[s] = true;
                }
            }

            // 2. Vecindades y Sinergias
            for (int j = i + 1; j < todosLosAlumnos.Count; j++) 
            {
                Student vecino = todosLosAlumnos[j];
                if (vecino == null) continue;
                
                Student3D vecino3d = vecino as Student3D;
                if (vecino3d != null && vecino3d.IsDragged) continue;

                if (vecino.currentState != StudentState.Working && vecino.currentState != StudentState.Finished && vecino.currentState != StudentState.Flow) continue;
                if (vecino.personalityData == null) continue;

                Vector3 posS = new Vector3(s.transform.position.x, 0, s.transform.position.z);
                Vector3 posVecino = new Vector3(vecino.transform.position.x, 0, vecino.transform.position.z);
                float distancia = Vector3.Distance(posS, posVecino);

                if (distancia <= radioVecinos)
                {
                    neighborGraph[s].Add(vecino);
                    neighborGraph[vecino].Add(s);
                    
                    if (sinergiasHabilitadas)
                    {
                        bool sActivo = (s.currentState == StudentState.Working || s.currentState == StudentState.Flow);
                        bool vecinoActivo = (vecino.currentState == StudentState.Working || vecino.currentState == StudentState.Flow);
                        
                        if (sActivo && vecinoActivo)
                        {
                            int badCountSBefore = tempBadNeighborCount[s];
                            int badCountVBefore = tempBadNeighborCount[vecino];
                            ApplySynergy(s, vecino, parejasActuales, tempSinergiaLearning, tempSinergiaStress, spawnParticles);

                            // Slacker + Slacker contagion risk (visual restlessness even if rule is neutral)
                            if (s.personalityData.personalityType == StudentPersonality.Slacker &&
                                vecino.personalityData.personalityType == StudentPersonality.Slacker)
                            {
                                if (tempBadNeighborCount[s] == badCountSBefore)
                                {
                                    tempHasBadSynergy[s] = true;
                                    tempBadNeighborPosSum[s] += vecino.transform.position;
                                    tempBadNeighborCount[s]++;
                                    tempExtraMoodPenalty[s] -= 0.35f;
                                }
                                if (tempBadNeighborCount[vecino] == badCountVBefore)
                                {
                                    tempHasBadSynergy[vecino] = true;
                                    tempBadNeighborPosSum[vecino] += s.transform.position;
                                    tempBadNeighborCount[vecino]++;
                                    tempExtraMoodPenalty[vecino] -= 0.35f;
                                }
                            }
                        }
                    }
                }
            }
        }

        foreach (Student s in todosLosAlumnos)
        {
            if (s == null || s.currentState == StudentState.DroppedOut || s.currentState == StudentState.Graduated) continue;

            Student3D s3d = s as Student3D;
            bool estaVolando = (s3d != null && s3d.IsDragged);

            // Aura de Tutor (Nerd Finished = x2.0, otro Finished = x1.5)
            float bestTutorMult = 1f;
            if (efectosHabilitados && neighborGraph.ContainsKey(s))
            {
                foreach (Student vecino in neighborGraph[s])
                {
                    if (vecino != null && vecino.currentState == StudentState.Finished) 
                    {
                        float mult = (vecino.personalityData != null && vecino.personalityData.personalityType == StudentPersonality.Nerd) ? 2.0f : 1.5f;
                        if (mult > bestTutorMult) bestTutorMult = mult;
                    }
                }
            }

            if (bestTutorMult > 1f) s.AddLearningModifier(ModifierID.Tutor, bestTutorMult);
            else s.RemoveLearningModifier(ModifierID.Tutor);

            // Solo inyectamos etiquetas si no está volando
            if (!estaVolando && (s.currentState == StudentState.Working || s.currentState == StudentState.Flow))
            {
                if (efectosHabilitados && !Mathf.Approximately(tempEntornoLearning[s], 1f)) s.AddLearningModifier(ModifierID.Entorno, tempEntornoLearning[s]);
                else s.RemoveLearningModifier(ModifierID.Entorno);

                if (sinergiasHabilitadas && !Mathf.Approximately(tempSinergiaLearning[s], 1f)) s.AddLearningModifier(ModifierID.Sinergia, tempSinergiaLearning[s]);
                else s.RemoveLearningModifier(ModifierID.Sinergia);

                if (sinergiasHabilitadas && !Mathf.Approximately(tempSinergiaStress[s], 1f)) s.AddStressModifier(ModifierID.Sinergia, tempSinergiaStress[s]);
                else s.RemoveStressModifier(ModifierID.Sinergia);
            }
            else 
            {
                s.RemoveLearningModifier(ModifierID.Entorno);
                s.RemoveLearningModifier(ModifierID.Sinergia);
                s.RemoveStressModifier(ModifierID.Sinergia);
            }

            if (s3d != null)
            {
                if (estaVolando || (s.currentState != StudentState.Working && s.currentState != StudentState.Flow && s.currentState != StudentState.Finished))
                {
                    s3d.SetSpatialPosture(0f, false, false, Vector3.zero, false);
                }
                else
                {
                    float mood = (tempEntornoLearning[s] - 1f)
                               + (tempSinergiaLearning[s] - 1f)
                               + (1f - tempSinergiaStress[s])
                               + (bestTutorMult - 1f)
                               + tempExtraMoodPenalty[s];
                    bool badZone = tempHasBadZone[s];
                    bool badSyn = tempHasBadSynergy[s];
                    if (IsBullySupervised(s) && !badSyn && mood >= -0.05f)
                        mood = Mathf.Max(mood, 0.25f);
                    int badCount = tempBadNeighborCount[s];
                    Vector3 avgBadPos = badCount > 0 ? (tempBadNeighborPosSum[s] / badCount) : Vector3.zero;
                    s3d.SetSpatialPosture(mood, badZone, badSyn, avgBadPos, badCount > 0);
                }
            }
        }

        parejasMostradas.IntersectWith(parejasActuales);

        // Aplicar Políticas Escolares, Manuales de Estudio y Reglas de Jefe (Bloque 2)
        if (RoguelikeManager.Instance != null)
        {
            RoguelikeManager.Instance.ApplySpatialPolicyModifiers(todosLosAlumnos, neighborGraph, zFilaFrente);
        }

        // Resolver bloqueos de tema al 50% si ahora tienen un Nerd o Tutor vecino
        if (Logic.Instance != null && Logic.Instance.currentPhase == PartialPhase.InClass)
        {
            foreach (Student s in todosLosAlumnos)
            {
                if (s != null && s.hasActiveQuestion)
                {
                    s.TryResolveQuestionByNeighbor(false);
                }
            }
        }
    }

    public static bool IsRuleNeutral(SynergyRuleSO regla)
    {
        if (regla == null) return true;
        return Mathf.Approximately(regla.learningMultA, 1f) &&
               Mathf.Approximately(regla.stressMultA, 1f) &&
               Mathf.Approximately(regla.learningMultB, 1f) &&
               Mathf.Approximately(regla.stressMultB, 1f);
    }

    void ApplySynergy(Student me, Student neighbor, HashSet<string> parejasActuales, Dictionary<Student, float> synLearn, Dictionary<Student, float> synStress, bool spawnParticles)
    {
        // Si alguno es un Bully vigilado en la fila de adelante, su aura tóxica se anula
        if (IsBullySupervised(me) || IsBullySupervised(neighbor)) return;

        int id1 = me.GetInstanceID();
        int id2 = neighbor.GetInstanceID();
        string pairHash = Mathf.Min(id1, id2).ToString() + "_" + Mathf.Max(id1, id2).ToString();

        parejasActuales.Add(pairHash);

        StudentPersonality myType = me.personalityData.personalityType;
        StudentPersonality neighborType = neighbor.personalityData.personalityType;

        SynergyRuleSO reglaValida = null;
        
        if (reglasDeSinergia != null && reglasDeSinergia.Count > 0)
        {
            foreach (SynergyRuleSO regla in reglasDeSinergia)
            {
                if (regla != null && regla.Matches(myType, neighborType))
                {
                    reglaValida = regla;
                    break;
                }
            }
        }

        if (reglaValida == null || IsRuleNeutral(reglaValida)) return;

        bool huboSinergia = false;
        float scoreMe = 0f;
        float scoreNeighbor = 0f;

        if (reglaValida.personalityA == myType && reglaValida.personalityB == neighborType)
        {
            synLearn[me] *= reglaValida.learningMultA;
            synStress[me] *= reglaValida.stressMultA;
            synLearn[neighbor] *= reglaValida.learningMultB;
            synStress[neighbor] *= reglaValida.stressMultB;
            
            huboSinergia = true;

            scoreMe = (reglaValida.learningMultA - 1f) + (1f - reglaValida.stressMultA);
            scoreNeighbor = (reglaValida.learningMultB - 1f) + (1f - reglaValida.stressMultB);
        }
        else if (reglaValida.personalityA == neighborType && reglaValida.personalityB == myType)
        {
            synLearn[me] *= reglaValida.learningMultB;
            synStress[me] *= reglaValida.stressMultB;
            synLearn[neighbor] *= reglaValida.learningMultA;
            synStress[neighbor] *= reglaValida.stressMultA;
            
            huboSinergia = true;

            scoreMe = (reglaValida.learningMultB - 1f) + (1f - reglaValida.stressMultB);
            scoreNeighbor = (reglaValida.learningMultA - 1f) + (1f - reglaValida.stressMultA);
        }

        if (huboSinergia)
        {
            if (scoreMe < -0.01f)
            {
                tempHasBadSynergy[me] = true;
                tempBadNeighborPosSum[me] += neighbor.transform.position;
                tempBadNeighborCount[me]++;
            }
            if (scoreNeighbor < -0.01f)
            {
                tempHasBadSynergy[neighbor] = true;
                tempBadNeighborPosSum[neighbor] += me.transform.position;
                tempBadNeighborCount[neighbor]++;
            }

            if (!parejasMostradas.Contains(pairHash))
            {
                if (spawnParticles)
                {
                    int sentimentMe = scoreMe > 0.01f ? 1 : (scoreMe < -0.01f ? -1 : (scoreNeighbor > 0.01f ? 1 : 0));
                    int sentimentNeighbor = scoreNeighbor > 0.01f ? 1 : (scoreNeighbor < -0.01f ? -1 : (scoreMe > 0.01f ? 1 : 0));
                    StartCoroutine(ShowFeedback(me, neighbor, sentimentMe, sentimentNeighbor));
                }
                parejasMostradas.Add(pairHash);
            }
        }
    }

    private IEnumerator ShowFeedback(Student student, Student neighbor, int sentimentMe, int sentimentNeighbor)
    {
        if (student == null || neighbor == null) yield break;

        SpawnSynergyBurst(student, neighbor, sentimentMe);
        SpawnSynergyBurst(neighbor, student, sentimentNeighbor);

        yield return null; 
    }

    private void SpawnSynergyBurst(Student target, Student other, int sentiment)
    {
        if (target == null || sentiment == 0) return;

        bool isPositive = sentiment > 0;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PostEvent(isPositive ? "Synergy_Positive" : "Synergy_Negative", target.gameObject);
        }

        if (isPositive)
        {
            if (positiveParticlesPrefab != null)
            {
                Vector3 pos = target.transform.position + new Vector3(0f, 3.2f, -0.8f);
                GameObject part = Instantiate(positiveParticlesPrefab, pos, Quaternion.identity);
                part.transform.SetParent(target.transform);
                SynergyFeedbackAnimator anim = part.GetComponent<SynergyFeedbackAnimator>();
                if (anim == null) anim = part.AddComponent<SynergyFeedbackAnimator>();
                anim.Initialize(true, 2.15f);
            }
        }
        else
        {
            ComicLaughingSkullVFX.Spawn(target.transform, new Vector3(0f, 3.25f, -0.6f), 2.25f);
        }

        if (target is Student3D t3d)
        {
            t3d.PlaySynergyReaction(isPositive, other != null ? other.transform.position : (Vector3?)null);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.5f);
        Vector3 size = new Vector3(20f, 0.1f, 0.5f);
        
        Gizmos.DrawCube(new Vector3(0, 0, zFilaFrente), size);
        Gizmos.DrawCube(new Vector3(0, 0, zFilaAtras), size);

        Student[] todosLosAlumnos = FindObjectsByType<Student>(FindObjectsSortMode.None);
        if (todosLosAlumnos == null) return;

        foreach (Student s in todosLosAlumnos)
        {
            if (s.currentState == StudentState.DroppedOut || s.currentState == StudentState.Graduated) continue;

            bool tieneVecinos = neighborGraph != null && neighborGraph.ContainsKey(s) && neighborGraph[s].Count > 0;
            Gizmos.color = tieneVecinos ? Color.green : new Color(1f, 1f, 1f, 0.2f);

            Vector3 pisoPos = new Vector3(s.transform.position.x, 0, s.transform.position.z);
            Gizmos.DrawWireSphere(pisoPos, radioVecinos);
        }
    }
}

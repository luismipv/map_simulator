using UnityEngine;

public enum BossRuleType
{
    None,
    DirectorInspection, // Prohibido usar Relax o Break en clase
    BoltedChairs,       // Prohibido mover asientos una vez iniciada la clase
    PhoneCraze,         // Radio de distracción doble y oleadas de chisme más fuertes
    DepartmentalExam,   // Quien cierre con estrés >= 80% reprueba automáticamente
    RoundTable          // Alumnos con 2+ vecinos ganan x1.5 estrés
}

[System.Serializable]
public struct SemesterConfig
{
    public int semesterNumber;
    public string gradeName;
    public string topicName;
    public float partial1Quota;
    public float partial2Quota;
    public float bossQuota;
}

public static class RunProgressData
{
    private static readonly SemesterConfig[] Semesters = new SemesterConfig[]
    {
        new SemesterConfig { semesterNumber = 1, gradeName = "Primaria Baja",  topicName = "Sumas y restas",   partial1Quota = 100f,    partial2Quota = 140f,    bossQuota = 200f },
        new SemesterConfig { semesterNumber = 2, gradeName = "Primaria Alta",  topicName = "Fracciones",       partial1Quota = 250f,    partial2Quota = 350f,    bossQuota = 500f },
        new SemesterConfig { semesterNumber = 3, gradeName = "Secundaria",     topicName = "Álgebra",          partial1Quota = 650f,    partial2Quota = 900f,    bossQuota = 1300f },
        new SemesterConfig { semesterNumber = 4, gradeName = "Preparatoria",   topicName = "Trigonometría",    partial1Quota = 1800f,   partial2Quota = 2500f,   bossQuota = 3500f },
        new SemesterConfig { semesterNumber = 5, gradeName = "Universidad",    topicName = "Cálculo",          partial1Quota = 5000f,   partial2Quota = 7000f,   bossQuota = 10000f },
        new SemesterConfig { semesterNumber = 6, gradeName = "Ingeniería",     topicName = "Termodinámica",    partial1Quota = 14000f,  partial2Quota = 20000f,  bossQuota = 28000f },
        new SemesterConfig { semesterNumber = 7, gradeName = "Maestría",       topicName = "Tesis",            partial1Quota = 40000f,  partial2Quota = 55000f,  bossQuota = 80000f },
        new SemesterConfig { semesterNumber = 8, gradeName = "Doctorado",      topicName = "Física Cuántica",  partial1Quota = 110000f, partial2Quota = 150000f, bossQuota = 220000f }
    };

    public static SemesterConfig GetSemester(int semester)
    {
        if (semester <= 1) return Semesters[0];
        if (semester <= Semesters.Length) return Semesters[semester - 1];

        // Modo Infinito (S9+): Post-Doc escalando x2.2 por semestre
        int extraSemesters = semester - Semesters.Length;
        float scale = Mathf.Pow(2.2f, extraSemesters);
        SemesterConfig last = Semesters[Semesters.Length - 1];
        return new SemesterConfig
        {
            semesterNumber = semester,
            gradeName = $"Post-Doc {extraSemesters}",
            topicName = "Premio Nobel",
            partial1Quota = RoundNice(last.partial1Quota * scale),
            partial2Quota = RoundNice(last.partial2Quota * scale),
            bossQuota = RoundNice(last.bossQuota * scale)
        };
    }

    public static float GetQuota(int semester, int partialInSemester)
    {
        SemesterConfig cfg = GetSemester(semester);
        if (partialInSemester <= 1) return cfg.partial1Quota;
        if (partialInSemester == 2) return cfg.partial2Quota;
        return cfg.bossQuota;
    }

    public static BossRuleType GetBossRuleForSemester(int semester)
    {
        BossRuleType[] rotation = new BossRuleType[]
        {
            BossRuleType.DirectorInspection,
            BossRuleType.BoltedChairs,
            BossRuleType.PhoneCraze,
            BossRuleType.RoundTable,
            BossRuleType.DepartmentalExam
        };
        int idx = Mathf.Max(0, semester - 1) % rotation.Length;
        return rotation[idx];
    }

    public static (string title, string description) GetBossInfo(BossRuleType rule)
    {
        switch (rule)
        {
            case BossRuleType.DirectorInspection:
                return ("Inspección del Director", "Prohibido usar Descanso o Recreo.");
            case BossRuleType.BoltedChairs:
                return ("Sillas Atornilladas", "No puedes mover asientos durante la clase.");
            case BossRuleType.PhoneCraze:
                return ("Celulares de Moda", "Distracciones con doble radio y más chisme.");
            case BossRuleType.DepartmentalExam:
                return ("Examen Departamental", "Quien cierre con estrés >= 80% reprueba.");
            case BossRuleType.RoundTable:
                return ("Mesa Redonda", "Con 2+ vecinos ganan x1.5 estrés.");
            default:
                return ("Sin Jefe", "");
        }
    }

    private static float RoundNice(float val)
    {
        if (val < 1000f) return Mathf.Round(val / 10f) * 10f;
        if (val < 10000f) return Mathf.Round(val / 100f) * 100f;
        return Mathf.Round(val / 1000f) * 1000f;
    }
}

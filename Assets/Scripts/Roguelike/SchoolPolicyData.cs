using System.Collections.Generic;

public enum PolicyEffectId
{
    CoffeeForAll,      // Todos inician clase con +40 estrés (listos para Flow)
    DominoEffect,      // Al entrar en Flow, vecinos ganan +15% de la cuota
    LoneWolf,          // Alumnos sin vecinos ganan x3.0 aprendizaje
    MotivationalNag,   // Regañar a un distraído lo mete en Flow y da +1⚡
    PeerTutoring,      // Cada Tutor en el salón da +0.5 Mult; vecinos de Tutor tienen x0.6 estrés
    DiamondPressure,   // Con estrés >= 70%, x2.5 aprendizaje
    FrontRowHonor,     // Fila delantera gana +4 Base y x1.5 aprendizaje
    FlowResonance,     // +0.6 Mult global por cada alumno actualmente en Flow
    ScholarshipBonus,  // Nerds x1.4 en evaluación y +$35 extra por aprobado
    FastCaffeine       // +1 Energía máxima y recarga 30% más rápida
}

public enum ConsumableType
{
    DoubleCoffee,      // Activa Flow en los alumnos Working con estrés >= 30%
    VocationalSwitch,  // Cambia la personalidad de un alumno al azar (Nerd o Cool)
    StressResetTea     // Reduce 35% estrés a toda la clase para el siguiente parcial
}

[System.Serializable]
public class SchoolPolicyDef
{
    public PolicyEffectId id;
    public string displayName;
    public string description;
    public int price;
    public int SellValue => price / 2;
}

[System.Serializable]
public class StudyManualDef
{
    public StudentPersonality targetPersonality;
    public string displayName;
    public string description;
    public float baseBonus;
    public float stressMultBonus;
    public int price;
}

[System.Serializable]
public class ConsumableDef
{
    public ConsumableType type;
    public string displayName;
    public string description;
    public int price;
}

public static class RoguelikeCatalog
{
    public static readonly List<SchoolPolicyDef> Policies = new List<SchoolPolicyDef>
    {
        new SchoolPolicyDef
        {
            id = PolicyEffectId.CoffeeForAll,
            displayName = "☕ Café para Todos",
            description = "Al iniciar la clase todos arrancan con +40 estrés.",
            price = 75
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.DominoEffect,
            displayName = "🁣 Efecto Dominó",
            description = "Al entrar en Flow, los vecinos ganan +15% de la meta.",
            price = 90
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.LoneWolf,
            displayName = "🐺 Lobo Solitario",
            description = "Alumnos sin vecinos ganan x3.0 aprendizaje.",
            price = 95
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.MotivationalNag,
            displayName = "📣 Regaño Motivacional",
            description = "Regañar a un distraído activa Flow y da +1⚡.",
            price = 70
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.PeerTutoring,
            displayName = "🤝 Tutoría Solidaria",
            description = "+0.5 Mult por cada Tutor; vecinos de Tutor x0.6 estrés.",
            price = 85
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.DiamondPressure,
            displayName = "💎 Presión de Diamante",
            description = "Con estrés >= 70%, x2.5 aprendizaje.",
            price = 100
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.FrontRowHonor,
            displayName = "🏆 Cuadro de Honor",
            description = "Fila de adelante gana +4 Base y x1.5 aprendizaje.",
            price = 85
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.FlowResonance,
            displayName = "⚡ Resonancia de Flow",
            description = "Todo el salón gana +0.6 Mult por cada alumno en Flow.",
            price = 95
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.ScholarshipBonus,
            displayName = "💰 Beca al Mérito",
            description = "Nerds x1.4 en examen y +$35 extra por aprobado.",
            price = 80
        },
        new SchoolPolicyDef
        {
            id = PolicyEffectId.FastCaffeine,
            displayName = "🔋 Energía Docente",
            description = "+1 Energía máx. y recarga 30% más rápido.",
            price = 90
        }
    };

    public static readonly List<StudyManualDef> Manuals = new List<StudyManualDef>
    {
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Nerd,
            displayName = "📘 Guía de Nerds",
            description = "Nerds: +4 Base aprendizaje permanente.",
            baseBonus = 4f,
            stressMultBonus = 1f,
            price = 55
        },
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Slacker,
            displayName = "📗 Técnica Pomodoro",
            description = "Flojos: +3.5 Base aprendizaje permanente.",
            baseBonus = 3.5f,
            stressMultBonus = 1f,
            price = 50
        },
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Anxious,
            displayName = "📙 Respiración 4-7-8",
            description = "Ansiosos: +2 Base y x0.85 estrés permanente.",
            baseBonus = 2f,
            stressMultBonus = 0.85f,
            price = 55
        },
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Bully,
            displayName = "📕 Canalizar Energía",
            description = "Bullies: +4 Base aprendizaje permanente.",
            baseBonus = 4f,
            stressMultBonus = 1f,
            price = 50
        },
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Cool,
            displayName = "📓 Liderazgo Positivo",
            description = "Buena Onda: +3 Base aprendizaje permanente.",
            baseBonus = 3f,
            stressMultBonus = 1f,
            price = 55
        },
        new StudyManualDef
        {
            targetPersonality = StudentPersonality.Normal,
            displayName = "📒 Hábitos de Estudio",
            description = "Normales: +3 Base aprendizaje permanente.",
            baseBonus = 3f,
            stressMultBonus = 1f,
            price = 45
        }
    };

    public static readonly List<ConsumableDef> Consumables = new List<ConsumableDef>
    {
        new ConsumableDef
        {
            type = ConsumableType.DoubleCoffee,
            displayName = "🥤 Café Doble",
            description = "Carga usable en clase: activa Flow si estrés >= 30%.",
            price = 45
        },
        new ConsumableDef
        {
            type = ConsumableType.VocationalSwitch,
            displayName = "🎯 Orientación Vocacional",
            description = "Cambia 1 alumno aleatorio a Nerd o Buena Onda.",
            price = 55
        },
        new ConsumableDef
        {
            type = ConsumableType.StressResetTea,
            displayName = "🍵 Té de Tila Grupal",
            description = "Reduce -35 de estrés heredado a todo el salón.",
            price = 40
        }
    };
}

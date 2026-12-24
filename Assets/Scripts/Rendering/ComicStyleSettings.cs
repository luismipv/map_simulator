using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum OutlineCornerStyle
{
    Recto = 0,
    Biselado = 1,
    Redondo = 2
}

[CreateAssetMenu(fileName = "ComicStyleSettings", menuName = "MAP Simulator/Comic Style Settings")]
public class ComicStyleSettings : ScriptableObject
{
    [Header("Outline Tipo Cómic")]
    [Tooltip("Activa o desactiva las líneas de contorno tipo cómic en toda la escena 3D.")]
    public bool enableOutlines = true;

    [Tooltip("Grosor de la línea de contorno en píxeles.")]
    [Range(0f, 8f)]
    public float outlineThickness = 2.0f;

    [Tooltip("Forma de las esquinas del outline: Recto (afilado/cuadrado), Biselado (intermedio) o Redondo (suave).")]
    public OutlineCornerStyle outlineCorners = OutlineCornerStyle.Recto;

    [Tooltip("Color de la tinta del contorno (recomendado: morado/negro profundo en lugar de negro puro).")]
    public Color outlineColor = new Color(0.118f, 0.086f, 0.188f, 1f);

    [Tooltip("Opacidad general del contorno.")]
    [Range(0f, 1f)]
    public float outlineOpacity = 0.92f;

    [Header("Jerarquía Outline Mobiliario (Muebles y Paredes)")]
    [Tooltip("Color más suave para contornos de muebles y paredes (deja que los alumnos resalten con tinta negra).")]
    public Color furnitureOutlineColor = new Color(0.29f, 0.23f, 0.24f, 1f);

    [Tooltip("Opacidad relativa de los contornos del mobiliario respecto a los alumnos.")]
    [Range(0f, 1f)]
    public float furnitureOutlineOpacity = 0.52f;

    [Tooltip("Escala de grosor de los contornos del mobiliario (ej. 0.68 = 32% más delgados que los alumnos).")]
    [Range(0.2f, 1.2f)]
    public float furnitureOutlineThicknessScale = 0.68f;

    [Tooltip("Sensibilidad para detectar bordes de silueta por profundidad.")]
    [Range(0.05f, 2.5f)]
    public float depthThreshold = 0.22f;

    [Tooltip("Sensibilidad para detectar pliegues/aristas internas por normales.")]
    [Range(0.05f, 1.5f)]
    public float normalThreshold = 0.85f;

    [Tooltip("Intensidad de las líneas interiores en esquinas y pliegues (0 = solo silueta exterior).")]
    [Range(0f, 1f)]
    public float creaseStrength = 0.0f;

    [Tooltip("Ángulo rasante donde se suaviza la detección de profundidad (evita ruido en pisos y paredes).")]
    [Range(0.1f, 0.95f)]
    public float grazingAngleThreshold = 0.50f;

    [Tooltip("Fuerza del suavizado en ángulos rasantes.")]
    [Range(0f, 12f)]
    public float grazingAngleScale = 6.0f;

    [Header("Cel Shading Tipo Cómic")]
    [Tooltip("Posición del corte principal entre luz y sombra.")]
    [Range(-0.5f, 0.5f)]
    public float shadowThreshold = 0.06f;

    [Tooltip("Suavidad del borde de la sombra cel (valores bajos = corte más cómic).")]
    [Range(0.001f, 0.15f)]
    public float shadowSmoothness = 0.015f;

    [Tooltip("Tinte de las sombras estilo cómic (morado frío da más vida que gris).")]
    public Color shadowTint = new Color(0.43f, 0.36f, 0.58f, 1f);

    [Tooltip("Qué tanto se oscurece y tiñe la banda de sombra.")]
    [Range(0f, 1f)]
    public float shadowIntensity = 0.58f;

    [Tooltip("Posición de la banda intermedia (3 tonos: sombra / medio / luz).")]
    [Range(0f, 0.8f)]
    public float midtoneThreshold = 0.38f;

    [Tooltip("Diferencia visual de la banda intermedia respecto a la zona iluminada.")]
    [Range(0f, 0.5f)]
    public float midtoneStrength = 0.12f;

    [Tooltip("Cuánto afectan las sombras proyectadas en el cel shading.")]
    [Range(0f, 1f)]
    public float shadowReceiveStrength = 0.85f;

    [Header("Acentos Cómic (Halftone, Rim y Brillo)")]
    [Tooltip("Intensidad de los puntitos tipo Ben-Day / halftone en las zonas de sombra.")]
    [Range(0f, 0.6f)]
    public float halftoneStrength = 0.16f;

    [Tooltip("Tamaño/densidad de los puntitos halftone en pantalla.")]
    [Range(60f, 360f)]
    public float halftoneScale = 170f;

    [Tooltip("Intensidad de la luz de borde (rim light) que separa siluetas.")]
    [Range(0f, 1f)]
    public float rimIntensity = 0.18f;

    [Tooltip("Qué tan pegado al borde aparece el rim light.")]
    [Range(0.2f, 0.95f)]
    public float rimThreshold = 0.74f;

    [Tooltip("Color de la luz de borde.")]
    public Color rimColor = new Color(1f, 0.965f, 0.88f, 1f);

    [Tooltip("Intensidad del brillo especular escalonado tipo cómic.")]
    [Range(0f, 1f)]
    public float specularIntensity = 0.16f;

    [Tooltip("Tamaño del parche de brillo especular.")]
    [Range(0.01f, 0.3f)]
    public float specularSize = 0.045f;

    [Tooltip("Saturación global de los colores cel-shaded.")]
    [Range(0.6f, 1.6f)]
    public float colorSaturation = 1.16f;

    [Tooltip("Brillo global de los colores cel-shaded.")]
    [Range(0.7f, 1.4f)]
    public float colorBrightness = 1.06f;

    private static readonly int PropInitialized = Shader.PropertyToID("_GlobalComicInitialized");

    // Outline globals
    private static readonly int PropOutlineEnabled = Shader.PropertyToID("_GlobalComicOutlineEnabled");
    private static readonly int PropOutlineThickness = Shader.PropertyToID("_GlobalComicOutlineThickness");
    private static readonly int PropOutlineCornerRoundness = Shader.PropertyToID("_GlobalComicOutlineCornerRoundness");
    private static readonly int PropOutlineColor = Shader.PropertyToID("_GlobalComicOutlineColor");
    private static readonly int PropOutlineOpacity = Shader.PropertyToID("_GlobalComicOutlineOpacity");
    private static readonly int PropFurnitureOutlineColor = Shader.PropertyToID("_GlobalComicFurnitureOutlineColor");
    private static readonly int PropFurnitureOutlineOpacity = Shader.PropertyToID("_GlobalComicFurnitureOutlineOpacity");
    private static readonly int PropFurnitureOutlineScale = Shader.PropertyToID("_GlobalComicFurnitureOutlineScale");
    private static readonly int PropOutlineDepthThreshold = Shader.PropertyToID("_GlobalComicOutlineDepthThreshold");
    private static readonly int PropOutlineNormalThreshold = Shader.PropertyToID("_GlobalComicOutlineNormalThreshold");
    private static readonly int PropOutlineCreaseStrength = Shader.PropertyToID("_GlobalComicOutlineCreaseStrength");
    private static readonly int PropOutlineGrazingThreshold = Shader.PropertyToID("_GlobalComicOutlineGrazingThreshold");
    private static readonly int PropOutlineGrazingScale = Shader.PropertyToID("_GlobalComicOutlineGrazingScale");

    // Cel shading globals
    private static readonly int PropShadowThreshold = Shader.PropertyToID("_GlobalComicShadowThreshold");
    private static readonly int PropShadowSmoothness = Shader.PropertyToID("_GlobalComicShadowSmoothness");
    private static readonly int PropShadowTint = Shader.PropertyToID("_GlobalComicShadowTint");
    private static readonly int PropShadowIntensity = Shader.PropertyToID("_GlobalComicShadowIntensity");
    private static readonly int PropMidtoneThreshold = Shader.PropertyToID("_GlobalComicMidtoneThreshold");
    private static readonly int PropMidtoneStrength = Shader.PropertyToID("_GlobalComicMidtoneStrength");
    private static readonly int PropShadowReceive = Shader.PropertyToID("_GlobalComicShadowReceive");

    // Comic accent globals
    private static readonly int PropHalftoneStrength = Shader.PropertyToID("_GlobalComicHalftoneStrength");
    private static readonly int PropHalftoneScale = Shader.PropertyToID("_GlobalComicHalftoneScale");
    private static readonly int PropRimIntensity = Shader.PropertyToID("_GlobalComicRimIntensity");
    private static readonly int PropRimThreshold = Shader.PropertyToID("_GlobalComicRimThreshold");
    private static readonly int PropRimColor = Shader.PropertyToID("_GlobalComicRimColor");
    private static readonly int PropSpecularIntensity = Shader.PropertyToID("_GlobalComicSpecularIntensity");
    private static readonly int PropSpecularSize = Shader.PropertyToID("_GlobalComicSpecularSize");
    private static readonly int PropSaturation = Shader.PropertyToID("_GlobalComicSaturation");
    private static readonly int PropBrightness = Shader.PropertyToID("_GlobalComicBrightness");

    private void OnEnable()
    {
        ApplyToGlobals();
    }

    private void OnValidate()
    {
        ApplyToGlobals();
    }

    public void ApplyToGlobals()
    {
        Shader.SetGlobalFloat(PropInitialized, 1f);

        // Outline
        Shader.SetGlobalFloat(PropOutlineEnabled, enableOutlines ? 1f : 0f);
        Shader.SetGlobalFloat(PropOutlineThickness, outlineThickness);
        float cornerRoundness = outlineCorners == OutlineCornerStyle.Recto ? 0f
            : (outlineCorners == OutlineCornerStyle.Biselado ? 0.45f : 1f);
        Shader.SetGlobalFloat(PropOutlineCornerRoundness, cornerRoundness);
        Shader.SetGlobalColor(PropOutlineColor, outlineColor);
        Shader.SetGlobalFloat(PropOutlineOpacity, outlineOpacity);
        Shader.SetGlobalColor(PropFurnitureOutlineColor, furnitureOutlineColor);
        Shader.SetGlobalFloat(PropFurnitureOutlineOpacity, furnitureOutlineOpacity);
        Shader.SetGlobalFloat(PropFurnitureOutlineScale, furnitureOutlineThicknessScale);
        Shader.SetGlobalFloat(PropOutlineDepthThreshold, depthThreshold);
        Shader.SetGlobalFloat(PropOutlineNormalThreshold, normalThreshold);
        Shader.SetGlobalFloat(PropOutlineCreaseStrength, creaseStrength);
        Shader.SetGlobalFloat(PropOutlineGrazingThreshold, grazingAngleThreshold);
        Shader.SetGlobalFloat(PropOutlineGrazingScale, grazingAngleScale);

        // Cel shading
        Shader.SetGlobalFloat(PropShadowThreshold, shadowThreshold);
        Shader.SetGlobalFloat(PropShadowSmoothness, shadowSmoothness);
        Shader.SetGlobalColor(PropShadowTint, shadowTint);
        Shader.SetGlobalFloat(PropShadowIntensity, shadowIntensity);
        Shader.SetGlobalFloat(PropMidtoneThreshold, midtoneThreshold);
        Shader.SetGlobalFloat(PropMidtoneStrength, midtoneStrength);
        Shader.SetGlobalFloat(PropShadowReceive, shadowReceiveStrength);

        // Accents
        Shader.SetGlobalFloat(PropHalftoneStrength, halftoneStrength);
        Shader.SetGlobalFloat(PropHalftoneScale, halftoneScale);
        Shader.SetGlobalFloat(PropRimIntensity, rimIntensity);
        Shader.SetGlobalFloat(PropRimThreshold, rimThreshold);
        Shader.SetGlobalColor(PropRimColor, rimColor);
        Shader.SetGlobalFloat(PropSpecularIntensity, specularIntensity);
        Shader.SetGlobalFloat(PropSpecularSize, specularSize);
        Shader.SetGlobalFloat(PropSaturation, colorSaturation);
        Shader.SetGlobalFloat(PropBrightness, colorBrightness);

#if UNITY_EDITOR
        UnityEditor.SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
#endif
    }

    private static bool sceneLoadedHookRegistered = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void ApplyActiveSettings()
    {
        ComicStyleSettings settings = Resources.Load<ComicStyleSettings>("ComicStyleSettings");
        if (settings != null)
        {
            settings.ApplyToGlobals();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterRuntimeCleanup()
    {
        StripNullMaterialSlotsInLoadedScenes();
        if (!sceneLoadedHookRegistered)
        {
            SceneManager.sceneLoaded += OnSceneLoadedCleanup;
            sceneLoadedHookRegistered = true;
        }
    }

    private static void OnSceneLoadedCleanup(Scene scene, LoadSceneMode mode)
    {
        StripNullMaterialSlotsInLoadedScenes();
    }

    public static int StripNullMaterialSlotsInLoadedScenes()
    {
        int cleanedCount = 0;
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<Material> validMats = new List<Material>(4);

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            if (mats == null || mats.Length <= 1) continue;

            bool hasNull = false;
            validMats.Clear();
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) hasNull = true;
                else validMats.Add(mats[i]);
            }

            if (hasNull && validMats.Count > 0)
            {
                r.sharedMaterials = validMats.ToArray();
                cleanedCount++;
            }
        }

        return cleanedCount;
    }
}

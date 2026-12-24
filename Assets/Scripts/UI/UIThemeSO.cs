using UnityEngine;
using UnityEngine.UI;
using TMPro;

[CreateAssetMenu(fileName = "UITheme", menuName = "MAP Simulator/UI Theme")]
public class UIThemeSO : ScriptableObject
{
    [Header("Papelería / Cartas (9-slice)")]
    public Sprite cardPaper;
    public Sprite cardManila;
    public Sprite folderBody;

    [Header("Botones")]
    public Sprite btnMint;
    public Sprite btnSky;
    public Sprite btnLemon;
    public Sprite btnPink;
    public Sprite btnPaper;

    [Header("Post-its")]
    public Sprite postitYellow;
    public Sprite postitMint;
    public Sprite postitSky;
    public Sprite postitPink;
    public Sprite postitOrange;
    public Sprite postitPurple;

    [Header("Decoración")]
    public Sprite decorPaperclip;
    public Sprite decorPushpin;

    [Header("Fuentes TMP")]
    public TMP_FontAsset fontTitle;
    public TMP_FontAsset fontBody;

    [Header("Paleta de Tintas (Alto Contraste)")]
    public Color inkDark = new Color32(50, 40, 74, 255);      // #32284A
    public Color inkMuted = new Color32(92, 82, 117, 255);    // #5C5275
    public Color inkGreen = new Color32(31, 122, 77, 255);    // #1F7A4D
    public Color inkRed = new Color32(184, 51, 58, 255);      // #B8333A
    public Color inkOrange = new Color32(184, 92, 20, 255);   // #B85C14
    public Color inkBlue = new Color32(43, 98, 168, 255);     // #2B62A8

    private static UIThemeSO _cached;

    public static UIThemeSO Load()
    {
        if (_cached == null)
        {
            _cached = Resources.Load<UIThemeSO>("UITheme");
        }
        return _cached;
    }

    public static void ApplySprite(Image img, Sprite sprite, Color fallbackColor, bool sliced = true)
    {
        if (img == null) return;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = sliced && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.color = fallbackColor;
        }
    }

    public static void ApplyFont(TMP_Text tmp, bool isTitle)
    {
        if (tmp == null) return;
        UIThemeSO theme = Load();
        if (theme == null) return;
        TMP_FontAsset target = isTitle ? theme.fontTitle : theme.fontBody;
        if (target != null) tmp.font = target;
    }

    public static Color GetReadableInkForWhiteBackground(Color requested)
    {
        UIThemeSO theme = Load();
        Color dark = theme != null ? theme.inkDark : new Color32(50, 40, 74, 255);
        Color red = theme != null ? theme.inkRed : new Color32(184, 51, 58, 255);
        Color green = theme != null ? theme.inkGreen : new Color32(31, 122, 77, 255);
        Color orange = theme != null ? theme.inkOrange : new Color32(184, 92, 20, 255);
        Color blue = theme != null ? theme.inkBlue : new Color32(43, 98, 168, 255);

        // Si el color es muy claro/brillante (ej. amarillo, blanco, cian claro), mapear a tinta oscura legible
        float lum = 0.299f * requested.r + 0.587f * requested.g + 0.114f * requested.b;
        if (lum <= 0.5f) return requested;

        if (requested.r > 0.8f && requested.g < 0.55f && requested.b < 0.4f) return red;
        if (requested.r > 0.8f && requested.g >= 0.4f && requested.b < 0.3f) return orange;
        if (requested.g > 0.7f && requested.r < 0.5f && requested.b < 0.5f) return green;
        if (requested.b > 0.7f && requested.r < 0.5f) return blue;
        return dark;
    }
}

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FloatingText : MonoBehaviour
{
    public enum ComicPopupIcon
    {
        None,
        Learn,
        Stress,
        Energy,
        Shield
    }

    [Header("Configuración de Animación")]
    public float moveSpeed = 2f;
    public float duration = 1.45f;

    private TextMeshProUGUI textTmp;
    private Image iconImage;

    private static readonly Dictionary<ComicPopupIcon, Sprite> iconCache = new Dictionary<ComicPopupIcon, Sprite>();

    private static readonly string[] StrayEmojiTokens =
    {
        "🧠", "💢", "⚡", "😱", "🁣", "📣", "🥤", "🚫", "🔒", "😎"
    };

    public void Setup(string text, Color color)
    {
        textTmp = GetComponent<TextMeshProUGUI>();
        if (textTmp == null) return;

        // Asegurar sortingOrder encima de tarjetas de alumnos
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = 25;
        }

        // Parsear ícono cómic y limpiar emojis bitmap
        ComicPopupIcon icon = ParseTextAndIcon(text, out string cleanText);

        // Respetar el tamaño World-Space del prefab (FloatingTextCanvas.prefab usa fontSize = 0.2)
        float baseFontSize = textTmp.fontSize > 0.01f ? textTmp.fontSize : 0.2f;
        textTmp.fontSize = baseFontSize * 1.70f;

        UIThemeSO.ApplyFont(textTmp, true);
        textTmp.text = cleanText;
        textTmp.color = color;
        textTmp.fontStyle = FontStyles.Bold;
        textTmp.textWrappingMode = TextWrappingModes.NoWrap;
        textTmp.overflowMode = TextOverflowModes.Overflow;
        textTmp.alignment = TextAlignmentOptions.Center;
        textTmp.outlineWidth = 0.28f;
        textTmp.outlineColor = new Color32(30, 22, 48, 255); // #1E1630

        if (icon != ComicPopupIcon.None)
        {
            Sprite sp = GetIconSprite(icon);
            if (sp != null)
            {
                textTmp.ForceMeshUpdate();
                float textW = Mathf.Max(textTmp.preferredWidth, textTmp.fontSize * 1.2f);
                float iconSize = textTmp.fontSize * 1.45f;

                GameObject iconGo = new GameObject("ComicIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(transform, false);

                iconImage = iconGo.GetComponent<Image>();
                iconImage.sprite = sp;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                iconImage.color = Color.white;

                RectTransform iconRect = iconGo.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(iconSize, iconSize);
                iconRect.anchoredPosition = new Vector2(-(textW * 0.5f + iconSize * 0.52f), 0f);
            }
        }

        StartCoroutine(FloatingRoutine());
    }

    private static ComicPopupIcon ParseTextAndIcon(string raw, out string cleanText)
    {
        if (string.IsNullOrEmpty(raw))
        {
            cleanText = "";
            return ComicPopupIcon.None;
        }

        ComicPopupIcon icon = ComicPopupIcon.None;

        if (raw.Contains("[LEARN]") || raw.Contains("🧠"))
            icon = ComicPopupIcon.Learn;
        else if (raw.Contains("[STRESS]") || raw.Contains("💢") || raw.Contains("😱"))
            icon = ComicPopupIcon.Stress;
        else if (raw.Contains("[SHIELD]"))
            icon = ComicPopupIcon.Shield;
        else if (raw.Contains("[ENERGY]") || raw.Contains("⚡") || raw.Contains("+1E") || raw.Contains("+2E"))
            icon = ComicPopupIcon.Energy;

        string s = raw
            .Replace("[LEARN]", "")
            .Replace("[STRESS]", "")
            .Replace("[ENERGY]", "")
            .Replace("[SHIELD]", "");

        for (int i = 0; i < StrayEmojiTokens.Length; i++)
        {
            s = s.Replace(StrayEmojiTokens[i], "");
        }

        // Simplificar "+1E" / "+2E" cuando ya llevan el ícono de rayo
        if (icon == ComicPopupIcon.Energy)
        {
            s = s.Replace("+1E", "+1").Replace("+2E", "+2");
        }

        // Colapsar espacios dobles y recortar
        while (s.Contains("  ")) s = s.Replace("  ", " ");
        cleanText = s.Trim();
        return icon;
    }

    private static Sprite GetIconSprite(ComicPopupIcon icon)
    {
        if (iconCache.TryGetValue(icon, out Sprite cached) && cached != null)
            return cached;

        string resourceName = icon switch
        {
            ComicPopupIcon.Learn => "ComicIcons/icon_learn",
            ComicPopupIcon.Stress => "ComicIcons/icon_stress",
            ComicPopupIcon.Energy => "ComicIcons/icon_energy",
            ComicPopupIcon.Shield => "ComicIcons/icon_shield",
            _ => null
        };

        Sprite loaded = !string.IsNullOrEmpty(resourceName) ? Resources.Load<Sprite>(resourceName) : null;
        if (loaded == null)
        {
            loaded = BuildFallbackSprite(icon);
        }

        iconCache[icon] = loaded;
        return loaded;
    }

    // Fallback procedural 64x64 por si Play Mode inicia antes de importar los PNG desde Edit Mode
    private static Sprite BuildFallbackSprite(ComicPopupIcon icon)
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color ink = new Color32(30, 22, 48, 255);
        Color mainCol = icon switch
        {
            ComicPopupIcon.Learn => new Color32(34, 197, 94, 255),
            ComicPopupIcon.Stress => new Color32(239, 68, 68, 255),
            ComicPopupIcon.Energy => new Color32(250, 204, 21, 255),
            ComicPopupIcon.Shield => new Color32(56, 189, 248, 255),
            _ => Color.white
        };
        Color hiCol = icon switch
        {
            ComicPopupIcon.Learn => new Color32(254, 240, 138, 255),
            ComicPopupIcon.Stress => new Color32(251, 146, 60, 255),
            ComicPopupIcon.Energy => new Color32(254, 249, 195, 255),
            ComicPopupIcon.Shield => new Color32(186, 230, 253, 255),
            _ => Color.white
        };

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = ((x + 0.5f) / size) * 2f - 1f;
                float v = ((y + 0.5f) / size) * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);

                if (r > 0.88f)
                {
                    pixels[y * size + x] = Color.clear;
                }
                else if (r > 0.72f)
                {
                    pixels[y * size + x] = ink;
                }
                else
                {
                    float core = (new Vector2(u + 0.14f, v - 0.16f)).magnitude;
                    pixels[y * size + x] = core < 0.32f ? hiCol : mainCol;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private IEnumerator FloatingRoutine()
    {
        float timer = 0f;
        Color originalColor = textTmp.color;
        Vector3 startScale = transform.localScale;
        if (startScale.sqrMagnitude < 0.0001f) startScale = Vector3.one;

        while (timer < duration)
        {
            float t = timer / duration;

            float scaleMult;
            if (t < 0.12f)
                scaleMult = Mathf.Lerp(0.35f, 1.32f, t / 0.12f);
            else if (t < 0.24f)
                scaleMult = Mathf.Lerp(1.32f, 1.0f, (t - 0.12f) / 0.12f);
            else
                scaleMult = 1.0f;

            transform.localScale = startScale * scaleMult;

            float speedFactor = Mathf.Lerp(1.1f, 0.35f, t);
            transform.Translate(Vector3.up * (moveSpeed * speedFactor * Time.deltaTime));

            float alpha = t < 0.68f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.68f) / 0.32f);
            textTmp.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            if (iconImage != null)
            {
                iconImage.color = new Color(1f, 1f, 1f, alpha);
            }

            timer += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }
}

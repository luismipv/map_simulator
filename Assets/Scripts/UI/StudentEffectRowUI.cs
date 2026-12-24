using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StudentEffectRowUI : MonoBehaviour
{
    [Header("Componentes UI")]
    public Image iconImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI badgeText;
    public TextMeshProUGUI flavorPhraseText;
    public Image cardBackground;
    public Image badgeBackground;

    [Header("Colores")]
    public Color positiveColor = new Color(0.3098f, 0.6980f, 0.5254f, 1f);
    public Color negativeColor = new Color(0.9490f, 0.4274f, 0.4941f, 1f);
    public Color positiveBgColor = new Color(0.3098f, 0.6980f, 0.5254f, 0.15f);
    public Color negativeBgColor = new Color(0.9490f, 0.4274f, 0.4941f, 0.15f);

    public void SetupEffect(string title, string badge, string flavorPhrase, bool isPositive, Sprite icon = null)
    {
        UIThemeSO theme = UIThemeSO.Load();
        if (titleText != null)
        {
            UIThemeSO.ApplyFont(titleText, true);
            titleText.text = title;
            if (theme != null) titleText.color = theme.inkDark;
        }
        if (badgeText != null)
        {
            UIThemeSO.ApplyFont(badgeText, true);
            badgeText.text = badge;
        }
        if (flavorPhraseText != null)
        {
            UIThemeSO.ApplyFont(flavorPhraseText, false);
            flavorPhraseText.text = flavorPhrase;
            if (theme != null) flavorPhraseText.color = theme.inkMuted;
        }

        if (iconImage != null)
        {
            if (icon != null)
            {
                iconImage.sprite = icon;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }

        Color mainColor = isPositive
            ? (theme != null ? theme.inkGreen : positiveColor)
            : (theme != null ? theme.inkRed : negativeColor);
        Color bgColor = isPositive
            ? new Color32(214, 242, 224, 255)
            : new Color32(252, 220, 222, 255);

        if (badgeText != null) badgeText.color = mainColor;
        if (badgeBackground != null) badgeBackground.color = bgColor;
        if (cardBackground != null) cardBackground.color = bgColor;
    }
}

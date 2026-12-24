using UnityEngine;
using UnityEditor;
using TMPro;

[InitializeOnLoad]
public static class UIThemeAutoSetup
{
    private const string ThemePath = "Assets/Resources/UITheme.asset";

    static UIThemeAutoSetup()
    {
        EditorApplication.delayCall += EnsureThemeExists;
    }

    private static void EnsureThemeExists()
    {
        if (Application.isPlaying) return;
        UIThemeSO existing = AssetDatabase.LoadAssetAtPath<UIThemeSO>(ThemePath);
        if (existing == null || existing.cardPaper == null || existing.fontTitle == null)
        {
            RebuildThemeAsset();
        }
    }

    [MenuItem("MAP Simulator/Rebuild UI Theme Asset")]
    public static void RebuildThemeAsset()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(ThemePath);
        bool created = false;
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UIThemeSO>();
            created = true;
        }

        theme.cardPaper = LoadSprite("Assets/Graphics/UI/Cards/card_paper.png");
        theme.cardManila = LoadSprite("Assets/Graphics/UI/Cards/card_manila.png");
        theme.folderBody = LoadSprite("Assets/Graphics/UI/Cards/folder_body.png");

        theme.btnMint = LoadSprite("Assets/Graphics/UI/Buttons/btn_mint_blank.png");
        theme.btnSky = LoadSprite("Assets/Graphics/UI/Buttons/btn_sky_blank.png");
        theme.btnLemon = LoadSprite("Assets/Graphics/UI/Buttons/btn_lemon_blank.png");
        theme.btnPink = LoadSprite("Assets/Graphics/UI/Buttons/btn_pink_blank.png");
        theme.btnPaper = LoadSprite("Assets/Graphics/UI/Buttons/btn_paper_blank.png");

        theme.postitYellow = LoadSprite("Assets/Graphics/UI/PostIts/postit_yellow.png");
        theme.postitMint = LoadSprite("Assets/Graphics/UI/PostIts/postit_mint.png");
        theme.postitSky = LoadSprite("Assets/Graphics/UI/PostIts/postit_sky.png");
        theme.postitPink = LoadSprite("Assets/Graphics/UI/PostIts/postit_pink.png");
        theme.postitOrange = LoadSprite("Assets/Graphics/UI/PostIts/postit_orange.png");
        theme.postitPurple = LoadSprite("Assets/Graphics/UI/PostIts/postit_purple.png");

        theme.decorPaperclip = LoadSprite("Assets/Graphics/UI/Decor/decor_paperclip.png");
        theme.decorPushpin = LoadSprite("Assets/Graphics/UI/Decor/decor_pushpin.png");

        theme.fontTitle = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/LilitaOne-Regular SDF.asset");
        theme.fontBody = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/Baloo2-VariableFont_wght SDF.asset");

        if (created)
        {
            AssetDatabase.CreateAsset(theme, ThemePath);
        }
        else
        {
            EditorUtility.SetDirty(theme);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("✅ [UIThemeAutoSetup] UITheme.asset generado/actualizado en Assets/Resources/UITheme.asset");
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

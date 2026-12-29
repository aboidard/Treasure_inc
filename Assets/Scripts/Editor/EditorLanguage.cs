using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Remembers the language chosen in the editor (menu of the Game view or menu Treasure Inc > Langue en jeu): Play
/// starts in it (see EditorLocaleSelector).
/// </summary>
[InitializeOnLoad]
public static class EditorLanguage
{
    static EditorLanguage()
    {
        EditorApplication.delayCall += () => LocalizationSettings.SelectedLocaleChanged += Remember;
    }

    private static void Remember(Locale locale)
    {
        if (locale != null) EditorPrefs.SetString(EditorLocaleSelector.PREF, locale.Identifier.Code);
    }

    [MenuItem("Treasure Inc/Langue en jeu/Celle de l'ordinateur")]
    private static void System() => EditorPrefs.DeleteKey(EditorLocaleSelector.PREF);

    [MenuItem("Treasure Inc/Langue en jeu/English")]
    private static void English() => EditorPrefs.SetString(EditorLocaleSelector.PREF, "en");

    [MenuItem("Treasure Inc/Langue en jeu/Français")]
    private static void French() => EditorPrefs.SetString(EditorLocaleSelector.PREF, "fr");

    [MenuItem("Treasure Inc/Langue en jeu/Português")]
    private static void Portuguese() => EditorPrefs.SetString(EditorLocaleSelector.PREF, "pt");
}

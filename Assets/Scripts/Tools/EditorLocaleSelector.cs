using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// First of the startup selectors: in the editor, the language last chosen in the Game view (or with the menu
/// Treasure Inc > Langue en jeu), so that Play does not go back to the language of the computer. Does nothing in a
/// build: the language of the device is used.
/// </summary>
[Serializable]
public class EditorLocaleSelector : IStartupLocaleSelector
{
    public const string PREF = "TreasureInc.EditorLanguage";

    public Locale GetStartupLocale(ILocalesProvider availableLocales)
    {
#if UNITY_EDITOR
        string code = UnityEditor.EditorPrefs.GetString(PREF, "");
        return code == "" ? null : availableLocales.GetLocale(code);
#else
        return null;
#endif
    }
}

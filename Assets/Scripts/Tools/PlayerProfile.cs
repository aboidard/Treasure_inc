using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Profils de joueur, à choisir dans l'éditeur seulement : chaque profil a ses propres clés PlayerPrefs.
/// Le profil principal (nom vide) garde les clés d'origine ; dans un build, c'est lui en production, et le profil
/// « dev » sur le serveur de DEV (voir GameServer) : le compte de production n'est pas touché par un test interne.
/// </summary>
public static class PlayerProfile
{
    public const string Main = "";

#if UNITY_EDITOR
    const string CurrentPref = "TreasureInc.PlayerProfile.Current";
    const string ListPref = "TreasureInc.PlayerProfile.List";

    public static string Current
    {
        get => UnityEditor.EditorPrefs.GetString(CurrentPref, Main);
        set => UnityEditor.EditorPrefs.SetString(CurrentPref, value ?? Main);
    }

    /// <summary>Profils créés, hors profil principal.</summary>
    public static List<string> All
    {
        get => UnityEditor.EditorPrefs.GetString(ListPref, "")
            .Split('|').Where(p => p != "").ToList();
        set => UnityEditor.EditorPrefs.SetString(ListPref, string.Join("|", value));
    }
#else
    public static string Current => GameServer.IsDev ? GameServer.DevProfile : Main;
#endif

    /// <summary>Nom de la clé PlayerPrefs pour le profil courant.</summary>
    public static string Key(string key) => KeyFor(Current, key);

    public static string KeyFor(string profile, string key) =>
        string.IsNullOrEmpty(profile) ? key : key + "@" + profile;
}

using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Treasure Inc > Profils de joueur : choisir le joueur de test utilisé en Play mode.
/// Un profil neuf n'a pas de clés : au lancement, le jeu crée un nouveau joueur.
/// </summary>
public class PlayerProfileWindow : EditorWindow
{
    static readonly string[] Keys = { "publicKey", "privateKey" };

    string newName = "";

    [MenuItem("Treasure Inc/Profils de joueur")]
    static void Open() => GetWindow<PlayerProfileWindow>("Profils de joueur");

    void OnGUI()
    {
        EditorGUILayout.LabelField("Profil actif", Label(PlayerProfile.Current), EditorStyles.boldLabel);
        if (EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("Le changement de profil se fait hors Play mode.", MessageType.Info);
        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
        {
            ProfileRow(PlayerProfile.Main);
            foreach (var profile in PlayerProfile.All)
                ProfileRow(profile);

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            newName = EditorGUILayout.TextField("Nouveau profil", newName);
            bool valid = Regex.IsMatch(newName, "^[A-Za-z0-9_-]+$") && !PlayerProfile.All.Contains(newName);
            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button("Créer et activer", GUILayout.Width(120)))
                {
                    var all = PlayerProfile.All;
                    all.Add(newName);
                    PlayerProfile.All = all;
                    PlayerProfile.Current = newName;
                    newName = "";
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    void ProfileRow(string profile)
    {
        bool active = profile == PlayerProfile.Current;
        bool hasUser = PlayerPrefs.HasKey(PlayerProfile.KeyFor(profile, "publicKey"));

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField((active ? "● " : "   ") + Label(profile),
            hasUser ? "joueur créé" : "nouveau joueur au lancement");

        using (new EditorGUI.DisabledScope(active))
        {
            if (GUILayout.Button("Activer", GUILayout.Width(70)))
                PlayerProfile.Current = profile;
        }

        using (new EditorGUI.DisabledScope(profile == PlayerProfile.Main))
        {
            if (GUILayout.Button("Supprimer", GUILayout.Width(80)) && EditorUtility.DisplayDialog(
                    "Supprimer le profil",
                    $"Supprimer le profil « {profile} » et ses clés ? Le joueur restera en base mais ne sera plus accessible depuis ce poste.",
                    "Supprimer", "Annuler"))
            {
                foreach (var key in Keys)
                    PlayerPrefs.DeleteKey(PlayerProfile.KeyFor(profile, key));
                PlayerPrefs.Save();

                var all = PlayerProfile.All;
                all.Remove(profile);
                PlayerProfile.All = all;
                if (active)
                    PlayerProfile.Current = PlayerProfile.Main;
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    static string Label(string profile) => profile == PlayerProfile.Main ? "Principal" : profile;
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>The skins of the interface, and the one the player chose, kept on the device. A change is seen at once.</summary>
public static class UISkins
{
    private const string Folder = "Skins";
    private const string ChoicePref = "TreasureInc.InterfaceSkin";

    private static List<UISkin> all;
    private static UISkin current;

    /// <summary>Raised once another skin is chosen, after Current changed.</summary>
    public static event Action Changed;

    /// <summary>The skins that can be chosen here, in their order.</summary>
    public static IReadOnlyList<UISkin> All
    {
        get
        {
            if (all == null)
            {
                bool development = Application.isEditor || Debug.isDebugBuild;
                all = Resources.LoadAll<UISkin>(Folder)
                    .Where(skin => development || !skin.developmentOnly)
                    .OrderBy(skin => skin.developmentOnly).ThenBy(skin => skin.order).ToList();
                if (all.Count == 0)
                {
                    Debug.LogError("No skin in Resources/" + Folder);
                    all.Add(ScriptableObject.CreateInstance<UISkin>());
                }
            }
            return all;
        }
    }

    /// <summary>The chosen skin; the first one until the player chooses, or when the chosen one is gone.</summary>
    public static UISkin Current
    {
        get
        {
            // the scene shows the default skin outside of the play mode
            if (!Application.isPlaying) return All[0];
            if (current == null)
            {
                string chosen = PlayerPrefs.GetString(ChoicePref, "");
                current = All.FirstOrDefault(skin => skin.id == chosen) ?? All[0];
            }
            return current;
        }
    }

    /// <summary>Whether there is a choice to offer.</summary>
    public static bool HasChoice => All.Count > 1;

    public static void Choose(UISkin skin)
    {
        if (skin == null || skin == Current) return;
        current = skin;
        PlayerPrefs.SetString(ChoicePref, skin.id);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// <summary>The skin after the current one, and the first one after the last.</summary>
    public static void ChooseNext()
    {
        int index = All.ToList().IndexOf(Current);
        Choose(All[(index + 1) % All.Count]);
    }

#if UNITY_EDITOR
    // a play mode without domain reload keeps the statics; a skin edited or added is read again
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget()
    {
        all = null;
        current = null;
        Changed = null;
    }
#endif
}

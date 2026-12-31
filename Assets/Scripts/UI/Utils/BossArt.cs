using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The frames of a boss of a raid: a sheet of Resources/Sprites/Bosses named like the boss (its "kind", decided by the
/// engine: never rename one), sliced in frames from top to bottom. The troll of the expeditions stands in for a boss
/// whose sheet is missing.
/// </summary>
public static class BossArt
{
    /// <summary>Standing, waiting for its turn.</summary>
    public const int IDLE = 0;
    /// <summary>Its club raised: it charges its big blow.</summary>
    public const int WINDUP = 1;
    /// <summary>The blow itself: the big one, or an ordinary attack.</summary>
    public const int STRIKE = 2;
    /// <summary>Hurt: shown when the boss takes a critical hit.</summary>
    public const int HURT = 3;
    /// <summary>On its way in or out of its shell; only on the sheet of a boss that has one.</summary>
    public const int HIDING = 4;
    /// <summary>Shut in its shell; only on the sheet of a boss that has one.</summary>
    public const int SHUT = 5;

    private const string CHEST_CRAB = "crabe_coffre";

    private const string resourcePath = "Sprites/Bosses/";
    private const string fallbackMonster = "troll";
    private static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();

    /// <summary>
    /// Whether the boss looks to the right on its sheet: it is then turned over to face the party, which stands on the
    /// left of the screen.
    /// </summary>
    public static bool FacesRight(string kind)
    {
        return true;
    }

    /// <summary>Whether a few coins fall from the boss when it is hurt: it lives in a chest full of them.</summary>
    public static bool DropsCoins(string kind)
    {
        return kind == CHEST_CRAB;
    }

    /// <summary>A frame of the boss; the first one when the sheet has fewer.</summary>
    public static Sprite Frame(string kind, int frame)
    {
        Sprite[] frames = Frames(kind);
        if (frames.Length == 0) return null;
        return frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
    }

    /// <summary>The portrait of the boss: its first frame.</summary>
    public static Sprite Portrait(string kind)
    {
        return Frame(kind, IDLE);
    }

    private static Sprite[] Frames(string kind)
    {
        string key = string.IsNullOrEmpty(kind) ? "" : kind;
        if (sheets.TryGetValue(key, out Sprite[] known)) return known;

        // the frames come in the order of their names: fulbubulg_0, fulbubulg_1... from the top of the sheet
        Sprite[] frames = key.Length == 0 ? new Sprite[0] : Resources.LoadAll<Sprite>(resourcePath + key)
            .OrderBy(s => FrameNumber(s.name)).ToArray();
        if (frames.Length == 0)
        {
            Debug.LogWarning("Unknown boss or missing sprite sheet: " + resourcePath + key);
            Sprite monster = MonsterArt.Sprite(fallbackMonster);
            frames = monster != null ? new[] { monster } : new Sprite[0];
        }
        sheets[key] = frames;
        return frames;
    }

    private static int FrameNumber(string name)
    {
        int underscore = name.LastIndexOf('_');
        return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int number) ? number : 0;
    }
}

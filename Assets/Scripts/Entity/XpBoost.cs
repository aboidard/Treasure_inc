using System;
using UnityEngine;

/// <summary>
/// The experience bonus of the user, as the server tells it (login, use of a potion, claimed quest): while it lasts,
/// the characters earn factor (x1.5) times the experience of the expeditions whose chest is opened. A second bonus
/// does not raise the factor: it makes the bonus last longer. The client only counts the time down (XpBoostBar).
/// </summary>
public static class XpBoost
{
    /// <summary>The name of the potion of experience, as the server sends it: the item that gives the bonus.</summary>
    public const string PotionName = "item.xp_potion.name";

    private static float endsAt;
    private static float duration = 1f;

    public static float Factor { get; private set; } = 1.5f;

    /// <summary>Raised each time the server told the bonus.</summary>
    public static event Action Changed;

    /// <summary>The seconds the bonus still lasts; 0 without a bonus.</summary>
    public static float SecondsLeft => Mathf.Max(0f, endsAt - Time.realtimeSinceStartup);

    public static bool Active => SecondsLeft > 0f;

    /// <summary>How full the bar is: 1 when the bonus was last given or made longer, 0 at its end.</summary>
    public static float Fraction => Mathf.Clamp01(SecondsLeft / duration);

    /// <summary>
    /// The bonus the server sent; null when the user has none. The time left is counted from now, whatever the clock
    /// of the device says.
    /// </summary>
    public static void Apply(XpBoostAPI boost)
    {
        if (boost == null || boost.remaining <= 0)
        {
            endsAt = 0f;
        }
        else
        {
            endsAt = Time.realtimeSinceStartup + boost.remaining;
            duration = Mathf.Max(1f, Mathf.Max(boost.duration, boost.remaining));
            if (boost.factor > 1f) Factor = boost.factor;
        }
        Changed?.Invoke();
    }

    /// <summary>Whether the item is a potion of experience: it can be used from its description.</summary>
    public static bool IsPotion(Item item)
    {
        return item != null && !item.IsEquipable && item.name == PotionName;
    }

    /// <summary>"x1.5" in the language of the device.</summary>
    public static string FactorText => "x" + Factor.ToString("0.##", L.Culture);
}

/// <summary>The experience bonus the server sends: seconds left, and seconds from its last extension to its end.</summary>
[Serializable]
public class XpBoostAPI
{
    public float factor { get; set; }
    public string endsAt { get; set; }
    public long remaining { get; set; }
    public long duration { get; set; }
}

/// <summary>The answer to a used item: the id of the item used up and the bonus afterwards.</summary>
[Serializable]
public class UseItemResponse
{
    public int item { get; set; }
    public XpBoostAPI xpBoost { get; set; }
}

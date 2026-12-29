using System.Collections.Generic;

/// <summary>
/// The path of seven stamps of the user, one per day, as the API answers it. The server alone knows the day, what each
/// stamp gives and the chances of the big wheel; the client shows what it received (StampsPanel).
/// </summary>
[System.Serializable]
public class StampsAPI
{
    /// <summary>The number of the path: it only grows, and is sent back with a stamp.</summary>
    public int map { get; set; }
    /// <summary>The place drawn behind the path: "mordak", "gardakan" or "ondrakar".</summary>
    public string location { get; set; }
    /// <summary>How many stamps are on the path, from 0 to 7.</summary>
    public int stamps { get; set; }
    /// <summary>Whether the stamp of the day is still to take.</summary>
    public bool available { get; set; }
    /// <summary>In seconds: the next day of the server.</summary>
    public int resetIn { get; set; }
    /// <summary>The part of the wheel that was won, from 0; only on a path that is over.</summary>
    public int? won { get; set; }
    /// <summary>What each of the seven stamps gives.</summary>
    public List<StampLotAPI> lots { get; set; }
    /// <summary>The parts of the wheel, clockwise, the first one at the top.</summary>
    public List<StampLotAPI> wheel { get; set; }

    public bool IsOver => stamps >= lots.Count;
}

[System.Serializable]
public class StampLotAPI
{
    /// <summary>"money", "gems", "ore", "xp_potion", "treasure_map", "equipment", or "wheel" for the last stamp.</summary>
    public string kind { get; set; }
    public int amount { get; set; }
    /// <summary>"common"... "legendary"; null when it has none.</summary>
    public string rarity { get; set; }
    /// <summary>Its sprite; null when the client chooses it.</summary>
    public int? graphics { get; set; }
    /// <summary>In percent, for a part of the wheel.</summary>
    public double chance { get; set; }
}

/// <summary>The answer to a stamp: the path as it is now, what was given, and the balances of the user afterwards.</summary>
[System.Serializable]
public class StampClaimResponse : StampsAPI
{
    public int stamp { get; set; }
    public JournalGivenAPI reward { get; set; }
    public int money { get; set; }
    public int gems { get; set; }
    public MaterialsAPI materials { get; set; }
}

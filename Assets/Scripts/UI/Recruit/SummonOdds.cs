using System;
using UnityEngine;

/// <summary>What the player is asked for before a summoning: a promise on the best character drawn, or none.</summary>
public enum OfferingMessage
{
    /// <summary>"Jeter": promises nothing.</summary>
    Throw,
    /// <summary>"Jeter" in gold: an A at least.</summary>
    GoldThrow,
    /// <summary>"Jeter" in rainbow: an S at least.</summary>
    RainbowThrow,
    /// <summary>"Balancer !" in rainbow: an SS at least.</summary>
    RainbowHurl,
}

/// <summary>What happens around the well once the coins or the gems are thrown.</summary>
public enum OfferingOmen { None, Rat, Ghosts, Grimoire, Pentacle, Fishing, Hand, FrozenTime }

/// <summary>
/// The chances of each message and of each omen of a summoning (SummonOffering), by the best rank of its draws. The
/// draws are already made by the server: this only chooses how they are announced, and changes nothing to them.
/// Resources/SummonOdds holds the table, to be set in the editor. Whatever it says, a message or an omen that
/// promises a rank is never chosen under this rank (see Promise).
/// </summary>
[CreateAssetMenu(menuName = "Treasure Inc/Summon odds")]
public class SummonOdds : ScriptableObject
{
    private const string Asset = "SummonOdds";

    /// <summary>The weights for a best rank: a chance is a weight divided by the sum of its group.</summary>
    [Serializable]
    public class Row
    {
        [Tooltip("The best rank of the draws")]
        public string rank;
        [Header("Message")]
        public float normal;
        [Tooltip("Promises an A at least")]
        public float gold;
        [Tooltip("Promises an S at least")]
        public float rainbow;
        [Tooltip("\"Balancer !\": promises an SS at least")]
        public float hurl;
        [Header("Omen")]
        public float nothing;
        public float rat;
        public float ghosts;
        [Tooltip("Promises an A at least")]
        public float grimoire;
        [Tooltip("Promises an S at least")]
        public float pentacle;
        [Tooltip("Marius and his fishing rod")]
        public float fishing;
        [Tooltip("The hand of a skeleton: promises an A at least")]
        public float hand;
        [Tooltip("Promises an SS at least")]
        public float frozenTime;
        [Header("Number of ghosts, from 1 to 5")]
        public float[] ghostCounts;
    }

    [Tooltip("From D to SSS")]
    public Row[] rows =
    {
        NewRow("D", 100, 0, 0, 0, 66, 14, 10, 0, 0, 10, 0, 0, 50, 30, 14, 5, 1),
        NewRow("C", 100, 0, 0, 0, 66, 14, 10, 0, 0, 10, 0, 0, 50, 30, 14, 5, 1),
        NewRow("B", 100, 0, 0, 0, 60, 14, 15, 0, 0, 11, 0, 0, 40, 30, 18, 9, 3),
        NewRow("A", 60, 40, 0, 0, 45, 8, 20, 11, 0, 7, 9, 0, 25, 30, 25, 14, 6),
        NewRow("S", 45, 35, 20, 0, 30, 6, 20, 16, 9, 5, 14, 0, 15, 20, 30, 22, 13),
        NewRow("SS", 35, 25, 25, 15, 20, 4, 15, 15, 18, 3, 13, 12, 10, 15, 25, 27, 23),
        NewRow("SSS", 20, 20, 30, 30, 10, 3, 11, 14, 24, 2, 12, 24, 5, 10, 20, 30, 35),
    };

    private static SummonOdds instance;

    /// <summary>The table of the game; the one written above when the asset is missing.</summary>
    public static SummonOdds Current
    {
        get
        {
            if (instance == null) instance = Resources.Load<SummonOdds>(Asset);
            if (instance == null) instance = CreateInstance<SummonOdds>();
            return instance;
        }
    }

    /// <summary>The tier (see CharacterRank) a message promises; 0: nothing.</summary>
    public static int Promise(OfferingMessage message)
    {
        switch (message)
        {
            case OfferingMessage.GoldThrow: return CharacterRank.Tier("A");
            case OfferingMessage.RainbowThrow: return CharacterRank.Tier("S");
            case OfferingMessage.RainbowHurl: return CharacterRank.Tier("SS");
            default: return 0;
        }
    }

    /// <summary>The tier an omen promises; 0: nothing.</summary>
    public static int Promise(OfferingOmen omen)
    {
        switch (omen)
        {
            case OfferingOmen.Grimoire:
            case OfferingOmen.Hand: return CharacterRank.Tier("A");
            case OfferingOmen.Pentacle: return CharacterRank.Tier("S");
            case OfferingOmen.FrozenTime: return CharacterRank.Tier("SS");
            default: return 0;
        }
    }

    /// <summary>The message for a best tier drawn.</summary>
    /// <param name="roll">from 0 to 1</param>
    public OfferingMessage PickMessage(int best, float roll)
    {
        Row row = RowOf(best);
        if (row == null) return OfferingMessage.Throw;
        return (OfferingMessage)Pick(new[] { row.normal, row.gold, row.rainbow, row.hurl },
            i => Promise((OfferingMessage)i) <= best, roll);
    }

    /// <summary>The omen for a best tier drawn.</summary>
    public OfferingOmen PickOmen(int best, float roll)
    {
        Row row = RowOf(best);
        if (row == null) return OfferingOmen.None;
        return (OfferingOmen)Pick(
            new[] { row.nothing, row.rat, row.ghosts, row.grimoire, row.pentacle, row.fishing, row.hand, row.frozenTime },
            i => Promise((OfferingOmen)i) <= best, roll);
    }

    /// <summary>How many ghosts come out, from 1 to 5.</summary>
    public int PickGhosts(int best, float roll)
    {
        Row row = RowOf(best);
        if (row == null || row.ghostCounts == null || row.ghostCounts.Length == 0) return 1;
        return 1 + Pick(row.ghostCounts, i => true, roll);
    }

    private Row RowOf(int tier)
    {
        return rows != null && tier >= 0 && tier < rows.Length ? rows[tier] : null;
    }

    /// <summary>The index of a weight drawn among those allowed; 0, which never promises anything, without any.</summary>
    private static int Pick(float[] weights, Func<int, bool> allowed, float roll)
    {
        float total = 0f;
        for (int i = 0; i < weights.Length; i++)
        {
            if (allowed(i)) total += Mathf.Max(0f, weights[i]);
        }
        float left = Mathf.Clamp01(roll) * total;
        int last = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            if (!allowed(i) || weights[i] <= 0f) continue;
            last = i;
            left -= weights[i];
            if (left < 0f) return i;
        }
        return last;
    }

    private static Row NewRow(string rank, float normal, float gold, float rainbow, float hurl,
        float nothing, float rat, float ghosts, float grimoire, float pentacle,
        float fishing, float hand, float frozenTime, params float[] ghostCounts)
    {
        return new Row
        {
            rank = rank, normal = normal, gold = gold, rainbow = rainbow, hurl = hurl,
            nothing = nothing, rat = rat, ghosts = ghosts, grimoire = grimoire, pentacle = pentacle,
            fishing = fishing, hand = hand, frozenTime = frozenTime, ghostCounts = ghostCounts,
        };
    }
}

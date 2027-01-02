using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A character of the user: who it is (the engine defines the characters, see its CharacterCatalog), what it
/// wears, by slot number, and the expedition it is leading, if any.
/// </summary>
public class GameCharacter : Awakening
{
    /// <summary>Number of the character in the catalog of the server, from 1.</summary>
    public int num;
    public string name;
    /// <summary>The English name written in the administration; null when none.</summary>
    public string nameEn;
    /// <summary>The Portuguese one, likewise.</summary>
    public string namePt;
    /// <summary>The name in the language of the game.</summary>
    public string DisplayName => L.CharacterName(num, name, nameEn, namePt);
    /// <summary>"D" to "SSS", see CharacterRank.</summary>
    public string rank;
    /// <summary>How many times the user obtained the character: more than 1 after a duplicate was drawn.</summary>
    public int copies = 1;
    /// <summary>What its duplicates give, one tier after the other; null from an older server.</summary>
    public List<TierAPI> tiers;
    /// <summary>From 1 to 100: it grows with the experience earned in expeditions.</summary>
    public int level = 1;
    /// <summary>The experience earned since the level was reached.</summary>
    public int xp;
    /// <summary>The experience the level takes; 0 at the highest level.</summary>
    public int xpNext;
    /// <summary>
    /// The stats of the character itself at its level, with the keys of the stats of an item
    /// ("for", "con", "agi", "luk").
    /// </summary>
    public Dictionary<string, object> stats;
    /// <summary>The ids of the skills the character has by itself, whatever it wears (see Equipment.SkillDescription).</summary>
    public List<string> skills = new List<string>();
    /// <summary>What the character is worth in a fight, equipment included; null from a server older than the fights.</summary>
    public CombatStatsAPI combat;
    public Sprite graphics;
    /// <summary>Null unless the character is on an expedition whose chest is not opened yet.</summary>
    public string expeditionId;
    /// <summary>When its expedition comes back by itself (UTC); null when it is available or the server did not tell.</summary>
    public System.DateTime? expeditionReadyAt;
    public Dictionary<int, Item> equipment = new Dictionary<int, Item>();

    public bool IsAvailable => string.IsNullOrEmpty(expeditionId);

    /// <summary>"En expédition", with the time left before it comes back when it is known.</summary>
    public string AwayText
    {
        get
        {
            float left = ServerTime.SecondsUntil(expeditionReadyAt);
            return (left > 0f ? L.F("character.away_back", Quest.Duration(left)) : L.T("character.away"));
        }
    }

    public bool IsMaxLevel => xpNext <= 0;

    /// <summary>The sum of its stats, equipment included.</summary>
    public int Power => global::Equipment.Power(stats, equipment.Values);

    /// <summary>Chosen by the user, see CharacterFavorites.</summary>
    public bool IsFavorite => CharacterFavorites.Contains(num);

    /// <summary>"Niveau 12   50 / 200 XP", or "Niveau 100 (max)".</summary>
    public string LevelText => (IsMaxLevel ? L.F("character.level_max", level) : L.F("character.level_xp", level, UIBuilder.Number(xp), UIBuilder.Number(xpNext)));

    public Item Equipped(int slot)
    {
        return equipment.TryGetValue(slot, out Item item) ? item : null;
    }
}

/// <summary>
/// The ranks of the characters, from the weakest to the strongest. The tier of a rank is its place in this
/// order (0 for D, 6 for SSS): the higher it is, the more impressive the summoning of the character.
/// </summary>
public static class CharacterRank
{
    private static readonly string[] ranks = { "D", "C", "B", "A", "S", "SS", "SSS" };

    private static readonly Color[] colors =
    {
        new Color(0.66f, 0.68f, 0.72f), // D: grey
        new Color(0.38f, 0.85f, 0.45f), // C: green
        new Color(0.32f, 0.62f, 1f),    // B: blue
        new Color(0.74f, 0.45f, 1f),    // A: purple
        new Color(1f, 0.82f, 0.25f),    // S: gold
        new Color(1f, 0.42f, 0.2f),     // SS: fire
        new Color(1f, 0.3f, 0.75f),     // SSS: shown as a rainbow where it can move, this color elsewhere
    };

    public const int TIER_MAX = 6;

    /// <summary>0 for D (and for an unknown rank) to 6 for SSS.</summary>
    public static int Tier(string rank)
    {
        int tier = System.Array.IndexOf(ranks, rank);
        return tier < 0 ? 0 : tier;
    }

    public static Color Color(string rank)
    {
        return Color(Tier(rank));
    }

    /// <summary>The color of a rank written on a panel of the interface.</summary>
    public static Color TextColor(string rank)
    {
        Color[] texts = UISkins.Current.rankText;
        int tier = Tier(rank);
        return tier < texts.Length ? texts[tier] : colors[tier];
    }

    public static Color Color(int tier)
    {
        return colors[Mathf.Clamp(tier, 0, TIER_MAX)];
    }

    /// <summary>The color of a rank at a moment: the SSS cycles through the rainbow.</summary>
    public static Color AnimatedColor(int tier, float time)
    {
        return tier >= TIER_MAX ? UnityEngine.Color.HSVToRGB(Mathf.Repeat(time * 0.6f, 1f), 0.65f, 1f) : Color(tier);
    }

    /// <summary>The rank as a rich text in its color, e.g. for a description.</summary>
    public static string Colored(string rank)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(TextColor(rank)) + ">" + rank + "</color>";
    }
}

/// <summary>A character as sent by the API: its equipment is the item by slot number.</summary>
[System.Serializable]
public class CharacterAPI : Awakening
{
    public int num { get; set; }
    public string name { get; set; }
    /// <summary>The English text written in the administration; null when none (or from an older server).</summary>
    public string nameEn { get; set; }
    /// <summary>The Portuguese one, likewise.</summary>
    public string namePt { get; set; }
    public string rank { get; set; }
    public Dictionary<string, object> stats { get; set; }
    public List<string> skills { get; set; }
    public CombatStatsAPI combat { get; set; }
    public int level { get; set; }
    public int xp { get; set; }
    public int xpNext { get; set; }
    public int copies { get; set; }
    /// <summary>What its duplicates give; null from an older server.</summary>
    public List<TierAPI> tiers { get; set; }
    public string expeditionId { get; set; }
    /// <summary>When its expedition comes back by itself (ISO-8601, UTC); null from an older server.</summary>
    public string expeditionReadyAt { get; set; }
    public Dictionary<string, ItemAPI> equipment { get; set; }
    /// <summary>In a portal: it is about this character, announced when it is drawn (FeaturedCutIn); false from an older server.</summary>
    public bool featured { get; set; }
    /// <summary>In a portal: its chance of being drawn, in percent.</summary>
    public double rate { get; set; }
}

/// <summary>
/// A character as it fights, computed by the server from its stats, its skills and its equipment.
/// </summary>
[System.Serializable]
public class CombatStatsAPI
{
    public int hp { get; set; }
    public int attack { get; set; }
    public int defense { get; set; }
    /// <summary>Milliseconds between two attacks.</summary>
    public int interval { get; set; }
    /// <summary>Chance of a critical hit, in percent.</summary>
    public int crit { get; set; }
    /// <summary>Chance to dodge a hit, in percent.</summary>
    public int dodge { get; set; }

    /// <summary>"PV 84   Attaque 14   Défense 3" then "1 attaque / 1,7 s   Critique 6%".</summary>
    public string Describe()
    {
        string text = L.F("combat.stats", hp, attack, defense)
            + "\n" + L.F("combat.interval", L.Decimal(interval / 1000f, "0.0"))
            + "   " + L.F("combat.crit", crit);
        if (dodge > 0) text += "   " + L.F("combat.dodge", dodge);
        return text;
    }
}

/// <summary>
/// What an expedition brought to its character, as sent by the API when its chest is opened: the experience
/// gained, then the level, the experience in this level and the stats of the character afterwards.
/// </summary>
[System.Serializable]
public class XpGainAPI
{
    /// <summary>Number of the character.</summary>
    public int character { get; set; }
    /// <summary>0 for a character at the highest level.</summary>
    public int gained { get; set; }
    public int levelBefore { get; set; }
    public int level { get; set; }
    public int xp { get; set; }
    /// <summary>0 at the highest level.</summary>
    public int xpNext { get; set; }
    public Dictionary<string, object> statsBefore { get; set; }
    public Dictionary<string, object> stats { get; set; }
}

/// <summary>A portal the characters are summoned from, as sent by the API.</summary>
[System.Serializable]
public class PortalAPI
{
    public string id { get; set; }
    public string name { get; set; }
    /// <summary>The English text written in the administration; null when none (or from an older server).</summary>
    public string nameEn { get; set; }
    /// <summary>The Portuguese one, likewise.</summary>
    public string namePt { get; set; }
    /// <summary>
    /// A sprite of Resources/Portals, or the URL of a picture, shown instead of the animated rings; null: the rings.
    /// </summary>
    public string image { get; set; }
    /// <summary>Price of one draw, in currency.</summary>
    public int cost { get; set; }
    /// <summary>What the draws are paid with: "gems", or "money" for the gold of the game.</summary>
    public string currency { get; set; }

    /// <summary>The draws are paid in gold rather than in gems.</summary>
    public bool PaidInGold => currency == "money";
    /// <summary>How many draws the "several draws at once" request makes.</summary>
    public int multi { get; set; }
    /// <summary>The chance of each rank, from the strongest to the weakest.</summary>
    public List<RankRateAPI> rates { get; set; }
    /// <summary>Every character the portal can give.</summary>
    public List<CharacterAPI> characters { get; set; }
    /// <summary>What the portal guarantees after enough draws; null when nothing (or from an older server).</summary>
    public PityAPI pity { get; set; }
    /// <summary>The tokens each draw gives; null from an older server, which has neither tokens nor exchange.</summary>
    public int? tokens { get; set; }
    /// <summary>The price in gems of the one draw a day at the discount; null when the portal has none (or from an older server).</summary>
    public int? discountCost { get; set; }
}

/// <summary>The guarantee of a portal: a character of this rank or better, at this draw at the latest.</summary>
[System.Serializable]
public class PityAPI
{
    public string rank { get; set; }
    public int draws { get; set; }
}

/// <summary>What the summons gave the user beside the characters: its tokens, and where it is from each guarantee.</summary>
[System.Serializable]
public class SummonsAPI
{
    /// <summary>The tokens of the user, the same for every portal.</summary>
    public int tokens { get; set; }
    /// <summary>By portal, the draws made since the last character of the guaranteed rank; absent: none.</summary>
    public Dictionary<string, int> pity { get; set; }
    /// <summary>The ids of the portals whose daily discount is still to use today; null from an older server.</summary>
    public List<string> discounts { get; set; }
    /// <summary>
    /// The tokens the duplicates in excess gave when they were converted, until the player has read it
    /// (see CharacterManager.TellConversion); 0 the rest of the time, and from an older server.
    /// </summary>
    public int convertedTokens { get; set; }
    /// <summary>The characters that can be bought with tokens now.</summary>
    public List<ExchangeOfferAPI> characters { get; set; }
}

/// <summary>A character to buy with tokens.</summary>
[System.Serializable]
public class ExchangeOfferAPI : Awakening
{
    public int num { get; set; }
    public string name { get; set; }
    public string nameEn { get; set; }
    public string namePt { get; set; }
    public string rank { get; set; }
    public int price { get; set; }
    /// <summary>How many times the user has it; 0: not yet.</summary>
    public int copies { get; set; }
    /// <summary>The copies that reach the last tier of its duplicates: no more can be bought.</summary>
    public int maxCopies { get; set; }

    public bool IsComplete => copies >= maxCopies;
    public string DisplayName => L.CharacterName(num, name, nameEn, namePt);
}

[System.Serializable]
public class ExchangeRequest
{
    public int num { get; set; }
    /// <summary>The copies the user sees: the server refuses an order sent twice.</summary>
    public int copies { get; set; }
}

/// <summary>The answer to an exchange. Refused, only summons (up to date) and price are there.</summary>
[System.Serializable]
public class ExchangeResponse
{
    public DrawAPI draw { get; set; }
    public int price { get; set; }
    public int tokens { get; set; }
    public SummonsAPI summons { get; set; }
    public List<CharacterAPI> characters { get; set; }
}

[System.Serializable]
public class RankRateAPI
{
    public string rank { get; set; }
    public double percent { get; set; }
}

[System.Serializable]
public class RecruitRequest
{
    public string portal { get; set; }
    public int count { get; set; }
    /// <summary>The draw of the daily discount.</summary>
    public bool discount { get; set; }
}

/// <summary>The answer to a recruitment: the characters drawn, in order, and the state of the user afterwards.</summary>
[System.Serializable]
public class RecruitResponse
{
    public List<DrawAPI> draws { get; set; }
    /// <summary>What the draws were paid with: "gems" or "money".</summary>
    public string currency { get; set; }
    /// <summary>The gems of the user after the draws, when they were paid in gems.</summary>
    public int? gems { get; set; }
    /// <summary>The gold of the user after the draws, when they were paid in gold.</summary>
    public int? money { get; set; }
    public List<CharacterAPI> characters { get; set; }
    /// <summary>The tokens of the user after the draws; null from an older server.</summary>
    public int? tokens { get; set; }
    /// <summary>The draws made in this portal since the last character of the guaranteed rank.</summary>
    public int? pity { get; set; }
}

/// <summary>A character drawn: new for the user, or a duplicate of one it already had.</summary>
[System.Serializable]
public class DrawAPI : Awakening
{
    public int num { get; set; }
    public string name { get; set; }
    /// <summary>The English text written in the administration; null when none (or from an older server).</summary>
    public string nameEn { get; set; }
    /// <summary>The Portuguese one, likewise.</summary>
    public string namePt { get; set; }
    public string rank { get; set; }
    public Dictionary<string, object> stats { get; set; }
    public bool isNew { get; set; }
    /// <summary>It came from the guarantee of the portal.</summary>
    public bool guaranteed { get; set; }
    public int copies { get; set; }
    /// <summary>The copies beyond the first one; 0 for a new character.</summary>
    public int duplicates { get; set; }
    /// <summary>What this duplicate gave: the tiers it made the character reach; empty most of the time, null from an older server.</summary>
    public List<TierAPI> tiersReached { get; set; }
    /// <summary>The bonus of all the duplicates of the character on its stats, in percent.</summary>
    public double statsPercent { get; set; }

    /// <summary>The draw lit a star: the last of those of "stars".</summary>
    public bool starGained { get; set; }
    /// <summary>The character was at its maximum: the tokens given instead of a copy; 0 otherwise.</summary>
    public int duplicateTokens { get; set; }

    /// <summary>The duplicates between the last star lit and the next one; at least 1.</summary>
    public int StarSpan => System.Math.Max(1, HasStars && !IsAwakened ? starsAt[stars.Value] - LastStarAt : 1);
    /// <summary>The duplicates since the last star lit.</summary>
    public int StarProgress => System.Math.Max(0, duplicates - LastStarAt);
    private int LastStarAt => HasStars && stars.Value > 0 ? starsAt[System.Math.Min(stars.Value, MaxStars) - 1] : 0;

    public bool BrokeATier => tiersReached != null && tiersReached.Count > 0;
}

/// <summary>
/// A tier of the duplicates of a character: once the user has that many duplicates, the character gets either a bonus
/// on all its stats (statsPercent, in percent; the tiers reached add up) or one more skill (skill).
/// </summary>
[System.Serializable]
public class TierAPI
{
    public int duplicates { get; set; }
    public double? statsPercent { get; set; }
    public string skill { get; set; }

    /// <summary>What the tier gives, as shown to the player: "+2 % sur toutes les stats", "Nouvelle compétence : Épines".</summary>
    public string Describe()
    {
        if (!string.IsNullOrEmpty(skill)) return L.F("tier.skill", Equipment.SkillName(skill));
        double percent = statsPercent ?? 0;
        return L.F("tier.stats", L.Decimal(percent, "0.##"));
    }
}

[System.Serializable]
public class EquipItemRequest
{
    public int slot { get; set; }
    public int itemId { get; set; }
}

[System.Serializable]
public class UnequipItemRequest
{
    public int slot { get; set; }
}

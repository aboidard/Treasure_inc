using System.Collections.Generic;
using System.Linq;

/// <summary>
/// What the client knows about the equipment: the slots of a character and the texts shown for the stats of an
/// item. The stats come from the server as one JSON object, e.g. {"slot": 3, "for": 5, "luk": 2, "spe1": "thorns_1"}:
/// the slot numbers and the skill ids are those of the engine (see its README), never change them here alone.
/// </summary>
public static class Equipment
{
    public const string SLOT = "slot";
    public const string SKILL_PREFIX = "spe";

    public const int SLOT_HEAD = 1;
    public const int SLOT_ARMOR = 2;
    public const int SLOT_WEAPON = 3;
    public const int SLOT_SHIELD = 4;
    public const int SLOT_BOOTS = 5;
    public const int SLOT_GLOVES = 6;
    public const int SLOT_RING = 7;
    public const int SLOT_AMULET = 8;
    public const int SLOT_TALISMAN = 9;
    public const int SLOT_COUNT = 9;

    // the stats added to a character, in the order they are shown; their names are in strings.csv ("stat.<id>")
    private static readonly string[] statIds = { "for", "con", "agi", "luk" };

    private static string StatName(string id) => L.T("stat." + id);

    // The engine only sends the id of a skill. A skill is a family and a level: "riposte_1" is the first level of the
    // riposte, and a stronger version of it will be "riposte_2". The events of the fights carry the id of the family
    // ("riposte"); an id without a level (stored before the levels) is the first one. The name of a skill is the one
    // of its family ("skill.riposte.name"), what it does is the one of its level ("skill.riposte_1.effect"), where the
    // numbers that matter are between <y> and </y>: they are shown in yellow.

    /// <summary>The family of a skill id: "riposte" for "riposte_1" and for "riposte".</summary>
    public static string SkillFamily(string skill)
    {
        int cut = LevelStart(skill);
        return cut < 0 ? skill : skill.Substring(0, cut);
    }

    /// <summary>The level of a skill id: 1 for "riposte_1" and for "riposte", 2 for "riposte_2".</summary>
    public static int SkillLevel(string skill)
    {
        int cut = LevelStart(skill);
        return cut < 0 ? 1 : int.Parse(skill.Substring(cut + 1));
    }

    // where the "_<level>" of an id starts; -1 when it has none
    private static int LevelStart(string skill)
    {
        if (string.IsNullOrEmpty(skill)) return -1;
        int cut = skill.LastIndexOf('_');
        if (cut <= 0 || cut == skill.Length - 1) return -1;
        for (int i = cut + 1; i < skill.Length; i++)
        {
            if (!char.IsDigit(skill[i])) return -1;
        }
        return cut;
    }

    /// <summary>The name of a skill alone, e.g. "Finish him": what is shown above a character using it.</summary>
    public static string SkillName(string skill) => L.T("skill." + SkillFamily(skill) + ".name", skill);

    /// <summary>
    /// What a skill does, without its name, its numbers that matter in yellow; empty for a skill this version does
    /// not know. The numbers are those of the source: the character ("skill.riposte_1.effect"), or an item, which
    /// has smaller ones ("skill.riposte_1.effect_item", when the skill has distinct numbers for items).
    /// </summary>
    public static string SkillEffect(string skill, bool fromItem = false)
    {
        string key = "skill." + SkillFamily(skill) + "_" + SkillLevel(skill) + ".effect";
        string text = fromItem ? L.T(key + "_item", "") : "";
        return L.Highlight(text != "" ? text : L.T(key, ""));
    }

    /// <summary>Whether this version has the texts of the skill: one the game dropped ("breakable") has none.</summary>
    public static bool IsKnownSkill(string skill) =>
        !string.IsNullOrEmpty(skill) && L.T("skill." + SkillFamily(skill) + ".name", "") != "";

    // the icons of the sprite sheet that show an equipment, as the engine knows them (Equipment.forgeable): rings,
    // amulets, crowns and circlets (33-37), talisman gems, then the weapons, helmets, armors, gloves and boots (86-140,
    // with the axes, maces, spears and the bow), the staves and shields (143-152) and the dice (154). The forge refuses
    // the others (potions, books, herbs, ores...); the skins drawn by the client (ItemArt) are all equipment.
    private static readonly int[][] forgeableIcons =
    {
        new[] { 0, 37 }, new[] { 39, 45 }, new[] { 86, 140 }, new[] { 143, 152 }, new[] { 154, 154 },
    };

    /// <summary>Whether the icon of this sprite id shows an equipment: only such an item can be forged.</summary>
    public static bool IsEquipmentIcon(int graphicsId)
    {
        // the treasure maps come after the skins: they are no equipment
        if (TreasureMap.IsMapSprite(graphicsId)) return false;
        if (graphicsId >= ItemArt.FirstId) return true;
        return forgeableIcons.Any(range => graphicsId >= range[0] && graphicsId <= range[1]);
    }

    /// <summary>Whether the forge can make an equipment of the item: an ordinary item whose icon shows one.</summary>
    public static bool CanForge(Item item)
    {
        return item != null && !item.IsEquipable && IsEquipmentIcon(item.graphicsId);
    }

    public static string SlotName(int slot)
    {
        return slot >= 1 && slot <= SLOT_COUNT ? L.T("slot." + slot) : L.F("slot.unknown", slot);
    }

    /// <summary>The slot number of the stats of an item; 0 when the item cannot be equipped.</summary>
    public static int Slot(Dictionary<string, object> stats)
    {
        return Number(stats, SLOT);
    }

    /// <summary>The ids of the skills ("spe1", "spe2"...) of the stats of an item; those this version does not know are left out.</summary>
    public static List<string> Skills(Dictionary<string, object> stats)
    {
        if (stats == null) return new List<string>();
        return stats.Where(stat => stat.Key.StartsWith(SKILL_PREFIX) && stat.Value != null)
            .OrderBy(stat => stat.Key)
            .Select(stat => stat.Value.ToString())
            .Where(IsKnownSkill)
            .ToList();
    }

    /// <summary>The name and the effect of a skill, with the numbers of an item when fromItem.</summary>
    public static string SkillDescription(string skill, bool fromItem = false)
    {
        string effect = SkillEffect(skill, fromItem);
        return effect == "" ? SkillName(skill) : SkillName(skill) + L.Colon + effect;
    }

    /// <summary>One line per stat ("Force +5") then one per skill; empty when the item cannot be equipped.</summary>
    public static string Describe(Dictionary<string, object> stats)
    {
        if (stats == null) return "";
        List<string> lines = new List<string>();
        foreach (string stat in statIds)
        {
            int value = Number(stats, stat);
            if (value != 0) lines.Add(StatName(stat) + " " + Signed(value));
        }
        foreach (string skill in Skills(stats))
        {
            lines.Add("<i>" + SkillDescription(skill, true) + "</i>");
        }
        return string.Join("\n", lines);
    }

    /// <summary>The stats on one short line, e.g. "FOR +5 CHA +2".</summary>
    public static string Summary(Dictionary<string, object> stats)
    {
        if (stats == null) return "";
        List<string> parts = new List<string>();
        foreach (string stat in statIds)
        {
            int value = Number(stats, stat);
            if (value != 0) parts.Add(StatName(stat).Substring(0, 3).ToUpper() + " " + Signed(value));
        }
        if (Skills(stats).Count > 0) parts.Add("★");
        return string.Join(" ", parts);
    }

    /// <summary>
    /// The sum of each stat over several items, as lines ("Force +12").
    /// baseStats are the stats of the character wearing the items, added to the sums; null for none.
    /// </summary>
    public static string DescribeTotalStats(IEnumerable<Item> items, Dictionary<string, object> baseStats = null)
    {
        List<string> lines = new List<string>();
        foreach (string stat in statIds)
        {
            int total = Number(baseStats, stat);
            foreach (Item item in items)
            {
                total += Number(item.stats, stat);
            }
            lines.Add(StatName(stat) + " " + Signed(total));
        }
        return string.Join("\n", lines);
    }

    /// <summary>
    /// The ids of the skills of several items, each once, sorted.
    /// ownSkills are the skills the character wearing the items has by itself, listed with them; null for none.
    /// </summary>
    public static List<string> TotalSkills(IEnumerable<Item> items, IEnumerable<string> ownSkills = null)
    {
        List<string> all = (ownSkills ?? Enumerable.Empty<string>()).Where(IsKnownSkill).ToList();
        foreach (Item item in items)
        {
            all.AddRange(Skills(item.stats));
        }
        // a skill counts once, at the highest level the character has it
        return all.GroupBy(SkillFamily)
            .Select(family => family.OrderByDescending(SkillLevel).First())
            .Select(skill => SkillFamily(skill) + "_" + SkillLevel(skill))
            .OrderBy(skill => skill)
            .ToList();
    }

    /// <summary>The sum of the stats of a character and of the items it wears: what "power" means in the lists.</summary>
    public static int Power(Dictionary<string, object> baseStats, IEnumerable<Item> items = null)
    {
        int power = 0;
        foreach (string stat in statIds)
        {
            power += Number(baseStats, stat);
            if (items == null) continue;
            foreach (Item item in items)
            {
                power += Number(item.stats, stat);
            }
        }
        return power;
    }

    /// <summary>What a skill level is worth in the score of an item, as many points as stats (see Score).</summary>
    public const int SKILL_WEIGHT = 3;

    /// <summary>
    /// How good the stats of an item are, to tell which of two is better: the sum of its stats, plus SKILL_WEIGHT
    /// per level of each skill (a stat point and a point of the character's power are the same thing, see Power).
    /// </summary>
    public static int Score(Dictionary<string, object> stats)
    {
        int score = 0;
        foreach (string stat in statIds) score += Number(stats, stat);
        foreach (string skill in Skills(stats)) score += SKILL_WEIGHT * SkillLevel(skill);
        return score;
    }

    /// <summary>1 when "next" is better than "current" (null: empty slot), -1 when it is worse, 0 when they are worth the same.</summary>
    public static int Verdict(Dictionary<string, object> current, Dictionary<string, object> next)
    {
        return System.Math.Sign(Score(next) - Score(current));
    }

    public enum ChangeKind { StatUp, StatDown, SkillGained, SkillLost }

    /// <summary>One difference between two items of the same slot, e.g. StatUp "Force +3".</summary>
    public struct Change
    {
        public ChangeKind kind;
        public string text;

        public bool IsGood => kind == ChangeKind.StatUp || kind == ChangeKind.SkillGained;
        public bool IsSkill => kind == ChangeKind.SkillGained || kind == ChangeKind.SkillLost;
    }

    /// <summary>
    /// What changes for a character when the stats "current" are replaced by "next": the stats that differ, then
    /// the skills gained, then those lost. Either can be null (empty slot).
    /// </summary>
    public static List<Change> Compare(Dictionary<string, object> current, Dictionary<string, object> next)
    {
        List<Change> changes = new List<Change>();
        foreach (string stat in statIds)
        {
            int delta = Number(next, stat) - Number(current, stat);
            if (delta == 0) continue;
            changes.Add(new Change
            {
                kind = delta > 0 ? ChangeKind.StatUp : ChangeKind.StatDown,
                text = StatName(stat) + " " + Signed(delta),
            });
        }
        List<string> before = Skills(current);
        List<string> after = Skills(next);
        foreach (string skill in after.Except(before))
        {
            changes.Add(new Change { kind = ChangeKind.SkillGained, text = SkillDescription(skill) });
        }
        foreach (string skill in before.Except(after))
        {
            changes.Add(new Change { kind = ChangeKind.SkillLost, text = SkillDescription(skill) });
        }
        return changes;
    }

    // Json.NET reads the numbers of an untyped object as long
    private static int Number(Dictionary<string, object> stats, string key)
    {
        if (stats == null || !stats.TryGetValue(key, out object value) || value == null) return 0;
        try
        {
            return System.Convert.ToInt32(value);
        }
        catch (System.Exception)
        {
            return 0;
        }
    }

    private static string Signed(int value)
    {
        return (value >= 0 ? "+" : "") + value;
    }
}

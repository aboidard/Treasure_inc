using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The texts and the icons of the journals, found by the ids of the server: "journal.[journal].title",
/// "journal.[journal].chapter.[chapter]", "journal.[journal].[step]" and "journal.[journal].[step].text" in strings.csv.
/// A new journal is new texts, and its icons below.
/// </summary>
public static class JournalTexts
{
    /// <summary>The sprite of each step (ItemManager.sprites), by "journal.step".</summary>
    private static readonly Dictionary<string, int> icons = new Dictionary<string, int>
    {
        { "tutorial.chest", 46 },
        { "tutorial.equip", 98 },
        { "tutorial.sell", 142 },
        { "tutorial.summon", 145 },
        { "tutorial.mine", 83 },
        { "tutorial.forge", 110 },
        { "tutorial.explore", 48 },
        { "tutorial.raid", 122 },
        { "tutorial.arena", 152 },
    };

    // the sprites of the items a reward promises without telling which one
    private const int unknownItem = 47;
    private static readonly Dictionary<string, int> kinds = new Dictionary<string, int>
    {
        { "treasure_map", TreasureMap.FirstId },
        { "xp_potion", 75 },
        { "shield", 148 },
        { "equipment", 107 },
    };

    private static string Key(JournalAPI journal, string rest) => "journal." + journal.id + "." + rest;

    public static string Title(JournalAPI journal) => L.T(Key(journal, "title"));
    public static string Chapter(JournalAPI journal, JournalChapterAPI chapter) => L.T(Key(journal, "chapter." + chapter.id));
    public static string Step(JournalAPI journal, JournalStepAPI step) => L.T(Key(journal, step.id));
    /// <summary>What to do; empty when the game has no text for it.</summary>
    public static string Explanation(JournalAPI journal, JournalStepAPI step) => L.T(Key(journal, step.id + ".text"), "");
    /// <summary>What Marius says of the last reward; empty when he says nothing.</summary>
    public static string LastWord(JournalAPI journal) => L.T(Key(journal, journal.end.id + ".text"), "");
    /// <summary>"enough to summon 10 times", under the gems of the last reward; empty when there is nothing to say.</summary>
    public static string GemsNote(JournalAPI journal) => L.T(Key(journal, journal.end.id + ".gems"), "");

    public static Sprite Icon(JournalAPI journal, JournalStepAPI step) =>
        ItemManager.instance.PickSprite(icons.TryGetValue(journal.id + "." + step.id, out int sprite) ? sprite : unknownItem);

    // ---- the rewards

    /// <summary>One thing a reward gives.</summary>
    public struct Gift
    {
        public Sprite icon;
        public int count;
        /// <summary>Null for the money, the gems and the materials.</summary>
        public JournalItemAPI item;
        public bool gems;
    }

    public static List<Gift> Gifts(JournalRewardAPI reward)
    {
        List<Gift> gifts = new List<Gift>();
        if (reward == null) return gifts;
        if (reward.money > 0) gifts.Add(new Gift { icon = Coins.Icon, count = reward.money });
        if (reward.materials != null)
        {
            foreach (KeyValuePair<string, int> material in reward.materials)
            {
                gifts.Add(new Gift { icon = RawMaterial.SpriteOf(material.Key), count = material.Value });
            }
        }
        foreach (JournalItemAPI item in reward.items ?? new List<JournalItemAPI>())
        {
            int sprite = item.graphics ?? (kinds.TryGetValue(item.kind, out int known) ? known : unknownItem);
            gifts.Add(new Gift { icon = ItemManager.instance.PickSprite(sprite), count = 1, item = item });
        }
        if (reward.gems > 0) gifts.Add(new Gift { icon = Gems.Icon, count = reward.gems, gems = true });
        return gifts;
    }

    /// <summary>The picture that stands for a reward: its item when it has one.</summary>
    public static Sprite MainGift(JournalRewardAPI reward)
    {
        List<Gift> gifts = Gifts(reward);
        return gifts.Count == 0 ? null : gifts.OrderByDescending(gift => gift.item != null).First().icon;
    }
}

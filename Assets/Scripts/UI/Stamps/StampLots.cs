using System.Collections.Generic;
using UnityEngine;

/// <summary>The icon and the texts of what a stamp or a part of the big wheel gives.</summary>
public static class StampLots
{
    /// <summary>The places of the paths, in their order; after the last one, the first again.</summary>
    public static readonly string[] Locations = { "mordak", "gardakan", "ondrakar" };

    // the sprites of what the server does not draw
    private const int unknownItem = 47;
    private static readonly Dictionary<string, int> kinds = new Dictionary<string, int>
    {
        { "xp_potion", 75 },
        { "treasure_map", TreasureMap.FirstId },
        { "equipment", 107 },
    };

    /// <summary>Null for the wheel, whose picture is in the prefab.</summary>
    public static Sprite Icon(StampLotAPI lot)
    {
        switch (lot.kind)
        {
            case "money": return Coins.Icon;
            case "gems": return Gems.Icon;
            case "ore": return RawMaterial.SpriteOf(RawMaterial.Ore + "_1");
            case "wheel": return null;
            default:
                return ItemManager.instance.PickSprite(lot.graphics ?? (kinds.TryGetValue(lot.kind, out int known) ? known : unknownItem));
        }
    }

    /// <summary>Under its icon: "5 000", "x20", "Potion".</summary>
    public static string Short(StampLotAPI lot)
    {
        switch (lot.kind)
        {
            case "money":
            case "gems": return UIBuilder.Number(lot.amount);
            case "ore": return "x" + lot.amount;
            case "wheel": return L.T("stamps.wheel");
            default: return lot.amount > 1 ? "x" + lot.amount : L.T("stamps.short." + lot.kind, "");
        }
    }

    /// <summary>"Rare treasure map", "2 XP potions"; an amount of gold is to be written with Coins.Write.</summary>
    public static string Name(StampLotAPI lot)
    {
        switch (lot.kind)
        {
            case "money": return Coins.Amount(lot.amount);
            case "gems": return Gems.Amount(lot.amount);
            case "ore": return L.F("stamps.lot.ore", lot.amount);
            case "xp_potion": return lot.amount > 1 ? L.F("stamps.lot.potions", lot.amount) : L.T("item.xp_potion.name");
            case "treasure_map": return L.T("item.treasure_map." + lot.rarity + ".name");
            case "equipment": return L.F("stamps.lot.equipment", Gift.RarityName(lot.rarity, false));
            case "wheel": return L.T("stamps.wheel");
            default: return "";
        }
    }

    public static string LocationName(string location) => L.T("stamps.map." + location, "");

    public static string Next(string location) =>
        Locations[(System.Array.IndexOf(Locations, location) + 1) % Locations.Length];

    public static Sprite Background(string location) => Resources.Load<Sprite>("Sprites/StoryMaps/" + location);
}

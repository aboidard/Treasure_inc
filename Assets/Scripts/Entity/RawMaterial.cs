using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The materials: the ores and the plants brought back from the mine, the ingots and the cloth the forge makes of them.
/// The user has a quantity of each (see Inventory.Materials), not items; to be listed with the items they are shown as
/// an Item that has a quantity. This item never goes into Inventory.Items: it can neither be sold, forged, nor equipped.
/// The keys are those of the server ("ore_1"... see Materials of the engine), from the most common to the rarest:
/// 7 ores, each making the ingot of its number, and 14 plants, two for each of the 7 cloths.
/// </summary>
public static class RawMaterial
{
    public const int Grades = 7;
    public const int Plants = 2 * Grades;

    public const string Ore = "ore";
    public const string Plant = "plant";
    public const string Ingot = "ingot";
    public const string Cloth = "cloth";

    // the sprites of the items (ItemManager): a run of seven for the ores and the ingots, two runs for the plants
    private const int firstOreSprite = 52;
    private const int firstIngotSprite = 65;
    private const int firstPlantSprite = 155;
    private const int secondPlantSprite = 168;

    // the rarity shown for each grade: the one of the items the forge asks this grade for (3 and 6 are in between)
    private static readonly Rarity[] rarities =
    {
        Rarity.Common, Rarity.Uncommon, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Epic, Rarity.Legendary
    };

    /// <summary>Every material, in the order it is listed.</summary>
    public static readonly string[] Keys = KeysOf(Ore, Grades).Concat(KeysOf(Plant, Plants))
        .Concat(KeysOf(Ingot, Grades)).Concat(KeysOf(Cloth, Grades)).ToArray();

    public static IEnumerable<string> KeysOf(string family, int count) =>
        Enumerable.Range(1, count).Select(number => family + "_" + number);

    /// <summary>What there is of each material, as something to list; nothing for a material there is none of.</summary>
    public static List<Item> AsItems(MaterialsAPI materials)
    {
        List<Item> list = new List<Item>();
        if (materials == null) return list;
        foreach (string key in Keys)
        {
            int quantity = materials.Of(key);
            if (quantity > 0) list.Add(Create(key, quantity));
        }
        return list;
    }

    public static string Family(string key) => key.Substring(0, key.LastIndexOf('_'));

    public static int Number(string key) => int.Parse(key.Substring(key.LastIndexOf('_') + 1));

    /// <summary>1 (common) to 7 (legendary); the plants go by two.</summary>
    public static int Grade(string key) => Family(key) == Plant ? (Number(key) + 1) / 2 : Number(key);

    public static Rarity RarityOf(string key) => rarities[Mathf.Clamp(Grade(key), 1, Grades) - 1];

    public static string DisplayName(string key) => L.T("material." + key + ".name");

    /// <summary>What the forge makes of an ore or a plant.</summary>
    public static string Refined(string key) => (Family(key) == Ore ? Ingot : Cloth) + "_" + Grade(key);

    public static Sprite SpriteOf(string key)
    {
        int number = Number(key);
        switch (Family(key))
        {
            case Ore: return ItemManager.instance.PickSprite(firstOreSprite + number - 1);
            case Ingot: return ItemManager.instance.PickSprite(firstIngotSprite + number - 1);
            case Plant:
                return ItemManager.instance.PickSprite(number <= Grades
                    ? firstPlantSprite + number - 1 : secondPlantSprite + number - 1 - Grades);
            // the sheet of the items has no cloth
            default: return Resources.Load<Sprite>("Sprites/Materials/" + key);
        }
    }

    private static Item Create(string key, int quantity)
    {
        Item item = ScriptableObject.CreateInstance<Item>();
        item.name = "material." + key + ".name";
        item.description = "material." + Family(key) + ".desc";
        item.rarity = RarityOf(key);
        item.quantity = quantity;
        item.graphics = SpriteOf(key);
        return item;
    }
}

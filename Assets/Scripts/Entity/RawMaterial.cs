using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The raw materials brought back from the mine: ore and plants. The user has a quantity of each (see
/// Inventory.Materials), not items; to be listed with the items they are shown as an Item that has a quantity. This
/// item never goes into Inventory.Items: it can neither be sold, forged, nor equipped.
/// </summary>
public static class RawMaterial
{
    /// <summary>What there is of the two materials, as something to list; nothing for a material there is none of.</summary>
    public static List<Item> AsItems(int ore, int plants)
    {
        List<Item> list = new List<Item>();
        if (ore > 0) list.Add(Create(Match3Brick.Ore, "material.ore", ore));
        if (plants > 0) list.Add(Create(Match3Brick.Plant, "material.plant", plants));
        return list;
    }

    private static Item Create(Match3Brick brick, string key, int quantity)
    {
        Item item = ScriptableObject.CreateInstance<Item>();
        item.name = key + ".name";
        item.description = key + ".desc";
        item.quantity = quantity;
        item.graphics = Match3Panel.instance != null ? Match3Panel.instance.BrickSprite(brick) : null;
        return item;
    }
}

/// <summary>The categories of the inventory, in the order of its tabs (see InventoryTabs).</summary>
public enum ItemCategory
{
    Consumable = 0,
    Equipment = 1,
    Treasure = 2
}

public static class ItemCategories
{
    /// <summary>
    /// Equipment: what a character can wear. Consumable: the treasure maps and the potions of experience. Treasure:
    /// all the rest, with the raw items the forge can still make an equipment of.
    /// </summary>
    public static ItemCategory Of(Item item)
    {
        if (item.IsEquipable) return ItemCategory.Equipment;
        return TreasureMap.IsMap(item) || XpBoost.IsPotion(item) ? ItemCategory.Consumable : ItemCategory.Treasure;
    }
}

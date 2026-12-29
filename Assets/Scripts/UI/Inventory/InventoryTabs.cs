using System;
using UnityEngine;

/// <summary>
/// The tabs of the inventory, one per category in the order of ItemCategory, each with its number of items: the object
/// "CategoryTabs" of the InventoryPanel in the scene (see TabBar).
/// </summary>
public class InventoryTabs : TabBar
{
    /// <summary>Raised when the player touches another tab than the open one.</summary>
    public event Action<ItemCategory> Selected;

    public ItemCategory Current => (ItemCategory)Index;

    protected override int First => (int)ItemCategory.Equipment;

    protected override void Awake()
    {
        base.Awake();
        Opened += tab => Selected?.Invoke((ItemCategory)tab);
    }

    public RectTransform ButtonOf(ItemCategory category) => tabs[(int)category].button.GetComponent<RectTransform>();

    /// <summary>Opens the tab of a category, as a touch on it does; the panel has to be shown.</summary>
    public void Select(ItemCategory category) => Open((int)category);

    public void SetCount(ItemCategory category, int count) => SetCount((int)category, count);
}

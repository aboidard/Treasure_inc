using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tabs of the inventory, one per category, each with its number of items. Everything is laid out in the scene
/// (object "CategoryTabs" of the InventoryPanel); the code only counts, and shows which tab is open.
/// </summary>
public class InventoryTabs : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public Image icon;
        public Text count;
    }

    /// <summary>In the order of ItemCategory.</summary>
    public Tab[] tabs;
    [Header("Look of the open tab, and of the others")]
    public Sprite openSprite;
    public Color openColor = Color.white;
    public Sprite closedSprite;
    public Color closedColor = Color.white;
    [Range(0f, 1f)] public float closedIconAlpha = 0.65f;

    /// <summary>Raised when the player touches another tab than the open one.</summary>
    public event Action<ItemCategory> Selected;

    /// <summary>The open tab; kept from one opening of the inventory to the next.</summary>
    public ItemCategory Current { get; private set; } = ItemCategory.Equipment;

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            ItemCategory category = (ItemCategory)i;
            tabs[i].button.onClick.AddListener(() => Select(category));
        }
        ShowCurrent();
    }

    public RectTransform ButtonOf(ItemCategory category) => tabs[(int)category].button.GetComponent<RectTransform>();

    public void SetCount(ItemCategory category, int count)
    {
        tabs[(int)category].count.text = UIBuilder.Number(count);
    }

    private void Select(ItemCategory category)
    {
        if (category == Current) return;
        Current = category;
        ShowCurrent();
        Selected?.Invoke(category);
    }

    private void ShowCurrent()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool open = i == (int)Current;
            Image image = tabs[i].button.GetComponent<Image>();
            image.sprite = open ? openSprite : closedSprite;
            image.color = open ? openColor : closedColor;
            tabs[i].icon.color = new Color(1f, 1f, 1f, open ? 1f : closedIconAlpha);
        }
    }
}

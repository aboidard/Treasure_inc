using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A square of the panel of the showcase: one of its places, or an item that can be shown (see ShowcasePanel).</summary>
public class ShowcaseCell : MonoBehaviour
{
    public Button button;
    [Tooltip("Tinted with the color of the rarity; hidden when the place is empty")]
    public Image frame;
    public Image icon;
    [Tooltip("Around the chosen square")]
    public GameObject selected;
    [Tooltip("On an empty place; none on the items")]
    public GameObject plus;

    public Item Item { get; private set; }

    public void Show(Item item)
    {
        Item = item;
        frame.gameObject.SetActive(item != null);
        icon.gameObject.SetActive(item != null);
        if (plus != null) plus.SetActive(item == null);
        if (item == null) return;
        frame.color = Item.getRarityFrameColor(item.rarity);
        icon.sprite = item.graphics;
    }

    public void Select(bool chosen) => selected.SetActive(chosen);

    public void Bind(Action onClick) => button.onClick.AddListener(() => onClick());
}

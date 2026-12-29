using UnityEngine;
using UnityEngine.UI;

/// <summary>What is won somewhere on StampsPanel: a cell of the path, a part of the wheel, a line of the chances, a prize.</summary>
public class StampLotView : MonoBehaviour
{
    public Image icon;
    [Tooltip("Copies of the icon behind it, one pixel aside, in the color of its rarity")]
    public Image[] outline;
    public Text label;
    [Tooltip("The chance of a part of the wheel; none elsewhere")]
    public Text note;

    [Header("A cell of the path")]
    [Tooltip("Around the stamp of the day")]
    public GameObject today;
    public RectTransform stamp;
    public Text word;

    private int labelSize;

    /// <param name="rarity">as the server names it; null for what has none</param>
    public void Show(Sprite sprite, string text, string rarity)
    {
        // the wheel at the end of the path keeps its own picture
        if (sprite != null) icon.sprite = sprite;
        foreach (Image copy in outline)
        {
            copy.enabled = rarity != null;
            if (rarity == null) continue;
            copy.sprite = icon.sprite;
            copy.color = Item.getRarityFrameColor(ArenaPanel.ParseRarity(rarity));
        }
        if (labelSize == 0) labelSize = label.fontSize;
        label.fontSize = labelSize;
        label.text = text;
        UIBuilder.FitOneLine(label);
        CoinIcons.Show(label);
    }
}

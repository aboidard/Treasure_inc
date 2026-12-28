using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The decoration of a big panel: the plate of its title, an eye on each side, teeth above and under its content. Laid
/// out in the prefab Resources/Prefabs/System/PanelDecor, and in the scene where a panel holds a copy of it. Each part
/// is a SkinImage: it is hidden when the skin has no picture for it.
/// </summary>
public class PanelDecor : MonoBehaviour
{
    [Tooltip("The plate and the eyes, at the height of the title")]
    public RectTransform header;
    public RectTransform plate;

    /// <summary>Puts the plate at the height of a title of the same panel, and the title on the plate.</summary>
    public void PutUnder(Text title)
    {
        RectTransform rect = title.rectTransform;
        header.anchorMin = new Vector2(header.anchorMin.x, rect.anchorMin.y);
        header.anchorMax = new Vector2(header.anchorMax.x, rect.anchorMax.y);
        header.offsetMin = new Vector2(header.offsetMin.x, rect.offsetMin.y);
        header.offsetMax = new Vector2(header.offsetMax.x, rect.offsetMax.y);
        rect.anchorMin = new Vector2(plate.anchorMin.x + 0.045f, rect.anchorMin.y);
        rect.anchorMax = new Vector2(plate.anchorMax.x - 0.045f, rect.anchorMax.y);
        rect.offsetMin = new Vector2(0f, rect.offsetMin.y);
        rect.offsetMax = new Vector2(0f, rect.offsetMax.y);
        title.alignment = TextAnchor.MiddleCenter;
        SkinText.Set(title, SkinColor.TextOnTitlePlate);
    }
}

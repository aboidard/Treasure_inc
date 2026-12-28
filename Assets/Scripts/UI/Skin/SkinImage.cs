using UnityEngine;
using UnityEngine.UI;

/// <summary>An Image whose picture comes from the skin. A decoration is hidden when the skin has no picture for it.</summary>
[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public class SkinImage : SkinElement
{
    [SerializeField] private SkinSprite role;
    [Tooltip("The color stays the one of the Image: a frame tinted by the code, a transparency")]
    [SerializeField] private bool keepColor;
    [Tooltip("The size follows the picture, whose shape changes with the skin: a decoration")]
    [SerializeField] private bool pictureSize;
    [SerializeField, HideInInspector] private Color painted = Color.white;

    // the "reference pixels per unit" of the canvases of the game
    private const float CanvasPixelsPerUnit = 300f;

    public SkinSprite Role => role;

    /// <summary>Gives an image a role, and paints it.</summary>
    public static SkinImage Set(Image image, SkinSprite role, bool keepColor = false)
    {
        SkinImage skinned = image.GetComponent<SkinImage>();
        if (skinned == null) skinned = image.gameObject.AddComponent<SkinImage>();
        skinned.role = role;
        skinned.keepColor = keepColor;
        skinned.painted = image.color;
        skinned.Repaint();
        return skinned;
    }

    protected override void Apply(UISkin skin)
    {
        Image image = GetComponent<Image>();
        UISkin.Entry entry = skin.Find(role);
        image.enabled = entry != null;
        if (entry == null) return;
        image.sprite = entry.sprite;
        image.type = entry.type;
        if (pictureSize && entry.sprite != null)
        {
            image.rectTransform.sizeDelta = entry.sprite.rect.size * CanvasPixelsPerUnit / entry.sprite.pixelsPerUnit;
        }
        if (!keepColor) image.color = Follow(image.color, ref painted, entry.tint);
    }
}

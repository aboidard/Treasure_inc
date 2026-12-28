using UnityEngine;
using UnityEngine.UI;

/// <summary>A button of the skin: its picture and the color of its texts and icon, also while it cannot be pressed.</summary>
[RequireComponent(typeof(Button)), DisallowMultipleComponent]
public class SkinButton : SkinElement
{
    [Tooltip("A quieter button, beside a main one")]
    [SerializeField] private bool secondary;
    [Tooltip("The texts and the icons of one color drawn on the button")]
    [SerializeField] private Graphic[] labels = new Graphic[0];

    [SerializeField, HideInInspector] private Color painted = Color.white;

    private bool shownInteractable;

    public static SkinButton Set(Button button, bool secondary, params Graphic[] labels)
    {
        SkinButton skinned = button.GetComponent<SkinButton>();
        if (skinned == null) skinned = button.gameObject.AddComponent<SkinButton>();
        skinned.secondary = secondary;
        skinned.labels = labels;
        if (button.targetGraphic != null) skinned.painted = button.targetGraphic.color;
        skinned.Repaint();
        return skinned;
    }

    /// <summary>Something more drawn on the button, in the color of its texts.</summary>
    public static void AddLabel(Button button, Graphic label)
    {
        SkinButton skinned = button.GetComponent<SkinButton>();
        if (skinned == null) return;
        // the texts destroyed since are forgotten
        skinned.labels = System.Array.FindAll(skinned.labels, known => known != null && known != label);
        System.Array.Resize(ref skinned.labels, skinned.labels.Length + 1);
        skinned.labels[skinned.labels.Length - 1] = label;
        skinned.Repaint();
    }

    /// <summary>The color of what is written on the button now.</summary>
    public static SkinColor LabelColor(bool secondary, bool interactable) =>
        !interactable ? SkinColor.TextOnButtonDisabled : secondary ? SkinColor.TextOnButtonSecondary : SkinColor.TextOnButton;

    void LateUpdate()
    {
        if (GetComponent<Button>().interactable != shownInteractable) Repaint();
    }

    protected override void Apply(UISkin skin)
    {
        Button button = GetComponent<Button>();
        shownInteractable = button.interactable;
        UISkin.Entry off = skin.Find(SkinSprite.ButtonDisabled);
        UISkin.Entry entry = !shownInteractable && off != null ? off
            : skin.Find(secondary ? SkinSprite.ButtonSecondary : SkinSprite.Button);
        Image image = button.targetGraphic as Image;
        if (image != null && entry != null)
        {
            image.sprite = entry.sprite;
            image.type = entry.type;
            image.color = Follow(image.color, ref painted, entry.tint);
        }
        // the picture of an inactive button is enough: it is not faded on top of it
        ColorBlock colors = button.colors;
        colors.disabledColor = off != null ? Color.white : ColorBlock.defaultColorBlock.disabledColor;
        button.colors = colors;
        foreach (Graphic label in labels)
        {
            if (label != null) label.color = skin.Of(LabelColor(secondary, shownInteractable));
        }
    }
}

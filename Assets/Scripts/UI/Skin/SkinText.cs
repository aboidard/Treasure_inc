using UnityEngine;
using UnityEngine.UI;

/// <summary>A text, or a small icon of one color, whose color comes from the skin.</summary>
[RequireComponent(typeof(Graphic)), DisallowMultipleComponent]
public class SkinText : SkinElement
{
    [SerializeField] private SkinColor role;
    [SerializeField, HideInInspector] private Color painted = Color.white;

    public SkinColor Role => role;

    /// <summary>Gives a text the color of a role.</summary>
    public static void Set(Graphic graphic, SkinColor role)
    {
        SkinText skinned = graphic.GetComponent<SkinText>();
        if (skinned == null) skinned = graphic.gameObject.AddComponent<SkinText>();
        skinned.role = role;
        skinned.painted = graphic.color;
        skinned.Repaint();
    }

    protected override void Apply(UISkin skin)
    {
        Graphic graphic = GetComponent<Graphic>();
        graphic.color = Follow(graphic.color, ref painted, skin.Of(role));
    }
}

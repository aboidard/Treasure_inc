using UnityEngine;
using UnityEngine.UI;

/// <summary>The shadow (or the outline) of a text, in the color of the skin: none on a light skin, whose texts are dark.</summary>
[RequireComponent(typeof(Shadow)), DisallowMultipleComponent]
public class SkinShadow : SkinElement
{
    /// <summary>Puts a shadow under a text built by code.</summary>
    public static void Add(Graphic graphic, float distance)
    {
        Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(distance, -distance);
        shadow.gameObject.AddComponent<SkinShadow>();
    }

    /// <summary>Surrounds a text built by code.</summary>
    public static void Outline(Graphic graphic, float distance)
    {
        Outline outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(distance, -distance);
        outline.gameObject.AddComponent<SkinShadow>();
    }

    protected override void Apply(UISkin skin)
    {
        // Outline is a Shadow too
        Shadow shadow = GetComponent<Shadow>();
        shadow.effectColor = skin.textShadow;
        shadow.enabled = skin.textShadow.a > 0f;
    }
}

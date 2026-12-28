using UnityEngine;

/// <summary>
/// Something of the interface that follows the skin: applied when it is first enabled and when the skin changes. In the
/// editor, the scene shows the default skin.
/// </summary>
public abstract class SkinElement : MonoBehaviour
{
    private UISkin applied;

    protected abstract void Apply(UISkin skin);

    protected virtual void OnEnable()
    {
        UISkins.Changed += Refresh;
        Refresh();
    }

    protected virtual void OnDisable()
    {
        UISkins.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (applied == UISkins.Current) return;
        Repaint();
    }

    protected void Repaint()
    {
        applied = UISkins.Current;
        Apply(applied);
    }

    /// <summary>
    /// The color to show: the one of the skin, unless the code gave this element another one meanwhile (a missing
    /// price in red...). "painted" is the last color of a skin, saved with the scene.
    /// </summary>
    protected static Color Follow(Color shown, ref Color painted, Color wanted)
    {
        bool own = !Same(shown, painted);
        painted = wanted;
        return own ? shown : wanted;
    }

    // the scenes and the canvas keep a color on 8 bits per channel
    private static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f && Mathf.Abs(a.a - b.a) < 0.004f;
}

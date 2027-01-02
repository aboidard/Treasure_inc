using UnityEngine;
using UnityEngine.UI;

/// <summary>A piece of the gauge of the stars: one duplicate, or the whole gauge when there are too many of them.</summary>
public class SummonGaugeSegment : MonoBehaviour
{
    public Image fill;
    public Color color = Color.white;
    [Tooltip("The duplicate just drawn")]
    public Color gainedColor = Color.white;

    /// <param name="share">from 0 to 1</param>
    public void Fill(float share, bool gained)
    {
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
        fill.color = gained ? gainedColor : color;
    }
}

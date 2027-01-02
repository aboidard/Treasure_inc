using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gold frame of a character whose stars are all lit, around its portrait. Its picture is in the prefab
/// Resources/Prefabs/Awakening/AwakenedFrame; its border follows the size of the portrait.
/// </summary>
[ExecuteAlways, RequireComponent(typeof(Image))]
public class AwakenedFrame : MonoBehaviour
{
    private const string Prefab = "Prefabs/Awakening/AwakenedFrame";

    [Tooltip("The border, for the width of the portrait")]
    public float share = 0.17f;
    [Tooltip("The border of a small portrait, as long as it leaves room for it")]
    public float smallest = 32f;
    [Tooltip("The part of the border that goes past the portrait")]
    public float outside = 0.35f;

    /// <summary>Puts the frame around a portrait, or takes it away.</summary>
    /// <returns>the frame; null when there is none</returns>
    public static AwakenedFrame Set(Component portrait, bool awakened)
    {
        AwakenedFrame frame = null;
        foreach (Transform child in portrait.transform)
        {
            if (child.TryGetComponent(out frame)) break;
        }
        if (frame == null && awakened)
        {
            AwakenedFrame model = Resources.Load<AwakenedFrame>(Prefab);
            if (model == null)
            {
                Debug.LogError("Resources/" + Prefab + " not found : no frame");
                return null;
            }
            frame = Instantiate(model, portrait.transform, false);
            frame.name = model.name;
            // under what is written on the portrait
            frame.transform.SetAsFirstSibling();
        }
        if (frame == null) return null;
        frame.gameObject.SetActive(awakened);
        frame.Fit();
        return frame;
    }

    private bool fitting;

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        if (fitting) return;
        RectTransform rect = (RectTransform)transform;
        RectTransform portrait = rect.parent as RectTransform;
        Image image = GetComponent<Image>();
        if (portrait == null || image.sprite == null) return;
        float width = Mathf.Min(portrait.rect.width, portrait.rect.height);
        if (width <= 0f) return;
        float border = Mathf.Max(width * share, Mathf.Min(smallest, width * 0.3f));
        // its own size changes here: not again for that
        fitting = true;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * (border * outside * 2f);
        fitting = false;
        // the border as the canvas draws it without a multiplier
        Canvas canvas = image.canvas;
        float perUnit = canvas != null ? canvas.referencePixelsPerUnit : 100f;
        float drawn = image.sprite.border.x * perUnit / image.sprite.pixelsPerUnit;
        float multiplier = drawn / border;
        if (!Mathf.Approximately(image.pixelsPerUnitMultiplier, multiplier)) image.pixelsPerUnitMultiplier = multiplier;
    }
}

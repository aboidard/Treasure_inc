using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The bar of the experience bonus (XpBoost), under the buttons of the quests and of the gift box, above the
/// expeditions: it is full when the bonus is given or made longer, and empties until its end, when it hides.
/// <para>
/// The bar is laid out in the scene: an object "XpBoostBar" (its frame) with the children "Fill" (an Image whose
/// right anchor follows the time left) and "Label" (a Text). The code only fills them; without them (a scene that
/// does not have the bar yet), it builds them under the HUD, where they should be.
/// </para>
/// </summary>
public class XpBoostBar : MonoBehaviour
{
    public const string ObjectName = "XpBoostBar";
    private static readonly Color frameColor = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color fillColor = new Color(0.98f, 0.78f, 0.18f);
    private static readonly Color labelColor = Color.white;

    public RectTransform fill;
    public Text label;
    /// <summary>What is hidden without a bonus: the frame and its children.</summary>
    private Graphic[] graphics;
    private bool shown = true;

    /// <summary>The bar of the scene, made ready to show the bonus; built by code when the scene has none.</summary>
    public static XpBoostBar Ensure(Canvas canvas)
    {
        Transform found = FindDeep(canvas.transform, ObjectName);
        RectTransform rect = found != null ? (RectTransform)found : Build(canvas);
        // not "??": a missing component is a fake null for Unity
        XpBoostBar bar = rect.GetComponent<XpBoostBar>();
        if (bar == null) bar = rect.gameObject.AddComponent<XpBoostBar>();
        bar.Bind();
        return bar;
    }

    /// <summary>
    /// The bar with its fill and its label, under the HUD of the scene (the buttons of the quests and of the gift
    /// box), above the expeditions; at the top of the screen without the HUD. Also used by the editor to put the bar
    /// in the scene once (Treasure Inc > Ajouter l'UI de la potion d'XP).
    /// </summary>
    public static RectTransform Build(Canvas canvas)
    {
        Transform hud = canvas.transform.Find("HUDPanel");
        RectTransform rect;
        if (hud != null)
        {
            float width = ((RectTransform)hud).rect.width;
            rect = UIBuilder.Child(ObjectName, hud, new Vector2(0.5f, 0f), new Vector2(0f, -56f),
                new Vector2(width > 0 ? width - 40f : 950f, 56f));
        }
        else
        {
            rect = UIBuilder.Child(ObjectName, canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -230f),
                new Vector2(950f, 56f));
        }
        UIBuilder.Image(rect, null, frameColor, false);

        RectTransform fillRect = UIBuilder.Child("Fill", rect, Vector2.zero, Vector2.one);
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        UIBuilder.Image(fillRect, null, fillColor, false);

        RectTransform labelRect = UIBuilder.Child("Label", rect, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));
        Text text = labelRect.gameObject.AddComponent<Text>();
        Text model = Object.FindObjectOfType<InventoryPanel>(true)?.title;
        if (model != null)
        {
            text.font = model.font;
            text.fontStyle = model.fontStyle;
        }
        text.color = labelColor;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = 40;
        text.fontSize = 40;
        // readable on the gold of the bar as on the dark frame
        labelRect.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return rect;
    }

    /// <summary>Finds the fill and the label among the children, if they were not set in the inspector.</summary>
    private void Bind()
    {
        if (fill == null) fill = transform.Find("Fill") as RectTransform;
        if (label == null) label = transform.Find("Label")?.GetComponent<Text>();
        graphics = GetComponentsInChildren<Graphic>(true);
        XpBoost.Changed -= Render;
        XpBoost.Changed += Render;
        Render();
    }

    private void OnDestroy()
    {
        XpBoost.Changed -= Render;
    }

    private void Update()
    {
        Render();
    }

    private void Render()
    {
        bool active = XpBoost.Active;
        if (active != shown)
        {
            shown = active;
            // hidden without disabling the object, which keeps counting the time down
            if (graphics != null) foreach (Graphic graphic in graphics) graphic.enabled = active;
        }
        if (!active) return;
        if (fill != null)
        {
            Vector2 max = fill.anchorMax;
            max.x = XpBoost.Fraction;
            fill.anchorMax = max;
        }
        if (label != null)
        {
            label.text = L.F("xp_boost.bar", XpBoost.FactorText, Quest.Duration(XpBoost.SecondsLeft));
        }
    }

    private static Transform FindDeep(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}

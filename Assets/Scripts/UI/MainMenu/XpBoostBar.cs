using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The bar of the experience bonus (XpBoost), under the buttons of the quests and of the gift box, above the
/// expeditions: it is full when the bonus is given or made longer, and empties until its end, when it hides.
/// <para>
/// The bar is laid out in the scene: an object "XpBoostBar" (its frame) with the children "Fill" (an Image whose
/// right anchor follows the time left, from its left anchor to the end of the bar) and "Icon" (an Image on its left:
/// "XP" under an arrow, drawn by the code when it has no sprite) and "Timer" (a Text in its middle: the time left).
/// The code only fills them; without them (a scene that
/// does not have the bar yet), it builds them under the HUD, where they should be.
/// </para>
/// </summary>
public class XpBoostBar : MonoBehaviour
{
    public const string ObjectName = "XpBoostBar";
    private static readonly Color frameColor = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color fillColor = new Color(0.98f, 0.78f, 0.18f);
    private static readonly Color iconColor = Color.white;
    private const float iconSize = 64f;
    private static Sprite iconSprite;

    public RectTransform fill;
    public Image icon;
    public Text timer;
    /// <summary>The seconds written on the timer, so that it is only written when they change.</summary>
    private int shownSeconds = -1;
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
    /// The bar with its fill, its icon and its timer, under the HUD of the scene (the buttons of the quests and of the gift
    /// box), above the expeditions; at the top of the screen without the HUD.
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

        // the icon on the left, the fill in the rest of the bar
        RectTransform fillRect = UIBuilder.Child("Fill", rect, new Vector2((iconSize + 6f) / rect.sizeDelta.x, 0f),
            Vector2.one);
        fillRect.offsetMin = new Vector2(0f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        UIBuilder.Image(fillRect, null, fillColor, false);

        RectTransform iconRect = UIBuilder.Child("Icon", rect, new Vector2(0f, 0.5f), Vector2.zero,
            new Vector2(iconSize, iconSize));
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        UIBuilder.Image(iconRect, IconSprite, iconColor, false).preserveAspect = true;

        RectTransform timerRect = UIBuilder.Child("Timer", rect, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(300f, 56f));
        Text text = timerRect.gameObject.AddComponent<Text>();
        Text model = Object.FindObjectOfType<InventoryPanel>(true)?.title;
        if (model != null) text.font = model.font;
        text.fontSize = 36;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        // never hidden for lack of room
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        // readable on the gold of the bar as on the dark frame
        timerRect.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return rect;
    }

    /// <summary>"XP" under an arrow pointing up.</summary>
    private static Sprite IconSprite
    {
        get
        {
            if (iconSprite == null)
            {
                iconSprite = UIBuilder.PixelSprite(
                    "......#......",
                    ".....###.....",
                    "....#####....",
                    "...#######...",
                    ".....###.....",
                    ".....###.....",
                    ".............",
                    ".#...#.####..",
                    "..#.#..#...#.",
                    "...#...####..",
                    "..#.#..#.....",
                    ".#...#.#.....",
                    ".............");
            }
            return iconSprite;
        }
    }

    /// <summary>Finds the fill, the icon and the timer among the children, if they were not set in the inspector.</summary>
    private void Bind()
    {
        if (fill == null) fill = transform.Find("Fill") as RectTransform;
        if (icon == null) icon = transform.Find("Icon")?.GetComponent<Image>();
        if (icon != null && icon.sprite == null) icon.sprite = IconSprite;
        if (timer == null) timer = transform.Find("Timer")?.GetComponent<Text>();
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
            max.x = Mathf.Lerp(fill.anchorMin.x, 1f, XpBoost.Fraction);
            fill.anchorMax = max;
        }
        int seconds = Mathf.CeilToInt(XpBoost.SecondsLeft);
        if (timer != null && seconds != shownSeconds)
        {
            shownSeconds = seconds;
            timer.text = Clock(seconds);
        }
    }

    /// <summary>mm:ss, or h:mm:ss from an hour on.</summary>
    private static string Clock(int seconds)
    {
        return seconds >= 3600
            ? string.Format("{0}:{1:00}:{2:00}", seconds / 3600, seconds / 60 % 60, seconds % 60)
            : string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);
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

using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small menu opened by the expedition button of the main menu: the story (the locations, always there), the
/// mine (the match 3, see Match3Panel) or the events (limited in time or special, given by the server). Same as CrewMenu: it is built by code above the button,
/// on top of the canvas; a click anywhere else closes it.
/// </summary>
public class ExpeditionMenu : MonoBehaviour
{
    private static ExpeditionMenu instance;

    private static readonly Vector2 boxSize = new Vector2(500f, 492f);
    private const float margin = 16f;

    private RectTransform box;
    private Action onStory;
    private Action onMine;
    private Action onEvents;

    /// <summary>Whether the menu is on the screen.</summary>
    public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

    /// <summary>The button of the story; null while the menu was never opened.</summary>
    public static RectTransform StoryButton => instance != null ? instance.box.Find("Story") as RectTransform : null;

    /// <summary>The button of the mine; null while the menu was never opened.</summary>
    public static RectTransform MineButton => instance != null ? instance.box.Find("Mine") as RectTransform : null;

    /// <summary>The button of the events; null while the menu was never opened.</summary>
    public static RectTransform EventsButton => instance != null ? instance.box.Find("Events") as RectTransform : null;

    /// <summary>Opens the menu above the button, or closes it when it is open.</summary>
    public static void Toggle(RectTransform button, Action onStory, Action onMine, Action onEvents)
    {
        if (instance != null && instance.gameObject.activeSelf)
        {
            instance.Close();
            return;
        }
        if (instance == null)
        {
            Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform root = UIBuilder.Child("ExpeditionMenu", canvas.transform, Vector2.zero, Vector2.one);
            instance = root.gameObject.AddComponent<ExpeditionMenu>();
            instance.Build();
        }
        instance.onStory = onStory;
        instance.onMine = onMine;
        instance.onEvents = onEvents;
        // the screen under way is left as soon as the menu opens
        UIManager.instance.CloseAllPanel();
        instance.transform.SetAsLastSibling();
        instance.gameObject.SetActive(true);
        instance.Place(button);
        SoundManager.Play(Sfx.PanelOpen, 1.3f);
    }

    private void Build()
    {
        // invisible, but it takes the clicks made outside of the menu
        Image blocker = UIBuilder.Image(GetComponent<RectTransform>(), null, new Color(0f, 0f, 0f, 0f), true);
        Button outside = gameObject.AddComponent<Button>();
        outside.targetGraphic = blocker;
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);

        box = UIBuilder.Child("Box", transform, new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
        Image frame = UIBuilder.Panel(box, true);

        UIBuilder.Button(UIBuilder.Child("Story", box, new Vector2(0.12f, 0.66f), new Vector2(0.88f, 0.87f)),
            L.T("expedition.story"), 52, () => Choose(onStory));
        UIBuilder.Button(UIBuilder.Child("Mine", box, new Vector2(0.12f, 0.395f), new Vector2(0.88f, 0.605f)),
            L.T("expedition.mine"), 52, () => Choose(onMine));
        UIBuilder.Button(UIBuilder.Child("Events", box, new Vector2(0.12f, 0.13f), new Vector2(0.88f, 0.34f)),
            L.T("events.title"), 52, () => Choose(onEvents));
    }

    /// <summary>Just above the button, without leaving the screen.</summary>
    private void Place(RectTransform button)
    {
        RectTransform root = GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        button.GetWorldCorners(corners);
        Vector2 topLeft = root.InverseTransformPoint(corners[1]);
        Vector2 topRight = root.InverseTransformPoint(corners[2]);
        Rect area = root.rect;

        float x = (topLeft.x + topRight.x) / 2f;
        float y = topLeft.y + margin + boxSize.y / 2f;
        float xLimit = Mathf.Max(0f, area.width / 2f - boxSize.x / 2f - margin);
        float yLimit = Mathf.Max(0f, area.height / 2f - boxSize.y / 2f - margin);
        x = Mathf.Clamp(x, area.center.x - xLimit, area.center.x + xLimit);
        y = Mathf.Clamp(y, area.center.y - yLimit, area.center.y + yLimit);
        box.localPosition = new Vector3(x, y, 0f);
    }

    private void Choose(Action action)
    {
        gameObject.SetActive(false);
        action?.Invoke();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small menu opened by the "équipe" button of the main menu: the crew (TeamPanel), the recruitment
/// (RecruitPanel), the forge (ForgePanel), the shop (ShopPanel) or the arena (ArenaPanel), which is not in the menu when
/// the server closed it. It is built by code above the button, on top of the canvas; a click anywhere else closes it.
/// </summary>
public class CrewMenu : MonoBehaviour
{
    private static CrewMenu instance;

    private const float boxWidth = 460f;
    private const float buttonHeight = 102f;
    private const float buttonSpacing = 29f;
    private const float boxPadding = 27.5f;
    private const float margin = 16f;

    private RectTransform box;
    private Vector2 boxSize;
    private int buttons;
    private bool withArena;

    /// <summary>Whether the menu is on the screen.</summary>
    public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

    /// <summary>The buttons of the menu; null while the menu was never opened.</summary>
    public static RectTransform TeamButton => instance != null ? instance.box.Find("Team") as RectTransform : null;
    public static RectTransform RecruitButton => instance != null ? instance.box.Find("Recruit") as RectTransform : null;

    /// <summary>Opens the menu above the button, or closes it when it is open.</summary>
    public static void Toggle(RectTransform button)
    {
        if (instance != null && instance.gameObject.activeSelf)
        {
            instance.Close();
            return;
        }
        // the arena opened or closed since the menu was built
        if (instance != null && instance.withArena != HasArena)
        {
            Destroy(instance.gameObject);
            instance = null;
        }
        if (instance == null)
        {
            Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform root = UIBuilder.Child("CrewMenu", canvas.transform, Vector2.zero, Vector2.one);
            instance = root.gameObject.AddComponent<CrewMenu>();
            instance.Build();
        }
        // the screen under way is left as soon as the menu opens
        UIManager.instance.CloseAllPanel();
        instance.transform.SetAsLastSibling();
        instance.gameObject.SetActive(true);
        instance.Place(button);
        SoundManager.Play(Sfx.PanelOpen, 1.3f);
    }

    private static bool HasArena => ArenaManager.IsOpen && ArenaPanel.instance != null;

    private void Build()
    {
        withArena = HasArena;
        int count = withArena ? 5 : 4;
        boxSize = new Vector2(boxWidth, 2f * boxPadding + count * buttonHeight + (count - 1) * buttonSpacing);
        // invisible, but it takes the clicks made outside of the menu
        Image blocker = UIBuilder.Image(GetComponent<RectTransform>(), null, new Color(0f, 0f, 0f, 0f), true);
        Button outside = gameObject.AddComponent<Button>();
        outside.targetGraphic = blocker;
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);

        box = UIBuilder.Child("Box", transform, new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
        Image frame = UIBuilder.Image(box, UIBuilder.ModelPanel.sprite, Color.white, true);
        frame.type = UIBuilder.ModelPanel.type;

        Add("Team", "menu.team", () => TeamPanel.instance.OpenTeam());
        Add("Recruit", "menu.recruit", () => RecruitPanel.instance.OpenRecruit());
        Add("Forge", "menu.forge", () => ForgePanel.instance.OpenForge());
        Add("Shop", "menu.shop", () => ShopPanel.instance.OpenShop());
        if (withArena) Add("Arena", "menu.arena", () => ArenaPanel.instance.OpenArena());
    }

    /// <summary>One more button, below the others.</summary>
    private void Add(string name, string key, System.Action onClick)
    {
        float y = -boxPadding - buttonHeight / 2f - buttons++ * (buttonHeight + buttonSpacing);
        UIBuilder.Button(UIBuilder.Child(name, box, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(boxWidth * 0.84f, buttonHeight)),
            L.T(key), 52, () =>
            {
                Close();
                onClick();
            });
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

    public void Close()
    {
        gameObject.SetActive(false);
    }
}

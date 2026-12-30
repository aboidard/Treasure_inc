using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The drawer of the chests of the expeditions back home, on the right of the screen: a tab with their number, which
/// slides the drawer out. The tab is hidden while no chest waits.
/// It is in front of the panels, at the bottom of the screen near the menu: opening it closes the panel under way.
/// <para>
/// Everything is laid out in the scene (object "ChestDrawer" of the canvas); the code only opens, closes and counts.
/// The drawer is hidden by its CanvasGroup rather than deactivated: the chests stay active, so that they can still
/// be found (ExpeditionManager, tutorial) while it is closed.
/// </para>
/// </summary>
public class ChestDrawer : MonoBehaviour
{
    private const float slideSeconds = 0.18f;

    public static ChestDrawer instance;

    public RectTransform tab;
    public Text tabCount;
    public CanvasGroup drawer;
    /// <summary>What slides, from the right edge of the screen to its place in the scene.</summary>
    public RectTransform window;
    public Text title;
    /// <summary>The parent of the chests (LootPanelGrid).</summary>
    public RectTransform chests;
    /// <summary>Closing the drawer: what darkens the screen around it, and its own arrow.</summary>
    public Button[] closeButtons;
    /// <summary>Opens all the chests, one after the other.</summary>
    public Button openAllButton;
    /// <summary>The arrows of the tab and of the drawer: drawn by the code when they have no sprite.</summary>
    public Image openArrow;
    public Image closeArrow;

    private Vector2 home;
    private float slide;
    private int shownCount = -1;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        instance = this;
        home = window.anchoredPosition;
        if (openArrow != null && openArrow.sprite == null) openArrow.sprite = Arrow(true);
        if (closeArrow != null && closeArrow.sprite == null) closeArrow.sprite = Arrow(false);
        tab.GetComponent<Button>().onClick.AddListener(Open);
        foreach (Button button in closeButtons) button.onClick.AddListener(Close);
        if (openAllButton != null) openAllButton.onClick.AddListener(OpenAll);
        Apply();
    }

    /// <summary>A white triangle pointing to the left or to the right.</summary>
    private static Sprite Arrow(bool left)
    {
        string[] rows = { "...#", "..##", ".###", "####", ".###", "..##", "...#" };
        if (!left) rows = System.Array.ConvertAll(rows, row =>
        {
            char[] pixels = row.ToCharArray();
            System.Array.Reverse(pixels);
            return new string(pixels);
        });
        return UIBuilder.PixelSprite(rows);
    }

    private void Start()
    {
        if (openAllButton != null) openAllButton.GetComponentInChildren<Text>(true).text = L.T("loot.open_all");
    }

    /// <summary>The chests waiting now, the first one back first; those that come back meanwhile wait in the drawer.</summary>
    private void OpenAll()
    {
        LootPanel.instance.OpenAll(chests.GetComponentsInChildren<LootButton>());
    }

    public void Open()
    {
        if (IsOpen || chests.childCount == 0) return;
        Navigation.CloseAll();
        IsOpen = true;
        SoundManager.Play(Sfx.PanelOpen);
    }

    public void Close()
    {
        if (!IsOpen) return;
        Hide();
        SoundManager.Play(Sfx.PanelClose);
    }

    /// <summary>Closes the drawer without a sound: another panel opens, with its own.</summary>
    public void Hide()
    {
        IsOpen = false;
    }

    /// <summary>What to touch to reach a chest: the tab while the drawer is closed.</summary>
    public static RectTransform PointAt(RectTransform chest)
    {
        return instance == null || instance.IsOpen ? chest : instance.tab;
    }

    private void Update()
    {
        int count = chests.childCount;
        if (count == 0 && IsOpen) Close();
        if (count != shownCount)
        {
            shownCount = count;
            tabCount.text = count.ToString();
            title.text = L.T("loot.drawer") + "  " + count;
        }
        slide = Mathf.MoveTowards(slide, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / slideSeconds);
        Apply();
    }

    private void Apply()
    {
        bool visible = slide > 0f;
        drawer.alpha = visible ? 1f : 0f;
        drawer.blocksRaycasts = IsOpen;
        drawer.interactable = IsOpen;
        // the arrow of the drawer sticks out on its left: it leaves the screen too
        float away = window.rect.width * 1.25f;
        window.anchoredPosition = home + new Vector2(away * (1f - slide) * (1f - slide), 0f);
        // over a screen, the tab would cover its buttons
        bool showTab = !visible && chests.childCount > 0 && Navigation.Current == GameScreen.None;
        if (tab.gameObject.activeSelf != showTab) tab.gameObject.SetActive(showTab);
    }
}

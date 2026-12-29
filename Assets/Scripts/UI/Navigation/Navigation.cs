using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The only one that knows which screen and which windows are open, and in what order. It holds the bar of the five tabs,
/// the row of the screens of the open tab, the gear of the settings, what darkens the game behind a screen or a window,
/// and the Back key of Android, which leaves one level at a time.
/// <para>
/// A screen (GameScreen) is alone: it closes everything else, and the bar stays usable. A window opens over the screen,
/// which is still there once it is closed. Each one tells when it opens (Opening) and is asked whether it is still shown.
/// </para>
/// Everything is laid out in MainScene ("Navigation", "MenuPanel", "SubTabs"...): the code writes the names of the tabs,
/// shows which one is open, and moves the row of the screens under the bar of the experience bonus.
/// </summary>
public class Navigation : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public Image icon;
        public Text label;
        public string nameKey;
        [Tooltip("In the order of the touches; none for the hideout")]
        public GameScreen[] screens;
        [Tooltip("Under the icon, one for each screen: hidden when the tab has only one")]
        public CanvasGroup[] dots;

        /// <summary>The last screen that was looked at; None until one is.</summary>
        [NonSerialized] public GameScreen seen;
    }

    public static Navigation instance;

    [Header("The bar")]
    public RectTransform bar;
    public Tab[] tabs;
    [Tooltip("How much higher the open tab is")]
    public float openRise = 34f;
    [Range(0f, 1f)] public float closedIconAlpha = 1f;
    [Tooltip("The dots of the screens that are not shown")]
    [Range(0f, 1f)] public float otherDotAlpha = 0.35f;
    [Tooltip("On the tab of the hideout, while the stamp of the day is to take")]
    public GameObject hideoutMark;

    [Header("The screens of the open tab, under the buttons of the top")]
    public RectTransform subTabs;
    public Button[] subButtons;
    [Tooltip("How much lower the row is while the bar of the experience bonus is there")]
    public float boostShift = 56f;

    [Header("The settings, on the hideout only")]
    public Button gear;

    [Header("What is behind: a touch closes what is in front")]
    public GameObject screenShade;
    public GameObject windowShade;

    [Tooltip("The clock shown while the server is asked: it stays over the windows")]
    public Transform loader;

    [Header("Hidden during a fight of the arena")]
    public CanvasGroup[] interfaceGroups;

    [Header("Before leaving")]
    public ConfirmWindow confirm;
    public CanvasGroup quitHint;
    public Text quitText;
    [Tooltip("In seconds: the second press of the Back key")]
    public float quitDelay = 2f;

    /// <summary>What is open, the last opened at the end; some may be closed since.</summary>
    private readonly List<ILayer> layers = new List<ILayer>();
    private int labelSize;
    private Vector2 subTabsHome;
    private float quitUntil = -1f;
    private (GameScreen screen, bool showcase, bool arena, bool boost, bool fighting, bool mine, int width, int height) painted;
    private static readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        instance = this;
        subTabsHome = subTabs.anchoredPosition;
        labelSize = subButtons[0].GetComponentInChildren<Text>(true).fontSize;
        foreach (Tab tab in tabs) tab.button.onClick.AddListener(() => Touch(tab));
        for (int i = 0; i < subButtons.Length; i++)
        {
            int place = i;
            subButtons[i].onClick.AddListener(() => TouchSub(place));
        }
        gear.onClick.AddListener(() => SettingsPanel.instance.Show());
        TouchBeside.Closes(screenShade, () => OpenScreen?.Dismiss());
        TouchBeside.Closes(windowShade, () => TopWindow?.Dismiss());
        confirm.Prepare();
        quitHint.alpha = 0f;
    }

    private void Start()
    {
        foreach (Tab tab in tabs)
        {
            tab.label.text = L.T(tab.nameKey);
            UIBuilder.FitOneLine(tab.label);
        }
        quitText.text = L.T("nav.quit");
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---- what is open

    private ILayer OpenScreen => layers.FindLast(layer => layer.IsShown && layer.ScreenId != GameScreen.None);
    private ILayer TopWindow => layers.FindLast(layer => layer.IsShown && layer.ScreenId == GameScreen.None);

    /// <summary>The screen that is open; None at the hideout.</summary>
    public static GameScreen Current => instance != null ? instance.OpenScreen?.ScreenId ?? GameScreen.None : GameScreen.None;

    /// <summary>Whether a window hides the screen: nothing else opens over it by itself.</summary>
    public static bool IsCovered => instance != null && instance.TopWindow != null || Match3Panel.IsOpen || IsFighting;

    /// <summary>Whether nothing is open: the player sees the hideout, and may touch its rooms.</summary>
    public static bool AtHome => instance != null && instance.OpenScreen == null && !IsCovered && !SummonAnimation.IsPlaying
        && !MessagePanel.IsOpen && !instance.confirm.IsOpen && !(ChestDrawer.instance != null && ChestDrawer.instance.IsOpen);

    /// <summary>Whether something keeps the player: Marius, the server, or anything that is open.</summary>
    public static bool IsBusy => TutorialManager.IsRunning || JournalGuide.IsRunning || Loader.instance != null && Loader.instance.loading
        || !AtHome;

    private static bool IsFighting => ArenaPanel.instance != null && ArenaPanel.instance.IsFighting;

    // ---- opening and closing

    /// <summary>To call before a screen or a window is shown: a screen closes all the others, a window goes over them.</summary>
    public static void Opening(ILayer layer)
    {
        if (instance == null) return;
        if (layer.ScreenId != GameScreen.None) CloseAll();
        instance.layers.Remove(layer);
        instance.layers.Add(layer);
        if (layer.ScreenId == GameScreen.None)
        {
            instance.RootOf(layer).SetAsLastSibling();
            instance.loader.SetAsLastSibling();
        }
        instance.painted = default;
    }

    /// <summary>Closes the screen, the windows and the drawer of the chests.</summary>
    public static void CloseAll()
    {
        if (instance != null)
        {
            foreach (ILayer layer in instance.layers.ToArray())
            {
                if (layer.IsShown) layer.Close();
            }
            instance.layers.Clear();
        }
        if (ChestDrawer.instance != null) ChestDrawer.instance.Hide();
    }

    /// <summary>Opens a screen of the bar, unless it is already there or the server does not have it.</summary>
    public static void Open(GameScreen screen)
    {
        if (!Exists(screen)) return;
        switch (screen)
        {
            case GameScreen.Inventory: InventoryPanel.instance.OpenInventory(); break;
            case GameScreen.Forge: ForgePanel.instance.OpenForge(); break;
            case GameScreen.Showcase: ShowcasePanel.OpenAt(0); break;
            case GameScreen.Team: TeamPanel.instance.OpenTeam(); break;
            case GameScreen.Recruit: RecruitPanel.instance.OpenRecruit(); break;
            case GameScreen.Story: SendExpeditionPanel.instance.OpenStory(); break;
            case GameScreen.Mine: if (Current != GameScreen.Mine) Match3Panel.instance.Choose(); break;
            case GameScreen.Events: EventsWindow.OpenEvents(); break;
            case GameScreen.Arena: ArenaPanel.instance.OpenArena(); break;
            case GameScreen.Shop: ShopPanel.instance.OpenShop(); break;
        }
    }

    /// <summary>Opens the inventory on a category, instead of the last one that was looked at.</summary>
    public static void OpenInventory(ItemCategory category)
    {
        Open(GameScreen.Inventory);
        if (InventoryPanel.instance.tabs != null) InventoryPanel.instance.tabs.Select(category);
    }

    private static bool Exists(GameScreen screen)
    {
        switch (screen)
        {
            case GameScreen.Showcase: return ShowcasePanel.instance != null && ShowcaseManager.Instance.IsKnown;
            case GameScreen.Arena: return ArenaPanel.instance != null && ArenaManager.IsOpen;
            case GameScreen.Shop: return ShopPanel.instance != null;
            default: return true;
        }
    }

    private static string NameKey(GameScreen screen)
    {
        switch (screen)
        {
            case GameScreen.Inventory: return "inventory.title";
            case GameScreen.Forge: return "menu.forge";
            case GameScreen.Showcase: return "showcase.title";
            case GameScreen.Team: return "menu.team";
            case GameScreen.Recruit: return "menu.recruit";
            case GameScreen.Story: return "expedition.story";
            case GameScreen.Mine: return "expedition.mine";
            case GameScreen.Events: return "events.title";
            case GameScreen.Arena: return "menu.arena";
            default: return "menu.shop";
        }
    }

    private void Touch(Tab tab)
    {
        if (tab.screens.Length > 0)
        {
            // Marius knows the way from the first screen
            if (tab != OpenTab) Open(IsGuided ? tab.screens[0] : ScreenToOpen(tab));
            else if (!IsHeld) OpenNext(tab);
            return;
        }
        if (AtHome)
        {
            // the board of the hideout may be hidden by the expeditions: the marked tab leads to it too
            if (StampsManager.ToTake && !IsBusy) StampsPanel.Open();
            return;
        }
        CloseAll();
        SoundManager.Play(Sfx.PanelClose);
    }

    private static bool IsGuided => TutorialManager.IsRunning || JournalGuide.IsRunning;

    /// <summary>Whether another touch of the open tab does nothing: something waits for the player, or he waits.</summary>
    private static bool IsHeld => IsGuided || TutorialOverlay.IsTalking || IsAsking || MessagePanel.IsOpen || IsCovered
        || SummonAnimation.IsPlaying || StoryRevealOverlay.IsPlaying || Loader.instance != null && Loader.instance.loading;

    /// <summary>Whether a touch of the tab may open a screen: not the mine when it would show a message or start by itself.</summary>
    private static bool IsOnTheWay(GameScreen screen) => Exists(screen) && (screen != GameScreen.Mine || Match3Panel.CanChoose);

    /// <summary>The screen the first touch of a tab opens: the last one that was looked at, or else the first one.</summary>
    private static GameScreen ScreenToOpen(Tab tab) =>
        tab.seen != GameScreen.None && IsOnTheWay(tab.seen) ? tab.seen : tab.screens[0];

    /// <summary>Another touch of the open tab: its next screen, the first one after the last.</summary>
    private void OpenNext(Tab tab)
    {
        // the choice of an equipment is a part of the crew: it goes back to it first
        if (OpenScreen == (ILayer)InventoryPanel.instance && InventoryPanel.instance.IsEquipMode)
        {
            InventoryPanel.instance.CancelEquip();
            return;
        }
        int place = Array.IndexOf(tab.screens, Current);
        for (int i = 1; i < tab.screens.Length; i++)
        {
            GameScreen next = tab.screens[(place + i) % tab.screens.Length];
            if (!IsOnTheWay(next)) continue;
            Open(next);
            return;
        }
    }

    private void TouchSub(int place)
    {
        GameScreen screen = ScreensOf(OpenTab)[place];
        // the choice of an equipment is a part of the crew: its tab leads back to it
        if (screen == Current && OpenScreen != (ILayer)InventoryPanel.instance) return;
        if (screen == GameScreen.Team && Current == GameScreen.Team) InventoryPanel.instance.CancelEquip();
        else Open(screen);
    }

    /// <summary>The tab of the screen that is open; the one of the hideout when there is none.</summary>
    private Tab OpenTab => TabOf(Current);

    private Tab TabOf(GameScreen screen) => tabs.First(tab => screen == GameScreen.None ? tab.screens.Length == 0 : tab.screens.Contains(screen));

    private static List<GameScreen> ScreensOf(Tab tab) => tab.screens.Where(Exists).ToList();

    // ---- what Marius points at

    /// <summary>Whether a screen has its button in the row under the buttons of the top: its tab is open on another one.</summary>
    public static bool HasSubTab(GameScreen screen) => instance != null && Current != GameScreen.None
        && instance.OpenTab == instance.TabOf(screen);

    /// <summary>What to touch to get to a screen: its tab, then its button in the row; null when there is none.</summary>
    public static RectTransform ButtonTo(GameScreen screen)
    {
        if (instance == null) return null;
        Tab tab = instance.TabOf(screen);
        if (!HasSubTab(screen)) return (RectTransform)tab.button.transform;
        int place = ScreensOf(tab).IndexOf(screen);
        return place >= 0 ? (RectTransform)instance.subButtons[place].transform : null;
    }

    // ---- the Back key

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
        float hint = Time.unscaledTime < quitUntil ? 1f : 0f;
        quitHint.alpha = Mathf.MoveTowards(quitHint.alpha, hint, Time.unscaledDeltaTime * 6f);
    }

    /// <summary>
    /// Leaves one level: a message, a sheet or a tooltip, a window, the drawer of the chests, a page of the arena, the
    /// screen; at the hideout, the game itself after a second press. Nothing while the player has to wait, nor during the
    /// tutorial.
    /// </summary>
    public void Back()
    {
        if (TutorialManager.IsRunning || Loader.instance.loading || SummonAnimation.IsPlaying || StoryRevealOverlay.IsPlaying) return;
        if (JournalGuide.IsRunning)
        {
            JournalGuide.Leave();
            return;
        }
        // Marius explains the mine
        if (TutorialOverlay.IsTalking) return;
        if (MessagePanel.IsOpen) MessagePanel.instance.CloseMessage();
        else if (confirm.IsOpen) confirm.Cancel();
        else if (Match3Panel.IsOpen) Match3Panel.instance.GoBack();
        else if (TopWindow != null) GoBack(TopWindow);
        else if (ChestDrawer.instance != null && ChestDrawer.instance.IsOpen) ChestDrawer.instance.Close();
        else if (OpenScreen != null) GoBack(OpenScreen);
        else if (Time.unscaledTime < quitUntil) Application.Quit();
        else quitUntil = Time.unscaledTime + quitDelay;
    }

    private static void GoBack(ILayer layer)
    {
        if (!layer.GoBack()) layer.Dismiss();
    }

    /// <summary>A question over everything, the mine included.</summary>
    public static void Ask(string title, string text, string yes, Action onYes)
    {
        instance.confirm.transform.SetAsLastSibling();
        instance.confirm.Ask(title, text, yes, onYes);
    }

    /// <summary>Whether the question of Ask waits for its answer.</summary>
    public static bool IsAsking => instance != null && instance.confirm.IsOpen;

    // ---- the look

    private void LateUpdate()
    {
        layers.RemoveAll(layer => !layer.IsShown);
        ILayer window = TopWindow;
        ILayer screen = OpenScreen;
        Show(screenShade, screen != null);
        Show(windowShade, window != null);
        if (window != null) PutUnder(windowShade.transform, RootOf(window));
        if (hideoutMark != null) Show(hideoutMark, StampsManager.ToTake);

        if (screen != null) OpenTab.seen = screen.ScreenId;

        // painted again only when something changed
        bool fighting = IsFighting;
        bool mine = TabOf(GameScreen.Mine).seen == GameScreen.Mine && Match3Panel.CanChoose;
        var state = (Current, Exists(GameScreen.Showcase), Exists(GameScreen.Arena), XpBoost.Active, fighting, mine,
            Screen.width, Screen.height);
        if (state.Equals(painted)) return;
        painted = state;
        foreach (CanvasGroup group in interfaceGroups)
        {
            group.alpha = fighting ? 0f : 1f;
            group.blocksRaycasts = !fighting;
        }
        Show(gear.gameObject, screen == null);
        PaintTabs();
        PaintSubTabs();
        if (screen != null) Place(screen);
    }

    private static void Show(GameObject part, bool shown)
    {
        if (part.activeSelf != shown) part.SetActive(shown);
    }

    private void PaintTabs()
    {
        Tab open = OpenTab;
        foreach (Tab tab in tabs)
        {
            RectTransform rect = (RectTransform)tab.button.transform;
            rect.offsetMax = new Vector2(rect.offsetMax.x, tab == open ? openRise : 0f);
            TabBar.Paint(tab.button, tab.icon, tab == open, closedIconAlpha);
            PaintDots(tab, tab == open);
        }
    }

    /// <summary>How many screens a tab has, and the one that is open, or that its next touch opens.</summary>
    private static void PaintDots(Tab tab, bool open)
    {
        if (tab.dots.Length == 0) return;
        List<GameScreen> screens = ScreensOf(tab);
        GameScreen shown = open ? Current : ScreenToOpen(tab);
        for (int i = 0; i < tab.dots.Length; i++)
        {
            CanvasGroup dot = tab.dots[i];
            Show(dot.gameObject, screens.Count > 1 && i < screens.Count);
            if (i >= screens.Count) continue;
            dot.alpha = screens[i] == shown ? 1f : instance.otherDotAlpha;
            SkinText.Set(dot.GetComponent<Graphic>(), open ? SkinColor.TextOnTabOpen : SkinColor.TextOnTabClosed);
        }
    }

    private void PaintSubTabs()
    {
        subTabs.anchoredPosition = subTabsHome + new Vector2(0f, XpBoost.Active ? -boostShift : 0f);
        List<GameScreen> screens = ScreensOf(OpenTab);
        Show(subTabs.gameObject, screens.Count > 1);
        for (int i = 0; i < subButtons.Length; i++) Show(subButtons[i].gameObject, i < screens.Count);
        if (screens.Count <= 1) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(subTabs);
        GameScreen current = Current;
        for (int i = 0; i < screens.Count; i++)
        {
            Text label = subButtons[i].GetComponentInChildren<Text>(true);
            label.fontSize = labelSize;
            label.text = L.T(NameKey(screens[i]));
            UIBuilder.FitOneLine(label);
            TabBar.Paint(subButtons[i], null, screens[i] == current, 1f);
        }
    }

    /// <summary>
    /// The place of what opens: a window in the middle of the screen, a screen of the bar in the middle of what is left
    /// between the row of the screens, shown or not, and the bar.
    /// </summary>
    public static void Place(ILayer layer)
    {
        Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (instance != null && layer.ScreenId != GameScreen.None)
        {
            instance.subTabs.GetWorldCorners(corners);
            float top = corners[0].y;
            instance.bar.GetWorldCorners(corners);
            center.y = (top + corners[1].y) / 2f;
        }
        layer.Frame.position = center;
    }

    /// <summary>The child of the canvas that holds a layer: the one whose rank tells what is in front.</summary>
    private Transform RootOf(ILayer layer)
    {
        Transform root = layer.Frame;
        while (root.parent != transform.parent && root.parent != null) root = root.parent;
        return root;
    }

    private static void PutUnder(Transform shade, Transform root)
    {
        int rank = root.GetSiblingIndex();
        if (shade.GetSiblingIndex() == rank - 1) return;
        shade.SetSiblingIndex(shade.GetSiblingIndex() < rank ? rank - 1 : rank);
    }
}

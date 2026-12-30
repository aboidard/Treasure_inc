using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The path of stamps, one per day, whose seventh turns the big wheel (StampsManager). Three pages: the path, the wheel
/// and the chances. The server draws: the wheel only turns to the part it answered.
/// Everything is laid out in the prefab Resources/Prefabs/StampsPanel; the code fills it. Opened from the board of the
/// hideout (RepaireRooms) and from the tab of the hideout, and alone once a day while the stamp is to take.
/// </summary>
public class StampsPanel : Panel
{
    private const string Prefab = "Prefabs/StampsPanel";
    // the midnight that ends the last day the window was shown, in seconds
    private const string shownPref = "stampsShownUntil";

    public static StampsPanel instance;

    public Text title;

    [Header("The path")]
    public GameObject pathPage;
    public Image map;
    [Tooltip("In the order of the stamps")]
    public StampLotView[] cells;
    [Tooltip("The lot of the day, while it is to take")]
    public Text day;
    [Tooltip("What the stamp of the day gave, once it is taken: a line of text, not a frame")]
    public StampLotView taken;
    public Text tomorrow;

    [Header("The wheel")]
    public GameObject wheelPage;
    public Text subtitle;
    public RectTransform wheel;
    public RectTransform pointer;
    [Tooltip("Clockwise, the first one at the top")]
    public StampLotView[] parts;
    public StampLotView prize;
    public Text wheelTomorrow;

    [Header("The chances")]
    public GameObject chancesPage;
    public Text chancesHint;
    public StampLotView[] chances;

    [Header("Under the three pages")]
    public Button action;
    public Text actionLabel;
    [Tooltip("In the place of the button once the stamp is taken: when the next one comes")]
    public Text next;
    public Button chancesButton;
    public Text chancesLabel;

    [Header("Movements, in seconds")]
    public float fallTime = 0.2f;
    public float spinTime = 3.4f;
    [Tooltip("Whole turns before the part that is won")]
    public int turns = 5;

    private StampsManager manager;
    private int actionSize;
    private int daySize;
    private int nextSize;
    /// <summary>A stamp falls or the wheel turns: the path the server answered is shown afterwards.</summary>
    private bool playing;
    /// <summary>The page of the wheel stays until the window is closed.</summary>
    private bool wheelShown;
    /// <summary>What the stamp just taken gave; null when it was taken before the window was opened.</summary>
    private Sprite givenIcon;
    private string givenName;
    private string countdown;

    /// <summary>Puts the panel of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static StampsPanel Create(GameObject crewPanel)
    {
        StampsPanel model = Resources.Load<StampsPanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no stamps");
            return null;
        }
        Transform source = crewPanel.transform;
        StampsPanel created = Instantiate(model, source.parent, false);
        created.name = "StampsPanel";
        created.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return created;
    }

    /// <summary>Shows the path; nothing happens with a server that has none.</summary>
    public static void Open()
    {
        if (instance == null || !StampsManager.IsKnown || instance.IsOpen()) return;
        instance.Show();
    }

    /// <summary>The tutorial is over, long ago or just now: the path is read, and shown if its stamp is to take.</summary>
    public static void OnTutorialOver()
    {
        if (Navigation.instance != null) Navigation.instance.StartCoroutine(OpenAlone());
    }

    /// <summary>Once a day, after the news, when the player has nothing else open.</summary>
    private static IEnumerator OpenAlone()
    {
        yield return StampsManager.Instance.Reading();
        if (!StampsManager.ToTake || WasShownToday()) yield break;
        // a screen that closes to open another one must not let the window in between
        float free = 0f;
        while (free < 0.5f)
        {
            free = NewsWindow.IsExpected || Navigation.IsBusy ? 0f : free + Time.unscaledDeltaTime;
            yield return null;
        }
        // the player may have opened it, or another day may have begun
        if (StampsManager.ToTake && !WasShownToday()) Open();
    }

    private static double Midnight() =>
        (StampsManager.Instance.ResetAt - new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalSeconds;

    // two midnights are a day apart: an hour is enough to tell them, whatever the delay of the answers
    private static bool WasShownToday() =>
        double.TryParse(PlayerPrefs.GetString(PlayerProfile.Key(shownPref), ""), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double shown) && Midnight() < shown + 3600;

    private static void NoteShown()
    {
        PlayerPrefs.SetString(PlayerProfile.Key(shownPref),
            Midnight().ToString("F0", System.Globalization.CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    protected override void WillStart()
    {
        actionSize = actionLabel.fontSize;
        daySize = day.fontSize;
        nextSize = next.fontSize;
        subtitle.text = L.T("stamps.wheel.subtitle");
        chancesHint.text = L.T("stamps.chances.hint");
        UIBuilder.FitOneLine(subtitle);
        UIBuilder.FitOneLine(chancesHint);
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].word.text = L.T("stamps.word." + (i + 1));
            UIBuilder.FitOneLine(cells[i].word);
        }
        action.onClick.AddListener(Take);
        chancesButton.onClick.AddListener(() => ShowChances(!chancesPage.activeSelf));
        manager = StampsManager.Instance;
        manager.Changed += OnChanged;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        // not through Instance, which would create a manager while the game is closing
        if (manager != null) manager.Changed -= OnChanged;
    }

    private void OnChanged()
    {
        if (!IsOpen() || playing) return;
        if (!StampsManager.IsKnown)
        {
            Close();
            return;
        }
        // another day: what was won is no longer the lot of the day
        if (StampsManager.ToTake)
        {
            givenName = null;
            wheelShown = false;
        }
        Render();
    }

    protected override void WillShow()
    {
        // the animation of a window closed too soon stopped with it
        playing = false;
        wheelShown = false;
        givenName = null;
        NoteShown();
        ShowChances(false);
        Render();
    }

    /// <summary>From the chances to the page they were opened from.</summary>
    public override bool GoBack()
    {
        if (!chancesPage.activeSelf) return false;
        ShowChances(false);
        return true;
    }

    private void ShowChances(bool shown)
    {
        chancesPage.SetActive(shown);
        chancesLabel.text = L.T(shown ? "stamps.back" : "stamps.chances");
        ShowPages();
    }

    private void ShowPages()
    {
        bool open = chancesPage.activeSelf;
        pathPage.SetActive(!open && !wheelShown);
        wheelPage.SetActive(!open && wheelShown);
        StampsAPI path = manager.Path;
        title.text = open ? L.T("stamps.chances.title") : wheelShown ? L.T("stamps.wheel")
            : path != null ? StampLots.LocationName(path.location) : "";
    }

    // ---- the path as the server knows it

    private void Render()
    {
        StampsAPI path = manager.Path;
        Sprite background = StampLots.Background(path.location);
        if (background != null) map.sprite = background;
        for (int i = 0; i < cells.Length; i++)
        {
            StampLotAPI lot = path.lots[i];
            cells[i].Show(StampLots.Icon(lot), StampLots.Short(lot), lot.rarity);
            cells[i].today.SetActive(path.available && i == path.stamps);
            cells[i].stamp.gameObject.SetActive(i < path.stamps);
        }
        for (int i = 0; i < parts.Length; i++)
        {
            StampLotAPI lot = path.wheel[i];
            parts[i].Show(StampLots.Icon(lot), StampLots.Short(lot), lot.rarity);
            chances[i].Show(StampLots.Icon(lot), BesideIcon(lot), lot.rarity);
            chances[i].note.text = L.F("stamps.percent", L.Decimal(lot.chance, "0.##"));
        }
        ShowPages();
        RenderDay(path);
        countdown = null;
        RenderAction();
    }

    /// <summary>The icon is already next to the text: it is not repeated after an amount of gold.</summary>
    private static string BesideIcon(StampLotAPI lot) => lot.kind == "money" ? UIBuilder.Number(lot.amount) : StampLots.Name(lot);

    private void RenderDay(StampsAPI path)
    {
        bool toTake = path.available;
        day.gameObject.SetActive(toTake);
        taken.gameObject.SetActive(!toTake);
        tomorrow.gameObject.SetActive(!toTake);
        prize.gameObject.SetActive(!toTake);
        wheelTomorrow.gameObject.SetActive(!toTake);
        if (toTake)
        {
            day.fontSize = daySize;
            Coins.Write(day, L.F("stamps.day", path.stamps + 1, StampLots.Name(path.lots[path.stamps])));
            UIBuilder.FitOneLine(day);
            return;
        }
        if (path.stamps == 0) return;
        StampLotAPI last = path.IsOver && path.won.HasValue ? path.wheel[path.won.Value] : path.lots[path.stamps - 1];
        Sprite icon = givenName != null ? givenIcon : StampLots.Icon(last);
        string name = L.F("stamps.got", givenName ?? BesideIcon(last));
        taken.Show(icon, name, last.rarity);
        prize.Show(icon, name, last.rarity);
        string following = path.IsOver ? StampLots.LocationName(StampLots.Next(path.location)) : StampLots.Name(path.lots[path.stamps]);
        Coins.Write(tomorrow, L.F("stamps.tomorrow", following));
        Coins.Write(wheelTomorrow, tomorrow.text);
    }

    private void RenderAction()
    {
        StampsAPI path = manager.Path;
        // nothing to take, nothing that looks like a button
        action.gameObject.SetActive(path.available);
        next.gameObject.SetActive(!path.available);
        string text = !path.available ? L.F("stamps.next_in", Quest.Duration(manager.SecondsLeft))
            : L.T(path.stamps == cells.Length - 1 ? "stamps.spin" : "stamps.take");
        if (text == countdown) return;
        countdown = text;
        Text shown = path.available ? actionLabel : next;
        shown.fontSize = path.available ? actionSize : nextSize;
        shown.text = text;
        UIBuilder.FitOneLine(shown);
    }

    private void Update()
    {
        if (playing || manager == null || manager.Path == null) return;
        RenderAction();
        if (!pathPage.activeSelf || !manager.Path.available) return;
        // the stamp of the day waits
        cells[manager.Path.stamps].today.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4f));
    }

    // ---- the stamp of the day

    private void Take()
    {
        if (playing || manager.isBusy || !StampsManager.ToTake) return;
        ShowChances(false);
        manager.Claim((claimed, items) =>
        {
            if (claimed == null) return;
            // on Navigation: the window may be closed before the end
            Navigation.instance.StartCoroutine(ShowReceived(claimed, items));
            // closed while the server answered
            if (!IsOpen()) return;
            playing = true;
            // the HUD must not tell the lot before the animation does
            Inventory.Instance.HoldGain(claimed.reward?.money ?? 0, claimed.reward?.gems ?? 0);
            action.gameObject.SetActive(false);
            bool last = claimed.stamp == cells.Length;
            StampLotAPI lot = last && claimed.won.HasValue ? claimed.wheel[claimed.won.Value] : claimed.lots[claimed.stamp - 1];
            // the item itself, better than its kind
            Item item = lot.kind == "equipment" ? items.FirstOrDefault() : null;
            givenIcon = item != null ? item.graphics : StampLots.Icon(lot);
            givenName = item != null ? item.GetColoredName() : BesideIcon(lot);
            StartCoroutine(last && claimed.won.HasValue ? Spin(claimed.won.Value) : Fall(claimed.stamp - 1));
        });
    }

    /// <summary>
    /// Tells what was received, in the window of the loot, once the stamp fell or the wheel stopped. When the player
    /// closed the stamps before, it waits for a moment when it hides nothing: no other window, no mine, no fight.
    /// </summary>
    private IEnumerator ShowReceived(StampClaimResponse claimed, List<Item> items)
    {
        yield return null;
        while (playing) yield return null;
        // a screen that closes to open another one must not let the window in between
        for (float free = 0f; !IsOpen() && free < 0.3f; free = IsInterrupting ? 0f : free + Time.unscaledDeltaTime) yield return null;
        LootPanel.instance.ShowItems(L.T(claimed.stamp == cells.Length ? "stamps.received.wheel" : "stamps.received"), items,
            claimed.reward?.gems ?? 0, claimed.reward?.money ?? 0, claimed.reward?.materials);
    }

    private static bool IsInterrupting => Navigation.IsCovered || Navigation.instance.confirm.IsOpen || MessagePanel.IsOpen
        || SummonAnimation.IsPlaying || TutorialManager.IsRunning || JournalGuide.IsRunning || Loader.instance.loading;

    private IEnumerator Fall(int place)
    {
        StampLotView cell = cells[place];
        cell.today.SetActive(false);
        cell.stamp.gameObject.SetActive(true);
        // over the other cells
        cell.transform.SetAsLastSibling();
        for (float time = 0f; time < fallTime; time += Time.unscaledDeltaTime)
        {
            cell.stamp.localScale = Vector3.one * Mathf.Lerp(3f, 1f, time / fallTime);
            yield return null;
        }
        cell.stamp.localScale = Vector3.one;
        SoundManager.Play(Sfx.BillStamp);
        RectTransform shaken = (RectTransform)map.transform.parent;
        Vector2 rest = shaken.anchoredPosition;
        for (float time = 0f; time < 0.18f; time += Time.unscaledDeltaTime)
        {
            shaken.anchoredPosition = rest + new Vector2(Mathf.Sin(time * 90f), Mathf.Cos(time * 70f)) * 9f * (1f - time / 0.18f);
            yield return null;
        }
        shaken.anchoredPosition = rest;
        yield return new WaitForSecondsRealtime(0.25f);
        Finish();
    }

    private IEnumerator Spin(int won)
    {
        wheelShown = true;
        ShowPages();
        prize.gameObject.SetActive(false);
        wheelTomorrow.gameObject.SetActive(false);
        float slice = 360f / parts.Length;
        // the part comes under the pointer by the right, never on its edge
        float to = -360f * turns + slice * won + Random.Range(-0.32f, 0.32f) * slice;
        int crossed = 0;
        float knock = 0f;
        for (float time = 0f; time < spinTime; time += Time.unscaledDeltaTime)
        {
            float left = 1f - time / spinTime;
            float angle = to * (1f - left * left * left);
            wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
            int now = Mathf.FloorToInt(-angle / slice + 0.5f);
            if (now != crossed)
            {
                crossed = now;
                knock = 1f;
                SoundManager.Play(Sfx.Tick);
            }
            knock = Mathf.MoveTowards(knock, 0f, Time.unscaledDeltaTime * 8f);
            pointer.localRotation = Quaternion.Euler(0f, 0f, 14f * knock);
            yield return null;
        }
        wheel.localRotation = Quaternion.Euler(0f, 0f, to);
        pointer.localRotation = Quaternion.identity;
        // the time to see where it stopped, before the window of the loot
        yield return new WaitForSecondsRealtime(0.6f);
        Finish();
    }

    private void Finish()
    {
        // ShowReceived was waiting for it: the window of the loot has its own sound
        playing = false;
        Inventory.Instance.ShowGain();
        Render();
    }

    private void OnDisable()
    {
        // closed while the wheel turned, or while a stamp fell
        if (playing) Inventory.Instance.ShowGain();
        playing = false;
    }
}

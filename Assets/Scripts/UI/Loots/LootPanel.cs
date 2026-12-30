using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

public class LootPanel : MonoBehaviour, ILayer
{
    public GameObject lootPanel;
    public Text lootTitle;
    public Transform listObject;
    public GameObject objectPanelPrefab;
    public static LootPanel instance;
    private List<Item> items;
    /// <summary>For each item, the bonus that brought it (ItemOrigin), null for the loot of the case.</summary>
    private List<string> origins = new List<string>();
    // the small category of the bonus items, under the others
    private Text bonusTitle;
    private Transform bonusList;
    // the items then the experience, which scroll together when they are taller than the panel
    private RectTransform content;
    private readonly List<XpGainView> xpViews = new List<XpGainView>();
    // the gems and the money won, above the items
    private RectTransform gainsRow;
    // sends the character back to the case it returns from, or the party back to its raid: the object ResendButton of the scene
    private Button resendButton;
    private Text resendLabel;
    private Location resendLocation;
    private int resendCase;
    private GameCharacter resendCharacter;
    // the raid to send the party back to; null for an expedition of the story
    private GameEventAPI resendRaid;
    private List<GameCharacter> resendParty;
    /// <summary>The expedition whose chest is on the panel; null for a reward.</summary>
    private string shownExpedition;
    /// <summary>The chests to open one after the other, each once the player is done with the one before (OpenAll).</summary>
    private readonly Queue<LootButton> toOpen = new Queue<LootButton>();

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    private void Start()
    {
        CloseCross.Ensure(Frame);
        ClosePanel();
    }

    /// <summary>
    /// Opens the first of these chests; each of the others opens once the player validated the one before or sent its
    /// expedition back. Leaving the panel otherwise (cross, touch beside, Back key), or a chest that cannot be opened,
    /// stops there: the chests left stay in the drawer.
    /// </summary>
    public void OpenAll(IEnumerable<LootButton> chests)
    {
        toOpen.Clear();
        foreach (LootButton chest in chests) toOpen.Enqueue(chest);
        OpenNext();
    }

    private void OpenNext()
    {
        while (toOpen.Count > 0)
        {
            LootButton chest = toOpen.Dequeue();
            if (chest == null) continue;
            chest.onClick();
            return;
        }
    }

    /// <summary>
    /// The player is done with what the panel shows (OK button of the scene, or the expedition sent back): the next
    /// chest, if they are opened all together.
    /// </summary>
    public void CloseThenNext()
    {
        ClosePanel();
        OpenNext();
    }

    public void ShowLoot(string expeditionId, string title, Expedition expedition = null)
    {
        lootTitle.text = title;
        shownExpedition = expeditionId;
        InitPanel();
        OpenPanel();
        StartCoroutine(OpenChest(expeditionId, expedition));
    }

    /// <summary>
    /// Shows items the user just received otherwise than from a chest: the reward of a quest. The materials come after
    /// the items, one for each kind, with its quantity.
    /// </summary>
    public void ShowItems(string title, List<Item> received, int gems = 0, int money = 0, MaterialsAPI materials = null)
    {
        toOpen.Clear();
        lootTitle.text = title;
        shownExpedition = null;
        InitPanel();
        OpenPanel();
        ShowGains(gems, money);
        // a copy: the materials are not items of the user
        this.items = new List<Item>(received ?? new List<Item>());
        this.items.AddRange(RawMaterial.AsItems(materials));
        this.origins = new List<string>();
        FillPanel();
        bool rare = this.items.Exists(item => item.rarity == Rarity.Epic || item.rarity == Rarity.Legendary);
        SoundManager.Play(rare ? Sfx.RareItem : Sfx.ItemsFound);
    }

    IEnumerator OpenChest(string expeditionId, Expedition expedition)
    {
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.addUserItemsEndPoint,
            new OpenChestRequest { expeditionId = expeditionId }, (code, text) =>
            {
                status = code;
                response = text;
            });
        Loader.instance.SetLoading(false);

        // a chest refused stops the opening of the others: they stay in the drawer
        if (status != 201) toOpen.Clear();
        if (status == 409)
        {
            // the server decides when the character is back: the clock of the phone may run ahead of it
            ClosePanel();
            CharacterManager.Instance.Refresh(ok => { if (ok) ExpeditionManager.instance.RecoverLostExpeditions(); });
            MessagePanel.instance.DisplayMessage(L.T("loot.error.not_back.title"), L.T("loot.error.not_back"));
            yield break;
        }
        if (status != 201)
        {
            // the server knows whether the character of the expedition is back; if it is not, the chest can be
            // opened again later
            CharacterManager.Instance.Refresh(ok => { if (ok) ExpeditionManager.instance.RecoverLostExpeditions(); });
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("loot.error.failed") + "\n" + response);
            yield break;
        }

        // the chest is opened: the character of the expedition is available again
        CharacterManager.Instance.MarkFree(expeditionId);
        // an opened chest counts
        PlayerActions.Counted();

        // an API older than the levels answers the items alone, as a list
        OpenChestResponse chest = response.TrimStart().StartsWith("[")
            ? new OpenChestResponse { items = JsonConvert.DeserializeObject<List<ItemAPI>>(response) }
            : JsonConvert.DeserializeObject<OpenChestResponse>(response);
        this.items = new List<Item>();
        this.origins = new List<string>();
        foreach (ItemAPI it in chest.items ?? new List<ItemAPI>())
        {
            Item myItem = Item.CreateItemAPI(it);
            this.items.Add(myItem);
            this.origins.Add(it.origin);

            //add the item to the inventory
            Inventory.Instance.AddItem(myItem);
        }
        bool raid = chest.xps != null && chest.xps.Count > 0;
        // the portrait of the character who led the expedition marks the items its own bonus brought
        GameCharacter leader = chest.xp != null ? CharacterManager.Instance.Get(chest.xp.character) : null;
        leaderSprite = leader != null ? CharacterArt.Bust(leader.graphics) : null;
        if (raid && chest.floors > 0 && chest.floorsCompleted < chest.floors)
        {
            // the boss won: the party comes back empty-handed, with what it learned
            lootTitle.text = L.T("loot.raid_lost");
        }
        else if (chest.floors > 0 && chest.floorsCompleted < chest.floors)
        {
            // the character died on the way: it only brings back what it found before
            GameCharacter fallen = chest.xp != null ? CharacterManager.Instance.Get(chest.xp.character) : null;
            lootTitle.text = L.F(this.items.Count == 0 ? "loot.fallen_empty" : "loot.fallen", fallen != null ? fallen.DisplayName : L.T("loot.your_character"),
                chest.floorsCompleted + 1, chest.floors);
        }
        // the chest of an event also gives gems or money
        if (chest.balance != null)
        {
            Inventory.Instance.CurrentMoney = chest.balance.money;
            Inventory.Instance.CurrentGems = chest.balance.gems;
        }
        ShowGains(chest.gems, chest.money);
        // an expedition of the story that revealed cases: the map first, its fog lifting, then the loot
        if (chest.map != null && chest.map.revealed != null && chest.map.revealed.Count > 0)
        {
            StoryMapAPI map = null;
            yield return ReadMap(chest.map.region, read => map = read);
            if (map != null)
            {
                // the panel is only made invisible: deactivating it would stop this coroutine, which runs on it
                CanvasGroup group = lootPanel.GetComponent<CanvasGroup>();
                if (group == null) group = lootPanel.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                yield return StoryRevealOverlay.Play(map, chest.map);
                group.alpha = 1f;
                group.blocksRaycasts = true;
            }
        }
        FillPanel();
        if (raid) chest.xps.ForEach(ShowXp);
        else ShowXp(chest.xp);
        if (!raid) ShowResend(chest, expedition);
        if (TeamPanel.instance != null) TeamPanel.instance.RenderIfOpen();
        bool rare = this.items.Exists(item => item.rarity == Rarity.Epic || item.rarity == Rarity.Legendary);
        SoundManager.Play(rare ? Sfx.RareItem : Sfx.ItemsFound);
        if (raid) yield return ShowResendRaid(chest, expeditionId, expedition);
    }

    /// <summary>
    /// The map of the story of the expedition as it is now; null when it cannot be read. Each location has its own
    /// map, whose region is named after it.
    /// </summary>
    private IEnumerator ReadMap(string region, System.Action<StoryMapAPI> onRead)
    {
        if (string.IsNullOrEmpty(region)) yield break;
        long status = 0;
        string response = null;
        string endPoint = string.Format(NetworkManager.storyMapEndPoint, "{0}", System.Uri.EscapeDataString(region));
        yield return NetworkManager.Instance.GetJson(endPoint, (code, text) =>
        {
            status = code;
            response = text;
        });
        if (status == 200) onRead(JsonConvert.DeserializeObject<StoryMapAPI>(response));
        else Debug.LogWarning("the map of the story could not be read: " + status + " " + response);
    }

    /// <summary>
    /// The gems and the money won, each with its icon, in a row above the items; nothing when there are
    /// none.
    /// </summary>
    private void ShowGains(int gems, int money)
    {
        if (gainsRow != null) Destroy(gainsRow.gameObject);
        gainsRow = null;
        if (gems <= 0 && money <= 0) return;

        gainsRow = UIBuilder.Child("Gains", content, new Vector2(0f, 1f), new Vector2(1f, 1f));
        gainsRow.SetAsFirstSibling();
        LayoutElement size = gainsRow.gameObject.AddComponent<LayoutElement>();
        size.minHeight = 90f;
        size.preferredHeight = 90f;
        HorizontalLayoutGroup row = gainsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 30f;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        if (gems > 0)
        {
            Text amount = UIBuilder.Text(UIBuilder.Child("GemsAmount", gainsRow, Vector2.zero, Vector2.one), lootTitle,
                "+ " + UIBuilder.Number(gems), 60, TextAnchor.MiddleRight);
            amount.color = Gems.TextColor;
            amount.resizeTextForBestFit = false;
            Image icon = Gems.AddIcon(gainsRow, Vector2.zero, Vector2.one);
            LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.minWidth = 80f;
            iconSize.minHeight = 80f;
            iconSize.preferredWidth = 80f;
            iconSize.preferredHeight = 80f;
        }
        if (money > 0)
        {
            Text coins = UIBuilder.Text(UIBuilder.Child("MoneyAmount", gainsRow, Vector2.zero, Vector2.one), lootTitle,
                "+ " + Coins.Amount(money), 60, TextAnchor.MiddleLeft);
            coins.resizeTextForBestFit = false;
            CoinIcons.Show(coins);
        }
    }

    /// <summary>
    /// The button that sends the character back to the case it returns from, with its cost: for an expedition of the
    /// story only (the chest tells its case), never in the tutorial.
    /// </summary>
    private void ShowResend(OpenChestResponse chest, Expedition expedition)
    {
        if (chest.map == null || string.IsNullOrEmpty(chest.map.region) || TutorialManager.IsRunning) return;
        resendLocation = LocationsDatabase.instance.allLocations.FirstOrDefault(l =>
            string.Equals(l.name, chest.map.region, System.StringComparison.OrdinalIgnoreCase));
        resendCase = chest.map.@case;
        resendCharacter = chest.xp != null ? CharacterManager.Instance.Get(chest.xp.character) : null;
        if (resendCharacter == null && expedition != null && expedition.character != null)
        {
            resendCharacter = CharacterManager.Instance.Get(expedition.character.num);
        }
        if (resendLocation == null || resendCharacter == null) return;
        resendRaid = null;

        Button button = ResendButton();
        int cost = ExpeditionManager.instance.ComputeCost(SendExpeditionPanel.Floors, resendLocation);
        if (resendLabel != null)
        {
            // the cost stays on one line
            Coins.Write(resendLabel, L.F("loot.resend",
                (cost == 0 ? L.T("expedition.free") : "- " + Coins.Amount(cost)).Replace(' ', '\u00a0')));
        }
        button.interactable = true;
        button.gameObject.SetActive(true);
    }

    /// <summary>
    /// The button that sends the same party back to its raid, for free. The events are read again: nothing when the raid
    /// is closed or asks for another party, a greyed button when the player may not go there any more today.
    /// </summary>
    private IEnumerator ShowResendRaid(OpenChestResponse chest, string expeditionId, Expedition expedition)
    {
        if (TutorialManager.IsRunning) yield break;
        List<GameCharacter> party = (chest.characters ?? chest.xps.Select(gain => gain.character).ToList())
            .Select(num => CharacterManager.Instance.Get(num)).Where(member => member != null).ToList();
        string code = expedition != null ? expedition.eventCode : null;
        string boss = expedition != null && expedition.raid != null && expedition.raid.boss != null ? expedition.raid.boss.kind : null;

        List<GameEventAPI> events = null;
        yield return EventsWindow.Read(read => events = read);
        // another chest was opened meanwhile
        if (events == null || shownExpedition != expeditionId) yield break;
        // the code is not known after a restart on another device: the boss tells the raid
        GameEventAPI ev = events.FirstOrDefault(e => e.IsRaid
            && (string.IsNullOrEmpty(code) ? boss != null && e.boss == boss : e.code == code));
        if (ev == null || party.Count != Mathf.Max(1, ev.partySize)) yield break;

        resendRaid = ev;
        resendParty = party;
        Button button = ResendButton();
        bool done = ev.remainingToday.HasValue && ev.remainingToday.Value <= 0;
        if (resendLabel != null)
        {
            Coins.Write(resendLabel, done ? L.T("events.tomorrow") : L.F("loot.resend", L.T("expedition.free")));
        }
        button.interactable = !done;
        button.gameObject.SetActive(true);
    }

    /// <summary>The button of the scene, under the panel; built by code when the scene has not got it.</summary>
    private Button ResendButton()
    {
        if (resendButton != null) return resendButton;
        RectTransform rect = lootPanel.transform.Find("ResendButton") as RectTransform;
        if (rect == null)
        {
            rect = UIBuilder.Child("ResendButton", lootPanel.transform, new Vector2(0.25f, 0.02f), new Vector2(0.75f, 0.09f));
            UIBuilder.Button(rect, "", 44, OnClickResend);
        }
        resendButton = rect.GetComponent<Button>();
        resendLabel = rect.GetComponentInChildren<Text>(true);
        resendButton.onClick.RemoveAllListeners();
        resendButton.onClick.AddListener(OnClickResend);
        return resendButton;
    }

    private void OnClickResend()
    {
        ExpeditionManager manager = ExpeditionManager.instance;
        if (manager.isSending || !resendButton.gameObject.activeSelf) return;
        if (resendRaid != null)
        {
            if (resendParty.Exists(member => !member.IsAvailable))
            {
                MessagePanel.instance.DisplayMessage(L.T("character.away"), L.T("raid.error.away"));
                return;
            }
            if (manager.CheckRoom(ExpeditionGridPanel.SIZE_M)) manager.SendRaid(resendRaid, resendParty, CloseThenNext);
            return;
        }
        if (!resendCharacter.IsAvailable)
        {
            MessagePanel.instance.DisplayMessage(L.T("character.away"),
                L.F("expedition.error.away", resendCharacter.DisplayName));
            return;
        }
        if (!manager.CheckRoom(ExpeditionGridPanel.SIZE_S)) return;
        manager.SendExpedition(resendLocation, SendExpeditionPanel.Floors, resendCase, resendCharacter, () =>
        {
            // its map, if it is on the screen behind, shows the case as explored
            if (SendExpeditionPanel.instance.IsShown) SendExpeditionPanel.instance.LoadMap();
            CloseThenNext();
        });
    }

    public void OpenPanel()
    {
        Navigation.Opening(this);
        Navigation.Place(this);
        lootPanel.SetActive(true);
    }

    public void InitPanel()
    {
        MakeScrollable();
        // only the chest of an expedition of the story shows it, once received
        ResendButton().gameObject.SetActive(false);
        for (int i = 0; i < listObject.childCount; i++)
        {
            Destroy(listObject.GetChild(i).gameObject);
        }
        for (int i = 0; i < bonusList.childCount; i++)
        {
            Destroy(bonusList.GetChild(i).gameObject);
        }
        bonusTitle.gameObject.SetActive(false);
        bonusList.gameObject.SetActive(false);
        foreach (XpGainView view in xpViews)
        {
            if (view != null) Destroy(view.gameObject);
        }
        xpViews.Clear();
        content.anchoredPosition = Vector2.zero;
        if (gainsRow != null) Destroy(gainsRow.gameObject);
        gainsRow = null;
    }

    /// <summary>
    /// The list of the scene only holds the items, and as many as the panel is tall. It is moved, once, into a
    /// content that scrolls in its place: the experience of the character comes below the items, whatever their
    /// number.
    /// </summary>
    private void MakeScrollable()
    {
        if (content != null) return;

        RectTransform list = listObject.GetComponent<RectTransform>();
        RectTransform viewport = UIBuilder.Child("Scroll", list.parent, list.anchorMin, list.anchorMax);
        viewport.offsetMin = list.offsetMin;
        viewport.offsetMax = list.offsetMax;
        viewport.SetSiblingIndex(list.GetSiblingIndex());
        // invisible, but it takes the drags made between the items
        UIBuilder.Image(viewport, null, new Color(0f, 0f, 0f, 0f), true);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = UIBuilder.Child("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 20f;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        list.SetParent(content, false);

        // the bonus items (scout, treasure map, item of the character) come in a small category of their own
        RectTransform title = UIBuilder.Child("BonusTitle", content, Vector2.zero, Vector2.one);
        bonusTitle = UIBuilder.Text(title, lootTitle, "", 34, TextAnchor.MiddleCenter);
        LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
        titleSize.minHeight = 48f;
        titleSize.preferredHeight = 48f;
        GameObject bonus = Instantiate(list.gameObject, content);
        bonus.name = "BonusList";
        bonusList = bonus.transform;
        for (int i = 0; i < bonusList.childCount; i++)
        {
            Destroy(bonusList.GetChild(i).gameObject);
        }

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
    }

    /// <summary>
    /// After the items: what the expedition brought to its character, one after the other for the party of a raid.
    /// Nothing when nobody led it.
    /// </summary>
    private void ShowXp(XpGainAPI gain)
    {
        if (gain == null) return;

        // the view shows where the character comes from, so it is built before the character changes
        xpViews.Add(XpGainView.Create(content, lootTitle, gain, CharacterManager.Instance.Get(gain.character)));
        CharacterManager.Instance.ApplyXp(gain);
    }
    public void FillPanel()
    {


        List<string> bonuses = new List<string>();
        for (int i = 0; i < this.items.Count; i++)
        {
            string origin = i < origins.Count ? origins[i] : null;
            if (origin != null && !bonuses.Contains(origin)) bonuses.Add(origin);
            GameObject panel = Instantiate(objectPanelPrefab, origin != null && bonusList != null ? bonusList : listObject);
            ObjectPanel objectPanel = panel.GetComponent<ObjectPanel>();
            if (objectPanel == null)
            {
                Debug.LogError("Object Panel prefab is missing ObjectPanel script.");
                return;
            }
            objectPanel.SetItem(this.items[i]);
            objectPanel.ShowBonus(BonusSprite(origin));
        }
        if (bonusTitle != null)
        {
            bool any = bonuses.Count > 0;
            bonusTitle.text = any ? L.T("loot.bonus") + " : " + string.Join(", ", bonuses.Select(o => L.T("loot.origin." + o))) : "";
            bonusTitle.gameObject.SetActive(any);
            bonusList.gameObject.SetActive(any);
        }
    }

    private Sprite leaderSprite;
    private static Sprite treasureMapSprite;

    /// <summary>The small icon of the bonus that brought an item: the pickaxe of the scout, the treasure map, the
    /// portrait of the character of the expedition; null for the loot of the case.</summary>
    private Sprite BonusSprite(string origin)
    {
        switch (origin)
        {
            case ItemOrigin.Scout:
                return SendExpeditionPanel.instance != null ? SendExpeditionPanel.instance.PickaxeSprite() : null;
            case ItemOrigin.TreasureMap:
                if (treasureMapSprite == null) treasureMapSprite = Resources.Load<Sprite>("Sprites/TreasureMap");
                return treasureMapSprite != null ? treasureMapSprite : TreasureMapArt.Sprites[0];
            case ItemOrigin.Character:
                return leaderSprite;
            default:
                return null;
        }
    }

    public void ClosePanel()
    {
        lootPanel.SetActive(false);
    }

    // ---- a window of Navigation

    public GameScreen ScreenId => GameScreen.None;
    public bool IsShown => lootPanel.activeInHierarchy;
    public RectTransform Frame => (RectTransform)lootPanel.transform;
    public bool GoBack() => false;

    public void Close()
    {
        toOpen.Clear();
        ClosePanel();
    }

    public void Dismiss()
    {
        Close();
        SoundManager.Play(Sfx.PanelClose);
    }
}

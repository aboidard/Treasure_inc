using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// The recruitment: the user summons characters through a portal, by one draw or several at once, without
/// knowing who will come. The server makes the draws (see CharacterManager.Recruit) and SummonAnimation shows them.
/// The panel shows the portal (its picture, or animated rings when it has none), its price in gems or in gold, the
/// chances of each rank and which of its characters the user already has; these can be sorted and filtered like the
/// other lists of characters (CharacterFilterBar). Arrows go from a portal to another when there are several.
/// The guarantee of the portal and the tokens are laid out in a prefab (SummonExtras).
/// The scene has no such panel: it is built by code with the frame of the crew panel (see Create).
/// </summary>
public class RecruitPanel : Panel
{
    public static RecruitPanel instance;

    private const int columns = 5;
    private const int compactRatesSize = 30;
    private static readonly Vector2 ratesMin = new Vector2(0.48f, 0.615f);
    private static readonly Vector2 ratesMax = new Vector2(0.95f, 0.82f);
    private static readonly Color unknownColor = new Color(0f, 0f, 0f, 0.6f);

    private Text portalName;
    private Text portalContent;
    private RectTransform ratesBox;
    // the chances, on one column or on two when the guarantee needs the place
    private Text rateRanks;
    private Text rates;
    private Text moreRanks;
    private Text moreRates;
    private SummonExtras extras;
    private Text collectionTitle;
    private Text singleLabel;
    private Text multiLabel;
    private Text singleCost;
    private Text multiCost;
    private Button singleButton;
    private Button multiButton;
    private RectTransform collection;
    private RectTransform ringA;
    private RectTransform ringB;
    private RectTransform glow;
    private RectTransform rings;
    private Image picture;
    private Image singleIcon;
    private Image multiIcon;
    private Button previousButton;
    private Button nextButton;
    private PortalAPI portal;
    /// <summary>The id of the portal shown: it stays shown when the portals are read again.</summary>
    private string shownPortal;
    /// <summary>The picture asked for the portal shown; null: the rings.</summary>
    private string shownPicture;
    /// <summary>The portals were read from the server at least once since the panel exists.</summary>
    private bool portalsLoaded;
    private CharacterListOptions options;

    /// <summary>The pictures of the portals, by their image (sprite name or URL); null when not found.</summary>
    private static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();

    /// <summary>Creates the panel next to the crew panel, with its place, its size and its frame.</summary>
    public static RecruitPanel Create(GameObject crewPanel)
    {
        RectTransform source = crewPanel.GetComponent<RectTransform>();
        GameObject created = new GameObject("RecruitPanel", typeof(RectTransform));
        RectTransform rect = created.GetComponent<RectTransform>();
        rect.SetParent(source.parent, false);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.sizeDelta = source.sizeDelta;
        // like the other panels, it waits out of the screen until it is opened
        rect.anchoredPosition = source.anchoredPosition;
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);

        UIBuilder.Panel(rect, true);

        RecruitPanel recruit = created.AddComponent<RecruitPanel>();
        recruit.panel = created;
        return recruit;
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
        Transform root = panel.transform;
        Text model = UIBuilder.ModelText;

        Text title = UIBuilder.Text(UIBuilder.Child("Title", root, new Vector2(0.06f, 0.925f), new Vector2(0.94f, 0.985f)),
            model, L.T("menu.recruit"), 64, TextAnchor.MiddleCenter);
        UIBuilder.Decorate((RectTransform)root, title);

        // the portal: its picture, or two rings turning around a light when it has none
        RectTransform visual = UIBuilder.Child("Portal", root, new Vector2(0.25f, 0.765f), Vector2.zero, new Vector2(400f, 400f));
        rings = UIBuilder.Child("Rings", visual, Vector2.zero, Vector2.one);
        Color portalColor = new Color(0.55f, 0.4f, 1f);
        glow = UIBuilder.Child("Glow", rings, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 400f));
        UIBuilder.Image(glow, FxSprites.Soft, new Color(portalColor.r, portalColor.g, portalColor.b, 0.75f), false);
        ringA = UIBuilder.Child("RingA", rings, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 380f));
        UIBuilder.Image(ringA, FxSprites.RingA, Color.white, false);
        ringB = UIBuilder.Child("RingB", rings, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 280f));
        UIBuilder.Image(ringB, FxSprites.RingB, new Color(0.8f, 0.9f, 1f), false);
        UIBuilder.Image(UIBuilder.Child("Core", rings, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f)),
            FxSprites.Soft, Color.white, false);
        picture = UIBuilder.Image(UIBuilder.Child("Picture", visual, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 400f)),
            null, Color.white, false);
        picture.preserveAspect = true;
        picture.enabled = false;

        // from a portal to another, on both sides of the portal
        previousButton = UIBuilder.Button(UIBuilder.Child("Previous", root, new Vector2(0.02f, 0.74f), new Vector2(0.1f, 0.79f)),
            "<", 48, () => Switch(-1));
        nextButton = UIBuilder.Button(UIBuilder.Child("Next", root, new Vector2(0.4f, 0.74f), new Vector2(0.48f, 0.79f)),
            ">", 48, () => Switch(1));
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);

        portalName = UIBuilder.Text(UIBuilder.Child("PortalName", root, new Vector2(0.48f, 0.86f), new Vector2(0.95f, 0.915f)),
            model, "", 52, TextAnchor.MiddleLeft);
        portalContent = UIBuilder.Text(UIBuilder.Child("PortalContent", root, new Vector2(0.48f, 0.825f), new Vector2(0.95f, 0.86f)),
            model, "", 38, TextAnchor.MiddleLeft);
        // the chances in a hollow box: the rank in its color and its percent
        ratesBox = UIBuilder.Child("Rates", root, ratesMin, ratesMax);
        UIBuilder.Skinned(ratesBox, SkinSprite.Inset, false);
        rateRanks = UIBuilder.Text(UIBuilder.Child("Ranks", ratesBox, new Vector2(0.08f, 0.04f), new Vector2(0.45f, 0.96f)),
            model, "", 44, TextAnchor.MiddleLeft);
        rates = UIBuilder.Text(UIBuilder.Child("Percents", ratesBox, new Vector2(0.45f, 0.04f), new Vector2(0.92f, 0.96f)),
            model, "", 44, TextAnchor.MiddleRight);
        moreRanks = UIBuilder.Text(UIBuilder.Child("MoreRanks", ratesBox, new Vector2(0.53f, 0.06f), new Vector2(0.67f, 0.94f)),
            model, "", 44, TextAnchor.MiddleLeft);
        moreRates = UIBuilder.Text(UIBuilder.Child("MorePercents", ratesBox, new Vector2(0.67f, 0.06f), new Vector2(0.96f, 0.94f)),
            model, "", 44, TextAnchor.MiddleRight);
        SkinText.Set(rates, SkinColor.TextOnRow);
        SkinText.Set(moreRates, SkinColor.TextOnRow);
        Readable(rateRanks);
        Readable(rates);
        Readable(moreRanks);
        Readable(moreRates);
        extras = SummonExtras.Create(root, () => SummonExchangePanel.Open());

        singleButton = UIBuilder.Button(UIBuilder.Child("Single", root, new Vector2(0.06f, 0.51f), new Vector2(0.48f, 0.595f)),
            "", 40, () => Draw(1));
        multiButton = UIBuilder.Button(UIBuilder.Child("Multi", root, new Vector2(0.52f, 0.51f), new Vector2(0.94f, 0.595f)),
            "", 40, () => Draw(portal != null ? portal.multi : 0));
        singleLabel = singleButton.GetComponentInChildren<Text>();
        multiLabel = multiButton.GetComponentInChildren<Text>();
        singleCost = CostRow(singleButton, singleLabel, out singleIcon);
        multiCost = CostRow(multiButton, multiLabel, out multiIcon);

        collectionTitle = UIBuilder.Text(UIBuilder.Child("CollectionTitle", root, new Vector2(0.06f, 0.465f), new Vector2(0.94f, 0.5f)),
            model, "", 40, TextAnchor.MiddleLeft);
        // the strongest first, until the user sorts them otherwise: what the portal promises
        options = CharacterListOptions.For("recruit", CharacterSort.Rank, true);
        CharacterFilterBar.Create(UIBuilder.Child("Filters", root, new Vector2(0.04f, 0.422f), new Vector2(0.96f, 0.458f)),
            options, false, Render);
        collection = UIBuilder.Child("Collection", root, new Vector2(0.04f, 0.045f), new Vector2(0.96f, 0.414f));
    }

    /// <summary>
    /// A dark shadow under a text, so that it stays readable in any color on any background. A shadow rather than
    /// an outline: an outline thickens the strokes of the pixel font and makes everything look bold.
    /// </summary>
    private static void Readable(Text text)
    {
        SkinShadow.Add(text, 2f);
    }

    /// <summary>
    /// The label of a summon button keeps the top half; the bottom half shows the price, followed by the icon of
    /// the currency of the portal (a gem until the portal is known).
    /// </summary>
    private static Text CostRow(Button button, Text label, out Image icon)
    {
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.06f, 0.54f);
        labelRect.anchorMax = new Vector2(0.94f, 0.9f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        label.alignment = TextAnchor.MiddleCenter;

        // the price and its gem side by side, the pair centered whatever the width of the number
        RectTransform row = UIBuilder.Child("CostRow", button.transform, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.52f));
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Text cost = UIBuilder.Text(UIBuilder.Child("Cost", row, Vector2.zero, Vector2.one),
            UIBuilder.ModelText, "", 40, TextAnchor.MiddleCenter);
        cost.resizeTextForBestFit = false;
        // a line of the font may be taller than the row: the text would then be hidden instead of overflowing
        cost.fontSize = 34;
        cost.horizontalOverflow = HorizontalWrapMode.Overflow;
        cost.verticalOverflow = VerticalWrapMode.Overflow;
        SkinButton.AddLabel(button, cost);
        icon = Gems.AddIcon(row, Vector2.zero, Vector2.one);
        LayoutElement iconSize = icon.gameObject.AddComponent<LayoutElement>();
        iconSize.preferredWidth = 46f;
        iconSize.preferredHeight = 46f;
        return cost;
    }

    /// <summary>The icon after a price: a gem, or the coins of the HUD.</summary>
    private static void ShowCurrency(Image icon, bool gold)
    {
        icon.sprite = gold ? Coins.Icon : Gems.Icon;
        icon.gameObject.SetActive(icon.sprite != null);
    }

    void Update()
    {
        if (ringA == null) return;
        float time = Time.unscaledTime;
        ringA.localRotation = Quaternion.Euler(0f, 0f, time * 40f);
        ringB.localRotation = Quaternion.Euler(0f, 0f, -time * 65f);
        glow.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(time * 3f));
        // the picture of a portal breathes a little, like the light of the rings
        picture.rectTransform.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(time * 2f));
    }

    public override GameScreen ScreenId => GameScreen.Recruit;

    /// <summary>Opens the panel, unless it is already open.</summary>
    public void OpenRecruit()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        Render();
        CharacterManager manager = CharacterManager.Instance;
        // read again at each opening: the portals are changed from the administration (price, characters, rates)
        LoadPortals();
        if (!manager.loaded)
        {
            manager.Refresh(ok => { if (ok && IsOpen()) Render(); });
        }
    }

    /// <summary>A portal is shown: it can be drawn from.</summary>
    public bool HasPortal => portal != null;

    /// <summary>Reads the portals from the server, and shows them.</summary>
    public void LoadPortals()
    {
        CharacterManager manager = CharacterManager.Instance;
        manager.LoadPortals(ok =>
        {
            if (ok) portalsLoaded = true;
            // an older server has no tokens: nothing more to ask
            if (ok && manager.HasSummons) manager.LoadSummons(read => { if (read) RenderIfOpen(); });
            if (!IsOpen()) return;
            if (ok) Render();
            else if (manager.portals.Count == 0) portalName.text = L.T("recruit.unreachable");
        });
    }

    /// <summary>Shows the previous (-1) or the next (1) portal, the last one coming before the first.</summary>
    private void Switch(int step)
    {
        List<PortalAPI> portals = CharacterManager.Instance.portals;
        if (portals.Count < 2) return;
        int index = Mathf.Max(0, portals.FindIndex(p => p.id == shownPortal));
        shownPortal = portals[(index + step + portals.Count) % portals.Count].id;
        Render();
    }

    /// <summary>Shows again the characters, the guarantee and the tokens after an exchange.</summary>
    public void RenderIfOpen()
    {
        if (IsOpen()) Render();
    }

    private void Render()
    {
        List<PortalAPI> portals = CharacterManager.Instance.portals;
        portal = portals.FirstOrDefault(p => p.id == shownPortal) ?? portals.FirstOrDefault();
        shownPortal = portal?.id;
        previousButton.gameObject.SetActive(portals.Count > 1);
        nextButton.gameObject.SetActive(portals.Count > 1);
        ShowPicture(portal?.image);
        singleButton.interactable = portal != null;
        multiButton.interactable = portal != null;
        for (int i = collection.childCount - 1; i >= 0; i--)
        {
            Destroy(collection.GetChild(i).gameObject);
        }
        if (portal == null)
        {
            portalName.text = portalsLoaded ? L.T("recruit.none") : L.T("common.loading");
            portalContent.text = "";
            ShowRates(new List<RankRateAPI>(), false);
            if (extras != null) extras.Show(null, null);
            collectionTitle.text = "";
            singleLabel.text = L.F("recruit.summon", 1);
            multiLabel.text = L.F("recruit.summon", 10);
            singleCost.text = "";
            multiCost.text = "";
            return;
        }

        List<CharacterAPI> content = portal.characters ?? new List<CharacterAPI>();
        portalName.text = L.Admin(portal.name, portal.nameEn, portal.namePt);
        portalContent.text = L.N("count.character", content.Count)
            + (portals.Count > 1 ? "  ·  " + L.F("recruit.portal_index", portals.IndexOf(portal) + 1, portals.Count) : "");
        List<RankRateAPI> portalRates = portal.rates ?? new List<RankRateAPI>();
        ShowRates(portalRates, extras != null && SummonExtras.IsFor(portal));
        if (extras != null) extras.Show(portal, CharacterManager.Instance.summons);
        singleLabel.text = L.F("recruit.summon", 1);
        multiLabel.text = L.F("recruit.summon", portal.multi);
        singleCost.text = UIBuilder.Number(portal.cost);
        multiCost.text = UIBuilder.Number(portal.cost * portal.multi);
        ShowCurrency(singleIcon, portal.PaidInGold);
        ShowCurrency(multiIcon, portal.PaidInGold);

        int owned = content.Count(c => CharacterManager.Instance.Get(c.num) != null);
        collectionTitle.text = L.F("recruit.collection", owned, content.Count);

        List<CharacterAPI> sorted = options.Apply(content, Describe);
        // the cells keep their size when the filters leave fewer characters
        int rows = Mathf.Max(1, Mathf.CeilToInt(content.Count / (float)columns));
        if (sorted.Count == 0 && content.Count > 0)
        {
            UIBuilder.Text(UIBuilder.Child("NoMatch", collection, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f)),
                UIBuilder.ModelText, L.T("filter.none"), 40, TextAnchor.MiddleCenter);
        }
        for (int i = 0; i < sorted.Count; i++)
        {
            int column = i % columns;
            int row = i / columns;
            RectTransform cell = UIBuilder.Child("Character" + sorted[i].num, collection,
                new Vector2(column / (float)columns, 1f - (row + 1) / (float)rows),
                new Vector2((column + 1) / (float)columns, 1f - row / (float)rows));
            FillCell(cell, sorted[i], CharacterManager.Instance.Get(sorted[i].num));
        }
    }

    /// <summary>The chances of the ranks: on one column, or on two in the smaller box that leaves place to the guarantee.</summary>
    private void ShowRates(List<RankRateAPI> shown, bool compact)
    {
        ratesBox.anchorMin = compact ? extras.ratesPlace.anchorMin : ratesMin;
        ratesBox.anchorMax = compact ? extras.ratesPlace.anchorMax : ratesMax;
        rateRanks.rectTransform.anchorMin = compact ? new Vector2(0.04f, 0.06f) : new Vector2(0.08f, 0.04f);
        rateRanks.rectTransform.anchorMax = compact ? new Vector2(0.19f, 0.94f) : new Vector2(0.45f, 0.96f);
        rates.rectTransform.anchorMin = compact ? new Vector2(0.19f, 0.06f) : new Vector2(0.45f, 0.04f);
        rates.rectTransform.anchorMax = compact ? new Vector2(0.47f, 0.94f) : new Vector2(0.92f, 0.96f);
        int lines = compact ? Mathf.CeilToInt(shown.Count / 2f) : shown.Count;
        WriteRates(rateRanks, rates, shown.Take(lines).ToList(), lines, compact);
        WriteRates(moreRanks, moreRates, shown.Skip(lines).ToList(), lines, compact);
    }

    /// <summary>Writes a column of chances, with empty lines up to this number so that two columns are level.</summary>
    private static void WriteRates(Text ranks, Text percents, List<RankRateAPI> shown, int lines, bool compact)
    {
        foreach (Text text in new[] { ranks, percents })
        {
            // on two columns, the same size everywhere: each text would shrink on its own otherwise
            text.resizeTextForBestFit = !compact;
            text.fontSize = compact ? compactRatesSize : 44;
            text.horizontalOverflow = compact ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            text.verticalOverflow = compact ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
        }
        string rest = shown.Count == 0 ? "" : string.Concat(Enumerable.Repeat("\n ", lines - shown.Count));
        ranks.text = string.Join("\n", shown.Select(rate => CharacterRank.Colored(rate.rank))) + rest;
        percents.text = string.Join("\n", shown.Select(rate =>
            rate.percent.ToString("0.###", CultureInfo.InvariantCulture).Replace(".", ",") + " %")) + rest;
    }

    /// <summary>
    /// Shows the picture of the portal instead of the rings, once found: a sprite of Resources/Portals, or a picture
    /// downloaded from its URL. The rings stay while it loads, and when it cannot be found.
    /// </summary>
    private void ShowPicture(string image)
    {
        if (string.IsNullOrEmpty(image))
        {
            shownPicture = null;
            ApplyPicture(null);
            return;
        }
        if (image == shownPicture) return;
        shownPicture = image;
        if (pictures.TryGetValue(image, out Sprite known))
        {
            ApplyPicture(known);
            return;
        }
        ApplyPicture(null);
        StartCoroutine(LoadPicture(image));
    }

    private void ApplyPicture(Sprite sprite)
    {
        picture.sprite = sprite;
        picture.enabled = sprite != null;
        rings.gameObject.SetActive(sprite == null);
    }

    private IEnumerator LoadPicture(string image)
    {
        Sprite found = null;
        if (image.StartsWith("http://") || image.StartsWith("https://"))
        {
            using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(image))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    Texture2D texture = DownloadHandlerTexture.GetContent(request);
                    found = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
                else
                {
                    Debug.LogWarning("portal picture not loaded: " + image + " (" + request.error + ")");
                }
            }
        }
        else
        {
            found = Resources.Load<Sprite>("Portals/" + image);
        }
        // not asked again: the rings stay
        pictures[image] = found;
        if (shownPicture == image) ApplyPicture(found);
    }

    /// <summary>A character of the portal for the sorts and the filters: as the user has it, or as the portal gives it.</summary>
    private static CharacterEntry Describe(CharacterAPI character)
    {
        GameCharacter owned = CharacterManager.Instance.Get(character.num);
        if (owned != null) return CharacterEntry.Of(owned);
        return new CharacterEntry
        {
            num = character.num,
            name = L.CharacterName(character.num, character.name, character.nameEn, character.namePt),
            rank = character.rank,
            level = 0,
            power = Equipment.Power(character.stats),
            available = true,
        };
    }

    /// <summary>
    /// A character of the portal: its portrait, its level and its copies when the user has it, its shadow otherwise.
    /// </summary>
    private void FillCell(RectTransform cell, CharacterAPI character, GameCharacter owned)
    {
        Color rankColor = CharacterRank.Color(character.rank);
        RectTransform frame = UIBuilder.Child("Frame", cell, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
        UIBuilder.Image(frame, null, new Color(rankColor.r, rankColor.g, rankColor.b, owned != null ? 0.45f : 0.18f), false);

        Image portrait = UIBuilder.Image(UIBuilder.Child("Portrait", frame, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.97f)),
            CharacterArt.Portrait(character.num), owned != null ? Color.white : unknownColor, false);
        portrait.preserveAspect = true;
        portrait.enabled = portrait.sprite != null;

        Text rank = UIBuilder.Text(UIBuilder.Child("Rank", frame, new Vector2(0.05f, 0.01f), new Vector2(0.6f, 0.21f)),
            UIBuilder.ModelText, character.rank, 34, TextAnchor.MiddleLeft);
        rank.color = CharacterRank.TextColor(character.rank);
        Readable(rank);
        if (owned == null)
        {
            Text unknown = UIBuilder.Text(UIBuilder.Child("Unknown", frame, new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.85f)),
                UIBuilder.ModelText, "?", 90, TextAnchor.MiddleCenter);
            Color text = UISkins.Current.textOnPanel;
            unknown.color = new Color(text.r, text.g, text.b, 0.7f);
        }
        else
        {
            string state = L.F("character.lv", owned.level) + (owned.copies > 1 ? "  x" + owned.copies : "");
            Text level = UIBuilder.Text(UIBuilder.Child("Level", frame, new Vector2(0.4f, 0.01f), new Vector2(0.95f, 0.21f)),
                UIBuilder.ModelText, state, 30, TextAnchor.MiddleRight);
            level.color = UISkins.Current.textOnPanel;
            Readable(level);
            if (owned.IsFavorite)
            {
                Image star = UIBuilder.Image(UIBuilder.Child("Favorite", frame, new Vector2(0.72f, 0.78f), new Vector2(0.96f, 0.97f)),
                    CharacterFilterBar.Star, CharacterFilterBar.FavoriteColor, false);
                star.preserveAspect = true;
            }
        }
    }

    /// <summary>The button of one draw.</summary>
    public RectTransform SingleButton => singleButton != null ? singleButton.GetComponent<RectTransform>() : null;

    /// <summary>Whether the player can pay one draw of the portal shown.</summary>
    public bool CanPaySingle => portal != null
        && portal.cost <= (portal.PaidInGold ? Inventory.Instance.CurrentMoney : Inventory.Instance.CurrentGems);

    private void Draw(int count)
    {
        if (portal == null || count < 1 || CharacterManager.Instance.isBusy || SummonAnimation.IsPlaying) return;
        int price = portal.cost * count;
        if (portal.PaidInGold && Inventory.Instance.CurrentMoney < price)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.no_gold.title"),
                L.F("recruit.poor_gold", Coins.Amount(price), UIBuilder.Number(Inventory.Instance.CurrentMoney))
                + "\n" + L.T("recruit.poor_gold_hint"));
            return;
        }
        if (!portal.PaidInGold && Inventory.Instance.CurrentGems < price)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.no_gems.title"),
                L.F("recruit.poor_gems", Gems.Amount(price)) + "\n"
                + L.T("recruit.poor_gems_hint"));
            return;
        }
        HashSet<int> featured = new HashSet<int>((portal.characters ?? new List<CharacterAPI>())
            .Where(character => character.featured).Select(character => character.num));
        bool paidInGold = portal.PaidInGold;
        string drawnFrom = portal.id;
        CharacterManager.Instance.Recruit(portal, count, response =>
        {
            if (response == null || response.draws == null || response.draws.Count == 0) return;
            // the server has answered: the animation hints at what was drawn, then shows it
            SummonAnimation.Play(panel.transform, response.draws, featured, paidInGold, () =>
            {
                // the guarantee and the tokens change once the result was seen: they would tell it before
                CharacterManager.Instance.ApplyDraws(drawnFrom, response);
                if (IsOpen()) Render();
                TeamPanel.instance.RenderIfOpen();
            });
        });
    }
}

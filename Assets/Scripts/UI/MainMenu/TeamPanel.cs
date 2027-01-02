using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The crew: the characters of the user and what each of them wears. A click on a slot opens the inventory on the
/// items that fit it (see InventoryPanel.ShowForEquip).
/// The script finds its elements by name in the hierarchy of the panel:
///   Crew/Photo, Crew/Inventory/Photo_1     portrait of the selected character
///   Crew/Inventory/GameObject[_1.._8]      the 9 slots, each with an "Image" and a "Border"
///   Crew/Description/Text                  name, rank, level and state of the selected character
///   ListCrewMask/ListCrew/*                the portraits of the characters 1, 2, 3... (the art of the project);
///                                          the first one is the model of the list, which holds one portrait per
///                                          character of the user and scrolls sideways
/// Built by code: the row of sorts and filters above the list (CharacterFilterBar), the heart of the portrait,
/// which makes the selected character a favorite, and the "Stats" button of the description, which opens the
/// stats and the skills of the selected character in their own screen (CharacterDetails). The stars of the characters
/// and the gold frame of those fully awakened come from prefabs (StarRow, AwakenedFrame).
/// The panels built by code with the frame of this one are created here: RecruitPanel, ForgePanel, QuestPanel and
/// GiftPanel; so are the shop and the arena, from their prefabs.
/// </summary>
public class TeamPanel : Panel
{
    public static TeamPanel instance;

    // slot number (see Equipment) of each slot object of Crew/Inventory, by its place on the screen
    private static readonly KeyValuePair<string, int>[] slotObjects =
    {
        new KeyValuePair<string, int>("GameObject", Equipment.SLOT_HEAD),       // top
        new KeyValuePair<string, int>("GameObject_1", Equipment.SLOT_ARMOR),    // center
        new KeyValuePair<string, int>("GameObject_4", Equipment.SLOT_WEAPON),   // left
        new KeyValuePair<string, int>("GameObject_3", Equipment.SLOT_SHIELD),   // right
        new KeyValuePair<string, int>("GameObject_2", Equipment.SLOT_BOOTS),    // bottom
        new KeyValuePair<string, int>("GameObject_6", Equipment.SLOT_GLOVES),   // bottom left
        new KeyValuePair<string, int>("GameObject_5", Equipment.SLOT_RING),     // bottom right
        new KeyValuePair<string, int>("GameObject_7", Equipment.SLOT_AMULET),   // small, top left
        new KeyValuePair<string, int>("GameObject_8", Equipment.SLOT_TALISMAN), // small, top right
    };

    private static Color SelectedColor => UISkins.Current.highlight;
    /// <summary>The frame of a character that is not the selected one, and of an empty slot.</summary>
    private static Color FrameColor => UISkins.Current.rarityFrame.common;
    private static readonly Color awayColor = new Color(1f, 1f, 1f, 0.35f);

    private class SlotView
    {
        public int slot;
        public Image image;
        public Image border;
        public Text label;
    }

    private class CrewView
    {
        public int num;
        public GameObject member;
        public Image portrait;
        public Image border;
    }

    // just above the list of the characters, below the slots
    private static readonly Vector2 filtersPosition = new Vector2(0f, -551f);
    private static readonly Vector2 filtersSize = new Vector2(990f, 60f);
    private static readonly Color notFavoriteColor = new Color(1f, 1f, 1f, 0.45f);

    private readonly List<SlotView> slots = new List<SlotView>();
    private readonly List<CrewView> crew = new List<CrewView>();
    private Transform listCrew;
    private GameObject crewModel;
    private Image photo;
    private Image photoBackground;
    private Text description;
    private int selected = 1;
    private CharacterListOptions options;
    private Image favoriteHeart;
    private StarRow photoStars;
    private Text noMatch;
    // what the list shows: it is rebuilt when this changes
    private string crewShown;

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
        photo = UIBuilder.Find(root, "Crew/Photo").GetComponent<Image>();
        photoBackground = UIBuilder.Find(root, "Crew/Inventory/Photo_1").GetComponent<Image>();
        // the big portrait is behind the slots: it must not take their clicks
        photoBackground.raycastTarget = false;
        description = UIBuilder.Find(root, "Crew/Description/Text").GetComponent<Text>();
        description.supportRichText = true;
        // the text leaves the bottom of its box to the button opening the stats and the skills
        RectTransform descriptionBox = description.transform.parent.GetComponent<RectTransform>();
        RectTransform descriptionText = description.rectTransform;
        descriptionText.anchorMin = new Vector2(0f, 0.32f);
        descriptionText.anchorMax = Vector2.one;
        descriptionText.offsetMin = descriptionText.offsetMax = Vector2.zero;
        UIBuilder.Button(UIBuilder.Child("Details", descriptionBox, new Vector2(0f, 0.02f), new Vector2(0.36f, 0.28f)),
            L.T("team.stats"), 40, OnClickDetails);

        // the prototype was hidden behind this text
        Transform soon = root.Find("SOON");
        if (soon != null) soon.gameObject.SetActive(false);

        foreach (var slotObject in slotObjects)
        {
            Transform slot = UIBuilder.Find(root, "Crew/Inventory/" + slotObject.Key);
            SlotView view = new SlotView
            {
                slot = slotObject.Value,
                image = UIBuilder.Find(slot, "Image").GetComponent<Image>(),
                border = UIBuilder.Find(slot, "Border").GetComponent<Image>(),
            };
            // the name of the slot, shown while it is empty
            view.label = UIBuilder.Text(UIBuilder.Child("Label", slot, new Vector2(0.08f, 0.3f), new Vector2(0.92f, 0.7f)),
                description, Equipment.SlotName(view.slot), 40, TextAnchor.MiddleCenter);
            int slotNumber = view.slot;
            slot.gameObject.AddComponent<Button>().onClick.AddListener(() => OnClickSlot(slotNumber));
            slots.Add(view);
        }

        listCrew = UIBuilder.Find(root, "ListCrewMask/ListCrew");
        List<Sprite> portraits = new List<Sprite>();
        for (int i = 0; i < listCrew.childCount; i++)
        {
            portraits.Add(listCrew.GetChild(i).GetComponent<Image>().sprite);
        }
        // the list is filled again from its first portrait, with the characters the user really has
        crewModel = listCrew.GetChild(0).gameObject;
        for (int i = listCrew.childCount - 1; i >= 1; i--)
        {
            Destroy(listCrew.GetChild(i).gameObject);
        }
        crewModel.SetActive(false);
        MakeCrewListScroll();

        options = CharacterListOptions.For("team");
        CharacterFilterBar.Create(UIBuilder.Child("Filters", root, new Vector2(0.5f, 0.5f), filtersPosition, filtersSize),
            options, true, Render);
        noMatch = UIBuilder.Text(UIBuilder.Child("NoMatch", listCrew.parent, new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.9f)),
            description, L.T("filter.none"), 40, TextAnchor.MiddleCenter);
        noMatch.enabled = false;

        photoStars = StarRow.Create(StarRow.OnPortrait, photo.transform);

        // the heart of the big portrait: the selected character is a favorite, or not
        RectTransform heart = UIBuilder.Child("Favorite", photo.transform, new Vector2(0.7f, 0.76f), new Vector2(0.99f, 0.99f));
        favoriteHeart = UIBuilder.Image(heart, CharacterFilterBar.Heart, notFavoriteColor, true);
        favoriteHeart.preserveAspect = true;
        Shadow heartShadow = heart.gameObject.AddComponent<Shadow>();
        heartShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        heartShadow.effectDistance = new Vector2(3f, -3f);
        Button favorite = heart.gameObject.AddComponent<Button>();
        favorite.targetGraphic = favoriteHeart;
        favorite.onClick.AddListener(OnClickFavorite);

        RecruitPanel.Create(panel);
        SummonExchangePanel.Create(panel);
        SummonRatesPanel.Create(panel);
        ForgePanel.Create(panel);
        ShopPanel.Create(panel);
        ArenaPanel.Create(panel);
        QuestPanel.Create(panel);
        GiftPanel.Create(panel);
        JournalPanel.Create(panel);
        ShowcasePanel.Create(panel);
        StampsPanel.Create(panel);
        Match3Panel.Create(panel);

        CharacterManager.Instance.SetPortraits(portraits);
        LoadCrew(LOAD_ATTEMPTS);
    }

    // the expeditions under way only come back once the characters are read: a failure is tried again
    private const int LOAD_ATTEMPTS = 5;
    private const float LOAD_RETRY_SECONDS = 4f;

    private void LoadCrew(int attempts)
    {
        CharacterManager.Instance.Refresh(ok =>
        {
            // the scene may have been left meanwhile
            if (this == null) return;
            if (ok)
            {
                ExpeditionManager.instance.RecoverLostExpeditions();
                if (IsOpen()) Render();
                CharacterManager.Instance.TellConversion();
            }
            else if (attempts > 1)
            {
                CharacterManager.Instance.StartCoroutine(LoadCrewLater(attempts - 1));
            }
        });
    }

    private System.Collections.IEnumerator LoadCrewLater(int attempts)
    {
        yield return new WaitForSecondsRealtime(LOAD_RETRY_SECONDS);
        if (this != null) LoadCrew(attempts);
    }

    /// <summary>The characters stay on one row, which scrolls sideways once it is wider than the panel.</summary>
    private void MakeCrewListScroll()
    {
        RectTransform content = listCrew.GetComponent<RectTransform>();
        RectTransform viewport = listCrew.parent.GetComponent<RectTransform>();

        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = 1;
        content.anchorMin = content.anchorMax = new Vector2(0f, 0.5f);
        content.pivot = new Vector2(0f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        viewport.gameObject.AddComponent<RectMask2D>();
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    /// <summary>The number of the character shown.</summary>
    public int Selected => selected;

    /// <summary>The portrait of a character in the list; null when it is not there.</summary>
    public RectTransform PortraitOf(int num)
    {
        CrewView view = crew.Find(c => c.num == num && c.member != null);
        return view != null ? view.member.GetComponent<RectTransform>() : null;
    }

    /// <summary>The slot of this number (see Equipment) of the character shown.</summary>
    public RectTransform SlotOf(int slot)
    {
        SlotView view = slots.Find(s => s.slot == slot);
        return view != null ? view.image.transform.parent as RectTransform : null;
    }

    public override GameScreen ScreenId => GameScreen.Team;

    /// <summary>Opens the panel, unless it is already open.</summary>
    public void OpenTeam()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        Render();
        if (!CharacterManager.Instance.loaded)
        {
            CharacterManager.Instance.Refresh(ok => { if (ok && IsOpen()) Render(); });
        }
    }

    public void OnClickCharacter(int num)
    {
        selected = num;
        Render();
    }

    public void OnClickFavorite()
    {
        if (CharacterManager.Instance.Get(selected) == null) return;
        CharacterFavorites.Toggle(selected);
        Render();
    }

    public void OnClickDetails()
    {
        CharacterDetails.Show(CharacterManager.Instance.Get(selected), panel.transform);
    }

    public void OnClickSlot(int slot)
    {
        GameCharacter character = CharacterManager.Instance.Get(selected);
        if (character == null)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("error.characters"));
            return;
        }
        if (!character.IsAvailable)
        {
            MessagePanel.instance.DisplayMessage(L.T("character.away"), L.F("team.busy", character.DisplayName));
            return;
        }
        InventoryPanel.instance.ShowForEquip(character, slot);
    }

    public void RenderIfOpen()
    {
        if (IsOpen()) Render();
    }

    /// <summary>Shows the characters and the selected one again, e.g. after its equipment changed or a recruitment.</summary>
    public void Render()
    {
        List<GameCharacter> characters = options.Apply(CharacterManager.Instance.characters);
        // the selected character is one of the list, as long as the filters leave some
        if (characters.Count > 0 && !characters.Any(shown => shown.num == selected))
        {
            selected = characters[0].num;
        }
        else if (CharacterManager.Instance.Get(selected) == null && CharacterManager.Instance.characters.Count > 0)
        {
            selected = CharacterManager.Instance.characters[0].num;
        }
        GameCharacter character = CharacterManager.Instance.Get(selected);

        FillCrewList(characters);
        noMatch.enabled = characters.Count == 0 && CharacterManager.Instance.characters.Count > 0;
        favoriteHeart.color = character != null && character.IsFavorite ? CharacterFilterBar.FavoriteColor : notFavoriteColor;
        foreach (CrewView view in crew)
        {
            GameCharacter member = CharacterManager.Instance.Get(view.num);
            view.border.color = view.num == selected ? SelectedColor : FrameColor;
            view.portrait.color = member != null && !member.IsAvailable ? awayColor : Color.white;
        }

        if (character != null && character.graphics != null)
        {
            photo.sprite = character.graphics;
            photoBackground.sprite = character.graphics;
        }
        if (photoStars != null) photoStars.Show(character);
        AwakenedFrame.Set(photo, character != null && character.IsAwakened);

        foreach (SlotView view in slots)
        {
            Item item = character != null ? character.Equipped(view.slot) : null;
            view.image.enabled = item != null;
            view.label.enabled = item == null;
            if (item != null)
            {
                view.image.sprite = item.graphics;
                view.border.color = Item.getRarityFrameColor(item.rarity);
            }
            else
            {
                view.border.color = FrameColor;
            }
        }

        description.text = Describe(character);
    }

    /// <summary>
    /// One portrait per character, in the order given, with its rank, its level, its stars and a heart when it is a favorite;
    /// rebuilt only when one of these changed.
    /// </summary>
    private void FillCrewList(List<GameCharacter> characters)
    {
        string shown = string.Join(";", characters.Select(character =>
            character.num + ":" + character.level + ":" + (character.IsFavorite ? "f" : "") + ":" + character.stars + "/" + character.MaxStars));
        if (shown == crewShown) return;
        crewShown = shown;

        foreach (CrewView view in crew)
        {
            Destroy(view.member);
        }
        crew.Clear();
        foreach (GameCharacter character in characters)
        {
            GameObject member = Instantiate(crewModel, listCrew);
            member.name = "CrewMember" + character.num;
            member.SetActive(true);
            CrewView view = new CrewView
            {
                num = character.num,
                member = member,
                portrait = member.GetComponent<Image>(),
                border = UIBuilder.Find(member.transform, "Image").GetComponent<Image>(),
            };
            view.portrait.sprite = character.graphics;

            Text rank = UIBuilder.Text(UIBuilder.Child("Rank", member.transform, new Vector2(0.08f, 0.03f), new Vector2(0.5f, 0.24f)),
                description, character.rank, 40, TextAnchor.MiddleLeft);
            rank.color = CharacterRank.Color(character.rank);
            Outlined(rank);
            Text level = UIBuilder.Text(UIBuilder.Child("Level", member.transform, new Vector2(0.5f, 0.03f), new Vector2(0.92f, 0.24f)),
                description, L.F("character.lv", character.level), 34, TextAnchor.MiddleRight);
            level.color = Color.white;
            Outlined(level);
            if (character.IsFavorite)
            {
                Image heart = UIBuilder.Image(UIBuilder.Child("Favorite", member.transform, new Vector2(0.68f, 0.72f), new Vector2(0.94f, 0.96f)),
                    CharacterFilterBar.Heart, CharacterFilterBar.FavoriteColor, false);
                heart.preserveAspect = true;
                Outline heartOutline = heart.gameObject.AddComponent<Outline>();
                heartOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                heartOutline.effectDistance = new Vector2(2f, -2f);
            }

            // the gold frame is under the border, which keeps the color of the selected character
            AwakenedFrame.Set(view.portrait, character.IsAwakened);
            StarRow stars = StarRow.Create(StarRow.InList, member.transform);
            if (stars != null) stars.Show(character);

            int num = character.num;
            member.AddComponent<Button>().onClick.AddListener(() => OnClickCharacter(num));
            crew.Add(view);
        }
    }

    private static void Outlined(Text text)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static string Describe(GameCharacter character)
    {
        if (character == null)
        {
            return L.T("common.loading");
        }
        string text = character.DisplayName + "\n" + L.F("character.rank", CharacterRank.Colored(character.rank));
        if (character.copies > 1)
        {
            text += "   x" + character.copies;
        }
        text += "\n" + character.LevelText;
        if (character.IsAwakened) text += "\n<color=" + UISkin.Hex(UISkins.Current.highlight) + ">" + L.T("awakening.final") + "</color>";
        if (!character.IsAvailable)
        {
            text += "\n<color=" + UISkin.Hex(UISkins.Current.error) + ">" + character.AwayText + "</color>";
        }
        return text;
    }
}

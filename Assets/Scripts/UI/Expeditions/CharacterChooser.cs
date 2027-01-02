using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The window asking which character leads an expedition, shown when the expedition is sent. A character already
/// on an expedition cannot be chosen. The window is built by code, on top of the canvas of the panel opening it. For the mine, it
/// is the screen of a tab (ScreenId).
/// Up to 3 characters stand on one row; a bigger crew is shown smaller, on rows of 5.
/// The row of buttons below the title sorts and filters the characters (CharacterFilterBar); the star of a
/// character makes it a favorite.
/// For a raid, or several expeditions sent at once (ShowParty), several different characters are chosen: a click picks
/// a character or puts it back, its number in the party is shown on it, and a button below sends the party once it is
/// complete.
/// </summary>
public class CharacterChooser : MonoBehaviour, ILayer
{
    private static CharacterChooser instance;

    private static readonly Vector2 windowSize = new Vector2(980f, 790f);
    private static readonly Vector2 portraitSize = new Vector2(240f, 330f);
    private const float portraitSpacing = 300f;
    private const float rowSpacing = 470f;
    private const int smallColumns = 5;
    private const float smallScale = 0.6f;
    private const float titleHeight = 320f;
    // from the top of the window: the title, then the sorts and the filters, then the characters
    private const float titleBottom = 140f;
    private const float filtersBottom = 215f;
    private const float listTop = 230f;
    // the button sending a party, below the characters
    private const float partyButtonHeight = 120f;
    private static readonly Color pickedColor = Color.white;

    private RectTransform window;
    private RectTransform list;
    private Text model;
    private Action<GameCharacter> onChosen;
    private CharacterListOptions options;
    /// <summary>The only characters shown, when set (the tutorial: Kentucky Johanes alone).</summary>
    private Func<GameCharacter, bool> only;
    private Text title;
    /// <summary>The key of the title when it is not the one of the expeditions (the match 3 asks for a character too).</summary>
    private string titleKey;
    /// <summary>How many characters a party has; 0 when one character is chosen.</summary>
    private int partySize;
    private readonly List<GameCharacter> picked = new List<GameCharacter>();
    private Action<List<GameCharacter>> onParty;
    /// <summary>The keys of the title and of the button of a party: those of a raid unless told otherwise.</summary>
    private string partyTitleKey;
    private string partyButtonKey;
    private Button partyButton;

    /// <summary>Whether the window is on the screen.</summary>
    public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

    /// <summary>The window itself, with all its characters; null when it is not shown.</summary>
    public static RectTransform Window => IsOpen ? instance.window : null;

    /// <summary>The portrait of a character in the window; null when it is not shown.</summary>
    public static RectTransform EntryOf(int num)
    {
        return IsOpen ? instance.list.Find("Character" + num) as RectTransform : null;
    }

    /// <summary>
    /// Opens the window; onChosen is called with the character clicked, and not at all when the window is closed.
    /// </summary>
    /// <param name="owner">an element of the canvas the window opens in</param>
    /// <param name="model">a text whose font and color are used</param>
    /// <param name="background">sprite of the window, e.g. the one of a panel</param>
    /// <param name="only">when set, the only characters shown</param>
    /// <param name="screen">the screen of the bar it is; None for a window over the screen that opens it</param>
    public static void Show(Transform owner, Text model, Sprite background, Action<GameCharacter> onChosen,
        Func<GameCharacter, bool> only = null, string titleKey = null, GameScreen screen = GameScreen.None)
    {
        if (instance == null)
        {
            Canvas canvas = owner.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform root = UIBuilder.Child("CharacterChooser", canvas.transform, Vector2.zero, Vector2.one);
            instance = root.gameObject.AddComponent<CharacterChooser>();
            instance.Build(model, background);
        }
        instance.onChosen = onChosen;
        instance.only = only;
        instance.titleKey = titleKey;
        instance.partySize = 0;
        instance.onParty = null;
        instance.picked.Clear();
        instance.ScreenId = screen;
        instance.Fill();
        Navigation.Opening(instance);
        instance.gameObject.SetActive(true);
        Navigation.Place(instance);
    }

    /// <summary>
    /// Opens the window to choose a party of size different characters; onChosen is called with them, in the order
    /// they were picked, and not at all when the window is closed.
    /// </summary>
    /// <param name="titleKey">the text of the title, given the size; that of a raid when null</param>
    /// <param name="buttonKey">the text of the button, given how many are picked and the size; that of a raid when null</param>
    public static void ShowParty(Transform owner, Text model, Sprite background, int size, Action<List<GameCharacter>> onChosen,
        string titleKey = null, string buttonKey = null)
    {
        Show(owner, model, background, null);
        instance.partyTitleKey = titleKey ?? "chooser.party";
        instance.partyButtonKey = buttonKey ?? "chooser.send_party";
        instance.partySize = Mathf.Max(1, size);
        instance.onParty = onChosen;
        instance.Fill();
    }

    private void Build(Text model, Sprite background)
    {
        this.model = model;
        window = UIBuilder.Child("Window", transform, new Vector2(0.5f, 0.5f), Vector2.zero, windowSize);
        UIBuilder.Panel(window, true);

        // the title keeps its height at the top of the window, whose height depends on the number of characters
        RectTransform title = UIBuilder.Child("Title", window, new Vector2(0.06f, 1f), new Vector2(0.88f, 1f));
        title.offsetMin = new Vector2(0f, -titleBottom);
        title.offsetMax = new Vector2(0f, -35f);
        this.title = UIBuilder.Text(title, model, L.T("chooser.title"), 64, TextAnchor.MiddleCenter);

        options = CharacterListOptions.For("chooser");
        RectTransform filters = UIBuilder.Child("Filters", window, new Vector2(0.04f, 1f), new Vector2(0.96f, 1f));
        filters.offsetMin = new Vector2(0f, -filtersBottom);
        filters.offsetMax = new Vector2(0f, -titleBottom - 10f);
        CharacterFilterBar.Create(filters, options, true, Fill);

        list = UIBuilder.Child("List", window, new Vector2(0f, 0f), new Vector2(1f, 1f));
        list.offsetMax = new Vector2(0f, -listTop);

        RectTransform send = UIBuilder.Child("SendParty", window, new Vector2(0.3f, 0f), new Vector2(0.7f, 0f));
        send.offsetMin = new Vector2(0f, 30f);
        send.offsetMax = new Vector2(0f, partyButtonHeight);
        partyButton = UIBuilder.Button(send, "", 40, SendParty);
        CloseCross.Ensure(window);
    }

    private void Fill()
    {
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            Destroy(list.GetChild(i).gameObject);
        }
        bool party = partySize > 0;
        title.text = party ? L.F(partyTitleKey, partySize) : L.T(titleKey ?? "chooser.title");
        partyButton.gameObject.SetActive(party);
        // room for the button below the characters
        list.offsetMin = new Vector2(0f, party ? partyButtonHeight : 0f);
        if (party)
        {
            partyButton.interactable = picked.Count == partySize;
            Text label = partyButton.GetComponentInChildren<Text>();
            if (label != null) label.text = L.F(partyButtonKey, picked.Count, partySize);
        }

        // the characters the tutorial asks for are shown whatever the filters of the player
        List<GameCharacter> characters = only != null ? CharacterManager.Instance.characters.FindAll(c => only(c))
            : options.Apply(CharacterManager.Instance.characters);
        if (characters.Count == 0)
        {
            window.sizeDelta = windowSize + new Vector2(0f, party ? partyButtonHeight : 0f);
            UIBuilder.Text(UIBuilder.Child("NoMatch", list, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f)),
                model, L.T("filter.none"), 44, TextAnchor.MiddleCenter);
            return;
        }
        bool small = characters.Count > 3;
        int columns = small ? smallColumns : Mathf.Max(1, characters.Count);
        float scale = small ? smallScale : 1f;
        int rows = Mathf.Max(1, Mathf.CeilToInt(characters.Count / (float)columns));
        window.sizeDelta = new Vector2(windowSize.x, (small ? titleHeight + rows * rowSpacing * scale : windowSize.y)
            + (party ? partyButtonHeight : 0f));

        for (int i = 0; i < characters.Count; i++)
        {
            GameCharacter character = characters[i];
            int row = i / columns;
            int inRow = Mathf.Min(columns, characters.Count - row * columns);
            float x = (i % columns - (inRow - 1) / 2f) * portraitSpacing * scale;
            float y = ((rows - 1) / 2f - row) * rowSpacing * scale + 40f * scale;
            RectTransform entry = UIBuilder.Child("Character" + character.num, list, new Vector2(0.5f, 0.5f),
                new Vector2(x, y), portraitSize * scale);
            Image portrait = UIBuilder.Image(entry, character.graphics,
                character.IsAvailable ? Color.white : new Color(1f, 1f, 1f, 0.3f), true);
            portrait.preserveAspect = true;

            Button button = entry.gameObject.AddComponent<Button>();
            button.targetGraphic = portrait;
            button.interactable = character.IsAvailable;
            button.onClick.AddListener(() => Choose(character));

            // its place in the party being chosen
            int place = picked.IndexOf(character);
            if (place >= 0)
            {
                portrait.color = Color.white;
                RectTransform badge = UIBuilder.Child("Picked", entry, new Vector2(0f, 0.78f), new Vector2(0.3f, 1f));
                UIBuilder.Image(badge, null, pickedColor, false);
                // a text cannot share the object of an image: it goes in a child
                Text number = UIBuilder.Text(UIBuilder.Child("Number", badge, Vector2.zero, Vector2.one), model,
                    (place + 1).ToString(), 48, TextAnchor.MiddleCenter);
                number.color = Color.black;
                Outline frame = entry.gameObject.AddComponent<Outline>();
                frame.effectColor = pickedColor;
                frame.effectDistance = new Vector2(6f, -6f);
            }

            AwakenedFrame.Set(portrait, character.IsAwakened);

            // its heart: a click makes the character a favorite, or no longer one, without choosing it
            RectTransform heart = UIBuilder.Child("Favorite", entry, new Vector2(0.7f, 0.8f), new Vector2(1f, 1f));
            Image heartImage = UIBuilder.Image(heart, CharacterFilterBar.Heart,
                character.IsFavorite ? CharacterFilterBar.FavoriteColor : new Color(1f, 1f, 1f, 0.45f), true);
            heartImage.preserveAspect = true;
            Shadow heartShadow = heart.gameObject.AddComponent<Shadow>();
            heartShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            heartShadow.effectDistance = new Vector2(2f, -2f);
            Button favorite = heart.gameObject.AddComponent<Button>();
            favorite.targetGraphic = heartImage;
            favorite.onClick.AddListener(() =>
            {
                CharacterFavorites.Toggle(character.num);
                Fill();
            });

            string label = character.DisplayName + "\n" + CharacterRank.Colored(character.rank) + "   " + L.F("character.lv", character.level)
                + (character.IsAvailable ? "" : "\n<color=" + UISkin.Hex(UISkins.Current.error) + ">" + character.AwayText + "</color>");
            UIBuilder.Text(UIBuilder.Child("Name", entry, new Vector2(0.5f, 0f), new Vector2(0f, -65f * scale), new Vector2(280f, 120f) * scale),
                model, label, 34, TextAnchor.UpperCenter);
        }
    }

    private void Choose(GameCharacter character)
    {
        if (partySize > 0)
        {
            // a character is picked once: a second click puts it back
            if (picked.Contains(character)) picked.Remove(character);
            else if (picked.Count < partySize) picked.Add(character);
            Fill();
            return;
        }
        Close();
        onChosen?.Invoke(character);
    }

    private void SendParty()
    {
        if (partySize <= 0 || picked.Count != partySize) return;
        List<GameCharacter> party = new List<GameCharacter>(picked);
        Action<List<GameCharacter>> chosen = onParty;
        Close();
        chosen?.Invoke(party);
    }

    public GameScreen ScreenId { get; private set; }
    public bool IsShown => gameObject.activeInHierarchy;
    public RectTransform Frame => window;
    public bool GoBack() => false;

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void Dismiss()
    {
        Close();
        SoundManager.Play(Sfx.PanelClose);
    }
}

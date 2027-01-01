using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The mine, a match 3: a panel over the interface (the expeditions go on behind it) where the chosen character
/// walks for ever at the top of the screen while the player swaps bricks in a 6 x 6 board below (rules: Match3Board).
/// Plants and ore are collected; from time to time the walk stops at a monster (beaten by lines of swords) or a chest
/// (opened by lines of keys). The life bar of the character goes down all the time and with each blow of a monster;
/// the game ends when it is empty, or when the player heads home. The server opens the game and settles its end
/// (MineManager): what comes back and what the carts cost are on the return screen (MineReturnView). Marius explains the
/// mine before the first game, and the bill after it (MineGuide).
///
/// The whole layout is the prefab Resources/Prefabs/Match3Panel (places, sizes and colors are set in the editor, the
/// code finds its parts through the fields below). Without the prefab the same layout is built by code, which is
/// how the prefab is made the first time (see BuildFallback). The bricks themselves are dynamic: the code creates them.
/// </summary>
public class Match3Panel : MonoBehaviour
{
    private const string Prefab = "Prefabs/Match3Panel";

    // The sounds of the lines: light, they stay under those of the combos and of the chests
    private const float tileVolume = 0.6f;
    /// <summary>What is left of the volume of a key without a chest or of a sword without a monster: the line is lost.</summary>
    private const float lostTileVolume = 0.45f;
    /// <summary>Between the sounds of two kinds of bricks that disappear together.</summary>
    private const float tileSoundGap = 0.06f;
    private static readonly Sfx[] tileSounds = { Sfx.TilePlant, Sfx.TileOre, Sfx.TileKey, Sfx.TileSword, Sfx.TilePotion };

    // The rules of the game, to be tuned. The server only bounds what can be collected in the time of a game
    /// <summary>The wear, in percent of the maximum life per second, at level 0.</summary>
    private const float wearPercentPerSecond = 1f;
    private const float firstEncounterSeconds = 2f;
    private const float encounterEverySeconds = 3f;
    /// <summary>Life given by a unit of potions, in percent of the maximum (3 bricks = 1 unit = 5 %, 4 = 10 %, 5 or more = 15 %).</summary>
    private const float healPercentPerUnit = 5f;
    /// <summary>What a link of a chain adds to the gains (x1.25 at the second step...), up to maxCombo.</summary>
    private const float comboStep = 0.25f;
    private const float maxCombo = 2f;
    private const float scrollSpeed = 300f;
    /// <summary>Distance kept between the hero and the monster or chest that has come to him (pixels).</summary>
    private const float meetingGap = 250f;
    private const float swordDamage = 10f;
    private const float swordDamageFromAttack = 0.4f;
    private const float monsterInterval = 2.5f;
    private const int keysPerChest = 2;
    /// <summary>Every minute the wear grows, the monsters have more life and the chests ask for more keys.</summary>
    private const float levelSeconds = 60f;
    private const float wearGrowthPerMinute = 1f;
    private const float monsterHpGrowthPerMinute = 0.5f;
    private const int chestKeysGrowthPerMinute = 1;
    private const int maxChestKeys = 6;
    /// <summary>The ore a monster drops, by minute of the game; the last value for all the minutes after.</summary>
    private static readonly int[] monsterOre = { 2, 3, 4 };
    /// <summary>The size of a chest, in the box of the encounter (the box is made for the monsters).</summary>
    private const float chestScale = 0.5f;
    /// <summary>Height of the bottom of a chest above the ground of the zone (pixels).</summary>
    private const float chestFootHeight = 12f;
    private const int defaultHp = 100;
    private const int defaultAttack = 10;
    private static readonly string[] monsters = { "rat", "bat", "goblin", "spider", "slime", "skeleton" };

    private enum Meeting { None, Monster, Chest }

    /// <summary>False while the monster or chest comes in from the right: it can not be hit yet and does not hit.</summary>
    private bool arrived;
    private float comboMultiplier = 1f;
    private RectTransform recapRow;
    private GameCharacter hero;
    private int chestIndex = -1;
    /// <summary>The chests that have been opened (and the dust of the beaten monsters), which go away with the scenery, to the left.</summary>
    private readonly List<RectTransform> leavingChests = new List<RectTransform>();
    /// <summary>Seconds the hero still waits in front of the monster that crumbles.</summary>
    private float crumbleLeft;
    private int potions;
    private float encounterRestX;

    public static Match3Panel instance;

    /// <summary>Whether the mine is on the screen, its return screen included.</summary>
    public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

    [Header("Walk")]
    public RectTransform walkZone;
    public RectTransform character;
    public Image characterImage;
    [Tooltip("The row of counters (icon + number); the numbers are the five texts below")]
    public RectTransform statsRow;
    public Text plantsCount;
    public Text oreCount;
    public Text potionsCount;
    public Text killsCount;
    public Text chestsCount;
    [Tooltip("The icon of the chests: left without sprite, it gets the chest drawn by code")]
    public Image chestsIcon;
    public Button leaveButton;
    public Text leaveText;

    [Header("Life of the character")]
    public RectTransform hpFill;
    public Text hpText;

    [Header("The carts of the way back")]
    public MineCargoGauge cargoGauge;

    [Header("Monster or chest on the way")]
    public GameObject encounterBox;
    public Image encounterImage;
    public RectTransform encounterFill;
    public Text encounterText;
    [Tooltip("A beaten monster crumbles to dust: seconds to crumble from left to right, then seconds a grain flies")]
    public float dustCrumbleSeconds = 0.45f;
    public float dustFlySeconds = 0.7f;
    [Tooltip("How far the grains fly, to the right and up")]
    public Vector2 dustWind = new Vector2(280f, 170f);
    [Tooltip("The tint of the grains at the end of their flight")]
    public Color dustColor = new Color(0.85f, 0.8f, 0.75f);

    [Header("Board: the bricks are created here")]
    public RectTransform boardRoot;
    [Tooltip("Plant, ore, key, sword, potion: leave empty for the pixel icons drawn by code")]
    public Sprite[] brickSprites;
    public Sprite chestSprite;
    [Tooltip("The chests of the way: a closed one is drawn at random, the open one of the same index replaces it when the keys are in")]
    public Sprite[] closedChests;
    public Sprite[] openChests;

    [Header("End of the game")]
    public MineReturnView returnView;

    private static readonly Color[] brickColors =
    {
        new Color(0.45f, 0.85f, 0.35f),
        new Color(0.55f, 0.75f, 0.95f),
        new Color(1f, 0.82f, 0.25f),
        new Color(0.88f, 0.9f, 0.95f),
        new Color(0.9f, 0.3f, 0.4f),
    };
    private static Sprite[] pixelBricks;
    private static Sprite pixelChest;

    private Match3Board board;
    private Image[,] views = new Image[Match3Board.Rows, Match3Board.Cols];
    private float cell;
    private bool running;
    private bool busy;
    private bool wired;
    /// <summary>The opacity of the background in the prefab; negative until it is read.</summary>
    private float darkness = -1f;

    // the character
    private float maxHp;
    private float hp;
    private float attack;
    private float defense;
    private float walked;

    // the way
    private Meeting meeting;
    private int meetings;
    private float nextMeetingIn;
    private string monsterKind;
    private float monsterHp;
    private float elapsed;
    private int chestKeysNeeded = keysPerChest;
    private int Level => Mathf.FloorToInt(elapsed / levelSeconds);
    private float monsterMaxHp;
    private float monsterAttack;
    private float monsterTimer;
    private int chestKeys;

    // what was collected
    private int plants;
    private int ore;
    private int kills;
    private int chests;
    /// <summary>The chests by minute of the game in which they were opened: the deeper, the better (the server draws).</summary>
    private readonly List<int> chestDepths = new List<int>();

    private readonly List<RectTransform> backgrounds = new List<RectTransform>();
    private float backgroundWidth;

    private Match3Cell? pressed;
    private Vector2 pressedAt;

    private class Slide
    {
        public RectTransform rect;
        public Vector2 from;
        public Vector2 to;
    }

    // ---------------------------------------------------------------- creation

    /// <summary>
    /// Puts the panel (from the prefab, or built by code) in the root canvas, hidden. It is opened from the
    /// screen "La mine" (Choose).
    /// </summary>
    public static Match3Panel Create(GameObject crewPanel)
    {
        if (instance != null) return instance;
        Canvas canvas = crewPanel.GetComponentInParent<Canvas>().rootCanvas;
        Match3Panel model = Resources.Load<Match3Panel>(Prefab);
        Match3Panel panel;
        if (model != null)
        {
            panel = Instantiate(model, canvas.transform, false);
            panel.name = "Match3Panel";
        }
        else
        {
            Debug.LogWarning("Resources/" + Prefab + " not found : the panel of the match 3 is built by code");
            RectTransform root = UIBuilder.Child("Match3Panel", canvas.transform, Vector2.zero, Vector2.one);
            panel = root.gameObject.AddComponent<Match3Panel>();
            panel.BuildFallback(root);
        }
        instance = panel;
        panel.Wire();
        panel.gameObject.SetActive(false);
        return panel;
    }

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    /// <summary>Finds the parts the prefab leaves to the code: listeners of the buttons, the touch of the board.</summary>
    private void Wire()
    {
        if (wired) return;
        wired = true;
        if (chestsIcon != null && chestsIcon.sprite == null)
        {
            chestsIcon.sprite = ChestSprite();
            chestsIcon.color = new Color(0.85f, 0.6f, 0.3f);
        }
        encounterRestX = ((RectTransform)encounterBox.transform).anchoredPosition.x;
        leaveButton.onClick.AddListener(() => End(false));
        returnView.Wire(Close, SendGame, FadeBehind);
        leaveText.text = L.T("match3.leave");
        // the touch: a swipe on a brick moves it
        if (boardRoot.GetComponent<Graphic>() == null)
        {
            UIBuilder.Image(boardRoot, null, new Color(0f, 0f, 0f, 0f), true);
        }
        if (boardRoot.GetComponent<RectMask2D>() == null) boardRoot.gameObject.AddComponent<RectMask2D>();
        Match3Touch touch = boardRoot.GetComponent<Match3Touch>();
        if (touch == null) touch = boardRoot.gameObject.AddComponent<Match3Touch>();
        touch.panel = this;
        if (walkZone.GetComponent<RectMask2D>() == null) walkZone.gameObject.AddComponent<RectMask2D>();
    }

    // ---------------------------------------------------------------- the game

    /// <summary>Whether Choose asks who goes: no game waits for its end, and somebody is there.</summary>
    public static bool CanChoose => !MineManager.Instance.isBusy && MineManager.Instance.Pending == null
        && CharacterManager.Instance.characters.Exists(character => character.IsAvailable);

    /// <summary>
    /// "La mine": the window of the expeditions asks which character goes (only those that are not away can be chosen),
    /// the server opens the game, then it starts. A game whose end could not be told to the server is settled first.
    /// </summary>
    public void Choose()
    {
        if (MineManager.Instance.isBusy) return;
        if (MineManager.Instance.Pending != null)
        {
            OpenPending();
            return;
        }
        if (!CharacterManager.Instance.characters.Exists(character => character.IsAvailable))
        {
            MessagePanel.instance.DisplayMessage(L.T("error.nobody.title"), L.T("error.nobody"));
            return;
        }
        Transform send = transform.parent.Find("SendExpeditionPanel");
        Image background = send != null ? send.GetComponent<Image>() : null;
        CharacterChooser.Show(transform.parent, UIBuilder.ModelText, background != null ? background.sprite : null,
            character => MineManager.Instance.Begin(character, ok =>
            {
                if (ok) Open(character);
            }), null, "match3.choose", GameScreen.Mine);
    }

    /// <summary>The Back key: the return screen closes with its button; a game under way is only left after a question.</summary>
    public void GoBack()
    {
        if (returnView.gameObject.activeInHierarchy) returnView.GoBack();
        else if (running) Navigation.Ask(L.T("match3.leave.title"), L.T("match3.leave.text"), L.T("match3.leave"), () => End(false));
    }

    private void Open(GameCharacter chosen)
    {
        hero = chosen;
        OpenPanel();
        SoundManager.Play(Sfx.PanelOpen);
        Canvas.ForceUpdateCanvases();
        StartGame();
        // nothing moves, and the life does not go down, until Marius has explained the mine
        List<MineGuide.Line> lines = new List<MineGuide.Line>
        {
            new MineGuide.Line("mine.guide.intro.1", boardRoot),
            new MineGuide.Line("mine.guide.intro.2", boardRoot),
            new MineGuide.Line("mine.guide.intro.3", (RectTransform)hpFill.parent),
        };
        if (cargoGauge != null && cargoGauge.gameObject.activeSelf)
        {
            lines.Add(new MineGuide.Line("mine.guide.intro.cart", (RectTransform)cargoGauge.transform));
        }
        lines.Add(new MineGuide.Line("mine.guide.intro.4", (RectTransform)leaveButton.transform));
        MineGuide.Intro(() => running = true, lines.ToArray());
    }

    /// <summary>The return screen alone, for the last game, whose end the server did not hear.</summary>
    private void OpenPending()
    {
        // who went is not kept with the game
        hero = null;
        OpenPanel();
        ShowReturn(L.T("match3.title.home"));
    }

    private void OpenPanel()
    {
        Navigation.CloseAll();
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        FadeBehind(0f);
    }

    /// <summary>
    /// While the paid bill leaves (0..1), the mine behind it gives way to the interface; still nothing there can be
    /// touched before the panel closes. 0 puts everything back.
    /// </summary>
    private void FadeBehind(float gone)
    {
        foreach (Transform part in transform)
        {
            if (part == returnView.transform) continue;
            CanvasGroup group = part.GetComponent<CanvasGroup>();
            if (group == null) group = part.gameObject.AddComponent<CanvasGroup>();
            // the mine goes at once, only the darkness fades
            group.alpha = gone > 0f ? 0f : 1f;
        }
        Image dark = GetComponent<Image>();
        if (dark == null) return;
        if (darkness < 0f) darkness = dark.color.a;
        dark.color = new Color(dark.color.r, dark.color.g, dark.color.b, darkness * (1f - gone));
    }

    public void Close()
    {
        running = false;
        StopAllCoroutines();
        gameObject.SetActive(false);
    }

    private void StartGame()
    {
        StopAllCoroutines();
        busy = false;
        pressed = null;
        returnView.gameObject.SetActive(false);
        ClearLeavingChests();
        if (recapRow != null) Destroy(recapRow.gameObject);
        GameCharacter kentucky = hero;
        CombatStatsAPI stats = kentucky != null ? kentucky.combat : null;
        maxHp = stats != null && stats.hp > 0 ? stats.hp : defaultHp;
        attack = stats != null && stats.attack > 0 ? stats.attack : defaultAttack;
        defense = stats != null ? stats.defense : 0;
        hp = maxHp;
        if (kentucky != null && kentucky.graphics != null)
        {
            characterImage.sprite = kentucky.graphics;
            characterImage.preserveAspect = true;
        }
        walked = 0f;
        elapsed = 0f;
        meeting = Meeting.None;
        meetings = 0;
        nextMeetingIn = firstEncounterSeconds;
        plants = 0;
        potions = 0;
        ore = 0;
        kills = 0;
        chests = 0;
        chestDepths.Clear();
        if (cargoGauge != null) cargoGauge.Begin(MineManager.Instance.Cargo);
        encounterBox.SetActive(false);
        character.SetAsLastSibling();
        arrived = true;
        ResetEncounterX();
        SetupBackground();
        crumbleLeft = 0f;
        board = new Match3Board(Random.Range(0, int.MaxValue));
        BuildViews();
        running = false;
        Refresh();
    }

    private void Update()
    {
        // the life does not go down while the player says whether they leave
        if (!running || Navigation.IsAsking) return;
        float dt = Time.deltaTime;
        elapsed += dt;
        int levelBefore = Mathf.FloorToInt((elapsed - dt) / levelSeconds);
        if (Level > levelBefore)
        {
            // the chests stop getting better before the mine stops getting harder
            bool better = Level < MineManager.Instance.Depths;
            // in the middle of the way, above the heads: the gains fly over the hero
            EncounterView.FloatText(walkZone, new Vector2(0f, walkZone.rect.height * 0.12f), UIBuilder.ModelText,
                L.T("match3.harder") + (better ? "\n" + L.T("match3.better_chests") : ""), new Color(1f, 0.55f, 0.2f), 52);
        }
        hp -= maxHp * wearPercentPerSecond / 100f * (1f + wearGrowthPerMinute * Level) * dt;
        if (meeting == Meeting.None)
        {
            // the hero watches the beaten monster crumble before he walks on; the next meeting comes no later for it
            if (crumbleLeft > 0f) crumbleLeft -= dt;
            else Walk(dt);
            nextMeetingIn -= dt;
            if (nextMeetingIn <= 0f) Meet();
        }
        else if (!arrived)
        {
            // the hero keeps walking while the meeting comes in from the right, at the speed of the scenery
            Walk(dt);
            RectTransform box = (RectTransform)encounterBox.transform;
            float width = walkZone.rect.width;
            float stopX = character.anchorMin.x * width + meetingGap - box.anchorMin.x * width;
            float x = Mathf.Max(stopX, box.anchoredPosition.x - scrollSpeed * dt);
            box.anchoredPosition = new Vector2(x, box.anchoredPosition.y);
            if (x <= stopX)
            {
                arrived = true;
                monsterTimer = monsterInterval;
            }
        }
        else if (meeting == Meeting.Monster)
        {
            monsterTimer -= dt;
            if (monsterTimer <= 0f)
            {
                monsterTimer += monsterInterval;
                Hurt(Mathf.Max(1, Mathf.RoundToInt(monsterAttack * 100f / (100f + 3f * defense))));
            }
        }
        if (hp <= 0f)
        {
            hp = 0f;
            End(true);
        }
        Refresh();
    }

    private bool HasChestArt => closedChests != null && openChests != null && closedChests.Length > 0 && openChests.Length >= closedChests.Length;

    /// <summary>The opened chests (and the dust of the monsters) stay where they are in the scenery: they go left with it and are gone when out of the zone.</summary>
    private void MoveLeavingChests(float distance)
    {
        for (int i = leavingChests.Count - 1; i >= 0; i--)
        {
            RectTransform chest = leavingChests[i];
            if (chest == null)
            {
                leavingChests.RemoveAt(i);
                continue;
            }
            chest.anchoredPosition -= new Vector2(distance, 0f);
            float right = chest.anchorMin.x * walkZone.rect.width + chest.anchoredPosition.x + chest.rect.width * (1f - chest.pivot.x);
            if (right < 0f)
            {
                Destroy(chest.gameObject);
                leavingChests.RemoveAt(i);
            }
        }
    }

    private void ClearLeavingChests()
    {
        foreach (RectTransform chest in leavingChests)
        {
            if (chest != null) Destroy(chest.gameObject);
        }
        leavingChests.Clear();
    }

    /// <summary>The chest opens, stays on its place as a copy that goes away with the scenery, and the encounter is over.</summary>
    private void OpenChest()
    {
        chests++;
        while (chestDepths.Count <= Level) chestDepths.Add(0);
        chestDepths[Level]++;
        SoundManager.Play(Sfx.ChestOpen);
        if (HasChestArt && chestIndex >= 0 && chestIndex < openChests.Length && openChests[chestIndex] != null)
        {
            encounterImage.sprite = openChests[chestIndex];
        }
        RectTransform original = (RectTransform)encounterBox.transform;
        RectTransform copy = Instantiate(original, walkZone, false);
        copy.name = "OpenedChest";
        Transform bar = copy.Find("Bar");
        if (bar != null) Destroy(bar.gameObject);
        leavingChests.Add(copy);
        // the hero stays in front of everything that scrolls
        character.SetAsLastSibling();
        StartCoroutine(OpenPulse(copy));
        EndMeeting();
    }

    /// <summary>The beaten monster crumbles to dust on its place, which goes away with the scenery like an opened chest.</summary>
    private void CrumbleMonster()
    {
        DustEffect dust = DustEffect.Play(encounterImage, walkZone, dustCrumbleSeconds, dustFlySeconds, dustWind, dustColor);
        if (dust == null) return;
        leavingChests.Add(dust.rectTransform);
        crumbleLeft = dustCrumbleSeconds;
        // the hero stays in front of everything that scrolls
        character.SetAsLastSibling();
    }

    private IEnumerator OpenPulse(RectTransform chest)
    {
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            if (chest == null) yield break;
            float scale = 1f + 0.2f * Mathf.Sin(t / 0.3f * Mathf.PI);
            chest.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        if (chest != null) chest.localScale = Vector3.one;
    }

    private void Walk(float dt)
    {
        walked += scrollSpeed * dt;
        MoveLeavingChests(scrollSpeed * dt);
        // the character hops at each step
        Vector2 position = character.anchoredPosition;
        position.y = Mathf.Abs(Mathf.Sin(walked * 0.024f)) * 14f;
        character.anchoredPosition = position;
        if (backgrounds.Count > 0 && backgroundWidth > 0f)
        {
            float shift = -Mathf.Repeat(walked, backgroundWidth);
            for (int i = 0; i < backgrounds.Count; i++)
            {
                backgrounds[i].anchoredPosition = new Vector2(shift + backgroundWidth * (i + 0.5f), 0f);
            }
        }
    }

    private void Meet()
    {
        meetings++;
        // a chest every third meeting, or by chance
        bool chest = meetings % 3 == 0 || Random.value < 0.25f;
        encounterBox.SetActive(true);
        // it is born beyond the right edge of the walk zone
        arrived = false;
        RectTransform encounterRect = (RectTransform)encounterBox.transform;
        encounterRect.anchoredPosition = new Vector2(walkZone.rect.width - encounterRect.anchorMin.x * walkZone.rect.width + 150f, encounterRect.anchoredPosition.y);
        if (chest)
        {
            meeting = Meeting.Chest;
            chestKeys = 0;
            chestKeysNeeded = Mathf.Min(maxChestKeys, keysPerChest + chestKeysGrowthPerMinute * Level);
            if (HasChestArt)
            {
                chestIndex = Random.Range(0, closedChests.Length);
                encounterImage.sprite = closedChests[chestIndex];
                encounterImage.color = Color.white;
            }
            else
            {
                chestIndex = -1;
                encounterImage.sprite = ChestSprite();
                encounterImage.color = new Color(0.85f, 0.6f, 0.3f);
            }
            encounterImage.rectTransform.localScale = new Vector3(chestScale, chestScale, 1f);
            // the image shrinks around its center: it is lowered so that the chest stands on the ground of the hero
            RectTransform image = encounterImage.rectTransform;
            float gap = image.rect.height * (1f - chestScale) / 2f + image.anchorMin.y * ((RectTransform)encounterBox.transform).rect.height - chestFootHeight;
            image.anchoredPosition = new Vector2(0f, -gap);
        }
        else
        {
            meeting = Meeting.Monster;
            monsterKind = monsters[Random.Range(0, monsters.Length)];
            monsterMaxHp = Mathf.Round((30f + 10f * (meetings - 1)) * (1f + monsterHpGrowthPerMinute * Level));
            monsterHp = monsterMaxHp;
            monsterAttack = 4f + 0.8f * (meetings - 1);
            monsterTimer = monsterInterval;
            encounterImage.sprite = MonsterArt.Sprite(monsterKind);
            encounterImage.color = Color.white;
            encounterImage.rectTransform.anchoredPosition = Vector2.zero;
            float scale = MonsterArt.Scale(monsterKind);
            encounterImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }
        encounterImage.preserveAspect = true;
    }

    /// <summary>Back to the place set in the prefab.</summary>
    private void ResetEncounterX()
    {
        RectTransform box = (RectTransform)encounterBox.transform;
        box.anchoredPosition = new Vector2(encounterRestX, box.anchoredPosition.y);
    }

    private void EndMeeting()
    {
        meeting = Meeting.None;
        arrived = true;
        encounterBox.SetActive(false);
        ResetEncounterX();
        nextMeetingIn = encounterEverySeconds;
    }

    private void Hurt(int damage)
    {
        hp -= damage;
        SoundManager.Play(Sfx.Hurt, 1f, 0.5f);
        FloatOver(character, "-" + damage, new Color(1f, 0.35f, 0.3f));
        StartCoroutine(Flash(characterImage, new Color(1f, 0.4f, 0.4f)));
    }

    private IEnumerator Flash(Image image, Color color)
    {
        image.color = color;
        yield return new WaitForSeconds(0.15f);
        image.color = Color.white;
    }

    private void FloatOver(RectTransform target, string content, Color color)
    {
        Vector2 local = walkZone.InverseTransformPoint(target.position);
        EncounterView.FloatText(walkZone, local + new Vector2(0f, target.rect.height * 0.7f), UIBuilder.ModelText, content, color, 44);
    }

    /// <summary>What a line of bricks does: gives matter, hurts the monster, opens the chest.</summary>
    private void Apply(Match3Run run)
    {
        // the chain under way when the player heads home no longer counts: the game is already told to the server
        if (!running) return;
        // the later links of a chain give more
        int units = Mathf.Max(run.Units, Mathf.RoundToInt(run.Units * comboMultiplier));
        switch (run.brick)
        {
            case Match3Brick.Plant:
                plants += units;
                FloatOver(character, "+" + units, brickColors[0]);
                break;
            case Match3Brick.Ore:
                ore += units;
                FloatOver(character, "+" + units, brickColors[1]);
                break;
            case Match3Brick.Potion:
                // life comes back at any time
                int heal = Mathf.Max(1, Mathf.RoundToInt(maxHp * healPercentPerUnit / 100f * run.Units * comboMultiplier));
                heal = Mathf.Min(heal, Mathf.CeilToInt(maxHp - hp));
                potions += run.Units;
                if (heal > 0)
                {
                    hp = Mathf.Min(maxHp, hp + heal);
                    FloatOver(character, "+" + heal, new Color(0.35f, 0.9f, 0.4f));
                }
                break;
            case Match3Brick.Sword:
                // a sword without a monster is lost
                if (meeting != Meeting.Monster || !arrived) break;
                float multiplier = run.length >= 5 ? 2f : run.length == 4 ? 1.5f : 1f;
                int damage = Mathf.RoundToInt((swordDamage + attack * swordDamageFromAttack) * multiplier * comboMultiplier);
                monsterHp -= damage;
                FloatOver(encounterImage.rectTransform, "-" + damage, Color.white);
                StartCoroutine(EncounterView.Punch(character, new Vector2(18f, 0f), 0.15f));
                if (monsterHp > 0f)
                {
                    SoundManager.Play(Sfx.Hit, 1f, 0.35f);
                }
                else
                {
                    kills++;
                    CrumbleMonster();
                    int dropped = monsterOre[Mathf.Min(Level, monsterOre.Length - 1)];
                    ore += dropped;
                    FloatOver(character, "+" + dropped, brickColors[(int)Match3Brick.Ore]);
                    SoundManager.Play(Sfx.MonsterDown, 1f, 0.5f);
                    EndMeeting();
                }
                break;
            case Match3Brick.Key:
                // a key without a chest is lost
                if (meeting != Meeting.Chest || !arrived) break;
                chestKeys += units;
                if (chestKeys >= chestKeysNeeded) OpenChest();
                break;
        }
    }

    private void End(bool dead)
    {
        if (!running) return;
        running = false;
        MineManager.Instance.Finish(plants, ore, potions, kills, chests, new List<int>(chestDepths));
        ShowReturn(L.T(dead ? "match3.title.dead" : "match3.title.home"));
    }

    /// <summary>The return screen, first with the counters of the game alone, while the server settles it.</summary>
    private void ShowReturn(string title)
    {
        ShowReturnCounters(MineManager.Instance.Pending);
        returnView.ShowWaiting(title);
        SendGame();
    }

    /// <summary>Tells the server the end of the game; also the button to try again.</summary>
    private void SendGame()
    {
        if (MineManager.Instance.isBusy) return;
        returnView.ShowWaiting(returnView.title.text);
        MineManager.Instance.Send((result, lost) =>
        {
            // the scene may have been left meanwhile
            if (this == null) return;
            if (result == null)
            {
                returnView.ShowFailure(!lost);
                return;
            }
            returnView.ShowResult(result, InventoryPanel.instance.objectPanelPrefab, hero != null ? hero.graphics : null);
            bool rare = result.items.Exists(item => item.rarity.ToLowerInvariant() == "epic" || item.rarity.ToLowerInvariant() == "legendary");
            SoundManager.Play(rare ? Sfx.RareItem : Sfx.ItemsFound);
            MineGuide.Bill(null,
                new MineGuide.Line("mine.guide.bill.1"),
                new MineGuide.Line("mine.guide.bill.2", returnView.BillFrame),
                new MineGuide.Line("mine.guide.bill.3", returnView.BillFrame));
        });
    }

    /// <summary>The totals of the game, as the counters of the top of the screen (a copy of that row).</summary>
    private void ShowReturnCounters(MineManager.PendingGame game)
    {
        if (recapRow != null) Destroy(recapRow.gameObject);
        recapRow = null;
        if (statsRow == null || game == null) return;
        recapRow = Instantiate(statsRow, returnView.counters, false);
        recapRow.name = "RecapCounters";
        recapRow.anchorMin = Vector2.zero;
        recapRow.anchorMax = Vector2.one;
        recapRow.offsetMin = Vector2.zero;
        recapRow.offsetMax = Vector2.zero;
        Text[] counts = recapRow.GetComponentsInChildren<Text>();
        // on the panel, no longer on the sky of the game
        foreach (Text count in counts) SkinText.Set(count, SkinColor.TextOnPanel);
        if (counts.Length >= 5) SetCounts(counts[0], counts[1], counts[2], counts[3], counts[4], game.plants, game.ore, game.potions, game.monsters, game.chests);
    }

    private void Refresh()
    {
        SetBar(hpFill, hp / maxHp);
        hpText.text = Mathf.CeilToInt(hp) + " / " + Mathf.CeilToInt(maxHp) + "   " + L.F("match3.level", Level + 1);
        SetCounts(plantsCount, oreCount, potionsCount, killsCount, chestsCount, plants, ore, potions, kills, chests);
        string size = cargoGauge != null ? cargoGauge.SetLoot(plants + ore, chests) : null;
        if (size != null && running)
        {
            // from the bar of life, so that the gauge can still be read
            Vector2 above = transform.InverseTransformPoint(hpFill.parent.position);
            EncounterView.FloatText(transform, above, UIBuilder.ModelText, L.F("mine.cart.change", MineConvoyView.Name(size)), new Color(1f, 0.82f, 0.25f), 64);
            SoundManager.Play(Sfx.EventReach, 0.9f, 0.5f);
        }
        if (meeting == Meeting.Monster)
        {
            SetBar(encounterFill, monsterHp / monsterMaxHp);
            encounterText.text = Mathf.Max(0, Mathf.CeilToInt(monsterHp)) + " / " + Mathf.CeilToInt(monsterMaxHp);
        }
        else if (meeting == Meeting.Chest)
        {
            SetBar(encounterFill, (float)chestKeys / chestKeysNeeded);
            encounterText.text = chestKeys + " / " + chestKeysNeeded;
        }
    }

    private static void SetCounts(Text plantsText, Text oreText, Text potionsText, Text killsText, Text chestsText,
        int plantsValue, int oreValue, int potionsValue, int killsValue, int chestsValue)
    {
        if (plantsText != null) plantsText.text = plantsValue.ToString();
        if (oreText != null) oreText.text = oreValue.ToString();
        if (potionsText != null) potionsText.text = potionsValue.ToString();
        if (killsText != null) killsText.text = killsValue.ToString();
        if (chestsText != null) chestsText.text = chestsValue.ToString();
    }

    private static void SetBar(RectTransform fill, float ratio)
    {
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }

    // ---------------------------------------------------------------- the background

    /// <summary>The background of the level, twice side by side so that it can run past for ever.</summary>
    private void SetupBackground()
    {
        foreach (RectTransform old in backgrounds)
        {
            if (old != null) Destroy(old.gameObject);
        }
        backgrounds.Clear();
        backgroundWidth = 0f;
        if (BackgroundDatabase.instance == null) return;
        GameObject model = BackgroundDatabase.instance.PickBackground(Biome.MINE);
        if (model == null) return;
        // enough copies to cover the zone, then one more for the scroll
        RectTransform modelRect = (RectTransform)model.transform;
        float modelWidth = modelRect.sizeDelta.x * walkZone.rect.height / Mathf.Max(1f, modelRect.sizeDelta.y);
        int copies = modelWidth > 1f ? Mathf.CeilToInt(walkZone.rect.width / modelWidth) + 1 : 2;
        for (int i = 0; i < copies; i++)
        {
            GameObject copy = Instantiate(model, walkZone, false);
            copy.transform.SetSiblingIndex(i);
            RectTransform rect = (RectTransform)copy.transform;
            float scale = walkZone.rect.height / Mathf.Max(1f, rect.sizeDelta.y);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.localScale = new Vector3(scale, scale, 1f);
            backgroundWidth = rect.sizeDelta.x * scale;
            backgrounds.Add(rect);
        }
        Walk(0f);
    }

    // ---------------------------------------------------------------- the board

    private Vector2 Position(int row, int col)
    {
        return new Vector2((col - (Match3Board.Cols - 1) / 2f) * cell, ((Match3Board.Rows - 1) / 2f - row) * cell);
    }

    private void BuildViews()
    {
        for (int row = 0; row < Match3Board.Rows; row++)
        {
            for (int col = 0; col < Match3Board.Cols; col++)
            {
                if (views[row, col] != null) Destroy(views[row, col].gameObject);
                views[row, col] = null;
            }
        }
        cell = Mathf.Min(boardRoot.rect.width / Match3Board.Cols, boardRoot.rect.height / Match3Board.Rows);
        for (int row = 0; row < Match3Board.Rows; row++)
        {
            for (int col = 0; col < Match3Board.Cols; col++)
            {
                views[row, col] = CreateBrick(board.Get(row, col), Position(row, col));
            }
        }
    }

    private Image CreateBrick(Match3Brick brick, Vector2 position)
    {
        RectTransform rect = UIBuilder.Child("Brick", boardRoot, new Vector2(0.5f, 0.5f), position, new Vector2(cell * 0.92f, cell * 0.92f));
        Color color = brickColors[(int)brick];
        Image tile = UIBuilder.Image(rect, null, new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f, 0.9f), false);
        RectTransform iconRect = UIBuilder.Child("Icon", rect, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f));
        Image icon = UIBuilder.Image(iconRect, BrickSprite(brick), brickSprites != null && brickSprites.Length == 5 && brickSprites[(int)brick] != null ? Color.white : color, false);
        icon.preserveAspect = true;
        return tile;
    }

    public Sprite BrickSprite(Match3Brick brick)
    {
        if (brickSprites != null && brickSprites.Length == 5 && brickSprites[(int)brick] != null) return brickSprites[(int)brick];
        if (pixelBricks == null)
        {
            pixelBricks = new[]
            {
                UIBuilder.PixelSprite(
                    "##....##",
                    "###..###",
                    ".######.",
                    "..####..",
                    "...##...",
                    "...##...",
                    "...##...",
                    "...##..."),
                UIBuilder.PixelSprite(
                    "..####..",
                    ".######.",
                    "########",
                    "##.##.##",
                    "########",
                    "########",
                    ".######.",
                    "..####.."),
                UIBuilder.PixelSprite(
                    ".####...",
                    "##..##..",
                    "##..##..",
                    ".####...",
                    "..##....",
                    "..###...",
                    "..##....",
                    "..###..."),
                UIBuilder.PixelSprite(
                    "......##",
                    ".....###",
                    "....###.",
                    "...###..",
                    "#.###...",
                    ".###....",
                    ".##.....",
                    "#..#...."),
                UIBuilder.PixelSprite(
                    "..####..",
                    "...##...",
                    "..####..",
                    ".######.",
                    "########",
                    "########",
                    ".######.",
                    "..####.."),
            };
        }
        return pixelBricks[(int)brick];
    }

    private Sprite ChestSprite()
    {
        if (chestSprite != null) return chestSprite;
        if (pixelChest == null)
        {
            pixelChest = UIBuilder.PixelSprite(
                ".##########.",
                "############",
                "############",
                "############",
                "############",
                "#####..#####",
                "#####..#####",
                "############",
                "############",
                "############");
        }
        return pixelChest;
    }

    // ---------------------------------------------------------------- touch

    private bool CanPlay => running && !busy;

    // the row or column that follows the finger
    private enum Axis { None, Row, Column }
    private Axis dragAxis;
    private int dragIndex;
    private float dragOffset;
    private Image[] dragLine;
    private Image[] dragGhosts;

    private Match3Cell? CellAt(PointerEventData data)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRoot, data.position, data.pressEventCamera, out Vector2 local)) return null;
        Vector2 centered = local - boardRoot.rect.center;
        int col = Mathf.FloorToInt(centered.x / cell + Match3Board.Cols / 2f);
        int row = Mathf.FloorToInt(Match3Board.Rows / 2f - centered.y / cell);
        Match3Cell found = new Match3Cell(row, col);
        return Match3Board.IsInside(found) ? found : (Match3Cell?)null;
    }

    public void Pressed(PointerEventData data)
    {
        pressed = CanPlay ? CellAt(data) : null;
        pressedAt = data.position;
        dragAxis = Axis.None;
    }

    /// <summary>The finger moves: the axis is chosen at the first real movement, then the row or column follows it.</summary>
    public void Dragged(PointerEventData data)
    {
        if (!pressed.HasValue || !CanPlay) return;
        Vector2 delta = (data.position - pressedAt) / boardRoot.lossyScale.x;
        if (dragAxis == Axis.None)
        {
            if (delta.magnitude < cell * 0.15f) return;
            bool row = Mathf.Abs(delta.x) > Mathf.Abs(delta.y);
            dragAxis = row ? Axis.Row : Axis.Column;
            dragIndex = row ? pressed.Value.row : pressed.Value.col;
            StartDrag();
        }
        // along the row to the right, along the column downward
        int placesBefore = Mathf.RoundToInt(dragOffset / cell);
        dragOffset = dragAxis == Axis.Row ? delta.x : -delta.y;
        // a light notch each time the line passes a place
        if (Mathf.RoundToInt(dragOffset / cell) != placesBefore) SoundManager.Play(Sfx.Tick, 0.8f, 0.25f);
        RenderLine(dragOffset);
    }

    public void Released(PointerEventData data)
    {
        pressed = null;
        if (dragAxis == Axis.None) return;
        StartCoroutine(DropLine());
    }

    private bool IsRow => dragAxis == Axis.Row;

    /// <summary>The number of places of the line that is dragged: a row has Cols of them, a column Rows.</summary>
    private int LineLength => IsRow ? Match3Board.Cols : Match3Board.Rows;

    /// <summary>Position along the line of the place i, from the center of the board (to the right, or downward).</summary>
    private float Along(int i)
    {
        return (i - (LineLength - 1) / 2f) * cell;
    }

    private void StartDrag()
    {
        dragOffset = 0f;
        int size = LineLength;
        dragLine = new Image[size];
        dragGhosts = new Image[size];
        for (int i = 0; i < size; i++)
        {
            dragLine[i] = IsRow ? views[dragIndex, i] : views[i, dragIndex];
            dragGhosts[i] = CreateBrick(IsRow ? board.Get(dragIndex, i) : board.Get(i, dragIndex), Vector2.zero);
            dragLine[i].transform.SetAsLastSibling();
        }
        RenderLine(0f);
    }

    /// <summary>
    /// Puts the bricks of the line shifted by "offset" (pixels of the board): a brick that leaves one side comes back by
    /// the other, and a copy shows the part that is already in (the board hides what is outside of it).
    /// </summary>
    private void RenderLine(float offset)
    {
        int size = LineLength;
        float period = size * cell;
        for (int i = 0; i < size; i++)
        {
            float along = Mathf.Repeat(Along(i) + offset + period / 2f, period) - period / 2f;
            float other = along > 0f ? along - period : along + period;
            dragLine[i].rectTransform.anchoredPosition = OnLine(along);
            dragGhosts[i].rectTransform.anchoredPosition = OnLine(other);
        }
    }

    private Vector2 OnLine(float along)
    {
        return IsRow ? new Vector2(along, Position(dragIndex, 0).y) : new Vector2(Position(0, dragIndex).x, -along);
    }

    /// <summary>The finger is up: the line settles on the nearest place, if the move makes a line, otherwise it goes back.</summary>
    private IEnumerator DropLine()
    {
        busy = true;
        int size = LineLength;
        int places = Mathf.RoundToInt(dragOffset / cell);
        int offset = ((places % size) + size) % size;
        if (offset > size / 2) offset -= size;
        List<Match3Step> steps = null;
        bool done = offset != 0 && board.TryShift(IsRow, dragIndex, offset, out steps);
        float from = dragOffset;
        float to = done ? places * cell : 0f;
        if (!done && offset == 0) to = places * cell;
        // no line: a low note as it goes back
        if (!done && offset != 0) SoundManager.Play(Sfx.Pop, 0.5f, 0.35f);
        for (float time = 0f; time < 0.12f; time += Time.deltaTime)
        {
            RenderLine(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / 0.12f)));
            yield return null;
        }
        RenderLine(to);
        Image[] moved = new Image[size];
        for (int i = 0; i < size; i++)
        {
            Destroy(dragGhosts[i].gameObject);
            moved[((i + places) % size + size) % size] = dragLine[i];
        }
        if (!done)
        {
            // everything is back where it was (or went round the whole board)
            for (int i = 0; i < size; i++) moved[i] = dragLine[i];
            for (int i = 0; i < size; i++) dragLine[i].rectTransform.anchoredPosition = IsRow ? Position(dragIndex, i) : Position(i, dragIndex);
        }
        else
        {
            for (int i = 0; i < size; i++)
            {
                if (IsRow) views[dragIndex, i] = moved[i];
                else views[i, dragIndex] = moved[i];
                moved[i].rectTransform.anchoredPosition = IsRow ? Position(dragIndex, i) : Position(i, dragIndex);
            }
        }
        dragAxis = Axis.None;
        dragLine = null;
        dragGhosts = null;
        if (done)
        {
            int chain = 0;
            foreach (Match3Step step in steps)
            {
                chain++;
                comboMultiplier = Mathf.Min(maxCombo, 1f + comboStep * (chain - 1));
                if (chain > 1) ShowCombo(chain, comboMultiplier);
                PlayTileSounds(step, chain);
                yield return PlayStep(step);
            }
            comboMultiplier = 1f;
            if (board.Reshuffled) BuildViews();
        }
        busy = false;
    }

    /// <summary>"Combo x2 !", "Combo x3 !"... when the fall of the bricks makes new lines (for the moment only to look at).</summary>
    private void ShowCombo(int count, float multiplier)
    {
        Color color = Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.2f), Mathf.Clamp01((count - 2) / 4f));
        EncounterView.FloatText(boardRoot, Vector2.zero, UIBuilder.ModelText, string.Format(L.T("match3.combo"), count) + "\nx" + multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), color, 60 + 8 * Mathf.Min(count, 6));
        SoundManager.Play(Sfx.RareItem, 1f + 0.1f * Mathf.Min(count - 2, 6));
    }

    /// <summary>
    /// One sound for each kind of brick that disappears, however many lines it makes, one after the other and quieter when
    /// there are several kinds; a little higher at each link of a chain. To be called before the lines are applied: they
    /// may end the meeting that makes a key or a sword useful.
    /// </summary>
    private void PlayTileSounds(Match3Step step, int chain)
    {
        if (!running) return;
        List<Match3Brick> kinds = new List<Match3Brick>();
        foreach (Match3Run run in step.runs)
        {
            if (!kinds.Contains(run.brick)) kinds.Add(run.brick);
        }
        float pitch = 1f + 0.04f * Mathf.Min(chain - 1, 6);
        for (int i = 0; i < kinds.Count; i++)
        {
            Match3Brick kind = kinds[i];
            bool lost = (kind == Match3Brick.Key && !(meeting == Meeting.Chest && arrived))
                || (kind == Match3Brick.Sword && !(meeting == Meeting.Monster && arrived));
            float volume = tileVolume * (lost ? lostTileVolume : 1f) / Mathf.Sqrt(kinds.Count);
            StartCoroutine(PlayTileSound(tileSounds[(int)kind], pitch * Random.Range(0.95f, 1.05f), volume, i * tileSoundGap));
        }
    }

    private IEnumerator PlayTileSound(Sfx sfx, float pitch, float volume, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        SoundManager.Play(sfx, pitch, volume);
    }

    private IEnumerator PlayStep(Match3Step step)
    {
        foreach (Match3Run run in step.runs) Apply(run);
        foreach (Match3Cell cleared in step.cleared)
        {
            Image view = views[cleared.row, cleared.col];
            views[cleared.row, cleared.col] = null;
            if (view != null) StartCoroutine(Pop(view));
        }
        yield return new WaitForSeconds(0.14f);
        List<Slide> slides = new List<Slide>();
        foreach (Match3Move move in step.moves)
        {
            Image view = views[move.fromRow, move.col];
            views[move.fromRow, move.col] = null;
            views[move.toRow, move.col] = view;
            if (view != null)
            {
                slides.Add(new Slide { rect = view.rectTransform, from = Position(move.fromRow, move.col), to = Position(move.toRow, move.col) });
            }
        }
        foreach (Match3Spawn spawn in step.spawns)
        {
            Vector2 start = Position(spawn.fromRow, spawn.col);
            Image view = CreateBrick(spawn.brick, start);
            views[spawn.row, spawn.col] = view;
            slides.Add(new Slide { rect = view.rectTransform, from = start, to = Position(spawn.row, spawn.col) });
        }
        yield return Move(slides, 0.2f);
    }

    private IEnumerator Pop(Image view)
    {
        RectTransform rect = view.rectTransform;
        for (float t = 0f; t < 0.12f; t += Time.deltaTime)
        {
            if (rect == null) yield break;
            float scale = 1f - t / 0.12f;
            rect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        if (view != null) Destroy(view.gameObject);
    }

    private IEnumerator Move(List<Slide> slides, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            foreach (Slide slide in slides)
            {
                if (slide.rect != null) slide.rect.anchoredPosition = Vector2.Lerp(slide.from, slide.to, k);
            }
            yield return null;
        }
        foreach (Slide slide in slides)
        {
            if (slide.rect != null) slide.rect.anchoredPosition = slide.to;
        }
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>
    /// The layout when the prefab is missing, with the same parts as the fields above. It is the starting point of the
    /// prefab: once saved as Resources/Prefabs/Match3Panel, the layout is the editor's and this code is no longer used.
    /// </summary>
    private void BuildFallback(RectTransform root)
    {
        Text model = UIBuilder.ModelText;
        UIBuilder.Image(root, null, new Color(0.02f, 0.02f, 0.05f, 0.92f), true);

        walkZone = UIBuilder.Child("WalkZone", root, new Vector2(0.03f, 0.755f), new Vector2(0.97f, 0.94f));
        UIBuilder.Image(walkZone, null, new Color(0.12f, 0.12f, 0.16f), false);

        RectTransform characterRect = UIBuilder.Child("Character", walkZone, new Vector2(0.26f, 0.1f), Vector2.zero, new Vector2(200f, 200f));
        characterRect.pivot = new Vector2(0.5f, 0f);
        character = characterRect;
        characterImage = UIBuilder.Image(characterRect, null, Color.white, false);
        characterImage.preserveAspect = true;

        encounterBox = UIBuilder.Child("Encounter", walkZone, new Vector2(0.74f, 0.1f), Vector2.zero, new Vector2(200f, 270f)).gameObject;
        RectTransform box = (RectTransform)encounterBox.transform;
        box.pivot = new Vector2(0.5f, 0f);
        RectTransform imageRect = UIBuilder.Child("Image", box, new Vector2(0f, 0.2f), new Vector2(1f, 1f));
        encounterImage = UIBuilder.Image(imageRect, null, Color.white, false);
        encounterImage.preserveAspect = true;
        RectTransform barRect = UIBuilder.Child("Bar", box, new Vector2(0f, 0f), new Vector2(1f, 0.14f));
        UIBuilder.Image(barRect, null, new Color(0f, 0f, 0f, 0.7f), false);
        encounterFill = UIBuilder.Child("Fill", barRect, Vector2.zero, Vector2.one);
        UIBuilder.Image(encounterFill, null, new Color(0.85f, 0.25f, 0.2f), false);
        encounterText = UIBuilder.Text(UIBuilder.Child("Text", barRect, Vector2.zero, Vector2.one), model, "", 36, TextAnchor.MiddleCenter);
        encounterBox.SetActive(false);

        statsRow = UIBuilder.Child("StatsRow", root, new Vector2(0.03f, 0.94f), new Vector2(0.7f, 0.995f));
        Match3Brick[] kinds = { Match3Brick.Plant, Match3Brick.Ore, Match3Brick.Potion, Match3Brick.Sword, Match3Brick.Key };
        Text[] counts = new Text[kinds.Length];
        for (int i = 0; i < kinds.Length; i++)
        {
            RectTransform statBox = UIBuilder.Child("Stat" + i, statsRow, new Vector2(i / 5f, 0f), new Vector2((i + 1) / 5f, 1f));
            RectTransform iconRect = UIBuilder.Child("Icon", statBox, new Vector2(0f, 0f), new Vector2(0.4f, 1f));
            Image icon = UIBuilder.Image(iconRect, i == 4 ? ChestSprite() : BrickSprite(kinds[i]), i == 4 ? new Color(0.85f, 0.6f, 0.3f) : Color.white, false);
            icon.preserveAspect = true;
            if (i == 4) chestsIcon = icon;
            counts[i] = UIBuilder.Text(UIBuilder.Child("Count", statBox, new Vector2(0.45f, 0f), Vector2.one), model, "0", 40, TextAnchor.MiddleLeft);
        }
        plantsCount = counts[0];
        oreCount = counts[1];
        potionsCount = counts[2];
        killsCount = counts[3];
        chestsCount = counts[4];
        RectTransform leaveRect = UIBuilder.Child("LeaveButton", root, new Vector2(0.72f, 0.94f), new Vector2(0.97f, 0.995f));
        leaveButton = UIBuilder.Button(leaveRect, "", 40, () => { });
        leaveText = leaveRect.GetComponentInChildren<Text>();

        RectTransform hpRect = UIBuilder.Child("HpBar", root, new Vector2(0.03f, 0.712f), new Vector2(0.97f, 0.748f));
        UIBuilder.Image(hpRect, null, new Color(0f, 0f, 0f, 0.7f), false);
        hpFill = UIBuilder.Child("Fill", hpRect, Vector2.zero, Vector2.one);
        UIBuilder.Image(hpFill, null, new Color(0.25f, 0.75f, 0.3f), false);
        hpText = UIBuilder.Text(UIBuilder.Child("Text", hpRect, Vector2.zero, Vector2.one), model, "", 36, TextAnchor.MiddleCenter);

        cargoGauge = MineCargoGauge.Build(UIBuilder.Child("Cargo", root, new Vector2(0.03f, 0.65f), new Vector2(0.97f, 0.706f)), model);

        boardRoot = UIBuilder.Child("Board", root, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.645f));
        UIBuilder.Image(boardRoot, null, new Color(0f, 0f, 0f, 0.45f), true);

        returnView = MineReturnView.Build(UIBuilder.Child("Recap", root, new Vector2(0.01f, 0.01f), new Vector2(0.99f, 1f)));
        returnView.gameObject.SetActive(false);
    }
}

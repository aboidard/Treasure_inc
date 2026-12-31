using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The start of a summoning, before the portal charges (SummonAnimation): the cellar, with the well of the portal
/// below. The player swipes up to throw the coins or the gems in. The message that asks for it may promise a rank, and
/// something may happen around the well: a rat, ghosts, a grimoire, a pentacle, Marius fishing, the hand of a skeleton,
/// the time that stops (see SummonOdds).
/// The prefab Resources/Prefabs/SummonOffering holds the layout, the pictures, the colors and the timings, to be set in
/// the editor; the code plays the movement, and creates the coins in the hand and the signs of the grimoire.
/// </summary>
public class SummonOffering : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private const string Prefab = "Prefabs/SummonOffering";

    [Header("The cellar")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Everything but the message: it shakes, then grows when the player falls in the well")]
    [SerializeField] private RectTransform stage;
    [Tooltip("The decor: its material burns with the pentacle")]
    [SerializeField] private Image decor;
    [Tooltip("The middle of the mouth of the well; its size is the size of the mouth")]
    [SerializeField] private RectTransform mouth;
    [SerializeField] private RectTransform swirl;
    [SerializeField] private Image wellGlow;
    [SerializeField] private Image[] torches;
    [Tooltip("The white of the light when the player falls in the well")]
    [SerializeField] private Image flash;

    [Header("The gesture")]
    [SerializeField] private Text message;
    [SerializeField] private Text hint;
    [Tooltip("The arrows under the message, from the lowest to the highest")]
    [SerializeField] private Image[] arrows;
    [Tooltip("How far up the finger goes to throw, in units of the canvas")]
    [SerializeField] private float swipe = 260f;
    [SerializeField] private Color normalColor = new Color(0.94f, 0.92f, 0.97f);
    [SerializeField] private Color goldColor = new Color(1f, 0.8f, 0.22f);
    [Tooltip("Turns of the rainbow per second")]
    [SerializeField] private float rainbowSpeed = 0.45f;

    [Header("The coins and the gems")]
    [Tooltip("Where they are held; its size is the size of the pile")]
    [SerializeField] private RectTransform hand;
    [Tooltip("They fly in it")]
    [SerializeField] private RectTransform flying;
    [SerializeField] private Sprite[] coin;
    [SerializeField] private Sprite gem;
    [SerializeField] private float pieceSize = 96f;
    [SerializeField] private int piecesForOne = 9;
    [SerializeField] private int piecesForSeveral = 26;
    [Tooltip("Their size once in the well")]
    [SerializeField] private float farScale = 0.42f;
    [Tooltip("How high they fly over the well")]
    [SerializeField] private float throwHeight = 560f;
    [SerializeField] private float throwDuration = 0.85f;
    [Tooltip("Between the first one and the last one")]
    [SerializeField] private float throwSpread = 0.35f;

    [Header("Omen: the rat")]
    [SerializeField] private Image rat;
    [SerializeField] private Sprite[] ratRun;
    [Tooltip("Where the coins that miss the well stop: the rat takes them there")]
    [SerializeField] private RectTransform[] missed;
    [Tooltip("What the rat carries, in its mouth")]
    [SerializeField] private Image loot;
    [SerializeField] private float ratSpeed = 1050f;

    [Header("Omen: the ghosts")]
    [Tooltip("Where each of them flies to; the first ones are used first")]
    [SerializeField] private Image[] ghosts;
    [SerializeField] private float ghostDelay = 0.28f;
    [SerializeField] private float ghostDuration = 1.9f;

    [Header("Omen: the grimoire")]
    [SerializeField] private RectTransform book;
    [SerializeField] private RectTransform[] bookHalves;
    [SerializeField] private RectTransform[] pages;
    [SerializeField] private Image bookGlow;
    [Tooltip("A sign that flies out of the pages: the others are copies of it")]
    [SerializeField] private Image rune;
    [Tooltip("Pages turned per second at the most frantic")]
    [SerializeField] private float pageSpeed = 3.4f;
    [SerializeField] private float bookDuration = 2.6f;

    [Header("Omen: the pentacle")]
    [Tooltip("In the light over the well: a radial fill traces it")]
    [SerializeField] private Image pentacle;
    [SerializeField] private Image fireLight;
    [Tooltip("The flames, where they burn: the nearest to the well light up first")]
    [SerializeField] private Image[] flames;
    [SerializeField] private Sprite[] flame;
    [SerializeField] private float traceDuration = 0.8f;
    [SerializeField] private float burnDuration = 2.3f;

    [Header("Omen: Marius goes fishing")]
    [Tooltip("At the bottom of the screen, with his rod")]
    [SerializeField] private RectTransform marius;
    [SerializeField] private RectTransform rod;
    [SerializeField] private RectTransform rodTip;
    [SerializeField] private RectTransform line;
    [SerializeField] private Image bait;
    [Tooltip("He sees that he is seen")]
    [SerializeField] private Image alert;

    [Header("Omen: the hand")]
    [Tooltip("In a mask that ends behind the kerb of the well: the arm goes down in it")]
    [SerializeField] private Image skeletonHand;
    [Tooltip("Open, then closed")]
    [SerializeField] private Sprite[] handShapes;
    [Tooltip("Where it catches the coins")]
    [SerializeField] private RectTransform palm;

    [Header("Omen: the time stops")]
    [Tooltip("Its foot is in the well")]
    [SerializeField] private Image lightning;
    [SerializeField] private Sprite[] lightningShapes;
    [Tooltip("When it stops, in seconds from the throw: the coins must be in the air")]
    [SerializeField] private float freezeAt = 0.62f;
    [SerializeField] private float freezeDuration = 1.3f;

    private static readonly int Grey = Shader.PropertyToID("_Grey");
    private static readonly int Burn = Shader.PropertyToID("_Burn");

    private class Piece
    {
        public Image image;
        public RectTransform rect;
        public Vector2 held;
        public float phase;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private OfferingMessage asked;
    private bool gold;
    private bool dragging;
    private float dragged;
    private bool thrown;
    private bool hurried;
    private float nudge;
    private float clock;
    private float shake;
    private float light;
    private float dive = 1f;
    private bool frozen;
    private Material greyed;
    private string words;

    /// <summary>The message shown, and the omen that follows it: chosen when it starts.</summary>
    public OfferingMessage Message => asked;
    public OfferingOmen Omen { get; private set; }
    public int GhostCount { get; private set; }
    /// <summary>The player has thrown the coins or the gems.</summary>
    public bool Thrown => thrown;

    /// <summary>Creates it in the summoning; null when the prefab is missing: the portal then charges at once.</summary>
    public static SummonOffering Create(Transform parent)
    {
        SummonOffering model = Resources.Load<SummonOffering>(Prefab);
        if (model == null)
        {
            Debug.LogWarning("Resources/" + Prefab + " not found: nothing is thrown in the portal");
            return null;
        }
        SummonOffering created = Instantiate(model, parent, false);
        created.name = "SummonOffering";
        return created;
    }

    /// <summary>Chooses the message and the omen for the best tier drawn, and fills the hand.</summary>
    public void Prepare(int best, bool several, bool paidInGold)
    {
        SummonOdds odds = SummonOdds.Current;
        Prepare(odds.PickMessage(best, Random.value), odds.PickOmen(best, Random.value), odds.PickGhosts(best, Random.value),
            several, paidInGold);
    }

    /// <summary>The same with a message and an omen already chosen.</summary>
    public void Prepare(OfferingMessage message, OfferingOmen omen, int ghostCount, bool several, bool paidInGold)
    {
        asked = message;
        Omen = omen;
        GhostCount = ghostCount;
        gold = paidInGold;
        words = L.T(asked == OfferingMessage.RainbowHurl ? "summon.hurl" : "summon.throw");
        hint.text = L.T("summon.swipe");
        // the prefab keeps the omens visible, to be laid out
        rat.gameObject.SetActive(false);
        book.gameObject.SetActive(false);
        pentacle.gameObject.SetActive(false);
        fireLight.gameObject.SetActive(false);
        rune.gameObject.SetActive(false);
        marius.gameObject.SetActive(false);
        line.gameObject.SetActive(false);
        bait.gameObject.SetActive(false);
        skeletonHand.gameObject.SetActive(false);
        lightning.gameObject.SetActive(false);
        foreach (Image ghost in ghosts) ghost.gameObject.SetActive(false);
        foreach (Image one in flames) one.gameObject.SetActive(false);
        foreach (RectTransform place in missed) place.gameObject.SetActive(false);
        SetAlpha(flash, 0f);
        // its own material: burning must not change the asset
        decor.material = new Material(decor.material);
        decor.material.SetFloat(Burn, 0f);
        FillHand(several ? piecesForSeveral : piecesForOne);
        group.alpha = 0f;
        Refresh();
    }

    void OnDestroy()
    {
        if (decor != null && decor.material != null && decor.material != decor.defaultMaterial) Destroy(decor.material);
        if (greyed != null) Destroy(greyed);
    }

    /// <summary>Plays it, until the player has thrown everything and it fell, or until "skipped" says so.</summary>
    public IEnumerator Play(Func<bool> skipped)
    {
        for (float t = 0f; t < 0.3f && !skipped(); t += Time.unscaledDeltaTime)
        {
            group.alpha = t / 0.3f;
            yield return null;
        }
        group.alpha = 1f;

        while (!thrown && !skipped()) yield return null;
        if (skipped()) yield break;

        // it can be hurried once the coins are gone
        hurried = false;
        Func<bool> stop = () => hurried || skipped();
        StartCoroutine(HideMessage());
        yield return Throw(stop);
        if (!stop())
        {
            switch (Omen)
            {
                case OfferingOmen.Rat: yield return RatOmen(stop); break;
                case OfferingOmen.Ghosts: yield return GhostsOmen(stop); break;
                case OfferingOmen.Grimoire: yield return GrimoireOmen(stop); break;
                case OfferingOmen.Pentacle: yield return PentacleOmen(stop); break;
                case OfferingOmen.Fishing: yield return FishingOmen(stop); break;
                case OfferingOmen.Hand: yield return HandOmen(stop); break;
                // the time that stops: it did during the throw
                default: yield return Wait(0.35f, stop); break;
            }
        }
        if (!skipped()) yield return Dive();
    }

    // ---- the gesture

    public void OnPointerDown(PointerEventData data) { }

    public void OnBeginDrag(PointerEventData data)
    {
        dragging = true;
        dragged = 0f;
    }

    public void OnDrag(PointerEventData data)
    {
        if (!dragging || thrown || group.alpha < 1f) return;
        dragged = Mathf.Max(0f, Local(data, data.position).y - Local(data, data.pressPosition).y);
        if (dragged < swipe) return;
        thrown = true;
        dragging = false;
    }

    public void OnEndDrag(PointerEventData data)
    {
        dragging = false;
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.dragging) return;
        if (thrown) hurried = true;
        // a touch throws nothing: the arrows insist on the gesture
        else nudge = 1f;
    }

    private Vector2 Local(PointerEventData data, Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, data.pressEventCamera, out Vector2 local);
        return local;
    }

    // ---- what always moves

    void Update()
    {
        if (words == null) return;
        float delta = Time.unscaledDeltaTime;
        if (!frozen) clock += delta;
        nudge = Mathf.MoveTowards(nudge, 0f, 1.6f * delta);
        shake = Mathf.MoveTowards(shake, 0f, 40f * delta);
        light = Mathf.MoveTowards(light, 0f, 1.4f * delta);
        if (!dragging && !thrown) dragged = Mathf.MoveTowards(dragged, 0f, 1800f * delta);
        Refresh();
    }

    private void Refresh()
    {
        // falling in the well: it stays where it is while everything grows around it
        stage.localScale = Vector3.one * dive;
        stage.anchoredPosition = (Vector2)mouth.localPosition * (1f - dive)
            + (shake > 0.01f && dive <= 1f ? Random.insideUnitCircle * shake : Vector2.zero);
        swirl.localRotation = Quaternion.Euler(0f, 0f, -clock * (70f + 260f * light));
        SetAlpha(wellGlow, 0.38f + 0.07f * Mathf.Sin(clock * 3f) + 0.5f * light);
        for (int i = 0; i < torches.Length; i++) torches[i].sprite = Frame(flame, clock * 9f + i * 1.7f);

        bool hurl = asked == OfferingMessage.RainbowHurl;
        message.text = Painted(words);
        message.rectTransform.localScale = Vector3.one * (1f + (hurl ? 0.09f : 0.04f) * Mathf.Sin(clock * (hurl ? 9f : 4f)) + 0.12f * nudge);
        message.rectTransform.localRotation = Quaternion.Euler(0f, 0f, hurl ? 2.2f * Mathf.Sin(clock * 23f) : 0f);
        for (int i = 0; i < arrows.Length; i++)
        {
            // a wave going up
            float wave = Mathf.Repeat(clock * 1.5f - i / (float)arrows.Length, 1f);
            Color color = Paint(i * 0.12f);
            color.a = thrown ? 0f : Mathf.Clamp01(1f - wave * 0.85f + nudge);
            arrows[i].color = color;
        }

        if (thrown) return;
        foreach (Piece piece in pieces)
        {
            piece.rect.anchoredPosition = piece.held
                + new Vector2(0f, dragged * 0.55f + 7f * Mathf.Sin(clock * 3f + piece.phase));
        }
    }

    /// <summary>The color of the message at a place of it; the rainbow moves along.</summary>
    private Color Paint(float along)
    {
        switch (asked)
        {
            case OfferingMessage.Throw: return normalColor;
            case OfferingMessage.GoldThrow: return Color.Lerp(goldColor, Color.white, 0.35f * Mathf.Max(0f, Mathf.Sin(clock * 4f - along * 9f)));
            default: return Color.HSVToRGB(Mathf.Repeat(along - clock * rainbowSpeed, 1f), 0.6f, 1f);
        }
    }

    private string Painted(string text)
    {
        if (asked == OfferingMessage.Throw)
        {
            message.color = new Color(normalColor.r, normalColor.g, normalColor.b, message.color.a);
            return text;
        }
        StringBuilder painted = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            Color color = Paint(i / (float)Mathf.Max(6, text.Length));
            color.a = message.color.a;
            painted.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(color)).Append('>').Append(text[i]).Append("</color>");
        }
        return painted.ToString();
    }

    private IEnumerator HideMessage()
    {
        Outline[] outlines = message.GetComponents<Outline>();
        for (float t = 0f; t <= 0.25f; t += Time.unscaledDeltaTime)
        {
            SetAlpha(message, 1f - t / 0.25f);
            SetAlpha(hint, 1f - t / 0.25f);
            yield return null;
        }
        foreach (Outline outline in outlines) outline.enabled = false;
        message.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
    }

    // ---- the coins and the gems

    private void FillHand(int count)
    {
        Vector2 size = hand.rect.size;
        Vector2 middle = Middle(hand);
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = UIBuilder.Child("Piece", flying, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * pieceSize);
            Image image = UIBuilder.Image(rect, gold ? coin[0] : gem, Color.white, false);
            image.preserveAspect = true;
            // a heap: wide at the bottom, the last ones on the top
            float up = count > 1 ? i / (float)(count - 1) : 0f;
            float across = Random.Range(-0.5f, 0.5f) * (1f - 0.6f * up);
            Piece piece = new Piece
            {
                rect = rect, image = image, phase = up * 1.5f,
                held = middle + new Vector2(across * size.x, (up - 0.5f) * size.y),
            };
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            rect.anchoredPosition = piece.held;
            pieces.Add(piece);
        }
    }

    /// <summary>They fly over the well and fall in; those of the rat miss it and stay on the ground.</summary>
    private IEnumerator Throw(Func<bool> stop)
    {
        SoundManager.Play(Sfx.OfferingThrow);
        bool caught = Omen == OfferingOmen.Hand;
        bool stopsTime = Omen == OfferingOmen.FrozenTime;
        // read before the hand hides under the ground
        Vector2 inPalm = Middle(palm);
        if (caught) StartCoroutine(RaiseHand(stop));
        int missing = Omen == OfferingOmen.Rat ? Mathf.Min(missed.Length, pieces.Count - 1) : 0;
        Vector2 well = Middle(mouth);
        Vector2 size = mouth.rect.size;
        int count = pieces.Count;
        Vector2[] from = new Vector2[count];
        Vector2[] to = new Vector2[count];
        float[] start = new float[count];
        bool[] fallen = new bool[count];
        for (int i = 0; i < count; i++)
        {
            from[i] = pieces[i].rect.anchoredPosition;
            Vector2 spot = Random.insideUnitCircle * 0.3f;
            to[i] = caught ? inPalm + Random.insideUnitCircle * 70f : i < missing ? Middle(missed[i]) : well + new Vector2(spot.x * size.x, spot.y * size.y);
            // the top of the heap goes first
            start[i] = throwSpread * (count - 1 - i) / Mathf.Max(1, count - 1);
        }
        float sounded = -1f;
        float end = throwDuration + throwSpread + 0.2f;
        for (float t = 0f; t < end && !stop(); t += Time.unscaledDeltaTime)
        {
            if (stopsTime && t >= freezeAt)
            {
                stopsTime = false;
                yield return FrozenTimeOmen(stop);
            }
            for (int i = 0; i < count; i++)
            {
                Piece piece = pieces[i];
                float life = (t - start[i]) / throwDuration;
                if (life <= 0f) continue;
                float along = Mathf.Min(1f, life);
                Vector2 place = Vector2.Lerp(from[i], to[i], along);
                place.y += throwHeight * 4f * along * (1f - along) * (i < missing ? 0.7f : 1f);
                if (i >= missing && !caught && life > 1f)
                {
                    // down the well, into the light
                    float down = Mathf.Clamp01((life - 1f) * throwDuration / 0.2f);
                    place.y -= 26f * down;
                    SetAlpha(piece.image, 1f - down);
                    if (!fallen[i])
                    {
                        fallen[i] = true;
                        light = Mathf.Min(1f, light + 0.2f);
                        if (t - sounded > 0.07f)
                        {
                            sounded = t;
                            SoundManager.Play(gold ? Sfx.Coins : Sfx.EyeGlint, Random.Range(0.92f, 1.2f), 0.4f);
                        }
                    }
                }
                piece.rect.anchoredPosition = place;
                piece.rect.localScale = Vector3.one * Mathf.Lerp(1f, i < missing ? farScale * 1.35f : farScale, along);
                Spin(piece, (caught || i < missing) && life >= 1f ? 0f : t * 14f + piece.phase * 9f);
            }
            yield return null;
        }
        // the hand still has them, unless the player hurries
        if (caught && !stop()) yield break;
        for (int i = missing; i < count; i++) pieces[i].image.enabled = false;
        skeletonHand.gameObject.SetActive(false);
    }

    private void Spin(Piece piece, float angle)
    {
        if (!gold)
        {
            piece.rect.localRotation = Quaternion.Euler(0f, 0f, angle * 25f);
            return;
        }
        // four pictures, there and back
        int step = Mathf.FloorToInt(Mathf.Repeat(angle, 6f));
        piece.image.sprite = coin[Mathf.Min(coin.Length - 1, step <= 3 ? step : 6 - step)];
    }

    // ---- the omens

    /// <summary>A rat crosses the cellar, takes the coins that missed the well and runs away with them.</summary>
    private IEnumerator RatOmen(Func<bool> stop)
    {
        yield return Wait(0.15f, stop);
        RectTransform body = rat.rectTransform;
        float edge = ((RectTransform)transform).rect.width / 2f + body.rect.width;
        float ground = body.anchoredPosition.y;
        float mouthAt = loot.rectTransform.anchoredPosition.x;
        loot.sprite = gold ? coin[0] : gem;
        loot.enabled = false;
        rat.gameObject.SetActive(true);
        SoundManager.Play(Sfx.RatSqueak);
        float x = -edge;
        int taken = 0;
        int missing = Mathf.Min(missed.Length, pieces.Count - 1);
        float pause = 0f;
        while (x < edge && !stop())
        {
            float delta = Time.unscaledDeltaTime;
            if (pause > 0f)
            {
                // it looks at the player, caught in the act
                pause -= delta;
                rat.sprite = ratRun[1];
                if (pause <= 0f) SoundManager.Play(Sfx.RatSqueak, 1.25f);
            }
            else
            {
                x += ratSpeed * (taken >= missing ? 1.5f : 1f) * delta;
                rat.sprite = Frame(ratRun, x / 55f);
            }
            body.anchoredPosition = new Vector2(x, ground);
            // from the left to the right: the places are in this order in the prefab
            if (taken < missing && x + mouthAt >= Middle(missed[taken]).x)
            {
                pieces[taken].image.enabled = false;
                loot.enabled = true;
                SoundManager.Play(gold ? Sfx.Coins : Sfx.Pop, 1.2f, 0.6f);
                if (++taken == missing) pause = 0.4f;
            }
            yield return null;
        }
        for (int i = 0; i < missing; i++) pieces[i].image.enabled = false;
        rat.gameObject.SetActive(false);
    }

    /// <summary>One to five ghosts come out of the well, sway, and fade.</summary>
    private IEnumerator GhostsOmen(Func<bool> stop)
    {
        int count = Mathf.Clamp(GhostCount, 1, ghosts.Length);
        Vector2 well = Middle(mouth);
        Vector2[] places = new Vector2[count];
        bool[] out_ = new bool[count];
        for (int i = 0; i < count; i++) places[i] = ghosts[i].rectTransform.anchoredPosition;
        float end = ghostDuration + ghostDelay * (count - 1);
        for (float t = 0f; t < end && !stop(); t += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < count; i++)
            {
                float life = (t - i * ghostDelay) / ghostDuration;
                if (life < 0f || life > 1f)
                {
                    ghosts[i].gameObject.SetActive(false);
                    continue;
                }
                if (!out_[i])
                {
                    out_[i] = true;
                    ghosts[i].gameObject.SetActive(true);
                    light = 1f;
                    SoundManager.Play(Sfx.GhostWail, 1f + 0.11f * i, 0.8f);
                }
                float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(life / 0.55f), 3f);
                float sway = Mathf.Sin(life * 9f + i * 2f) * 34f * rise;
                RectTransform rect = ghosts[i].rectTransform;
                rect.anchoredPosition = Vector2.Lerp(well, places[i], rise) + new Vector2(sway, 170f * Mathf.Max(0f, life - 0.55f));
                rect.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, rise);
                rect.localRotation = Quaternion.Euler(0f, 0f, -sway * 0.2f);
                SetAlpha(ghosts[i], 0.88f * Mathf.Clamp01(life / 0.08f) * Mathf.Clamp01((1f - life) / 0.3f));
            }
            yield return null;
        }
        foreach (Image ghost in ghosts) ghost.gameObject.SetActive(false);
    }

    /// <summary>A grimoire rises from the well, opens, and its pages turn by themselves, faster and faster.</summary>
    private IEnumerator GrimoireOmen(Func<bool> stop)
    {
        Vector2 place = book.anchoredPosition;
        Vector2 well = Middle(mouth);
        List<Piece> signs = new List<Piece>();
        book.gameObject.SetActive(true);
        light = 1f;
        SoundManager.Play(Sfx.PortalOpen, 0.8f);
        float turned = 0f;
        float sounded = 0f;
        float nextSign = 0f;
        for (float t = 0f; t < bookDuration && !stop(); t += Time.unscaledDeltaTime)
        {
            float delta = Time.unscaledDeltaTime;
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 3f);
            float open = Mathf.SmoothStep(0f, 1f, (t - 0.4f) / 0.35f);
            float frenzy = Mathf.Clamp01((t - 0.7f) / 0.9f);
            float leave = Mathf.Clamp01((bookDuration - t) / 0.25f);
            book.anchoredPosition = Vector2.Lerp(well, place, rise)
                + new Vector2(0f, 14f * Mathf.Sin(t * 4f)) + Random.insideUnitCircle * 7f * frenzy;
            book.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, rise) * leave;
            // the left half is the mirror of the right one
            bookHalves[0].localScale = new Vector3(-Mathf.Max(0.05f, open), 1f, 1f);
            bookHalves[1].localScale = new Vector3(Mathf.Max(0.05f, open), 1f, 1f);
            SetAlpha(bookGlow, (0.3f + 0.6f * frenzy + 0.08f * Mathf.Sin(t * 31f)) * rise * leave);
            turned += pageSpeed * (0.35f + 0.65f * frenzy) * delta;
            for (int i = 0; i < pages.Length; i++)
            {
                bool shown = open >= 1f;
                pages[i].gameObject.SetActive(shown);
                float phase = Mathf.Repeat(turned + i / (float)pages.Length, 1f);
                pages[i].localScale = new Vector3(Mathf.Cos(phase * Mathf.PI), 1f + 0.1f * Mathf.Sin(phase * Mathf.PI), 1f);
                // the page standing up hides the others
                if (Mathf.Abs(phase - 0.5f) < 0.5f / pages.Length) pages[i].SetAsLastSibling();
            }
            if (open >= 1f && turned - sounded > 0.42f)
            {
                sounded = turned;
                SoundManager.Play(Sfx.PageTurn, 0.9f + 0.4f * frenzy);
            }
            nextSign -= delta * (4f + 26f * frenzy) * open;
            while (nextSign < 0f && open >= 1f)
            {
                nextSign += 1f;
                signs.Add(NewSign());
            }
            foreach (Piece sign in signs)
            {
                sign.phase += delta;
                float life = sign.phase / 0.9f;
                sign.rect.anchoredPosition = sign.held * (0.15f + life) + new Vector2(0f, 160f * life);
                SetAlpha(sign.image, Mathf.Clamp01(1f - life) * leave);
            }
            shake = Mathf.Max(shake, 6f * frenzy);
            light = Mathf.Max(light, 0.4f + 0.5f * frenzy);
            yield return null;
        }
        book.gameObject.SetActive(false);
    }

    private Piece NewSign()
    {
        Image image = Instantiate(rune, rune.transform.parent, false);
        image.gameObject.SetActive(true);
        image.rectTransform.localScale = Vector3.one * Random.Range(0.6f, 1.3f);
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0, 4) * 90f);
        Vector2 way = Random.insideUnitCircle.normalized;
        return new Piece { image = image, rect = image.rectTransform, held = way * Random.Range(260f, 560f) };
    }

    /// <summary>A pentacle is traced around the well, then the flames it lights consume the decor.</summary>
    private IEnumerator PentacleOmen(Func<bool> stop)
    {
        pentacle.gameObject.SetActive(true);
        fireLight.gameObject.SetActive(true);
        SetAlpha(fireLight, 0f);
        pentacle.fillAmount = 0f;
        SoundManager.Play(Sfx.ShadowRise);
        for (float t = 0f; t < traceDuration && !stop(); t += Time.unscaledDeltaTime)
        {
            float traced = t / traceDuration;
            pentacle.fillAmount = traced;
            SetAlpha(pentacle, 0.75f + 0.25f * Mathf.Sin(clock * 30f));
            SetAlpha(fireLight, 0.25f * traced);
            shake = Mathf.Max(shake, 5f * traced);
            yield return null;
        }
        pentacle.fillAmount = 1f;
        SetAlpha(pentacle, 1f);
        if (stop()) yield break;

        SoundManager.Play(Sfx.Blaze);
        shake = 24f;
        Vector2 well = Middle(mouth);
        float farthest = 1f;
        foreach (Image one in flames) farthest = Mathf.Max(farthest, Vector2.Distance(one.rectTransform.anchoredPosition, well));
        for (float t = 0f; t < burnDuration && !stop(); t += Time.unscaledDeltaTime)
        {
            float burnt = t / burnDuration;
            // slow to catch, then everything goes
            decor.material.SetFloat(Burn, Mathf.Pow(burnt, 1.2f));
            for (int i = 0; i < flames.Length; i++)
            {
                float born = 0.6f * Vector2.Distance(flames[i].rectTransform.anchoredPosition, well) / farthest;
                float age = (burnt - born) / 0.22f;
                flames[i].gameObject.SetActive(age > 0f);
                if (age <= 0f) continue;
                flames[i].sprite = Frame(flame, clock * 12f + i * 1.3f);
                float size = Mathf.Min(1f, age) * (1f + 0.08f * Mathf.Sin(clock * 11f + i));
                flames[i].rectTransform.localScale = new Vector3(i % 2 == 0 ? size : -size, size, 1f);
            }
            SetAlpha(fireLight, 0.35f + 0.25f * burnt + 0.06f * Mathf.Sin(clock * 27f));
            shake = Mathf.Max(shake, 4f + 8f * burnt);
            light = Mathf.Max(light, burnt);
            yield return null;
        }
    }

    /// <summary>
    /// Marius fishes a coin back out of the well, sees that he is seen, and lets it fall again as if nothing had happened.
    /// </summary>
    private IEnumerator FishingOmen(Func<bool> stop)
    {
        const float rises = 0.45f, casts = 0.75f, bites = 1.15f, pulled = 1.75f, seen = 1.95f, drops = 2.75f, leaves = 3.05f, end = 3.45f;
        Vector2 place = marius.anchoredPosition;
        Vector2 well = Middle(mouth);
        float tilt = rod.localEulerAngles.z;
        float hidden = marius.rect.height * 1.6f;
        Vector2 alertSize = alert.rectTransform.localScale;
        bait.sprite = gold ? coin[0] : gem;
        alert.gameObject.SetActive(false);
        marius.gameObject.SetActive(true);
        int step = 0;
        for (float t = 0f; t < end && !stop(); t += Time.unscaledDeltaTime)
        {
            float shown = Mathf.SmoothStep(0f, 1f, t / rises) * (1f - Mathf.SmoothStep(0f, 1f, (t - leaves) / (end - leaves)));
            marius.anchoredPosition = place - new Vector2(0f, hidden * (1f - shown));
            float pull = Mathf.SmoothStep(0f, 1f, (t - bites) / (pulled - bites));
            float drop = Mathf.Clamp01((t - drops) / (leaves - drops));
            // the rod shivers when it bites, and leans back to pull
            float bite = t > casts && t < bites ? Mathf.Sin(t * 60f) * 1.2f : 0f;
            rod.localRotation = Quaternion.Euler(0f, 0f, tilt + bite - 4f * pull * (1f - drop));

            Vector2 tip = Middle(rodTip);
            Vector2 up = new Vector2(tip.x + 40f * Mathf.Sin(t * 5f) * pull, Mathf.Lerp(well.y, tip.y - 130f, 0.85f));
            Vector2 hook = Vector2.Lerp(well, up, pull);
            bool cast = t >= rises && t < drops;
            line.gameObject.SetActive(cast);
            if (cast)
            {
                Vector2 foot = Vector2.Lerp(tip, hook, Mathf.Clamp01((t - rises) / (casts - rises)));
                Vector2 way = foot - tip;
                line.anchoredPosition = tip;
                line.sizeDelta = new Vector2(line.sizeDelta.x, way.magnitude);
                line.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, way));
            }
            bait.gameObject.SetActive(pull > 0f && drop < 1f);
            bait.rectTransform.anchoredPosition = Vector2.Lerp(hook, well, drop * drop);
            bait.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, pull * (1f - drop));

            bool startled = t >= seen && t < drops;
            alert.gameObject.SetActive(startled);
            alert.rectTransform.localScale = alertSize * (1f + 0.8f * Mathf.Clamp01(1f - (t - seen) / 0.15f));

            if (step == 0 && t >= casts) { step++; light = 0.4f; SoundManager.Play(Sfx.Pop, 0.7f); }
            if (step == 1 && t >= bites) { step++; light = 0.8f; SoundManager.Play(Sfx.Reel); }
            if (step == 2 && t >= seen) { step++; SoundManager.Play(Sfx.Error, 1.3f, 0.6f); }
            if (step == 3 && t >= leaves) { step++; light = 1f; SoundManager.Play(gold ? Sfx.Coins : Sfx.EyeGlint, 1f, 0.6f); }
            yield return null;
        }
        marius.gameObject.SetActive(false);
        line.gameObject.SetActive(false);
        bait.gameObject.SetActive(false);
    }

    /// <summary>The hand comes out of the well while the coins fly to it.</summary>
    private IEnumerator RaiseHand(Func<bool> stop)
    {
        RectTransform rect = skeletonHand.rectTransform;
        Vector2 place = rect.anchoredPosition;
        skeletonHand.sprite = handShapes[0];
        skeletonHand.gameObject.SetActive(true);
        rect.anchoredPosition = place - new Vector2(0f, rect.rect.height);
        light = 1f;
        shake = 14f;
        SoundManager.Play(Sfx.BoneCrack, 0.8f);
        const float duration = 0.6f;
        for (float t = 0f; t < duration && !stop(); t += Time.unscaledDeltaTime)
        {
            float risen = 1f - Mathf.Pow(1f - t / duration, 3f);
            rect.anchoredPosition = place - new Vector2(0f, rect.rect.height * (1f - risen));
            yield return null;
        }
        rect.anchoredPosition = place;
    }

    /// <summary>The hand of the skeleton closes on the coins, and takes them down.</summary>
    private IEnumerator HandOmen(Func<bool> stop)
    {
        RectTransform rect = skeletonHand.rectTransform;
        Vector2 place = rect.anchoredPosition;
        yield return Wait(0.2f, stop);
        skeletonHand.sprite = handShapes[1];
        foreach (Piece piece in pieces) piece.image.enabled = false;
        SoundManager.Play(Sfx.BoneCrack);
        SoundManager.Play(gold ? Sfx.Coins : Sfx.EyeGlint, 0.9f, 0.7f);
        shake = 26f;
        for (float t = 0f; t < 0.55f && !stop(); t += Time.unscaledDeltaTime)
        {
            // it savours its catch
            rect.anchoredPosition = place + new Vector2(9f * Mathf.Sin(t * 45f), 0f);
            yield return null;
        }
        for (float t = 0f; t < 0.4f && !stop(); t += Time.unscaledDeltaTime)
        {
            float down = t / 0.4f;
            rect.anchoredPosition = place - new Vector2(0f, rect.rect.height * down * down);
            light = Mathf.Max(light, down);
            yield return null;
        }
        skeletonHand.gameObject.SetActive(false);
        shake = 20f;
    }

    /// <summary>The coins stop in the air and the colors go, until the lightning strikes the well.</summary>
    private IEnumerator FrozenTimeOmen(Func<bool> stop)
    {
        greyed = new Material(decor.material);
        List<Graphic> changed = new List<Graphic>();
        foreach (Graphic graphic in stage.GetComponentsInChildren<Graphic>())
        {
            if (graphic == decor) continue;
            graphic.material = greyed;
            changed.Add(graphic);
        }
        frozen = true;
        SoundManager.Play(Sfx.TimeStop);
        int ticks = 0;
        for (float t = 0f; t < freezeDuration && !stop(); t += Time.unscaledDeltaTime)
        {
            float grey = Mathf.Clamp01(t / 0.15f);
            greyed.SetFloat(Grey, grey);
            decor.material.SetFloat(Grey, grey);
            // a clock, somewhere
            if (t > 0.35f + 0.3f * ticks)
            {
                SoundManager.Play(Sfx.Tick, ticks % 2 == 0 ? 0.6f : 0.5f);
                ticks++;
            }
            yield return null;
        }
        frozen = false;
        decor.material.SetFloat(Grey, 0f);
        foreach (Graphic graphic in changed) graphic.material = null;
        if (stop()) yield break;

        SoundManager.Play(Sfx.Thunder);
        lightning.gameObject.SetActive(true);
        shake = 48f;
        for (float t = 0f; t < 0.5f && !stop(); t += Time.unscaledDeltaTime)
        {
            float life = t / 0.5f;
            lightning.sprite = Frame(lightningShapes, t * 16f);
            SetAlpha(lightning, life < 0.6f ? 1f : (1f - life) / 0.4f);
            SetAlpha(flash, 0.9f * Mathf.Pow(1f - life, 3f));
            light = 1f;
            yield return null;
        }
        SetAlpha(flash, 0f);
        lightning.gameObject.SetActive(false);
    }

    // ---- the end

    /// <summary>The player falls in the well: what follows is the portal, on the other side.</summary>
    private IEnumerator Dive()
    {
        const float duration = 0.45f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float fall = t / duration;
            dive = 1f + 2.6f * fall * fall;
            light = 1f;
            SetAlpha(flash, fall * fall);
            yield return null;
        }
    }

    // ---- tools

    private static IEnumerator Wait(float duration, Func<bool> stop)
    {
        for (float t = 0f; t < duration && !stop(); t += Time.unscaledDeltaTime) yield return null;
    }

    /// <summary>The middle of an element, in the coordinates of the stage.</summary>
    private Vector2 Middle(RectTransform rect)
    {
        return stage.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
    }

    private static Sprite Frame(Sprite[] frames, float at)
    {
        return frames[Mathf.FloorToInt(Mathf.Repeat(at, frames.Length)) % frames.Length];
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = Mathf.Clamp01(alpha);
        graphic.color = color;
    }
}

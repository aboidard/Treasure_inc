using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the tutorial puts on top of the game (see TutorialManager), on a canvas of its own above every other one:
///   - Talk: Marius speaks. The screen is darkened, nothing else can be touched and the game is paused
///     (Time.timeScale = 0); a touch shows the whole line, a second one goes on. He may show an element, that the
///     darkness leaves out, but it cannot be touched.
///   - Point: Marius tells what to do. The screen is darkened but for a hole around the element to touch, which an
///     arrow shows: only this element can be touched, the game runs. Without an element (a screen still opening),
///     nothing can be touched.
///   - Wait: nothing is shown but nothing can be touched, while the server is asked.
/// The overlay steps aside while a message of the game (MessagePanel) or a summon (SummonAnimation) is shown, so
/// that they can be closed. Everything is built by code; the look comes from the scene (UIBuilder).
/// </summary>
public class TutorialOverlay : MonoBehaviour
{
    private const float dim = 0.68f;
    private const float holePadding = 14f;
    private const float charactersPerSecond = 55f;
    /// <summary>The height of the box of Marius at least; it grows when a line needs more.</summary>
    private const float dialogHeight = 470f;
    /// <summary>The room above the text (the name of Marius) and below it (the hint to go on).</summary>
    private const float textTop = 110f;
    private const float textBottom = 55f;
    private const float portraitSize = 330f;
    private const float margin = 30f;
    private static readonly Color arrowColor = new Color(1f, 0.8f, 0.15f);

    private enum Mode { Hidden, Talk, Point, Wait }

    private Mode mode = Mode.Hidden;
    private RectTransform root;
    private GameObject content;
    private readonly RectTransform[] shades = new RectTransform[4];
    private GameObject tapCatcher;
    private RectTransform arrow;
    private RectTransform dialog;
    private Text speech;
    private GameObject continueHint;
    private Button leaveButton;

    /// <summary>Whether Marius is talking, on any overlay: the game waits for the player to read him.</summary>
    public static bool IsTalking { get; private set; }

    private string line = "";
    private float shownCharacters;
    private Action onNext;
    // touches made right after Marius starts talking are ignored: a player who taps several times (to cheer an
    // expedition on, for instance) would skip the line without reading it
    private const float tapGuard = 0.7f;
    private float talkStart;
    private Func<RectTransform> target;

    /// <summary>Creates the overlay on a canvas of its own, scaled as the canvas of the game.</summary>
    public static TutorialOverlay Create()
    {
        GameObject go = new GameObject("TutorialOverlay", typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        // as the canvas of the scenes: the pixels of the pictures of the skin keep one size
        scaler.referencePixelsPerUnit = 300f;
        CanvasScaler model = UIBuilder.ModelText.canvas.rootCanvas.GetComponent<CanvasScaler>();
        if (model != null)
        {
            scaler.uiScaleMode = model.uiScaleMode;
            scaler.referenceResolution = model.referenceResolution;
            scaler.screenMatchMode = model.screenMatchMode;
            scaler.matchWidthOrHeight = model.matchWidthOrHeight;
        }
        go.AddComponent<GraphicRaycaster>();
        TutorialOverlay overlay = go.AddComponent<TutorialOverlay>();
        overlay.Build();
        return overlay;
    }

    private void Build()
    {
        root = GetComponent<RectTransform>();
        content = UIBuilder.Child("Content", root, Vector2.zero, Vector2.one).gameObject;

        for (int i = 0; i < shades.Length; i++)
        {
            shades[i] = UIBuilder.Child("Shade" + i, content.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            shades[i].pivot = Vector2.zero;
            // they take the touches made outside of the hole
            UIBuilder.Image(shades[i], null, new Color(0f, 0f, 0f, dim), true);
        }

        // over everything while Marius talks: a touch anywhere goes on
        RectTransform catcher = UIBuilder.Child("TapCatcher", content.transform, Vector2.zero, Vector2.one);
        Image catcherImage = UIBuilder.Image(catcher, null, new Color(0f, 0f, 0f, 0f), true);
        Button tap = catcher.gameObject.AddComponent<Button>();
        tap.targetGraphic = catcherImage;
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(OnTap);
        tapCatcher = catcher.gameObject;

        arrow = UIBuilder.Child("Arrow", content.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
        Image arrowImage = UIBuilder.Image(arrow, UIBuilder.PixelSprite(
            "...#####...",
            "...#####...",
            "...#####...",
            "...#####...",
            "...#####...",
            "###########",
            ".#########.",
            "..#######..",
            "...#####...",
            "....###....",
            ".....#....."), arrowColor, false);
        arrowImage.preserveAspect = true;
        Shadow arrowShadow = arrow.gameObject.AddComponent<Shadow>();
        arrowShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        arrowShadow.effectDistance = new Vector2(4f, -4f);

        BuildDialog();
        content.SetActive(false);
    }

    /// <summary>The box of Marius: his portrait on the left, his name and what he says on the right.</summary>
    private void BuildDialog()
    {
        dialog = UIBuilder.Child("Dialog", content.transform, new Vector2(0f, 0f), new Vector2(1f, 0f));
        dialog.pivot = new Vector2(0.5f, 0f);
        Image frame = UIBuilder.Panel(dialog, true);
        // a touch on the box goes on too, while Marius talks
        Button tap = dialog.gameObject.AddComponent<Button>();
        tap.targetGraphic = frame;
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => { if (mode == Mode.Talk) OnTap(); });

        // the box grows with the line (PlaceDialog): everything keeps its distance to the top, the text fills the rest
        RectTransform portrait = UIBuilder.Child("Marius", dialog, new Vector2(0.03f, 1f), new Vector2(0.3f, 1f));
        portrait.offsetMin = new Vector2(0f, -(30f + portraitSize));
        portrait.offsetMax = new Vector2(0f, -30f);
        Image portraitImage = UIBuilder.Image(portrait, Portrait(), Color.white, false);
        portraitImage.preserveAspect = true;

        RectTransform nameRect = UIBuilder.Child("Name", dialog, new Vector2(0.33f, 1f), new Vector2(0.95f, 1f));
        nameRect.offsetMin = new Vector2(0f, -(textTop - 5f));
        nameRect.offsetMax = new Vector2(0f, -25f);
        Text name = UIBuilder.Text(nameRect, UIBuilder.ModelText, "Marius", 52, TextAnchor.MiddleLeft);
        SkinText.Set(name, SkinColor.Highlight);
        RectTransform speechRect = UIBuilder.Child("Speech", dialog, new Vector2(0.33f, 0f), new Vector2(0.96f, 1f));
        speechRect.offsetMin = new Vector2(0f, textBottom);
        speechRect.offsetMax = new Vector2(0f, -textTop);
        speech = UIBuilder.Text(speechRect, UIBuilder.ModelText, "", 46, TextAnchor.UpperLeft);
        // the line is written letter by letter: its size must not change meanwhile
        speech.resizeTextForBestFit = false;
        speech.fontSize = 44;
        speech.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform hint = UIBuilder.Child("Continue", dialog, new Vector2(0.93f, 0f), new Vector2(0.98f, 0f));
        hint.offsetMin = new Vector2(0f, 14f);
        hint.offsetMax = new Vector2(0f, 50f);
        UIBuilder.Image(hint, UIBuilder.PixelSprite(
            "#######",
            ".#####.",
            "..###..",
            "...#..."), arrowColor, false).preserveAspect = true;
        continueHint = hint.gameObject;
    }

    /// <summary>Adds to the box of Marius a button that leaves him: without it, the player does what he asks.</summary>
    public void LetLeave(string label, Action onLeave)
    {
        if (leaveButton != null) return;
        RectTransform rect = UIBuilder.Child("Leave", dialog, new Vector2(0.6f, 1f), new Vector2(0.96f, 1f));
        rect.offsetMin = new Vector2(0f, -(textTop - 8f));
        rect.offsetMax = new Vector2(0f, -28f);
        leaveButton = UIBuilder.Button(rect, label, 38, () => onLeave());
        SkinButton.Set(leaveButton, true, leaveButton.GetComponentInChildren<Text>());
    }

    /// <summary>The portrait of Marius (Resources/Tutorial/marius), pixel art kept sharp.</summary>
    private static Sprite Portrait()
    {
        Texture2D texture = Resources.Load<Texture2D>("Tutorial/marius");
        if (texture == null)
        {
            Debug.LogError("Resources/Tutorial/marius is missing");
            return null;
        }
        texture.filterMode = FilterMode.Point;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>
    /// Marius says a line; onNext is called once the player touched the screen after reading it. shows is the element
    /// he talks about, if any.
    /// </summary>
    public void Talk(string text, Action onNext, Func<RectTransform> shows = null)
    {
        mode = Mode.Talk;
        target = shows;
        this.onNext = onNext;
        talkStart = Time.unscaledTime;
        Say(text);
    }

    /// <summary>
    /// Marius tells what to do, and only the element given by target can be touched (null: nothing can be). target is
    /// asked again at each frame: the element may move, appear or disappear.
    /// </summary>
    public void Point(string text, Func<RectTransform> target)
    {
        mode = Mode.Point;
        this.target = target;
        onNext = null;
        if (text != line) Say(text);
    }

    /// <summary>Nothing can be touched, and nothing shows it.</summary>
    public void Wait()
    {
        mode = Mode.Wait;
        target = null;
        onNext = null;
    }

    public void Hide()
    {
        mode = Mode.Hidden;
        target = null;
        onNext = null;
        content.SetActive(false);
        IsTalking = false;
        Time.timeScale = 1f;
    }

    private void Say(string text)
    {
        line = text ?? "";
        shownCharacters = 0f;
        speech.text = "";
    }

    private void OnTap()
    {
        if (mode != Mode.Talk) return;
        if (Time.unscaledTime - talkStart < tapGuard) return;
        if (shownCharacters < line.Length)
        {
            // the first touch shows the whole line
            shownCharacters = line.Length;
            speech.text = line;
            return;
        }
        Action next = onNext;
        onNext = null;
        SoundManager.Play(Sfx.Tick, 1.2f);
        next?.Invoke();
    }

    private void LateUpdate()
    {
        // hidden, it leaves the time alone: Marius may be talking on another overlay (MineGuide)
        if (mode == Mode.Hidden) return;
        bool aside = (MessagePanel.instance != null && MessagePanel.instance.messagePanel.activeInHierarchy)
            || SummonAnimation.IsPlaying;
        content.SetActive(!aside);
        // the game only stops while Marius talks
        IsTalking = !aside && mode == Mode.Talk;
        Time.timeScale = IsTalking ? 0f : 1f;
        if (aside) return;

        transform.SetAsLastSibling();
        if (shownCharacters < line.Length)
        {
            shownCharacters = Mathf.Min(line.Length, shownCharacters + charactersPerSecond * Time.unscaledDeltaTime);
            speech.text = line.Substring(0, Mathf.FloorToInt(shownCharacters));
        }
        continueHint.SetActive(mode == Mode.Talk && shownCharacters >= line.Length
            && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f);
        tapCatcher.SetActive(mode == Mode.Talk);
        dialog.gameObject.SetActive(mode != Mode.Wait);
        foreach (RectTransform shade in shades) shade.GetComponent<Image>().color = new Color(0f, 0f, 0f, mode == Mode.Wait ? 0f : dim);

        Rect area = root.rect;
        RectTransform element = mode != Mode.Wait ? target?.Invoke() : null;
        Rect? hole = element != null && element.gameObject.activeInHierarchy ? HoleOf(element) : (Rect?)null;
        Shade(area, hole);
        PlaceArrow(hole);
        PlaceDialog(area, hole);
    }

    /// <summary>The rectangle of the element in the coordinates of the overlay, a little wider.</summary>
    private Rect HoleOf(RectTransform element)
    {
        Canvas canvas = element.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        element.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector3 corner in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }
        return Rect.MinMaxRect(min.x - holePadding, min.y - holePadding, max.x + holePadding, max.y + holePadding);
    }

    /// <summary>Four shades around the hole; without a hole, the first one covers the whole screen.</summary>
    private void Shade(Rect area, Rect? hole)
    {
        if (hole == null)
        {
            Place(shades[0], area);
            for (int i = 1; i < shades.Length; i++) Place(shades[i], Rect.zero);
            return;
        }
        Rect h = hole.Value;
        float left = Mathf.Clamp(h.xMin, area.xMin, area.xMax);
        float right = Mathf.Clamp(h.xMax, area.xMin, area.xMax);
        float bottom = Mathf.Clamp(h.yMin, area.yMin, area.yMax);
        float top = Mathf.Clamp(h.yMax, area.yMin, area.yMax);
        Place(shades[0], Rect.MinMaxRect(area.xMin, top, area.xMax, area.yMax));
        Place(shades[1], Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, bottom));
        Place(shades[2], Rect.MinMaxRect(area.xMin, bottom, left, top));
        Place(shades[3], Rect.MinMaxRect(right, bottom, area.xMax, top));
    }

    private static void Place(RectTransform rect, Rect where)
    {
        rect.anchoredPosition = where.position;
        rect.sizeDelta = new Vector2(Mathf.Max(0f, where.width), Mathf.Max(0f, where.height));
    }

    /// <summary>The arrow above the hole, pointing down at it, or below it, pointing up, near the top of the screen.</summary>
    private void PlaceArrow(Rect? hole)
    {
        arrow.gameObject.SetActive(hole != null);
        if (hole == null) return;
        Rect h = hole.Value;
        float bob = Mathf.Sin(Time.unscaledTime * 6f) * 14f;
        bool above = h.yMax + arrow.sizeDelta.y + 40f < root.rect.yMax;
        float y = above ? h.yMax + arrow.sizeDelta.y / 2f + 10f + bob : h.yMin - arrow.sizeDelta.y / 2f - 10f - bob;
        arrow.anchoredPosition = new Vector2(h.center.x, y);
        arrow.localEulerAngles = new Vector3(0f, 0f, above ? 0f : 180f);
    }

    /// <summary>The box of Marius at the bottom of the screen, or at the top when the hole is in the bottom half.</summary>
    private void PlaceDialog(Rect area, Rect? hole)
    {
        bool atTop = hole != null && hole.Value.center.y < area.center.y;
        dialog.anchorMin = new Vector2(0f, atTop ? 1f : 0f);
        dialog.anchorMax = new Vector2(1f, atTop ? 1f : 0f);
        dialog.pivot = new Vector2(0.5f, atTop ? 1f : 0f);
        dialog.sizeDelta = new Vector2(-2f * margin, HeightFor(line));
        dialog.anchoredPosition = new Vector2(0f, atTop ? -margin * 3f : margin * 3f);
    }

    private string measuredLine;
    private float measuredWidth = -1f;
    private float measuredHeight;

    /// <summary>
    /// The height of the box for the whole line, measured before it is written letter by letter, so that the box
    /// keeps its size while the line appears.
    /// </summary>
    private float HeightFor(string text)
    {
        float width = speech.rectTransform.rect.width;
        if (text != measuredLine || !Mathf.Approximately(width, measuredWidth))
        {
            TextGenerationSettings settings = speech.GetGenerationSettings(new Vector2(width, 0f));
            float textHeight = speech.cachedTextGeneratorForLayout.GetPreferredHeight(text, settings) / speech.pixelsPerUnit;
            measuredLine = text;
            measuredWidth = width;
            measuredHeight = Mathf.Max(dialogHeight, textTop + textHeight + textBottom + 15f);
        }
        return measuredHeight;
    }

    private void OnDestroy()
    {
        IsTalking = false;
        Time.timeScale = 1f;
    }
}

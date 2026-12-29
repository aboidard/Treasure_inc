using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// When a chest of the story is opened and its expedition revealed new cases: the map appears, the fog lifts from
/// these cases for two seconds, then a touch anywhere closes it, and the loot shows. On a canvas of its own, above
/// the tutorial, and in unscaled time: the game may be paused meanwhile.
/// </summary>
public class StoryRevealOverlay : MonoBehaviour
{
    public const float FogTime = 2f;
    /// <summary>How long the new cases stay under their fog before it lifts: time to see where they are.</summary>
    public const float HoldTime = 0.8f;

    /// <summary>Whether a map is being revealed: it closes by itself, with a touch.</summary>
    public static bool IsPlaying { get; private set; }

    private bool closable;
    private bool closed;

    /// <summary>Plays the reveal of what the expedition did to the map, until the user closes it.</summary>
    public static IEnumerator Play(StoryMapAPI map, StoryOutcomeAPI outcome)
    {
        if (map == null || outcome == null || outcome.revealed == null || outcome.revealed.Count == 0) yield break;

        GameObject go = new GameObject("StoryRevealOverlay", typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // above the tutorial (500): it can be closed while Marius guides
        canvas.sortingOrder = 600;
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
        StoryRevealOverlay overlay = go.AddComponent<StoryRevealOverlay>();
        IsPlaying = true;
        List<Image> fogs = overlay.Build(map, outcome);
        // the overlay plays on itself: it closes, and goes, even if whoever waits for it stops meanwhile
        yield return overlay.StartCoroutine(overlay.Animate(fogs));
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private IEnumerator Animate(List<Image> fogs)
    {
        // the time is counted frame by frame, each frame at most 1/30 s: the first ones, slowed by the loading of the
        // map (its picture, the overlay), would otherwise eat the whole animation, and the map would show unveiled
        yield return null;
        float elapsed = 0f;
        while (elapsed < HoldTime)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            yield return null;
        }
        SoundManager.Play(Sfx.EventReach);
        elapsed = 0f;
        while (elapsed < FogTime)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            Lift(fogs, Mathf.Clamp01(elapsed / FogTime));
            yield return null;
        }
        foreach (Image fog in fogs) fog.gameObject.SetActive(false);
        closable = true;
        hint.gameObject.SetActive(true);
        while (!closed) yield return null;
        Destroy(gameObject);
    }

    /// <summary>The fog of the new cases at t (0 to 1) of its lifting: it fades and swells a little.</summary>
    public static void Lift(List<Image> fogs, float t)
    {
        float eased = t * t * (3f - 2f * t);
        foreach (Image fog in fogs)
        {
            Color color = fog.color;
            color.a = StoryMapStyle.Fog.a * (1f - eased);
            fog.color = color;
            fog.rectTransform.localScale = Vector3.one * (1f + 0.25f * eased);
        }
    }

    private Text hint;

    private List<Image> Build(StoryMapAPI map, StoryOutcomeAPI outcome)
    {
        RectTransform root = GetComponent<RectTransform>();
        // the whole screen takes the touch that closes it
        RectTransform shade = UIBuilder.Child("Shade", root, Vector2.zero, Vector2.one);
        UIBuilder.Image(shade, null, new Color(0f, 0f, 0f, 0.75f), true);
        Button close = shade.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(() => { if (closable) closed = true; });

        // the map and its texts in a blue panel, like the other screens of the game
        RectTransform box = UIBuilder.Child("Panel", root, new Vector2(0.03f, 0.32f), new Vector2(0.97f, 0.68f));
        Image panel = UIBuilder.Panel(box, false);

        UIBuilder.Text(UIBuilder.Child("Title", box, new Vector2(0.06f, 0.8f), new Vector2(0.94f, 0.95f)),
            UIBuilder.ModelText, L.T("story.reveal.title"), 64, TextAnchor.MiddleCenter);
        hint = UIBuilder.Text(UIBuilder.Child("Hint", box, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.16f)),
            UIBuilder.ModelText, L.T("story.reveal.close"), 40, TextAnchor.MiddleCenter);
        hint.gameObject.SetActive(false);

        // the map keeps the shape of its drawing (of its grid when it has none), as wide as the screen allows
        Sprite art = StoryMapStyle.Background(map.region);
        float aspect = art != null ? art.rect.width / art.rect.height : (float)map.columns / Mathf.Max(1, map.rows);
        RectTransform holder = UIBuilder.Child("Holder", box, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.78f));
        RectTransform frame = UIBuilder.Child("Map", holder, Vector2.zero, Vector2.one);
        AspectRatioFitter fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = aspect;
        UIBuilder.Image(frame, art, art != null ? Color.white : StoryMapStyle.Grid, false);

        HashSet<int> revealed = new HashSet<int>(outcome.revealed);
        List<Image> lifting = new List<Image>();
        for (int id = 0; id < map.columns * map.rows; id++)
        {
            int column = id % map.columns;
            int row = id / map.columns;
            RectTransform cell = UIBuilder.Child("Case" + id, frame,
                new Vector2((float)column / map.columns, 1f - (float)(row + 1) / map.rows),
                new Vector2((float)(column + 1) / map.columns, 1f - (float)row / map.rows));
            cell.offsetMin = new Vector2(2f, 2f);
            cell.offsetMax = new Vector2(-2f, -2f);
            bool explored = id == outcome.@case;
            Color paper = art != null ? StoryMapStyle.Clear : StoryMapStyle.Paper;
            Color highlight = art != null ? new Color(1f, 0.92f, 0.6f, 0.35f) : new Color(1f, 0.92f, 0.6f, 1f);
            UIBuilder.Image(cell, null, explored ? highlight : paper, false);

            StoryCaseAPI state = map.Case(id);
            bool isNew = revealed.Contains(id);
            if (isNew || state == null || !state.revealed)
            {
                Image fog = UIBuilder.Image(UIBuilder.Child("Fog", cell, Vector2.zero, Vector2.one), null,
                    StoryMapStyle.Fog, false);
                if (isNew) lifting.Add(fog);
            }
        }
        return lifting;
    }
}

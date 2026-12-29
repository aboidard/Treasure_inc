using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A banner at the top of the screen that tells the player something, for a few seconds, then leaves: a title, a
/// subtitle, and maybe a picture, a word in the corner and a gift. Several notices are shown one after the other, and
/// they wait while a game or an animation takes the whole screen. A touch closes the banner, and does what the notice says.
/// Laid out in the prefab Resources/Prefabs/NotificationBanner, on a canvas of its own above the windows.
/// </summary>
public class NotificationBanner : MonoBehaviour
{
    public class Notice
    {
        public string title;
        public string subtitle;
        /// <summary>A short word at the right of the title ("6/9"); may be null, as all that follows.</summary>
        public string corner;
        public Sprite icon;
        /// <summary>A small picture under the corner.</summary>
        public Sprite gift;
        public Action onTouch;
    }

    private const string Prefab = "Prefabs/NotificationBanner";

    private static NotificationBanner instance;

    public RectTransform window;
    public Button touch;
    public Text title;
    public Text subtitle;
    public Text corner;
    public Image icon;
    public Image gift;
    [Tooltip("How long a notice stays, in seconds")]
    public float duration = 3.5f;
    public float slideDuration = 0.25f;

    private readonly Queue<Notice> waiting = new Queue<Notice>();
    private Vector2 home;
    private Notice shown;
    private bool touched;

    /// <summary>Shows a notice, after those already waiting.</summary>
    public static void Show(Notice notice)
    {
        if (instance == null)
        {
            NotificationBanner model = Resources.Load<NotificationBanner>(Prefab);
            if (model == null)
            {
                Debug.LogError("Resources/" + Prefab + " not found : nothing is announced");
                return;
            }
            instance = Instantiate(model);
            instance.name = "NotificationBanner";
        }
        instance.waiting.Enqueue(notice);
    }

    private void Awake()
    {
        home = window.anchoredPosition;
        window.gameObject.SetActive(false);
        touch.onClick.AddListener(() => touched = true);
    }

    private static bool ScreenTaken => Match3Panel.IsOpen || SummonAnimation.IsPlaying || TutorialOverlay.IsTalking;

    private void Update()
    {
        if (shown == null && waiting.Count > 0 && !ScreenTaken) StartCoroutine(Play(waiting.Dequeue()));
    }

    private IEnumerator Play(Notice notice)
    {
        shown = notice;
        touched = false;
        title.text = notice.title;
        subtitle.text = notice.subtitle;
        corner.text = notice.corner ?? "";
        Fill(icon, notice.icon);
        Fill(gift, notice.gift);
        window.gameObject.SetActive(true);
        SoundManager.Play(Sfx.RankStamp);
        yield return Slide(0f, 1f);
        // the game may be paused meanwhile
        for (float left = duration; left > 0f && !touched; left -= Time.unscaledDeltaTime) yield return null;
        yield return Slide(1f, 0f);
        window.gameObject.SetActive(false);
        shown = null;
        if (touched) notice.onTouch?.Invoke();
    }

    private static void Fill(Image image, Sprite sprite)
    {
        image.gameObject.SetActive(sprite != null);
        image.sprite = sprite;
    }

    /// <summary>From 0, above the screen, to 1, at its place in the prefab.</summary>
    private IEnumerator Slide(float from, float to)
    {
        // its place is given from the middle of the screen: whatever the height, the banner leaves it
        float away = ((RectTransform)transform).rect.height / 2f - home.y + window.rect.height;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / slideDuration)
        {
            Place(Mathf.Lerp(from, to, t), away);
            yield return null;
        }
        Place(to, away);
    }

    private void Place(float place, float away)
    {
        window.anchoredPosition = home + new Vector2(0f, away * (1f - place) * (1f - place));
    }
}

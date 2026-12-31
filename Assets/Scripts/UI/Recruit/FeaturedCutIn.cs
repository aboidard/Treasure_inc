using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The announcement of a featured character (see CharacterAPI.featured) during a summoning, right before the portal
/// takes the color of its rank: everything goes dark, its head rises as a shadow, then its eyes open and glint.
/// The prefab Resources/Prefabs/FeaturedCutIn holds the layout, the pictures and the timings, to be set in the
/// editor; the code only shows the character and plays the movement. Where its eyes are, and their color, come from
/// CharacterPortraits.eyes.
/// </summary>
public class FeaturedCutIn : MonoBehaviour
{
    private const string Prefab = "Prefabs/FeaturedCutIn";

    /// <summary>An eye: its root is placed on the eye of the portrait, its size and what it holds are those of the prefab.</summary>
    [Serializable]
    public class Eye
    {
        public RectTransform root;
        [Tooltip("The shape of the eye: it opens from its middle")]
        public Image iris;
        [Tooltip("The light around the eye")]
        public Image glow;
        [Tooltip("The star of the glint")]
        public Image star;
        [Tooltip("The line of light across the glint")]
        public Image streak;
    }

    [SerializeField] private CanvasGroup group;
    [Tooltip("The dim light behind the head: without it, the shadow would not be seen")]
    [SerializeField] private Image aura;
    [Tooltip("The portrait of the character: its color is the color of the shadow")]
    [SerializeField] private Image portrait;
    [SerializeField] private Eye left;
    [SerializeField] private Eye right;

    [Header("Timings, in seconds from the start")]
    [SerializeField] private float darkness = 0.25f;
    [SerializeField] private float headStart = 0.2f;
    [SerializeField] private float headDuration = 0.8f;
    [SerializeField] private float eyesOpen = 1.05f;
    [SerializeField] private float eyesDuration = 0.12f;
    [SerializeField] private float firstGlint = 1.1f;
    [SerializeField] private float secondGlint = 1.75f;
    [SerializeField] private float glintDuration = 0.55f;
    [SerializeField] private float end = 2.4f;

    [Header("Movement")]
    [Tooltip("How far under its place the head starts")]
    [SerializeField] private float rise = 110f;
    [Tooltip("How much the head has grown at the end")]
    [SerializeField] private float zoom = 0.07f;

    private Vector2 headPlace;
    private float auraAlpha;
    private bool ready;

    /// <summary>Creates it, hidden, in the summoning; null when the prefab is missing.</summary>
    public static FeaturedCutIn Create(Transform parent)
    {
        FeaturedCutIn model = Resources.Load<FeaturedCutIn>(Prefab);
        if (model == null)
        {
            Debug.LogWarning("Resources/" + Prefab + " not found: the featured characters are not announced");
            return null;
        }
        FeaturedCutIn created = Instantiate(model, parent, false);
        created.name = "FeaturedCutIn";
        created.gameObject.SetActive(false);
        return created;
    }

    /// <summary>Plays the announcement of a character, until its end or until "interrupted" says so.</summary>
    public IEnumerator Play(int num, Func<bool> interrupted)
    {
        if (!Prepare(num)) yield break;
        gameObject.SetActive(true);
        Pose(0f);
        SoundManager.Play(Sfx.ShadowRise);
        int glints = 0;
        for (float t = 0f; t < end && !interrupted(); t += Time.unscaledDeltaTime)
        {
            Pose(t);
            if (glints == 0 && t >= firstGlint || glints == 1 && t >= secondGlint)
            {
                SoundManager.Play(Sfx.EyeGlint, glints == 0 ? 1f : 1.12f);
                glints++;
            }
            yield return null;
        }
        gameObject.SetActive(false);
    }

    /// <summary>Puts the character in place; false when its portrait or its eyes are not known by this client.</summary>
    public bool Prepare(int num)
    {
        CharacterEyes eyes = CharacterArt.Eyes(num);
        Sprite sprite = CharacterArt.Portrait(num);
        if (eyes == null || sprite == null) return false;
        if (!ready)
        {
            headPlace = portrait.rectTransform.anchoredPosition;
            auraAlpha = aura.color.a;
            ready = true;
        }
        portrait.sprite = sprite;
        Place(left, eyes.left, eyes.color, sprite);
        Place(right, eyes.right, eyes.color, sprite);
        return true;
    }

    private static void Place(Eye eye, Vector2 pixel, Color color, Sprite sprite)
    {
        Vector2 anchor = new Vector2(pixel.x / sprite.rect.width, 1f - pixel.y / sprite.rect.height);
        eye.root.anchorMin = anchor;
        eye.root.anchorMax = anchor;
        eye.root.anchoredPosition = Vector2.zero;
        eye.iris.color = Color.Lerp(color, Color.white, 0.35f);
        eye.glow.color = color;
        eye.star.color = Color.Lerp(color, Color.white, 0.85f);
        eye.streak.color = Color.Lerp(color, Color.white, 0.5f);
    }

    /// <summary>Everything as it is at this time of the announcement.</summary>
    public void Pose(float t)
    {
        group.alpha = Mathf.Clamp01(t / darkness);

        float risen = Mathf.Clamp01((t - headStart) / headDuration);
        float eased = 1f - Mathf.Pow(1f - risen, 3f);
        portrait.rectTransform.anchoredPosition = headPlace + new Vector2(0f, -rise * (1f - eased));
        portrait.rectTransform.localScale = Vector3.one * (1f + zoom * Mathf.Clamp01(t / end));
        SetAlpha(portrait, risen);
        SetAlpha(aura, auraAlpha * eased * (1f + 0.12f * Mathf.Sin(t * 5f)));

        float open = Mathf.Clamp01((t - eyesOpen) / eyesDuration);
        float glint = Mathf.Max(Glint(t - firstGlint), Glint(t - secondGlint));
        // the second glint turns the other way
        float turn = t < secondGlint ? (t - firstGlint) * 70f : (secondGlint - t) * 70f;
        Light(left, open, glint, turn, t);
        Light(right, open, glint, -turn, t);
    }

    /// <summary>The strength of a glint at a time since its start: it bursts, then fades.</summary>
    private float Glint(float since)
    {
        if (since <= 0f || since >= glintDuration) return 0f;
        float life = since / glintDuration;
        return life < 0.25f ? life / 0.25f : 1f - (life - 0.25f) / 0.75f;
    }

    private static void Light(Eye eye, float open, float glint, float turn, float t)
    {
        eye.iris.rectTransform.localScale = new Vector3(1f, open, 1f);
        SetAlpha(eye.iris, open);
        // the eyes flicker between the glints
        SetAlpha(eye.glow, open * Mathf.Clamp01(0.5f + 0.12f * Mathf.Sin(t * 23f) + 0.4f * glint));
        eye.glow.rectTransform.localScale = Vector3.one * (1f + 0.5f * glint);
        eye.star.rectTransform.localScale = Vector3.one * glint;
        eye.star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
        eye.streak.rectTransform.localScale = new Vector3(glint, 1f, 1f);
        SetAlpha(eye.streak, glint * 0.85f);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = Mathf.Clamp01(alpha);
        graphic.color = color;
    }
}

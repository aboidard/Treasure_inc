using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gallery under the hideout, on the return screen of the mine (object "Convoy" of its content): the carts come in
/// with the character in the first one, pulled by the cable of the winch, and go on their way up once the bill is paid.
/// The place of Train is the one where a convoy of four carts stops; a shorter one stops in the middle as well.
/// </summary>
public class MineConvoyBand : MonoBehaviour
{
    public RectTransform train;
    public MineConvoyView convoy;
    [Tooltip("In the first cart, drawn behind it")]
    public Image hero;
    public float arriveSeconds = 1.1f;
    public float leaveSeconds = 0.8f;
    [Tooltip("The jolts of the carts on the rails, and the step of the moves: one pixel of the drawing")]
    public float pixel = 3f;

    private Vector2 rest;
    private float[] cartRest;
    private float stop;

    private void Awake() => Remember();

    private void Remember()
    {
        if (cartRest != null) return;
        rest = train.anchoredPosition;
        cartRest = new float[convoy.carts.Length];
        for (int i = 0; i < cartRest.Length; i++) cartRest[i] = convoy.carts[i].rectTransform.anchoredPosition.y;
    }

    /// <param name="who">the character, null when he is not known (a game of an earlier launch)</param>
    public void Arrive(int carts, bool empty, Sprite who)
    {
        Remember();
        StopAllCoroutines();
        convoy.Show(carts, empty);
        hero.sprite = who;
        hero.enabled = who != null;
        float step = convoy.carts.Length > 1
            ? convoy.carts[0].rectTransform.anchoredPosition.x - convoy.carts[1].rectTransform.anchoredPosition.x : 0f;
        stop = rest.x - step * (convoy.carts.Length - carts) / 2f;
        Place(stop - Width, true);
        StartCoroutine(Roll(stop - Width, stop, arriveSeconds, true));
    }

    /// <summary>The convoy goes out on the right.</summary>
    public IEnumerator Leave()
    {
        StopAllCoroutines();
        return Roll(stop, stop + Width, leaveSeconds, false);
    }

    private float Width => ((RectTransform)transform).rect.width;

    private IEnumerator Roll(float from, float to, float seconds, bool braking)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            Place(Mathf.Lerp(from, to, braking ? 1f - (1f - k) * (1f - k) : k * k), true);
            yield return null;
        }
        Place(to, false);
    }

    private void Place(float x, bool rolling)
    {
        train.anchoredPosition = new Vector2(Mathf.Round(x / pixel) * pixel, rest.y);
        for (int i = 0; i < cartRest.Length; i++)
        {
            // one cart after the other goes over the joint of the rails
            bool jolt = rolling && Mathf.FloorToInt(Time.unscaledTime / 0.09f + i) % 3 == 0;
            RectTransform cart = convoy.carts[i].rectTransform;
            cart.anchoredPosition = new Vector2(cart.anchoredPosition.x, cartRest[i] + (jolt ? pixel : 0f));
        }
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>The layout when the prefab is missing; also the starting point of the one of the prefab.</summary>
    public static MineConvoyBand Build(RectTransform root)
    {
        root.gameObject.AddComponent<RectMask2D>();
        MineConvoyBand band = root.gameObject.AddComponent<MineConvoyBand>();
        // three units for a pixel of the drawings; wider than any screen, the mask cuts it
        UIBuilder.Image(UIBuilder.Child("Gallery", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1980f, 240f)), null, new Color(0.1f, 0.09f, 0.13f), false);
        band.train = UIBuilder.Child("Train", root, new Vector2(0.5f, 0f), new Vector2(0f, 39f), new Vector2(618f, 180f));
        band.train.pivot = new Vector2(0.5f, 0f);
        // the cable goes from the first cart to beyond the edge, wherever the convoy is
        RectTransform cable = UIBuilder.Child("Cable", band.train, new Vector2(1f, 0f), new Vector2(0f, 39f), new Vector2(1200f, 6f));
        cable.pivot = new Vector2(0f, 0.5f);
        cable.anchoredPosition = new Vector2(-15f, 39f);
        UIBuilder.Image(cable, null, new Color(0.55f, 0.47f, 0.35f), false);
        RectTransform rider = UIBuilder.Child("Hero", band.train, new Vector2(1f, 0f), new Vector2(-72f, 78f), new Vector2(126f, 126f));
        rider.pivot = new Vector2(0.5f, 0f);
        band.hero = UIBuilder.Image(rider, null, Color.white, false);
        band.hero.preserveAspect = true;
        band.hero.enabled = false;
        RectTransform carts = UIBuilder.Child("Carts", band.train, Vector2.zero, Vector2.one);
        band.convoy = MineConvoyView.Build(carts, new Vector2(144f, 123f), -158f, 546f);
        band.convoy.missing = Color.clear;
        return band;
    }
}

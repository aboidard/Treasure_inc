using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The item on the anvil of the forge: the player taps it to forge it. Each tap is a blow of the hammer, which rings,
/// throws sparks and fills the bar; Forged is called at the last one. Laid out in the prefab of the forge, over its
/// confirmation ("Anvil" of Resources/Prefabs/ForgePanel); the tap zone is its child that takes the touches.
/// </summary>
public class ForgeAnvil : MonoBehaviour, IPointerDownHandler
{
    private const float punchDuration = 0.25f;
    private const float fillSpeed = 12f;

    [Tooltip("How many taps forge an item")]
    [Min(1)] public int blows = 10;
    public HammerSparks sparks;
    [Tooltip("At each blow, the first then the last")]
    public Vector2Int sparksPerBlow = new Vector2Int(10, 24);
    public GameObject bar;
    [Tooltip("Its right anchor follows the blows")]
    public RectTransform fill;

    /// <summary>The last blow was struck.</summary>
    public event Action Forged;

    private RectTransform icon;
    private RectTransform glow;
    private int struck;
    private float punchedAt;
    private float filled;

    /// <summary>Whether the item still waits for blows.</summary>
    public bool IsWaiting => isActiveAndEnabled && struck < blows;

    /// <summary>Whether the item still shakes from the last blow.</summary>
    public bool IsShaking => Time.unscaledTime - punchedAt < punchDuration;

    /// <summary>Puts an item on the anvil: the bar is empty.</summary>
    public void Begin(RectTransform icon, RectTransform glow)
    {
        this.icon = icon;
        this.glow = glow;
        struck = 0;
        punchedAt = float.NegativeInfinity;
        SetFill(0f);
        sparks.Clear();
        bar.SetActive(true);
        gameObject.SetActive(true);
    }

    /// <summary>The forged item comes out: the bar goes, and the item is left to the caller.</summary>
    public void End()
    {
        bar.SetActive(false);
        Rest();
        icon = null;
        glow = null;
    }

    public void OnPointerDown(PointerEventData touch)
    {
        if (IsWaiting) Strike();
    }

    private void Strike()
    {
        struck++;
        punchedAt = Time.unscaledTime;
        float done = struck / (float)blows;
        // never twice the same ring, a little higher as the item takes shape
        SoundManager.Play(Sfx.Hammer, 0.92f + 0.16f * done + UnityEngine.Random.Range(-0.03f, 0.03f));
        sparks.Burst(Mathf.RoundToInt(Mathf.Lerp(sparksPerBlow.x, sparksPerBlow.y, done)));
        if (struck == blows) Forged?.Invoke();
    }

    void Update()
    {
        if (icon == null) return;
        SetFill(Mathf.MoveTowards(filled, struck / (float)blows, Time.unscaledDeltaTime * fillSpeed / blows));
        if (IsShaking)
        {
            float punch = 1f - (Time.unscaledTime - punchedAt) / punchDuration;
            // flattened by the hammer, then back to its shape
            icon.localScale = new Vector3(1f + 0.22f * punch * punch, 1f - 0.18f * punch * punch, 1f);
            icon.localRotation = Quaternion.Euler(0f, 0f, (struck % 2 == 0 ? 7f : -7f) * punch);
            glow.localScale = Vector3.one * (1f + 0.4f * punch);
            return;
        }
        // it asks for the next blow
        Rest();
        glow.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f));
        if (IsWaiting) icon.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f));
    }

    private void Rest()
    {
        if (icon == null) return;
        icon.localScale = Vector3.one;
        icon.localRotation = Quaternion.identity;
    }

    private void SetFill(float ratio)
    {
        filled = ratio;
        fill.anchorMax = new Vector2(ratio, fill.anchorMax.y);
    }
}

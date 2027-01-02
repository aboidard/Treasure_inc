using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What a character drawn brings, under its name: its stars, then the star gained and what it gives, or the gauge to the
/// next star, or the tokens of a duplicate in excess. The look and the places are in the prefab
/// Resources/Prefabs/Awakening/SummonStars; SummonAnimation plays it.
/// </summary>
public class SummonStars : MonoBehaviour
{
    private const string Prefab = "Prefabs/Awakening/SummonStars";
    /// <summary>Above this many duplicates between two stars, the gauge is a single bar.</summary>
    private const int maxSegments = 10;

    public CanvasGroup group;
    public StarRow row;
    [Tooltip("The light behind the star gained")]
    public Image glow;
    public Text headline;
    [Tooltip("What the star, or the tier, gives")]
    public Text gain;
    public RectTransform gauge;
    public SummonGaugeSegment segmentModel;
    [Tooltip("The tokens of a duplicate in excess")]
    public GameObject tokensRow;
    public Text tokens;
    public Text next;

    public Color newColor = Color.white;
    public Color duplicateColor = Color.white;
    public Color starColor = Color.white;
    public Color nextColor = Color.white;

    private readonly List<SummonGaugeSegment> segments = new List<SummonGaugeSegment>();
    private SummonGaugeSegment gained;
    private RectTransform lighted;

    public static SummonStars Create(Transform parent)
    {
        SummonStars model = Resources.Load<SummonStars>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no stars");
            return null;
        }
        SummonStars stars = Instantiate(model, parent, false);
        stars.name = model.name;
        // drawn by code, like the light of the portal
        stars.glow.sprite = FxSprites.Soft;
        stars.gameObject.SetActive(false);
        return stars;
    }

    /// <summary>The character as it was before the draw: nothing says yet what the draw brings.</summary>
    public void Prepare(DrawAPI draw)
    {
        gameObject.SetActive(true);
        group.alpha = 0f;
        glow.gameObject.SetActive(false);
        row.Show((draw.stars ?? 0) - (draw.starGained ? 1 : 0), draw.MaxStars);
        foreach (Image star in row.stars) star.rectTransform.localScale = Vector3.one;
        headline.text = draw.isNew ? L.T("summon.new") : L.F("summon.duplicate", draw.copies);
        headline.color = draw.isNew ? newColor : duplicateColor;
        headline.rectTransform.localScale = Vector3.one;
        gain.gameObject.SetActive(false);
        gauge.gameObject.SetActive(false);
        tokensRow.SetActive(false);
        next.gameObject.SetActive(false);
    }

    /// <summary>The star the draw lit.</summary>
    public RectTransform LightStar(DrawAPI draw)
    {
        row.Show(draw.stars.Value, draw.MaxStars);
        RectTransform star = row.stars[Mathf.Clamp(draw.stars.Value - 1, 0, row.stars.Length - 1)].rectTransform;
        glow.gameObject.SetActive(true);
        lighted = star;
        headline.text = draw.IsAwakened ? L.T("summon.awakened") : L.T("summon.star." + draw.stars.Value);
        headline.color = starColor;
        return star;
    }

    // the star moves with the layout of the column
    private void LateUpdate()
    {
        if (lighted != null && glow.gameObject.activeSelf) glow.rectTransform.position = lighted.position;
    }

    /// <summary>What the tiers reached by the draw give; nothing most of the time.</summary>
    public bool ShowGain(DrawAPI draw)
    {
        bool any = draw.BrokeATier;
        gain.gameObject.SetActive(any);
        if (any) gain.text = string.Join("\n", draw.tiersReached.Select(tier => tier.Describe()));
        return any;
    }

    /// <summary>The line at the bottom; hidden when there is nothing to say.</summary>
    public void ShowNext(string text, bool gold = false)
    {
        next.gameObject.SetActive(!string.IsNullOrEmpty(text));
        next.text = text ?? "";
        next.color = gold ? starColor : nextColor;
    }

    public void ShowTokens(int count)
    {
        headline.text = L.T("summon.at_max");
        headline.color = duplicateColor;
        tokensRow.SetActive(true);
        tokens.text = "+" + UIBuilder.Number(count);
    }

    /// <summary>The gauge from the last star to the next one, as it was before the draw (see FillGauge).</summary>
    public void ShowGauge(DrawAPI draw)
    {
        foreach (SummonGaugeSegment segment in segments)
        {
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            segment.gameObject.SetActive(false);
            Destroy(segment.gameObject);
        }
        segments.Clear();
        segmentModel.gameObject.SetActive(false);
        gauge.gameObject.SetActive(true);
        bool several = draw.StarSpan <= maxSegments;
        int count = several ? draw.StarSpan : 1;
        for (int i = 0; i < count; i++)
        {
            SummonGaugeSegment segment = Instantiate(segmentModel, segmentModel.transform.parent, false);
            segment.gameObject.SetActive(true);
            int before = Mathf.Max(0, draw.StarProgress - 1);
            segment.Fill(several ? (i < before ? 1f : 0f) : before / (float)draw.StarSpan, false);
            segments.Add(segment);
        }
        gained = several ? segments[Mathf.Clamp(draw.StarProgress - 1, 0, count - 1)] : segments[0];
    }

    /// <summary>The duplicate just drawn enters the gauge.</summary>
    /// <param name="progress">from 0 to 1</param>
    public void FillGauge(DrawAPI draw, float progress)
    {
        if (gained == null || draw.StarProgress < 1) return;
        bool several = segments.Count > 1 || draw.StarSpan == 1;
        gained.Fill(several ? progress : (draw.StarProgress - 1 + progress) / draw.StarSpan, true);
    }
}

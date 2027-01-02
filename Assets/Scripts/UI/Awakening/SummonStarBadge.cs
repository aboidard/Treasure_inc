using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What a draw brings, on its card among the draws of a summoning: a star, where the character is from the next one, or
/// tokens. A copy of the prefab Resources/Prefabs/Awakening/SummonStarBadge, over the card.
/// </summary>
public class SummonStarBadge : MonoBehaviour
{
    private const string Prefab = "Prefabs/Awakening/SummonStarBadge";

    [Tooltip("Over the portrait, for a star gained")]
    public Text title;
    [Tooltip("At the bottom of the card")]
    public GameObject band;
    public Image star;
    public Text text;
    public Image token;
    public Color starColor = Color.white;
    public Color progressColor = Color.white;

    public static void Create(RectTransform cell, DrawAPI draw)
    {
        SummonStarBadge model = Resources.Load<SummonStarBadge>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no badge");
            return;
        }
        SummonStarBadge badge = Instantiate(model, cell, false);
        badge.name = model.name;
        badge.Show(draw);
    }

    private void Show(DrawAPI draw)
    {
        bool tokens = draw.duplicateTokens > 0;
        title.gameObject.SetActive(draw.starGained);
        title.text = L.T(draw.IsAwakened ? "summon.awakened_badge" : "summon.star_badge");
        star.gameObject.SetActive(draw.starGained);
        token.gameObject.SetActive(tokens);
        text.color = draw.starGained ? starColor : progressColor;
        if (draw.starGained) text.text = L.T("awakening.short." + draw.stars.Value);
        else if (tokens) text.text = "+" + UIBuilder.Number(draw.duplicateTokens);
        else if (draw.IsAwakened) text.text = L.T("summon.max");
        else if (draw.HasStars && !draw.isNew) text.text = draw.StarProgress + "/" + draw.StarSpan;
        else band.SetActive(false);
    }
}

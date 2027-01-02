using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Under the draws of a summoning, what they bring together: the stars gained, the tokens of the duplicates in excess.
/// A copy of the prefab Resources/Prefabs/Awakening/SummonTotals, which holds its place under two rows of cards.
/// </summary>
public class SummonTotals : MonoBehaviour
{
    private const string Prefab = "Prefabs/Awakening/SummonTotals";

    public Text stars;
    public GameObject tokensRow;
    public Text tokens;

    /// <param name="lower">how much lower than its place in the prefab</param>
    public static void Create(Transform parent, List<DrawAPI> draws, float lower)
    {
        int gained = draws.Count(draw => draw.starGained);
        int earned = draws.Sum(draw => draw.duplicateTokens);
        if (gained == 0 && earned == 0) return;
        SummonTotals model = Resources.Load<SummonTotals>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no totals");
            return;
        }
        SummonTotals totals = Instantiate(model, parent, false);
        totals.name = model.name;
        ((RectTransform)totals.transform).anchoredPosition += Vector2.down * lower;
        totals.stars.gameObject.SetActive(gained > 0);
        totals.stars.text = L.N("summon.stars_gained", gained);
        totals.tokensRow.SetActive(earned > 0);
        totals.tokens.text = L.F("summon.duplicate_tokens", UIBuilder.Number(earned));
    }
}

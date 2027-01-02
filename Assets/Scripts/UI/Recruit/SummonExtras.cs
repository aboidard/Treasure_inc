using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the recruitment shows around the portal: the button of its characters and their chances, the gauge of the guarantee
/// ("SS ou mieux garanti dans N tirages"), the tokens each draw gives, the button of the exchange with the tokens of the
/// user, and the ribbon of the daily discount on the button of one draw. Laid out in the prefab
/// Resources/Prefabs/SummonExtras, over the whole panel; the code fills it. Each part hides when it has nothing to say.
/// </summary>
public class SummonExtras : MonoBehaviour
{
    private const string Prefab = "Prefabs/SummonExtras";

    [Header("The chances")]
    public Button ratesButton;
    public Text ratesLabel;

    [Header("The daily discount")]
    [Tooltip("On the button of one draw, while the discount is still to use today")]
    public GameObject discountRibbon;
    public Text discountLabel;

    [Header("The guarantee")]
    public GameObject gauge;
    public Text gaugeText;
    [Tooltip("Its width follows the draws made, by its right anchor")]
    public RectTransform gaugeFill;

    [Header("The tokens")]
    public GameObject earned;
    public Text earnedText;
    public Button exchangeButton;
    public Text exchangeLabel;
    public Text balance;

    private int gaugeSize;
    private int earnedSize;

    /// <summary>The extras over the panel of the recruitment; null when the prefab is missing.</summary>
    public static SummonExtras Create(Transform panel, Action onExchange, Action onRates)
    {
        SummonExtras model = Resources.Load<SummonExtras>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no chances, guarantee, exchange nor ribbon");
            return null;
        }
        SummonExtras extras = Instantiate(model, panel, false);
        extras.name = model.name;
        extras.gaugeSize = extras.gaugeText.fontSize;
        extras.earnedSize = extras.earnedText.fontSize;
        extras.exchangeButton.onClick.AddListener(() => onExchange());
        extras.ratesButton.onClick.AddListener(() => onRates());
        extras.Show(null, null);
        return extras;
    }

    private static bool GivesTokens(PortalAPI portal) => portal != null && (portal.tokens ?? 0) > 0;

    /// <param name="portal">the portal shown; null: none</param>
    /// <param name="summons">null until the server told them, and with an older server</param>
    public void Show(PortalAPI portal, SummonsAPI summons)
    {
        ratesButton.gameObject.SetActive(portal != null);
        ratesLabel.text = L.T("recruit.rates");
        discountRibbon.SetActive(CharacterManager.Instance.HasDiscount(portal));
        discountLabel.text = L.T("recruit.discount");

        bool guarantee = portal?.pity != null && summons != null;
        gauge.SetActive(guarantee);
        if (guarantee)
        {
            int made = 0;
            summons.pity?.TryGetValue(portal.id, out made);
            // past the threshold when it was lowered since: the next draw is the one
            int left = Mathf.Clamp(portal.pity.draws - made, 1, portal.pity.draws);
            string rank = portal.pity.rank == "SSS" ? CharacterRank.Colored("SSS")
                : L.F("recruit.pity.rank", CharacterRank.Colored(portal.pity.rank));
            gaugeText.fontSize = gaugeSize;
            gaugeText.text = L.F(L.Plural("recruit.pity", left), rank, UIBuilder.Number(left));
            UIBuilder.FitOneLine(gaugeText);
            gaugeFill.anchorMax = new Vector2(1f - (left - 1f) / portal.pity.draws, gaugeFill.anchorMax.y);
        }

        earned.SetActive(GivesTokens(portal));
        if (GivesTokens(portal))
        {
            earnedText.fontSize = earnedSize;
            earnedText.text = L.N("recruit.tokens", portal.tokens.Value);
            UIBuilder.FitOneLine(earnedText);
        }

        // nothing to exchange while no portal gives tokens, unless the user kept some
        bool exchange = summons != null && (summons.tokens > 0 || CharacterManager.Instance.portals.Exists(GivesTokens));
        exchangeButton.gameObject.SetActive(exchange);
        if (!exchange) return;
        exchangeLabel.text = L.T("exchange.title");
        balance.text = UIBuilder.Number(summons.tokens);
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The exchange: the tokens earned with the draws buy a character of the open portals. A window over the recruitment,
/// laid out in the prefab Resources/Prefabs/SummonExchangePanel (the places, and the model of a line); the code fills it.
/// The server gives the characters and their prices; an exchange leaves the guarantees of the portals as they are.
/// </summary>
public class SummonExchangePanel : Panel
{
    private const string Prefab = "Prefabs/SummonExchangePanel";

    public static SummonExchangePanel instance;

    public Text title;
    public Text hint;
    public Text balance;
    public ScrollRect list;
    public SummonExchangeRow rowModel;
    [Tooltip("In the place of the list when it is empty")]
    public Text status;

    private bool loading;

    /// <summary>Puts the panel of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static SummonExchangePanel Create(GameObject crewPanel)
    {
        SummonExchangePanel model = Resources.Load<SummonExchangePanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no exchange");
            return null;
        }
        Transform source = crewPanel.transform;
        SummonExchangePanel created = Instantiate(model, source.parent, false);
        created.name = "SummonExchangePanel";
        created.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return created;
    }

    public static void Open()
    {
        if (instance != null && !instance.IsOpen()) instance.Show();
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    protected override void WillStart()
    {
        title.text = L.T("exchange.title");
        hint.text = L.T("exchange.hint");
        rowModel.gameObject.SetActive(false);
    }

    protected override void WillShow()
    {
        list.verticalNormalizedPosition = 1f;
        // read again at each opening: a character enters the exchange at its date
        loading = true;
        Render();
        CharacterManager.Instance.LoadSummons(ok =>
        {
            loading = false;
            if (IsOpen()) Render();
            if (ok) RecruitPanel.instance.RenderIfOpen();
        });
    }

    private void Render()
    {
        Transform rows = rowModel.transform.parent;
        for (int i = rows.childCount - 1; i >= 0; i--)
        {
            GameObject row = rows.GetChild(i).gameObject;
            if (row == rowModel.gameObject) continue;
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            row.SetActive(false);
            Destroy(row);
        }
        SummonsAPI summons = CharacterManager.Instance.summons;
        List<ExchangeOfferAPI> offers = summons?.characters ?? new List<ExchangeOfferAPI>();
        balance.text = UIBuilder.Number(summons?.tokens ?? 0);
        status.text = offers.Count > 0 ? "" : L.T(loading ? "common.loading" : summons == null ? "exchange.error.failed" : "exchange.none");
        // the strongest first, like the chances
        foreach (ExchangeOfferAPI offer in offers.OrderByDescending(o => CharacterRank.Tier(o.rank)).ThenBy(o => o.num))
        {
            Instantiate(rowModel, rows, false).Fill(offer, summons.tokens, () => Ask(offer));
        }
    }

    private void Ask(ExchangeOfferAPI offer)
    {
        int tokens = CharacterManager.Instance.summons.tokens;
        string text = L.F("exchange.confirm", L.N("count.token", offer.price), offer.DisplayName)
            + "\n" + L.F("exchange.left", L.N("count.token", tokens - offer.price));
        // what one more copy brings; only its number from an older server
        string stars = offer.copies == 0 ? null : offer.nextStarIn == 1 ? L.F("exchange.star", Awakening.StarName(offer.stars.Value + 1)) : offer.NextStarText;
        if (stars != null) text += "\n\n" + stars;
        else if (offer.copies > 0) text += "\n\n" + L.F("exchange.duplicate", offer.copies);
        Navigation.Ask(L.T("exchange.title"), text, L.T("exchange.button"), () => Buy(offer));
    }

    private void Buy(ExchangeOfferAPI offer)
    {
        CharacterManager manager = CharacterManager.Instance;
        if (manager.isBusy || SummonAnimation.IsPlaying) return;
        manager.Exchange(offer, response =>
        {
            if (response?.draw == null)
            {
                // refused: the list and the balance may have changed meanwhile
                if (IsOpen()) Render();
                RecruitPanel.instance.RenderIfOpen();
                return;
            }
            SummonAnimation.Show(panel.transform, response.draw, () =>
            {
                manager.summons = response.summons;
                if (IsOpen()) Render();
                RecruitPanel.instance.RenderIfOpen();
                TeamPanel.instance.RenderIfOpen();
            });
        });
    }
}

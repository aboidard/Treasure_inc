using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A character to buy with tokens: a copy of the model of the prefab SummonExchangePanel, filled by the code.</summary>
public class SummonExchangeRow : MonoBehaviour
{
    [Tooltip("Tinted with the color of the rank")]
    public Image portraitFrame;
    public Image portrait;
    public Text rank;
    public Text characterName;
    [Tooltip("New, at its maximum, or the duplicates missing for the next star")]
    public Text state;
    [Tooltip("The stars of a character the player has")]
    public StarRow stars;
    public GameObject priceRow;
    public Text price;
    public Button button;
    public Text buttonText;
    [Tooltip("Under the button: how many tokens are missing")]
    public Text missing;

    public void Fill(ExchangeOfferAPI offer, int tokens, Action onExchange)
    {
        Color rankColor = CharacterRank.Color(offer.rank);
        portraitFrame.color = new Color(rankColor.r, rankColor.g, rankColor.b, portraitFrame.color.a);
        portrait.sprite = CharacterArt.Portrait(offer.num);
        portrait.enabled = portrait.sprite != null;
        rank.text = CharacterRank.Colored(offer.rank);
        characterName.text = offer.DisplayName;
        state.text = offer.IsComplete ? L.T("exchange.max")
            : offer.copies == 0 ? L.T("exchange.new") : offer.NextStarText ?? L.F("exchange.duplicate", offer.copies);
        stars.Show(offer.copies > 0 ? offer : null);
        AwakenedFrame.Set(portraitFrame, offer.copies > 0 && offer.IsAwakened);
        int lacking = offer.price - tokens;
        priceRow.SetActive(!offer.IsComplete);
        price.text = UIBuilder.Number(offer.price);
        button.gameObject.SetActive(!offer.IsComplete);
        button.interactable = lacking <= 0;
        buttonText.text = L.T("exchange.button");
        missing.gameObject.SetActive(!offer.IsComplete && lacking > 0);
        missing.text = lacking > 0 ? L.N("exchange.missing", lacking) : "";
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onExchange());
        gameObject.SetActive(true);
    }
}

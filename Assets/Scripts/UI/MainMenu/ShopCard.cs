using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Something on a shelf of the shop: a mystery chest, an equipment of the day or a treasure map. Its look is in the
/// prefab of the shop (the models ChestCard, OfferCard and MapCard of Resources/Prefabs/ShopPanel); the code copies a
/// model and fills it.
/// </summary>
public class ShopCard : MonoBehaviour
{
    private static readonly Color priceColor = new Color(1f, 0.88f, 0.45f);
    private static readonly Color tooDearColor = new Color(1f, 0.45f, 0.4f);

    [Tooltip("Tinted with the color of the rarity")]
    public Image glow;
    public Image icon;
    public Text title;
    public Text price;
    [Tooltip("The currency of the price: the gem or the coins")]
    public Image gem;
    [Tooltip("One more line: how many maps the user has... May be missing")]
    public Text detail;
    [Tooltip("Covers the card once it is sold")]
    public GameObject sold;
    public Text soldText;
    public Button button;

    public void Fill(Sprite picture, string name, Rarity rarity, int cost, string currency, UnityAction onClick)
    {
        Color color = Item.getRarityColor(rarity);
        glow.color = new Color(color.r, color.g, color.b, glow.color.a);
        icon.sprite = picture;
        title.text = name;
        price.text = UIBuilder.Number(cost);
        price.color = ShopManager.Balance(currency) >= cost ? priceColor : tooDearColor;
        gem.gameObject.SetActive(true);
        gem.sprite = ShopManager.IsGems(currency) ? Gems.Icon : Coins.Icon;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onClick);
        SetSold(false, "");
        gameObject.SetActive(true);
    }

    public void SetSold(bool isSold, string text)
    {
        sold.SetActive(isSold);
        soldText.text = text;
        price.gameObject.SetActive(!isSold);
        if (isSold) gem.gameObject.SetActive(false);
        button.interactable = !isSold;
    }
}

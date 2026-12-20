using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The shop, opened from the menu of the crew (CrewMenu). One page that scrolls, with four shelves:
///   - the potion of experience, as many as wanted, kept in the inventory until it is used;
///   - the mystery chests: an equipment of a known rarity, unknown until the chest opens, as many as wanted;
///   - the equipments of the day: six windows, each sold once, replaced at midnight (a countdown tells when);
///   - the treasure maps: each rarity once a day.
/// The whole layout is the prefab Resources/Prefabs/ShopPanel: places, sizes, colors and the models of the cards are set
/// in the editor; the code only copies the models and fills them. The prices and the offers come from the server
/// (ShopManager).
/// </summary>
public class ShopPanel : Panel
{
    private const string Prefab = "Prefabs/ShopPanel";
    // the chest shakes for this long at least, even when the server answers at once
    private const float minShakeDuration = 1.1f;
    private const float shakePeriod = 0.28f;

    public static ShopPanel instance;

    [Header("Texts")]
    public Text title;
    public Text balance;
    public Text potionsTitle;
    public Text mysteryTitle;
    public Text mysteryHint;
    public Text dailyTitle;
    public Text countdown;
    public Text mapsTitle;
    public Text status;

    [Header("Shelves, and the model of their cards")]
    public ScrollRect page;
    public Transform potionsShelf;
    public ShopCard potionModel;
    public Transform mysteryShelf;
    public ShopCard chestModel;
    public Transform dailyShelf;
    public ShopCard offerModel;
    public Transform mapsShelf;
    public ShopCard mapModel;

    [Header("Mystery chests, from common to epic")]
    public Sprite[] chests;

    [Header("Confirmation and opening")]
    public GameObject overlay;
    public Text overlayTitle;
    public Image overlayGlow;
    public Image overlayIcon;
    public Text overlayText;
    public GameObject overlayButtons;
    public Button buyButton;
    public Text buyText;
    public Button cancelButton;
    public Text cancelText;

    private ShopOrder order;
    private Rarity orderRarity;
    private bool buying;
    private bool loading;

    /// <summary>Puts the shop of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static ShopPanel Create(GameObject crewPanel)
    {
        ShopPanel model = Resources.Load<ShopPanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no shop");
            return null;
        }
        Transform source = crewPanel.transform;
        ShopPanel shop = Instantiate(model, source.parent, false);
        shop.name = "ShopPanel";
        shop.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        // the panels close each other through this list
        List<Panel> panels = UIManager.instance.panels.ToList();
        panels.Add(shop);
        UIManager.instance.panels = panels.ToArray();
        return shop;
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

    protected override void WillStart()
    {
        title.text = L.T("menu.shop");
        potionsTitle.text = L.T("shop.potions");
        mysteryTitle.text = L.T("shop.mystery");
        mysteryHint.text = L.T("shop.mystery_hint");
        dailyTitle.text = L.T("shop.daily");
        mapsTitle.text = L.T("shop.maps");
        buyText.text = L.T("shop.buy");
        cancelText.text = L.T("common.cancel");
        buyButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(CloseOverlay);
        if (overlayGlow.sprite == null) overlayGlow.sprite = FxSprites.Soft;
        potionModel.gameObject.SetActive(false);
        chestModel.gameObject.SetActive(false);
        offerModel.gameObject.SetActive(false);
        mapModel.gameObject.SetActive(false);
        CloseOverlay();
    }

    /// <summary>Opens the shop, unless it is already open.</summary>
    public void OpenShop()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        UIManager.instance.setCameraPosition(CameraMovement.POSITION_CREW);
        // a purchase interrupted by another panel: the item is already in the inventory
        StopAllCoroutines();
        CloseOverlay();
        page.verticalNormalizedPosition = 1f;
        Render();
        Reload();
    }

    private void Reload()
    {
        if (loading) return;
        loading = true;
        ShopManager.Instance.Load(ok =>
        {
            loading = false;
            if (!IsOpen()) return;
            if (ok) Render();
            else
            {
                // nothing to sell without the server
                ShopManager.Instance.shop = null;
                Render();
                status.text = L.T("shop.closed");
            }
        });
    }

    void Update()
    {
        if (overlay.activeSelf && !buying)
        {
            overlayGlow.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f));
        }
        if (ShopManager.Instance.shop == null) return;
        float left = ShopManager.Instance.SecondsLeft;
        countdown.text = left > 0f ? L.F("shop.renewed_in", Quest.Duration(left)) : L.T("shop.renewing");
        // a new day: new equipments, but never under a purchase
        if (left <= 0f && !overlay.activeSelf) Reload();
    }

    private void Render()
    {
        balance.text = L.F("forge.gold", L.Money(Inventory.Instance.CurrentMoney));
        ShopAPI shop = ShopManager.Instance.shop;
        status.text = shop == null ? L.T("common.loading") : "";
        page.gameObject.SetActive(shop != null);
        if (shop == null) return;

        Clear(potionsShelf, potionModel);
        // an older server sells no potion
        bool potions = shop.potions != null && shop.potions.Count > 0;
        potionsTitle.gameObject.SetActive(potions);
        potionsShelf.gameObject.SetActive(potions);
        foreach (ShopPotionAPI potion in shop.potions ?? new List<ShopPotionAPI>())
        {
            Sprite picture = ItemManager.instance.PickSprite(potion.graphics);
            string name = L.T("item.xp_potion.name");
            ShopCard card = Copy(potionModel, potionsShelf);
            card.Fill(picture, name, Rarity.Rare, potion.price, potion.currency,
                () => Ask(new ShopOrder { shelf = ShopManager.Potion }, picture, name, L.T("item.xp_potion.desc"),
                    Rarity.Rare, potion.price, potion.currency));
            card.detail.text = L.T("xp_boost.used.title");
        }

        Clear(mysteryShelf, chestModel);
        foreach (ShopChestAPI chest in shop.mystery)
        {
            Rarity rarity = ParseRarity(chest.rarity);
            Sprite picture = ChestOf(rarity);
            string name = RarityName(chest.rarity);
            Copy(chestModel, mysteryShelf).Fill(picture, name, rarity, chest.price, chest.currency,
                () => Ask(new ShopOrder { shelf = ShopManager.Mystery, rarity = chest.rarity }, picture,
                    L.F("shop.chest", name.ToLower(L.Culture)), L.T("shop.chest_hint"), rarity, chest.price, chest.currency));
        }

        Clear(dailyShelf, offerModel);
        foreach (ShopOfferAPI offer in shop.daily)
        {
            Item item = Item.CreateItemAPI(offer.item);
            ShopCard card = Copy(offerModel, dailyShelf);
            string stats = "<b>" + Equipment.SlotName(item.Slot) + "</b>\n" + Equipment.Describe(item.stats);
            card.Fill(item.graphics, item.DisplayName, item.rarity, offer.price, offer.currency,
                () => Ask(new ShopOrder { shelf = ShopManager.Daily, slot = offer.slot, day = shop.day }, item.graphics,
                    item.GetColoredName(), stats, item.rarity, offer.price, offer.currency));
            card.detail.text = L.Capitalized(RarityName(offer.item.rarity));
            if (offer.sold) card.SetSold(true, L.T("shop.sold"));
        }

        Clear(mapsShelf, mapModel);
        foreach (ShopMapAPI map in shop.maps)
        {
            Rarity rarity = ParseRarity(map.rarity);
            Sprite picture = ItemManager.instance.PickSprite(map.graphics);
            string key = "item.treasure_map." + map.rarity;
            ShopCard card = Copy(mapModel, mapsShelf);
            card.Fill(picture, RarityName(map.rarity), rarity, map.price, map.currency,
                () => Ask(new ShopOrder { shelf = ShopManager.Map, rarity = map.rarity }, picture,
                    L.T(key + ".name"), L.T(key + ".desc"), rarity, map.price, map.currency));
            card.detail.text = L.F("shop.owned", map.owned);
            if (map.left <= 0) card.SetSold(true, L.T("shop.tomorrow"));
        }
    }

    private static ShopCard Copy(ShopCard model, Transform shelf)
    {
        return Instantiate(model, shelf, false);
    }

    /// <summary>Removes the cards of a shelf, but not their model.</summary>
    private static void Clear(Transform shelf, ShopCard model)
    {
        for (int i = shelf.childCount - 1; i >= 0; i--)
        {
            GameObject card = shelf.GetChild(i).gameObject;
            if (card == model.gameObject) continue;
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            card.SetActive(false);
            Destroy(card);
        }
    }

    private Sprite ChestOf(Rarity rarity)
    {
        int index = rarity == Rarity.Common ? 0 : rarity == Rarity.Uncommon ? 1 : rarity == Rarity.Rare ? 2 : 3;
        return chests[Mathf.Min(index, chests.Length - 1)];
    }

    private static Rarity ParseRarity(string rarity)
    {
        return (Rarity)System.Enum.Parse(typeof(Rarity), rarity, true);
    }

    private static string RarityName(string rarity)
    {
        return L.Capitalized(Gift.RarityName(rarity.ToLowerInvariant(), false) ?? rarity);
    }

    // ---- the confirmation, then the opening

    private void Ask(ShopOrder wanted, Sprite picture, string name, string text, Rarity rarity, int price, string currency)
    {
        if (buying || ShopManager.Instance.isBusy) return;
        int owned = ShopManager.Balance(currency);
        if (owned < price)
        {
            bool gems = ShopManager.IsGems(currency);
            MessagePanel.instance.DisplayMessage(L.T(gems ? "error.no_gems.title" : "error.no_gold.title"),
                L.F("shop.poor", ShopManager.Amount(price, currency), UIBuilder.Number(owned)));
            return;
        }
        order = wanted;
        orderRarity = rarity;
        overlayTitle.text = name;
        overlayIcon.sprite = picture;
        ResetIcon();
        overlayGlow.color = Glow(rarity);
        overlayText.text = text + "\n\n" + L.F("shop.confirm", ShopManager.Amount(price, currency));
        overlayButtons.SetActive(true);
        overlay.SetActive(true);
        SoundManager.Play(Sfx.PanelOpen);
    }

    private void CloseOverlay()
    {
        buying = false;
        order = null;
        overlay.SetActive(false);
    }

    private void Confirm()
    {
        if (order == null || buying || ShopManager.Instance.isBusy) return;
        StartCoroutine(Purchase(order));
    }

    /// <summary>
    /// The chest shakes harder and harder while the server answers, for a moment at least, then it bursts open on its
    /// item. An equipment of the day or a map, which the user already sees, is only paid.
    /// </summary>
    private IEnumerator Purchase(ShopOrder wanted)
    {
        buying = true;
        overlayButtons.SetActive(false);
        bool mystery = wanted.shelf == ShopManager.Mystery;
        overlayText.text = mystery ? L.T("shop.opening") : "";

        bool answered = false;
        Item bought = null;
        ShopManager.Instance.Buy(wanted, result =>
        {
            answered = true;
            bought = result;
        });

        RectTransform icon = overlayIcon.rectTransform;
        float start = Time.unscaledTime;
        int shake = 0;
        while (!answered || (mystery && bought != null && Time.unscaledTime - start < minShakeDuration))
        {
            if (mystery) SoundManager.Play(Sfx.Tick, 0.8f + 0.1f * Mathf.Min(shake, 8));
            shake++;
            float strength = mystery ? Mathf.Min(1f, 0.3f + 0.2f * shake) : 0f;
            float shakeStart = Time.unscaledTime;
            while (Time.unscaledTime - shakeStart < shakePeriod)
            {
                float t = (Time.unscaledTime - shakeStart) / shakePeriod;
                icon.localRotation = Quaternion.Euler(0f, 0f, 14f * strength * Mathf.Sin(t * Mathf.PI * 4f));
                overlayGlow.rectTransform.localScale = Vector3.one * (1f + 0.4f * strength * (1f - t));
                yield return null;
            }
        }
        ResetIcon();

        if (bought == null)
        {
            // the message of the error is already shown
            CloseOverlay();
            Render();
            yield break;
        }

        SoundManager.Play(mystery ? RevealSound(orderRarity) : Sfx.Coins);
        overlayIcon.sprite = bought.graphics;
        overlayTitle.text = bought.GetColoredName();
        overlayText.text = bought.IsEquipable ? "<b>" + Equipment.SlotName(bought.Slot) + "</b>" : "";
        float flash = mystery ? 0.7f : 0.35f;
        float flashStart = Time.unscaledTime;
        while (Time.unscaledTime - flashStart < flash)
        {
            float t = (Time.unscaledTime - flashStart) / flash;
            overlayGlow.rectTransform.localScale = Vector3.one * (1f + 1.2f * t);
            icon.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }

        CloseOverlay();
        Render();
        TeamPanel.instance.RenderIfOpen();
        LootPanel.instance.ShowItems(L.T("shop.bought"), new List<Item> { bought });
        // its stats, above the list of the items
        ItemInfoPanel.instance.ShowItemInfo(bought);
    }

    private void ResetIcon()
    {
        overlayIcon.rectTransform.localScale = Vector3.one;
        overlayIcon.rectTransform.localRotation = Quaternion.identity;
    }

    private static Color Glow(Rarity rarity)
    {
        Color color = Item.getRarityColor(rarity);
        return new Color(color.r, color.g, color.b, 0.8f);
    }

    private static Sfx RevealSound(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Legendary: return Sfx.RevealLegend;
            case Rarity.Epic: return Sfx.RevealEpic;
            case Rarity.Rare: return Sfx.RevealRare;
            default: return Sfx.RevealCommon;
        }
    }
}

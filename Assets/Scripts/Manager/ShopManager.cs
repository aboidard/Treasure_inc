using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The shop: what it sells today (Load) and the purchases (Buy). The server decides everything: the equipments of the
/// day, the content of the mystery chests and every price.
/// </summary>
public class ShopManager : MonoBehaviour
{
    public const string Potion = "potion";
    public const string Mystery = "mystery";
    public const string Daily = "daily";
    public const string Map = "map";

    private static ShopManager _Instance;

    /// <summary>The shop as the server last sent it; null until it was received.</summary>
    public ShopAPI shop;
    public bool isBusy = false;

    // when the equipments of the day are replaced, in the time of Time.realtimeSinceStartup
    private float renewedAt;

    public static ShopManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("ShopManager").AddComponent<ShopManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>How many seconds are left before the equipments of the day are replaced; 0 when they are over.</summary>
    public float SecondsLeft => Mathf.Max(0f, renewedAt - Time.realtimeSinceStartup);

    /// <summary>What the user has of a currency of the server: "money" (the gold) or "gems".</summary>
    public static int Balance(string currency)
    {
        return IsGems(currency) ? Inventory.Instance.CurrentGems : Inventory.Instance.CurrentMoney;
    }

    public static bool IsGems(string currency) => currency == "gems";

    /// <summary>"40 000 pièces", "10 gemmes".</summary>
    public static string Amount(int amount, string currency)
    {
        return IsGems(currency) ? Gems.Amount(amount) : Coins.Amount(amount);
    }

    /// <summary>Reads the shop of today, then calls onDone with true when it was received.</summary>
    public void Load(Action<bool> onDone = null)
    {
        StartCoroutine(Loading(onDone));
    }

    private IEnumerator Loading(Action<bool> onDone)
    {
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.GetJson(NetworkManager.shopEndPoint, (code, text) =>
        {
            status = code;
            response = text;
        });
        bool ok = status == 200;
        if (ok) Receive(JsonConvert.DeserializeObject<ShopAPI>(response));
        else Debug.LogWarning("Shop request failed (" + status + ") : " + response);
        onDone?.Invoke(ok);
    }

    /// <summary>
    /// Buys from the shop. onDone receives the new item, already in the inventory and paid, or null when nothing was
    /// bought (the message is already shown).
    /// </summary>
    public void Buy(ShopOrder order, Action<Item> onDone)
    {
        if (isBusy) return;
        StartCoroutine(Buying(order, onDone));
    }

    private IEnumerator Buying(ShopOrder order, Action<Item> onDone)
    {
        isBusy = true;
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.shopBuyEndPoint, order, (code, text) =>
        {
            status = code;
            response = text;
        });
        isBusy = false;

        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), Error(status, response));
            // what it sells is not what the user saw: sold already, or of the day before
            if (status == 409 || status == 410) yield return Loading(null);
            onDone?.Invoke(null);
            yield break;
        }
        ShopPurchase bought = JsonConvert.DeserializeObject<ShopPurchase>(response);
        Inventory.Instance.CurrentMoney = bought.money;
        Inventory.Instance.CurrentGems = bought.gems;
        Item item = Item.CreateItemAPI(bought.item);
        Inventory.Instance.AddItem(item);
        Receive(bought.shop);
        onDone?.Invoke(item);
    }

    private void Receive(ShopAPI received)
    {
        shop = received;
        renewedAt = Time.realtimeSinceStartup + received.resetIn;
    }

    private static string Error(long status, string response)
    {
        switch (status)
        {
            case 402: return L.T("shop.error.poor");
            case 409: return L.T("shop.error.renewed");
            case 410: return L.T("shop.error.sold_out");
            default:
                Debug.LogWarning("Purchase failed (" + status + ") : " + response);
                return L.T("shop.error.failed");
        }
    }
}

/// <summary>A purchase, as the API wants it: the shelf alone (potion), a rarity (mystery, map), or a slot and its day (daily).</summary>
[Serializable]
public class ShopOrder
{
    public string shelf { get; set; }
    public string rarity { get; set; }
    public int? slot { get; set; }
    public string day { get; set; }
}

/// <summary>The shop of the user for a day.</summary>
[Serializable]
public class ShopAPI
{
    public string day { get; set; }
    public int resetIn { get; set; }
    public List<ShopChestAPI> mystery { get; set; }
    public List<ShopOfferAPI> daily { get; set; }
    public List<ShopMapAPI> maps { get; set; }
    /// <summary>The potions of experience on sale; null from an older server.</summary>
    public List<ShopPotionAPI> potions { get; set; }
}

[Serializable]
public class ShopPotionAPI
{
    public int graphics { get; set; }
    public int price { get; set; }
    public string currency { get; set; }
}

[Serializable]
public class ShopChestAPI
{
    public string rarity { get; set; }
    public int price { get; set; }
    public string currency { get; set; }
}

[Serializable]
public class ShopOfferAPI
{
    public int slot { get; set; }
    public ItemAPI item { get; set; }
    public int price { get; set; }
    public string currency { get; set; }
    public bool sold { get; set; }
}

[Serializable]
public class ShopMapAPI
{
    public string rarity { get; set; }
    public int graphics { get; set; }
    public int price { get; set; }
    public string currency { get; set; }
    /// <summary>How many can still be bought today.</summary>
    public int left { get; set; }
    /// <summary>How many the user has.</summary>
    public int owned { get; set; }
}

/// <summary>The answer to a purchase: the new item, the balances and the shop afterwards.</summary>
[Serializable]
public class ShopPurchase
{
    public ItemAPI item { get; set; }
    public int money { get; set; }
    public int gems { get; set; }
    public ShopAPI shop { get; set; }
}

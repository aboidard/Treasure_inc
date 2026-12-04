using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// The forge: an ordinary item of the inventory becomes an equipment, for gold. The server decides everything: the
/// price of each rarity and the items it accepts, those whose sprite looks like an equipment (LoadCosts, the client
/// has none of them), and what the item becomes (Forge).
/// </summary>
public class ForgeManager : MonoBehaviour
{
    private static ForgeManager _Instance;

    /// <summary>The gold asked by rarity of the server ("common"... "legendary"); null until it was received.</summary>
    public Dictionary<string, int> costs;
    /// <summary>The sprites (graphicsId) of the items the forge accepts; null until they were received.</summary>
    public HashSet<int> sprites;
    public bool isBusy = false;

    public static ForgeManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("ForgeManager").AddComponent<ForgeManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>What forging the item costs; -1 while the prices are not known.</summary>
    public int CostOf(Item item)
    {
        if (costs == null || item == null) return -1;
        return costs.TryGetValue(RarityKey(item.rarity), out int cost) ? cost : -1;
    }

    /// <summary>Whether the forge accepts the item: an ordinary item whose sprite looks like an equipment.</summary>
    public bool CanForge(Item item)
    {
        return item != null && !item.IsEquipable && sprites != null && sprites.Contains(item.graphicsId);
    }

    /// <summary>The rarity as the server writes it.</summary>
    public static string RarityKey(Rarity rarity)
    {
        return rarity.ToString().ToLowerInvariant();
    }

    /// <summary>
    /// Reads the prices and the accepted sprites from the server, then calls onDone with true when they were received.
    /// </summary>
    public void LoadCosts(Action<bool> onDone = null)
    {
        StartCoroutine(ReadCosts(onDone));
    }

    private IEnumerator ReadCosts(Action<bool> onDone)
    {
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.GetJson(NetworkManager.forgeEndPoint, (code, text) =>
        {
            status = code;
            response = text;
        });
        bool ok = status == 200;
        if (ok)
        {
            ForgeInfo info = JsonConvert.DeserializeObject<ForgeInfo>(response);
            if (info?.costs != null && info.sprites != null)
            {
                sprites = new HashSet<int>(info.sprites);
                costs = info.costs;
            }
        }
        else
        {
            Debug.LogWarning("Forge request failed (" + status + ") : " + response);
        }
        onDone?.Invoke(ok && costs != null);
    }

    /// <summary>
    /// Forges an item of the inventory. onDone receives the item it became, which replaces it in the inventory once
    /// the gold of the user is up to date, or null when nothing was forged (the message is already shown).
    /// </summary>
    public void Forge(Item item, Action<Item> onDone)
    {
        if (isBusy) return;
        if (!Equipment.CanForge(item))
        {
            // the server would refuse it as well (422): a potion, a book... or an equipment already
            MessagePanel.instance.DisplayMessage("Erreur !", ForgeError(item != null && item.IsEquipable ? 409 : 422, item, null));
            onDone?.Invoke(null);
            return;
        }
        StartCoroutine(Forging(item, onDone));
    }

    private IEnumerator Forging(Item item, Action<Item> onDone)
    {
        isBusy = true;
        long status = 0;
        string response = null;
        string endPoint = String.Format(NetworkManager.forgeItemEndPoint, "{0}", item.id);
        yield return NetworkManager.Instance.PostJson(endPoint, new Dictionary<string, object>(), (code, text) =>
        {
            status = code;
            response = text;
        });
        isBusy = false;

        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage(status == 402 ? "Pas assez d'or" : "Erreur !", ForgeError(status, item, response));
            onDone?.Invoke(null);
            yield break;
        }

        ForgeResponse forged = JsonConvert.DeserializeObject<ForgeResponse>(response);
        Inventory.Instance.CurrentMoney = forged.money;
        Item made = Item.CreateItemAPI(forged.item);
        // the same place in the inventory: only what the item is has changed
        List<Item> inventory = Inventory.Instance.Items;
        int index = inventory.FindIndex(owned => owned.id == item.id);
        if (index >= 0) inventory[index] = made;
        else inventory.Add(made);
        onDone?.Invoke(made);
    }

    private string ForgeError(long status, Item item, string response)
    {
        switch (status)
        {
            case 402:
                int cost = CostOf(item);
                return "La forge demande " + (cost > 0 ? UIBuilder.Number(cost) + " pièces" : "plus d'or")
                    + " pour cet objet, vous n'en avez que " + UIBuilder.Number(Inventory.Instance.CurrentMoney) + ".\n"
                    + "Partez en expédition et vendez votre butin pour remplir vos coffres !";
            case 404: return "Cet objet n'est plus dans votre inventaire.";
            case 409: return "Cet objet est déjà un équipement.";
            case 422: return "La forge ne sait rien faire de cet objet : seuls les anneaux, amulettes, gemmes, armes et pièces d'armure se forgent.";
            default: return "La forge ne répond pas, veuillez réessayer ultérieurement !\n" + response;
        }
    }
}

/// <summary>What the forge asks, by rarity, and the sprites of the items it accepts.</summary>
[Serializable]
public class ForgeInfo
{
    public Dictionary<string, int> costs { get; set; }
    public List<int> sprites { get; set; }
}

/// <summary>The answer of the forge: the item it became, the gold left and the price paid.</summary>
[Serializable]
public class ForgeResponse
{
    public ItemAPI item { get; set; }
    public int money { get; set; }
    public int cost { get; set; }
}

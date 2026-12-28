using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// The forge: an ordinary item of the inventory becomes an equipment, for gold, ingots and cloth (Forge); ores become
/// ingots and plants become cloth (Refine). The server decides everything: the
/// price and the materials of each rarity and the items it accepts, those whose sprite looks like an equipment (LoadCosts, the client
/// has none of them), and what the item becomes (Forge).
/// </summary>
public class ForgeManager : MonoBehaviour
{
    private static ForgeManager _Instance;

    /// <summary>The gold asked by rarity of the server ("common"... "legendary"); null until it was received.</summary>
    public Dictionary<string, int> costs;
    /// <summary>The sprites (graphicsId) of the items the forge accepts; null until they were received.</summary>
    public HashSet<int> sprites;
    /// <summary>The kind of equipment ("helmet"...) each accepted sprite shows; null from an older server.</summary>
    public Dictionary<int, string> kinds;
    /// <summary>The materials asked, by kind of equipment then by rarity; null from an older server.</summary>
    public Dictionary<string, Dictionary<string, Dictionary<string, int>>> recipes;
    /// <summary>How many ores make an ingot, and how many plants a cloth.</summary>
    public int refining = 10;
    public bool isBusy = false;

    private static readonly Dictionary<string, int> nothing = new Dictionary<string, int>();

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

    /// <summary>The kind of equipment ("helmet", "shield"...) the item shows; null when it is not known.</summary>
    public string KindOf(Item item) => item != null && kinds != null && kinds.TryGetValue(item.graphicsId, out string kind) ? kind : null;

    /// <summary>The ingots and the cloth asked to forge the item, by key; empty when the server asks for none.</summary>
    public Dictionary<string, int> RecipeOf(Item item)
    {
        if (item != null && recipes != null && kinds != null && kinds.TryGetValue(item.graphicsId, out string kind)
            && recipes.TryGetValue(kind, out var byRarity) && byRarity.TryGetValue(RarityKey(item.rarity), out var recipe))
        {
            return recipe;
        }
        return nothing;
    }

    /// <summary>Whether the user has the ingots and the cloth to forge the item (the gold is another matter).</summary>
    public bool HasMaterialsFor(Item item)
    {
        foreach (KeyValuePair<string, int> needed in RecipeOf(item))
        {
            if (Inventory.Instance.Materials.Of(needed.Key) < needed.Value) return false;
        }
        return true;
    }

    /// <summary>How many ingots or cloths the user can make of an ore or a plant.</summary>
    public int CanMake(string material) => Inventory.Instance.Materials.Of(material) / refining;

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
                kinds = info.kinds;
                recipes = info.recipes;
                if (info.refining > 0) refining = info.refining;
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
            MessagePanel.instance.DisplayMessage(L.T("error.title"), ForgeError(item != null && item.IsEquipable ? 409 : 422, item, null));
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
            MessagePanel.instance.DisplayMessage(status == 402 ? L.T("error.no_gold.title") : L.T("error.title"), ForgeError(status, item, response));
            onDone?.Invoke(null);
            yield break;
        }

        ForgeResponse forged = JsonConvert.DeserializeObject<ForgeResponse>(response);
        Inventory.Instance.CurrentMoney = forged.money;
        if (forged.materials != null) Inventory.Instance.Materials.Take(forged.materials);
        Item made = Item.CreateItemAPI(forged.item);
        // the same place in the inventory: only what the item is has changed
        List<Item> inventory = Inventory.Instance.Items;
        int index = inventory.FindIndex(owned => owned.id == item.id);
        if (index >= 0) inventory[index] = made;
        else inventory.Add(made);
        PlayerActions.Counted();
        onDone?.Invoke(made);
    }

    /// <summary>
    /// Makes ingots of an ore, or cloth of a plant. onDone receives true once the materials of the user are up to date,
    /// false when nothing was made (the message is already shown).
    /// </summary>
    public void Refine(string material, int count, Action<bool> onDone)
    {
        if (isBusy) return;
        StartCoroutine(Refining(material, count, onDone));
    }

    private IEnumerator Refining(string material, int count, Action<bool> onDone)
    {
        isBusy = true;
        long status = 0;
        string response = null;
        var body = new Dictionary<string, object> { { "material", material }, { "count", count } };
        yield return NetworkManager.Instance.PostJson(NetworkManager.refineEndPoint, body, (code, text) =>
        {
            status = code;
            response = text;
        });
        isBusy = false;
        // 402: not enough of it, and what the user really has
        RefineResponse refined = status == 200 || status == 402 ? JsonConvert.DeserializeObject<RefineResponse>(response) : null;
        if (refined?.materials != null) Inventory.Instance.Materials = refined.materials;
        if (status != 200)
        {
            Debug.LogWarning("Refining failed (" + status + ") : " + response);
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T(status == 402 ? "forge.error.materials" : "forge.error.failed"));
        }
        onDone?.Invoke(status == 200);
    }

    private string ForgeError(long status, Item item, string response)
    {
        switch (status)
        {
            case 402:
                int cost = CostOf(item);
                return L.F("forge.poor", cost > 0 ? Coins.Amount(cost) : L.T("forge.more_gold"), UIBuilder.Number(Inventory.Instance.CurrentMoney))
                    + "\n" + L.T("forge.poor_hint");
            case 404: return L.T("error.item_gone");
            case 409: return L.T("forge.error.equipable");
            case 412: return L.T("forge.error.materials");
            case 422: return L.T("forge.error.not_forgeable");
            default: return L.T("forge.error.failed") + "\n" + response;
        }
    }
}

/// <summary>What the forge asks, by rarity, and the sprites of the items it accepts.</summary>
[Serializable]
public class ForgeInfo
{
    public Dictionary<string, int> costs { get; set; }
    public List<int> sprites { get; set; }
    public Dictionary<int, string> kinds { get; set; }
    public Dictionary<string, Dictionary<string, Dictionary<string, int>>> recipes { get; set; }
    public int refining { get; set; }
}

/// <summary>What was made of an ore or a plant, and all the materials of the user then.</summary>
[Serializable]
public class RefineResponse
{
    public string made { get; set; }
    public int count { get; set; }
    public MaterialsAPI materials { get; set; }
}

/// <summary>The answer of the forge: the item it became, the gold left, the price paid and the materials taken.</summary>
[Serializable]
public class ForgeResponse
{
    public ItemAPI item { get; set; }
    public int money { get; set; }
    public int cost { get; set; }
    public Dictionary<string, int> materials { get; set; }
}

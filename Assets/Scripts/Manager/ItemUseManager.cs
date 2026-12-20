using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// Uses an item of the inventory: a potion of experience is used up and gives its experience bonus (XpBoost). The
/// server decides: it refuses any other item (422).
/// </summary>
public class ItemUseManager : MonoBehaviour
{
    private static ItemUseManager _Instance;

    public bool isBusy = false;

    public static ItemUseManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("ItemUseManager").AddComponent<ItemUseManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>Whether the item can be used from its description.</summary>
    public static bool CanUse(Item item) => XpBoost.IsPotion(item);

    /// <summary>
    /// Uses the item; onDone receives true once it is out of the inventory and the bonus is up to date, false when
    /// nothing was used (the message is already shown).
    /// </summary>
    public void Use(Item item, Action<bool> onDone)
    {
        if (isBusy || item == null) return;
        StartCoroutine(Using(item, onDone));
    }

    private IEnumerator Using(Item item, Action<bool> onDone)
    {
        isBusy = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        string endPoint = String.Format(NetworkManager.useItemEndPoint, "{0}", item.id);
        yield return NetworkManager.Instance.PostJson(endPoint, new Dictionary<string, object>(), (code, text) =>
        {
            status = code;
            response = text;
        });
        Loader.instance.SetLoading(false);
        isBusy = false;

        if (status == 404)
        {
            // already used (on another device...): the inventory forgets it
            Inventory.Instance.Items.RemoveAll(owned => owned.id == item.id);
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), UseError(status, response));
            onDone?.Invoke(false);
            yield break;
        }

        UseItemResponse used = JsonConvert.DeserializeObject<UseItemResponse>(response);
        Inventory.Instance.Items.RemoveAll(owned => owned.id == item.id);
        XpBoost.Apply(used?.xpBoost);
        onDone?.Invoke(true);
    }

    private static string UseError(long status, string response)
    {
        switch (status)
        {
            case 404: return L.T("error.item_gone");
            case 422: return L.T("item.use.error.not_usable");
            default: return L.T("item.use.error.failed") + "\n" + response;
        }
    }
}

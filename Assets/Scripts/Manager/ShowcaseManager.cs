using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The showcase of the user: ten places where they show their finest equipments and treasures, in the hideout (Repaire).
/// As an item that is worn, an item that is shown is no longer in the inventory; the server says what is where, and the
/// inventory follows. An older server has no showcase: it stays empty and its panel does not open.
/// Changed is raised each time the places were received.
/// </summary>
public class ShowcaseManager : MonoBehaviour
{
    public const int Places = 10;

    private static ShowcaseManager _Instance;

    private Dictionary<int, Item> items = new Dictionary<int, Item>();
    /// <summary>One more at each login: an answer asked before it is about another player.</summary>
    private int session;

    /// <summary>The server answered: it has a showcase.</summary>
    public bool IsKnown { get; private set; }
    public bool IsBusy { get; private set; }
    public event Action Changed;

    public static ShowcaseManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("ShowcaseManager").AddComponent<ShowcaseManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>A player has just logged in: nothing is left of the showcase of another one.</summary>
    public static void Forget()
    {
        if (!_Instance) return;
        // a request under way ends by itself, and its answer is ignored
        _Instance.session++;
        _Instance.items = new Dictionary<int, Item>();
        _Instance.IsKnown = false;
        _Instance.Changed?.Invoke();
    }

    /// <summary>The item shown in a place, from 1 to Places; null when it is empty.</summary>
    public Item At(int place) => items.TryGetValue(place, out Item item) ? item : null;

    /// <summary>What can be shown: the equipments and the treasures, not what is used up.</summary>
    public static bool CanShow(Item item) => ItemCategories.Of(item) != ItemCategory.Consumable;

    /// <summary>Reads the showcase from the server, without the loading screen nor any message.</summary>
    public void Refresh() => StartCoroutine(Request(NetworkManager.showcaseEndPoint, null, null));

    /// <summary>Shows an item of the inventory; the one that was in this place goes back to the inventory.</summary>
    /// <param name="onDone">called with true when it is done; otherwise the message is already shown</param>
    public void Expose(int place, Item item, Action<bool> onDone = null) =>
        Change(NetworkManager.exposeItemEndPoint, place, new ExposeItemRequest { itemId = item.id }, onDone);

    /// <summary>Empties a place: its item goes back to the inventory.</summary>
    public void Remove(int place, Action<bool> onDone = null) =>
        Change(NetworkManager.removeShownItemEndPoint, place, new object(), onDone);

    private void Change(string endPoint, int place, object body, Action<bool> onDone)
    {
        if (IsBusy) return;
        StartCoroutine(Request(String.Format(endPoint, "{0}", place), body, onDone));
    }

    /// <param name="body">what is posted; null to only read</param>
    private IEnumerator Request(string endPoint, object body, Action<bool> onDone)
    {
        // one request at a time: each answer replaces every place
        while (IsBusy) yield return null;
        IsBusy = true;
        int asked = session;
        long status = 0;
        string response = null;
        void Received(long code, string text)
        {
            status = code;
            response = text;
        }
        if (body != null) Loader.instance.SetLoading(true);
        yield return body != null
            ? NetworkManager.Instance.PostJson(endPoint, body, Received)
            : NetworkManager.Instance.GetJson(endPoint, Received);
        if (body != null) Loader.instance.SetLoading(false);
        IsBusy = false;
        if (asked != session) yield break;

        bool ok = status == 200;
        if (ok) Apply(JsonConvert.DeserializeObject<ShowcaseAPI>(response));
        else if (body != null) MessagePanel.instance.DisplayMessage(L.T("error.title"), ErrorText(status));
        else Debug.LogWarning("Showcase request failed (" + status + ")");
        onDone?.Invoke(ok);
    }

    private static string ErrorText(long status)
    {
        switch (status)
        {
            case 404: return L.T("error.item_gone");
            case 422: return L.T("showcase.error.kind");
            default: return L.T("showcase.error.failed");
        }
    }

    /// <summary>
    /// Replaces the places by those of the server and keeps the inventory in line: what is no longer shown comes back to
    /// it, what is now shown leaves it.
    /// </summary>
    private void Apply(ShowcaseAPI showcase)
    {
        Dictionary<int, Item> before = items.Values.ToDictionary(item => item.id);
        List<Item> inventory = Inventory.Instance.Items;
        Dictionary<int, Item> updated = new Dictionary<int, Item>();
        foreach (KeyValuePair<string, ItemAPI> shown in showcase?.items ?? new Dictionary<string, ItemAPI>())
        {
            // the same Item object is kept while the user owns it
            if (!before.TryGetValue(shown.Value.id, out Item item))
            {
                item = inventory.Find(owned => owned.id == shown.Value.id) ?? Item.CreateItemAPI(shown.Value);
            }
            updated[int.Parse(shown.Key)] = item;
        }
        items = updated;
        IsKnown = true;

        HashSet<int> after = new HashSet<int>(updated.Values.Select(item => item.id));
        inventory.RemoveAll(item => after.Contains(item.id));
        foreach (Item item in before.Values)
        {
            if (!after.Contains(item.id) && !inventory.Exists(owned => owned.id == item.id)) Inventory.Instance.AddItem(item);
        }
        Changed?.Invoke();
    }
}

[Serializable]
public class ShowcaseAPI
{
    public int places { get; set; }
    /// <summary>The items shown, by the number of their place.</summary>
    public Dictionary<string, ItemAPI> items { get; set; }
}

[Serializable]
public class ExposeItemRequest
{
    public int itemId { get; set; }
}

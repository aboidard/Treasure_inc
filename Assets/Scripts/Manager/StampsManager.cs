using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The path of stamps of the user, as known by the server, which alone tells whether the stamp of the day is still to
/// take. Read once the tutorial is over (StampsPanel.OnTutorialOver), then again at each midnight of the server. An older
/// server does not know the stamps: nothing is shown then, and nothing is said.
/// Changed is raised each time the path was received.
/// </summary>
public class StampsManager : MonoBehaviour
{
    private const float retryDelay = 30f;
    // the clocks do not agree to the second
    private const double margin = 2;

    private static StampsManager _Instance;

    /// <summary>Null until it was received once, and with an older server.</summary>
    public StampsAPI Path { get; private set; }
    public bool isBusy;
    public event Action Changed;

    private DateTime resetAt;
    private float nextTry;
    private bool reading;
    /// <summary>One more at each login: an answer asked before it is about another player.</summary>
    private int session;

    public static StampsManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("StampsManager").AddComponent<StampsManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>Whether the server has the stamps, and told where the user is.</summary>
    public static bool IsKnown => _Instance && _Instance.Path != null;

    /// <summary>Whether the stamp of the day is still to take.</summary>
    public static bool ToTake => IsKnown && _Instance.Path.available;

    /// <summary>The next midnight of the server, by the clock of the phone.</summary>
    public DateTime ResetAt => resetAt;

    // not the time of Unity, which may stop while the phone sleeps
    public float SecondsLeft => Mathf.Max(0f, (float)(resetAt - DateTime.UtcNow).TotalSeconds);

    /// <summary>A player has just logged in: nothing is left of the path of another one.</summary>
    public static void Forget()
    {
        if (!_Instance) return;
        _Instance.StopAllCoroutines();
        _Instance.reading = _Instance.isBusy = false;
        _Instance.session++;
        _Instance.Path = null;
        _Instance.Changed?.Invoke();
    }

    /// <summary>Reads the path, without the loading screen nor any message.</summary>
    public void Refresh()
    {
        if (reading || isBusy) return;
        reading = true;
        StartCoroutine(Read());
    }

    /// <summary>Reads the path, until the answer.</summary>
    public IEnumerator Reading()
    {
        Refresh();
        while (reading) yield return null;
    }

    private IEnumerator Read()
    {
        int asked = session;
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.GetJson(NetworkManager.stampsEndPoint, (code, text) =>
        {
            status = code;
            response = text;
        });
        if (asked != session) yield break;
        reading = false;
        // a stamp was asked meanwhile: its answer is newer
        if (isBusy) yield break;
        StampsAPI read = status == 200 ? Parse<StampsAPI>(response) : null;
        if (read != null) Apply(read);
        else Debug.LogWarning("Stamps not read (" + status + ")");
    }

    /// <summary>
    /// Takes the stamp of the day: what it gives is added to what the user has. onDone receives the answer and the items
    /// given, now in the inventory, or nulls when nothing was given (the message is already shown).
    /// </summary>
    public void Claim(Action<StampClaimResponse, List<Item>> onDone)
    {
        if (isBusy || !ToTake) return;
        StartCoroutine(Claiming(onDone));
    }

    private IEnumerator Claiming(Action<StampClaimResponse, List<Item>> onDone)
    {
        isBusy = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        // the stamp the player sees: the server refuses it when it is not the next one any more
        yield return NetworkManager.Instance.PostJson(NetworkManager.claimStampEndPoint,
            new Dictionary<string, object> { { "map", Path.map }, { "stamp", Path.stamps + 1 } }, (code, text) =>
            {
                status = code;
                response = text;
            });
        Loader.instance.SetLoading(false);
        isBusy = false;

        StampClaimResponse claimed = status == 200 ? Parse<StampClaimResponse>(response) : null;
        if (claimed == null)
        {
            Debug.LogWarning("Stamp refused (" + status + ")");
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T(status == 409 ? "stamps.error.done" : "stamps.error.failed"));
            // a refusal comes with the path as it is; otherwise the stamp may have been taken all the same
            StampsAPI now = status == 409 ? Parse<StampsAPI>(response) : null;
            if (now != null) Apply(now);
            else Refresh();
            onDone?.Invoke(null, null);
            yield break;
        }

        Inventory.Instance.CurrentMoney = claimed.money;
        Inventory.Instance.CurrentGems = claimed.gems;
        if (claimed.materials != null) Inventory.Instance.Materials = claimed.materials;
        List<Item> given = new List<Item>();
        foreach (ItemAPI it in claimed.reward?.items ?? new List<ItemAPI>())
        {
            Item item = Item.CreateItemAPI(it);
            given.Add(item);
            Inventory.Instance.AddItem(item);
        }
        // before Changed: the window plays the stamp before it shows the path as it is now
        onDone?.Invoke(claimed, given);
        Apply(claimed);
    }

    private static T Parse<T>(string text) where T : StampsAPI
    {
        try
        {
            T path = JsonConvert.DeserializeObject<T>(text);
            return path?.lots != null && path.lots.Count > 0 && path.wheel != null ? path : null;
        }
        catch (JsonException e)
        {
            Debug.LogWarning("Unreadable stamps: " + e.Message);
            return null;
        }
    }

    private void Apply(StampsAPI path)
    {
        Path = path;
        resetAt = DateTime.UtcNow.AddSeconds(path.resetIn);
        Changed?.Invoke();
    }

    private void Update()
    {
        // another day began: there is a stamp to take, maybe on another path
        if (Path == null || reading || isBusy || !NetworkManager.logedIn || Time.realtimeSinceStartup < nextTry) return;
        if ((DateTime.UtcNow - resetAt).TotalSeconds < margin) return;
        nextTry = Time.realtimeSinceStartup + retryDelay;
        Refresh();
    }
}

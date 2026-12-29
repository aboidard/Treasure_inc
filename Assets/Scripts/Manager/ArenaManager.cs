using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The requests of the arena. The server decides everything: the opponents, the fights, the points and the ranking;
/// the client asks, then plays what it is told (ArenaPanel).
/// </summary>
public class ArenaManager : MonoBehaviour
{
    private static ArenaManager _Instance;

    /// <summary>The server has an arena, and it is open: told at login, false from an older server.</summary>
    public static bool IsOpen { get; private set; }

    /// <summary>The arena as the server last sent it; null until it was received.</summary>
    public ArenaAPI state;
    /// <summary>A request that changes something is under way: another one is not sent.</summary>
    public bool isBusy;

    // in the time of Time.realtimeSinceStartup
    private float receivedAt;

    public static ArenaManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("ArenaManager").AddComponent<ArenaManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>A player has just logged in: nothing is left of the arena of another one.</summary>
    public static void Apply(User user)
    {
        IsOpen = user.arena;
        if (_Instance) _Instance.state = null;
        ArenaDraft.Forget();
    }

    public float WeekLeft => state == null ? 0f : Left(state.weekEndsIn);
    public float DayLeft => state == null ? 0f : Left(state.dayEndsIn);

    private float Left(int seconds) => Mathf.Max(0f, receivedAt + seconds - Time.realtimeSinceStartup);

    // ---- the requests; onDone receives null (or false) when it failed, the message being already shown

    /// <summary>Reads the arena; says nothing when it fails.</summary>
    public void Load(Action<bool> onDone)
    {
        StartCoroutine(Send<ArenaAPI>(NetworkManager.arenaEndPoint, null, read =>
        {
            if (read != null) Receive(read);
            onDone(read != null);
        }, null));
    }

    /// <summary>Enrols a team until Monday.</summary>
    public void Enrol(List<ArenaChoice> team, Action<bool> onDone)
    {
        Act<ArenaAPI>(NetworkManager.arenaTeamEndPoint, new ArenaTeamRequest { heroes = team }, read =>
        {
            if (read != null)
            {
                Receive(read);
                PlayerActions.Counted();
            }
            onDone(read != null);
        }, "arena.error.locked");
    }

    /// <summary>An opponent with its skills.</summary>
    public void Study(ArenaOpponentAPI opponent, Action<ArenaOpponentAPI> onDone)
    {
        Act(For(NetworkManager.arenaOpponentEndPoint, opponent.token), null, onDone, "arena.error.stale");
    }

    /// <summary>
    /// Attacks an opponent: the fight counts as soon as the server played it, even if the player does not watch it.
    /// </summary>
    public void Attack(ArenaOpponentAPI opponent, Action<ArenaAttackAPI> onDone)
    {
        Act<ArenaAttackAPI>(For(NetworkManager.arenaAttackEndPoint, opponent.token), new object(), read =>
        {
            if (read != null && state != null)
            {
                state.points = read.points;
                state.chests = read.chests;
                state.rank = read.rank;
                state.ranked = read.ranked;
                state.attacksToRank = read.attacksToRank;
                state.attacksLeft = read.attacksLeft;
                state.locked = true;
                // the three opponents change after an attack
                state.opponents = new List<ArenaOpponentAPI>();
            }
            onDone(read);
        }, "arena.error.stale");
    }

    /// <summary>A fight against dummies: it counts for nothing.</summary>
    public void Train(List<ArenaChoice> team, string level, Action<ArenaTrainingAPI> onDone)
    {
        Act(NetworkManager.arenaTrainingEndPoint, new ArenaTeamRequest { heroes = team, level = level }, onDone, null);
    }

    /// <summary>Opens a chest of the week, 0 for the first one: its items are in the inventory when onDone is called.</summary>
    public void OpenChest(int chest, Action<List<Item>> onDone)
    {
        Act<ArenaOpenedAPI>(For(NetworkManager.arenaChestEndPoint, chest.ToString()), new object(), read =>
        {
            if (read == null)
            {
                onDone(null);
                return;
            }
            if (state != null) state.chests = read.chests;
            List<Item> items = read.items.Select(Item.CreateItemAPI).ToList();
            foreach (Item item in items) Inventory.Instance.AddItem(item);
            onDone(items);
        }, null);
    }

    /// <summary>The attacks suffered: they are read from now on.</summary>
    public void Journal(Action<ArenaJournalAPI> onDone)
    {
        Act<ArenaJournalAPI>(NetworkManager.arenaJournalEndPoint, null, read =>
        {
            if (read != null && state != null) state.unseen = 0;
            onDone(read);
        }, null);
    }

    public void Ranking(Action<ArenaRankingAPI> onDone)
    {
        Act(NetworkManager.arenaRankingEndPoint, null, onDone, null);
    }

    // ---- sending

    private void Receive(ArenaAPI read)
    {
        state = read;
        IsOpen = read.open;
        receivedAt = Time.realtimeSinceStartup;
    }

    /// <summary>An end point about one thing: "{1}" is that thing, "{0}" is left to NetworkManager.</summary>
    private static string For(string endPoint, string what) => string.Format(endPoint, "{0}", Uri.EscapeDataString(what));

    /// <summary>A request of the player: one at a time, the game waiting for its answer.</summary>
    private void Act<T>(string endPoint, object body, Action<T> onDone, string conflict) where T : class
    {
        if (isBusy) return;
        isBusy = true;
        Loader.instance.SetLoading(true);
        StartCoroutine(Send<T>(endPoint, body, read =>
        {
            isBusy = false;
            if (Loader.instance != null) Loader.instance.SetLoading(false);
            onDone(read);
        }, status => MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T(Error(status, conflict)))));
    }

    /// <param name="body">what is posted; null to read</param>
    private static IEnumerator Send<T>(string endPoint, object body, Action<T> onDone, Action<long> onError) where T : class
    {
        long status = 0;
        string response = null;
        Action<long, string> received = (code, text) =>
        {
            status = code;
            response = text;
        };
        yield return body == null ? NetworkManager.Instance.GetJson(endPoint, received)
            : NetworkManager.Instance.PostJson(endPoint, body, received);
        T read = null;
        if (status == 200)
        {
            try
            {
                read = JsonConvert.DeserializeObject<T>(response);
            }
            catch (JsonException e)
            {
                Debug.LogWarning("Arena answer not understood: " + e.Message);
            }
        }
        if (read == null)
        {
            Debug.LogWarning("Arena request failed (" + status + ")");
            if (status == 403) IsOpen = false;
            onError?.Invoke(status);
        }
        onDone(read);
    }

    private static string Error(long status, string conflict)
    {
        switch (status)
        {
            case 400: return "arena.error.team";
            case 403: return "arena.error.closed";
            case 409: return conflict ?? "arena.error.failed";
            case 410: return "arena.error.none_left";
            case 429: return "arena.error.too_many";
            default: return "arena.error.failed";
        }
    }
}

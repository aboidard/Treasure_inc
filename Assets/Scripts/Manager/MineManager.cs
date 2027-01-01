using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The games of the mine (Match3Panel): the server opens one (Begin), then receives what was collected (Finish) and
/// decides what comes back, what the carts cost and what is left behind for lack of gold.
/// What was collected is kept on the device until the server answered: a network failure, or the application being
/// closed at that moment, does not lose the game. The server gives the same answer when it is asked twice.
/// </summary>
public class MineManager : MonoBehaviour
{
    private const string PendingPref = "mine.pending";

    private static MineManager _Instance;

    public bool isBusy = false;

    private string mine;

    /// <summary>The sizes of convoy of the game that was opened last (null when the server does not tell them).</summary>
    public MineCargoAPI Cargo { get; private set; }

    /// <summary>For how many minutes the chests get better, in the game that was opened last.</summary>
    public int Depths { get; private set; }

    /// <summary>A game that is over, until the server knows it.</summary>
    [Serializable]
    public class PendingGame
    {
        public string mine;
        public int plants;
        public int ore;
        public int potions;
        public int monsters;
        public int chests;
        /// <summary>The chests of each minute; null in a game kept by an older version.</summary>
        public List<int> chestDepths;
    }

    public static MineManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("MineManager").AddComponent<MineManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>The game the server did not hear the end of; null when there is none.</summary>
    public PendingGame Pending
    {
        get
        {
            string saved = PlayerPrefs.GetString(PlayerProfile.Key(PendingPref), "");
            if (saved.Length == 0) return null;
            try
            {
                return JsonConvert.DeserializeObject<PendingGame>(saved);
            }
            catch (JsonException e)
            {
                Debug.LogWarning("Pending game of the mine not read : " + e.Message);
                return null;
            }
        }
        private set
        {
            if (value == null) PlayerPrefs.DeleteKey(PlayerProfile.Key(PendingPref));
            else PlayerPrefs.SetString(PlayerProfile.Key(PendingPref), JsonConvert.SerializeObject(value));
            PlayerPrefs.Save();
        }
    }

    /// <summary>Opens a game with a character; onDone receives false when it cannot start (the message is shown).</summary>
    public void Begin(GameCharacter character, Action<bool> onDone)
    {
        if (isBusy) return;
        StartCoroutine(Beginning(character, onDone));
    }

    private IEnumerator Beginning(GameCharacter character, Action<bool> onDone)
    {
        isBusy = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.mineEndPoint,
            new StartMineRequest { character = character.num }, (code, text) =>
            {
                status = code;
                response = text;
            });
        Loader.instance.SetLoading(false);
        isBusy = false;
        if (status != 200)
        {
            Debug.LogWarning("The mine did not open (" + status + ") : " + response);
            // away on an expedition: the list of the characters was not up to date
            if (status == 409) CharacterManager.Instance.Refresh(ok => { });
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T(status == 409 ? "mine.error.away" : "mine.error.start"));
            onDone?.Invoke(false);
            yield break;
        }
        MineStartAPI start = JsonConvert.DeserializeObject<MineStartAPI>(response);
        mine = start.mine;
        Cargo = start.cargo;
        Depths = start.depths;
        onDone?.Invoke(true);
    }

    /// <summary>The game is over: what was collected is kept until the server answered (see Send).</summary>
    public void Finish(int plants, int ore, int potions, int monsters, int chests, List<int> chestDepths)
    {
        Pending = new PendingGame { mine = mine, plants = plants, ore = ore, potions = potions, monsters = monsters, chests = chests, chestDepths = chestDepths };
    }

    /// <summary>
    /// Tells the server the end of the pending game. onDone receives what came back, already in the inventory and
    /// paid; or null, with lost = true when the server does not know the game any more, false when it can be sent
    /// again.
    /// </summary>
    public void Send(Action<MineResultAPI, bool> onDone)
    {
        if (isBusy) return;
        StartCoroutine(Sending(onDone));
    }

    private IEnumerator Sending(Action<MineResultAPI, bool> onDone)
    {
        PendingGame game = Pending;
        if (game == null)
        {
            onDone?.Invoke(null, true);
            yield break;
        }
        isBusy = true;
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(string.Format(NetworkManager.finishMineEndPoint, "{0}", game.mine),
            new FinishMineRequest { plants = game.plants, ore = game.ore, monsters = game.monsters, chests = game.chests, chestDepths = game.chestDepths },
            (code, text) =>
            {
                status = code;
                response = text;
            });
        isBusy = false;
        if (status != 200)
        {
            Debug.LogWarning("End of the mine failed (" + status + ") : " + response);
            bool lost = status == 404;
            if (lost) Pending = null;
            onDone?.Invoke(null, lost);
            yield break;
        }
        MineResultAPI result = JsonConvert.DeserializeObject<MineResultAPI>(response);
        Pending = null;
        Inventory.Instance.CurrentMoney = result.money;
        Inventory.Instance.Materials = result.materials;
        foreach (ItemAPI item in result.items)
        {
            // sent again after a new login, the items are already there
            if (!Inventory.Instance.Items.Exists(owned => owned.id == item.id)) Inventory.Instance.AddItem(Item.CreateItemAPI(item));
        }
        PlayerActions.Counted();
        onDone?.Invoke(result, false);
    }
}

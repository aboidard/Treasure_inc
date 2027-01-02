using System;
using System.Net.Http;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using Newtonsoft.Json;

public class NetworkManager : MonoBehaviour
{
    public static NetworkManager _Instance;
    public string publicKey;
    public string privateKey;
    public static readonly HttpClient client = new HttpClient();

    /// <summary>The server of this session, chosen by the main menu before the login: see GameServer.</summary>
    public static string apiUrl => GameServer.ApiUrl;

    public static bool logedIn = false;
    private Queue<NetworkRequest> queueRequest = new Queue<NetworkRequest>();
    public static String serverVersion;
    // the last healthcheck: maintenance and oldest client version allowed
    public static ServerInfos serverInfos;
    // a maintenance that started while playing, shown by the main menu
    public static MaintenanceInfos pendingMaintenance;

    //api end point
    public static string createUserEndPoint = "/V1/user/create";
    public static string loginEndPoint = "/V1/login/{0}";
    public static string versionEndPoint = "/version";
    public static string healthcheckEndPoint = "/healthcheck";
    public static string getUserItemsEndPoint = "/V1/user/{0}/items";
    public static string addUserItemsEndPoint = "/V1/user/{0}/items";
    public static string removeUserItemsEndPoint = "/V1/user/{0}/sellitems";
    public static string sendExpeditionEndPoint = "/V1/user/{0}/expedition";
    /// <summary>The events open now, with what the player may still do there today.</summary>
    public static string eventsEndPoint = "/V1/user/{0}/events?raids=1";
    /// <summary>{1}: the code of the event.</summary>
    public static string eventExpeditionEndPoint = "/V1/user/{0}/events/{1}/expedition";
    /// <summary>{1}: the code of the event; the characters go in the body.</summary>
    public static string raidEndPoint = "/V1/user/{0}/events/{1}/raid";
    public static string digCaseEndPoint = "/V1/user/{0}/expedition/dig";
    /// <summary>The map of the story of a location ({1}, escaped): its cases and their fog of war.</summary>
    public static string storyMapEndPoint = "/V1/user/{0}/expedition/map?location={1}";
    public static string charactersEndPoint = "/V1/user/{0}/characters";
    // {1} is the number of the character
    public static string equipItemEndPoint = "/V1/user/{0}/characters/{1}/equip";
    public static string unequipItemEndPoint = "/V1/user/{0}/characters/{1}/unequip";
    public static string portalsEndPoint = "/V1/portals";
    public static string recruitEndPoint = "/V1/user/{0}/recruit";
    /// <summary>The tokens of the user, its guarantees and the characters to buy with tokens.</summary>
    public static string summonsEndPoint = "/V1/user/{0}/summons/";
    /// <summary>POST {num, copies}: buys one copy of a character with tokens.</summary>
    public static string exchangeEndPoint = "/V1/user/{0}/summons/exchange/";
    /// <summary>POST: the player has read what its old duplicates in excess gave.</summary>
    public static string conversionSeenEndPoint = "/V1/user/{0}/summons/conversion-seen/";
    /// <summary>The articles published from the administration; the same for every player.</summary>
    public static string newsEndPoint = "/V1/news";
    /// <summary>Followed by the id of a picture sent from the administration.</summary>
    public static string newsImageEndPoint = "/V1/news/images/";
    public static string questsEndPoint = "/V1/user/{0}/quests";
    // {1} is the id of the quest
    public static string claimQuestEndPoint = "/V1/user/{0}/quests/{1}/claim";
    /// <summary>The gold the forge asks, by rarity of the item, and the sprites of the items it accepts.</summary>
    public static string forgeEndPoint = "/V1/forge";
    // {1} is the id of the item
    public static string forgeItemEndPoint = "/V1/user/{0}/items/{1}/forge";
    /// <summary>POST {material, count}: makes ingots of an ore, or cloth of a plant.</summary>
    public static string refineEndPoint = "/V1/user/{0}/materials/refine";
    public static string shopEndPoint = "/V1/user/{0}/shop";
    public static string shopBuyEndPoint = "/V1/user/{0}/shop/buy";
    public static string arenaEndPoint = "/V1/user/{0}/arena/";
    public static string arenaTeamEndPoint = "/V1/user/{0}/arena/team/";
    public static string arenaOpponentEndPoint = "/V1/user/{0}/arena/opponent/{1}/";
    public static string arenaAttackEndPoint = "/V1/user/{0}/arena/opponent/{1}/attack/";
    public static string arenaTrainingEndPoint = "/V1/user/{0}/arena/training/";
    public static string arenaChestEndPoint = "/V1/user/{0}/arena/chest/{1}/open/";
    public static string arenaJournalEndPoint = "/V1/user/{0}/arena/journal/";
    public static string arenaRankingEndPoint = "/V1/user/{0}/arena/ranking/";
    // POST: uses an item of the inventory (a potion of experience), answers {item, xpBoost}
    public static string useItemEndPoint = "/V1/user/{0}/items/{1}/use";
    /// <summary>POST: opens a game of the mine with a character.</summary>
    public static string mineEndPoint = "/V1/user/{0}/mine/";
    /// <summary>{1}: the id of the game; what was collected goes in the body.</summary>
    public static string finishMineEndPoint = "/V1/user/{0}/mine/{1}/finish/";
    /// <summary>POST: draws another nickname, answers like the login (see NicknameAPI).</summary>
    public static string drawNicknameEndPoint = "/V1/user/{0}/nickname/draw/";
    /// <summary>POST {take}: takes the nickname drawn, or keeps the other one; same answer.</summary>
    public static string chooseNicknameEndPoint = "/V1/user/{0}/nickname/choose/";
    public static string giftsEndPoint = "/V1/user/{0}/gifts";
    // {1} is the id of the gift
    public static string claimGiftEndPoint = "/V1/user/{0}/gifts/{1}/claim";
    public static string tutorialEndPoint = "/V1/user/{0}/tutorial";
    public static string tutorialStepEndPoint = "/V1/user/{0}/tutorial/step";
    public static string tutorialExpeditionEndPoint = "/V1/user/{0}/tutorial/expedition";
    /// <summary>The showcase; its two changes take the place (1 to 10).</summary>
    public static string showcaseEndPoint = "/V1/user/{0}/showcase/";
    public static string exposeItemEndPoint = "/V1/user/{0}/showcase/{1}/expose/";
    public static string removeShownItemEndPoint = "/V1/user/{0}/showcase/{1}/remove/";
    public static string journalsEndPoint = "/V1/user/{0}/journals/";
    /// <summary>POST: takes the reward of a step ({2}) of a journal ({1}).</summary>
    public static string claimJournalStepEndPoint = "/V1/user/{0}/journals/{1}/steps/{2}/claim/";
    /// <summary>POST: the journal ({1}) was shown to the player.</summary>
    public static string journalPresentedEndPoint = "/V1/user/{0}/journals/{1}/presented/";
    /// <summary>The path of stamps, one per day.</summary>
    public static string stampsEndPoint = "/V1/user/{0}/stamps/";
    public static string claimStampEndPoint = "/V1/user/{0}/stamps/claim/";

    public static NetworkManager Instance
    {
        get
        {
            if (!_Instance)
            {
                // NOTE: read docs to see directory requirements for Resources.Load!
                var prefab = Resources.Load<GameObject>("Prefabs/System/NetworkManager");
                // create the prefab in your scene
                var inScene = Instantiate<GameObject>(prefab);
                // try find the instance inside the prefab
                _Instance = inScene.GetComponentInChildren<NetworkManager>();
                // guess there isn't one, add one
                if (!_Instance) _Instance = inScene.AddComponent<NetworkManager>();
                // mark root as DontDestroyOnLoad();
                DontDestroyOnLoad(_Instance.transform.root.gameObject);
            }
            return _Instance;
        }
    }

    private void Start()
    {
        LoadAndSaveData.instance.LoadUserKeys();
    }

    /// <summary>
    /// Reads an end point of the current user, then calls onDone with the HTTP status and the response text;
    /// the status is 0 and the text is the error when the API could not be reached.
    /// </summary>
    public IEnumerator GetJson(string endPoint, Action<long, string> onDone)
    {
        string url = String.Format(apiUrl + endPoint, publicKey);
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            webRequest.SetRequestHeader("X-PRIVATE-KEY", privateKey);
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError)
            {
                Debug.LogError("ConnectionException: " + webRequest.error);
                onDone(0, webRequest.error);
            }
            else
            {
                Debug.Log("Received: " + webRequest.downloadHandler.text);
                if (OnMaintenance(webRequest.responseCode, webRequest.downloadHandler.text)) yield break;
                onDone(webRequest.responseCode, webRequest.downloadHandler.text);
            }
        }
    }

    /// <summary>
    /// Sends the body as JSON to an end point of the current user, then calls onDone with the HTTP status and the
    /// response text; the status is 0 and the text is the error when the API could not be reached.
    /// </summary>
    public IEnumerator PostJson(string endPoint, object body, Action<long, string> onDone)
    {
        string url = String.Format(apiUrl + endPoint, publicKey);
        using (UnityWebRequest webRequest = UnityWebRequest.Put(url, JsonConvert.SerializeObject(body)))
        {
            //TODO: remove this hack and use post before
            webRequest.method = "POST";
            webRequest.SetRequestHeader("X-PRIVATE-KEY", privateKey);
            webRequest.SetRequestHeader("Content-Type", "application/json");
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError)
            {
                Debug.LogError("ConnectionException: " + webRequest.error);
                onDone(0, webRequest.error);
            }
            else
            {
                Debug.Log("Received: " + webRequest.downloadHandler.text);
                if (OnMaintenance(webRequest.responseCode, webRequest.downloadHandler.text)) yield break;
                onDone(webRequest.responseCode, webRequest.downloadHandler.text);
            }
        }
    }

    /// <summary>
    /// A maintenance started while playing (the API answers 503): back to the main menu, which tells why and keeps the
    /// player from logging in again until it is over. True when the answer was a maintenance.
    /// </summary>
    public static bool OnMaintenance(long code, string text)
    {
        MaintenanceInfos maintenance = MaintenanceError.Read(code, text);
        if (maintenance == null) return false;
        Debug.Log("Maintenance: " + maintenance.reason);
        if (pendingMaintenance == null)
        {
            pendingMaintenance = maintenance;
            logedIn = false;
            SceneManager.LoadScene("MainMenu");
        }
        return true;
    }
}

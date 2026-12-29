using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using UnityEngine.UI;
using Google.Play.AppUpdate;
using Google.Play.Common;
using Newtonsoft.Json;

public class MainMenu : MonoBehaviour
{
    public GameObject settingsWindow;
    public GameObject creditsWindow;
    public Text infos;
    private AppUpdateManager appUpdateManager;
    private bool loggingProcess = false;
    // the last CheckServer read the server to play on: without it, no login (it could be the wrong one)
    private bool serverKnown = false;

    private void Start()
    {
        //appUpdateManager = new AppUpdateManager();
        //StartCoroutine(CheckForUpdate());
        //NetworkManager.Instance.AddRequest(new NetworkRequest(NetworkRequest.VERSION_SERVER));
        StartCoroutine(CheckServer(true));
    }

    /// <summary>
    /// Reads the healthcheck of the API: server version, maintenance and oldest client version allowed.
    /// The maintenance (or the update to make) is shown at once when showBlock; a maintenance that stopped the game
    /// while playing is shown in any case.
    /// </summary>
    IEnumerator CheckServer(bool showBlock)
    {
        Loader.instance.SetLoading(true);
        // production first: it tells whether this version is under internal test, and then plays on DEV
        ServerInfos infos = null;
        yield return ReadHealthcheck(GameServer.MainApiUrl, read => infos = read);
        if (infos != null)
        {
            GameServer.Choose(infos);
            if (GameServer.IsDev)
            {
                infos = null;
                yield return ReadHealthcheck(GameServer.ApiUrl, read => infos = read);
            }
        }
        serverKnown = infos != null;
        if (serverKnown)
        {
            NetworkManager.serverInfos = infos;
            NetworkManager.serverVersion = infos.version;
        }
        // the account of the server chosen
        LoadAndSaveData.instance.LoadUserKeys();
        // the maintenance that stopped the game is over when the server says so
        if (NetworkManager.serverInfos != null && !NetworkManager.serverInfos.InMaintenance)
        {
            NetworkManager.pendingMaintenance = null;
        }
        MajInfosUI();
        Loader.instance.SetLoading(false);
        if (showBlock || NetworkManager.pendingMaintenance != null)
        {
            ShowBlock();
        }
    }

    /// <summary>Reads the healthcheck of a server; onRead is not called when it fails (the message is shown).</summary>
    IEnumerator ReadHealthcheck(string url, Action<ServerInfos> onRead)
    {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url + NetworkManager.healthcheckEndPoint))
        {
            // the API waits 2 s at most for the engine
            webRequest.timeout = 10;
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError
                || webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.Log("Error: " + webRequest.error);
                MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("login.error") + "\n" + webRequest.error);
            }
            else
            {
                Debug.Log("Received: " + webRequest.downloadHandler.text);
                try
                {
                    ServerInfos infos = ServerInfos.Parse(webRequest.downloadHandler.text);
                    if (infos != null) onRead(infos);
                }
                catch (JsonException e)
                {
                    Debug.LogError("Unreadable healthcheck: " + e.Message);
                    MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("login.error"));
                }
            }
        }
    }

    /// <summary>The maintenance under way, or null: the one told by the healthcheck, or the one that stopped the game.</summary>
    MaintenanceInfos CurrentMaintenance()
    {
        if (NetworkManager.serverInfos != null && NetworkManager.serverInfos.InMaintenance) return NetworkManager.serverInfos.maintenance;
        return NetworkManager.pendingMaintenance;
    }

    /// <summary>Tells why the player cannot log in; false when nothing keeps them from it.</summary>
    bool ShowBlock()
    {
        MaintenanceInfos maintenance = CurrentMaintenance();
        if (maintenance != null)
        {
            MessagePanel.instance.DisplayMessage(L.T("maintenance.title"), maintenance.Text);
            return true;
        }
        if (NetworkManager.serverInfos != null && NetworkManager.serverInfos.UpdateRequired)
        {
            MessagePanel.instance.DisplayMessage(L.T("update.title"),
                L.T("update.body")
                + "\n\n" + L.F("update.yours", Application.version)
                + "\n" + L.F("update.min", NetworkManager.serverInfos.minClientVersion));
            return true;
        }
        return false;
    }

    public void StartGame()
    {
        StartCoroutine(CheckThenLogin());
    }

    /// <summary>Reads the healthcheck again (a maintenance may have started or ended), then logs in if nothing blocks.</summary>
    IEnumerator CheckThenLogin()
    {
        if (loggingProcess) yield break;
        yield return CheckServer(false);
        // the message is already shown; the button tries again
        if (!serverKnown) yield break;
        if (ShowBlock())
        {
            if (CurrentMaintenance() == null && Application.platform == RuntimePlatform.Android)
            {
                // the update: the page of the game in the Play Store
                Application.OpenURL("market://details?id=" + Application.identifier);
            }
            yield break;
        }
        yield return Login();
    }

    IEnumerator Login()
    {
        if (loggingProcess) yield break;

        bool createUser;
        string apiEndPoint;

        loggingProcess = true;
        Loader.instance.SetLoading(true);

        if (NetworkManager.Instance.publicKey == "" || NetworkManager.Instance.privateKey == "")
        {
            createUser = true;
            apiEndPoint = NetworkManager.createUserEndPoint;
        }
        else
        {
            createUser = false;
            apiEndPoint = NetworkManager.loginEndPoint;
        }
        Debug.Log("apiEndPoint: " + apiEndPoint);
        Debug.Log("createUser: " + createUser);
        Debug.Log("request: " + String.Format(NetworkManager.apiUrl + apiEndPoint, NetworkManager.Instance.publicKey));
        using (UnityWebRequest webRequest = UnityWebRequest.Get(String.Format(NetworkManager.apiUrl + apiEndPoint, NetworkManager.Instance.publicKey)))
        {
            if (!createUser)
                webRequest.SetRequestHeader("X-PRIVATE-KEY", NetworkManager.Instance.privateKey);

            Debug.Log("SendWebRequest : " + webRequest);
            yield return webRequest.SendWebRequest();
            Debug.Log("done SendWebRequest");

            try
            {
                if (webRequest.result == UnityWebRequest.Result.ConnectionError)
                {
                    Debug.Log("LoginException: " + webRequest.error);
                    throw new LoginException(webRequest.error);
                }
                else if (MaintenanceError.Read(webRequest.responseCode, webRequest.downloadHandler.text) is MaintenanceInfos maintenance)
                {
                    // started since the healthcheck
                    NetworkManager.pendingMaintenance = maintenance;
                    MajInfosUI();
                    MessagePanel.instance.DisplayMessage(L.T("maintenance.title"), maintenance.Text);
                }
                else if (webRequest.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.Log("LoginException: HTTP " + webRequest.responseCode + " " + webRequest.downloadHandler.text);
                    throw new LoginException("HTTP " + webRequest.responseCode);
                }
                else
                {
                    Debug.Log("Received: " + webRequest.downloadHandler.data);

                    User user = JsonConvert.DeserializeObject<User>(webRequest.downloadHandler.text);
                    Debug.Log("user : " + user);
                    if (createUser)
                    {
                        NetworkManager.Instance.publicKey = user.publicKey.ToString();
                        NetworkManager.Instance.privateKey = user.privateKey.ToString();
                        LoadAndSaveData.instance.SaveUserKeys();
                        NetworkManager.client.DefaultRequestHeaders.Add("X-PRIVATE-KEY", NetworkManager.Instance.privateKey);
                    }
                    Inventory.Instance.CurrentMoney = user.money;
                    Inventory.Instance.CurrentGems = user.gems;
                    ExpeditionManager.underWay = user.expeditions ?? new List<UnderWayAPI>();
                    XpBoost.Apply(user.xpBoost);
                    Nickname.Apply(user);
                    ArenaManager.Apply(user);
                    JournalManager.Forget();
                    ShowcaseManager.Forget();
                    StampsManager.Forget();
                    Inventory.Instance.Materials = user.materials;
                    NetworkManager.logedIn = true;
                    // shown in the main scene, once per login
                    NewsWindow.OnLogin();
                }
            }
            catch (LoginException e)
            {
                Debug.Log("Error: " + e.Message);
                MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("login.error") + "\n" + e.Message);
            }
            finally
            {
                loggingProcess = false;
                Loader.instance.SetLoading(false);
            }
        }
        if (NetworkManager.logedIn)
        {
            yield return GetUserItems();
        }
    }

    IEnumerator GetUserItems()
    {
        Loader.instance.SetLoading(true);

        using (UnityWebRequest webRequest = UnityWebRequest.Get(String.Format(NetworkManager.apiUrl + NetworkManager.getUserItemsEndPoint, NetworkManager.Instance.publicKey)))
        {
            webRequest.SetRequestHeader("X-PRIVATE-KEY", NetworkManager.Instance.privateKey);
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.ConnectionError)
            {
                Debug.Log("Error: " + webRequest.error);
            }
            else
            {
                Debug.Log(":\nReceived: " + webRequest.downloadHandler.text);

                List<ItemAPI> itemsFromJSON = JsonConvert.DeserializeObject<List<ItemAPI>>(webRequest.downloadHandler.text);
                // a login after a maintenance: the items of the previous one are still there
                Inventory.Instance.ClearItems();
                foreach (ItemAPI it in itemsFromJSON ?? Enumerable.Empty<ItemAPI>())
                {
                    Item myItem = Item.CreateItemAPI(it);
                    Inventory.Instance.AddItem(myItem);
                }

                Loader.instance.SetLoading(false);
                SoundManager.Play(Sfx.GameStart);
                SceneManager.LoadScene("MainScene");
            }
        }
    }

    public void Settings()
    {
        settingsWindow.SetActive(true);
    }
    public void CloseSettings()
    {
        settingsWindow.SetActive(false);
    }

    public void Credit()
    {
        creditsWindow.SetActive(true);
    }

    public void CloseCredit()
    {
        creditsWindow.SetActive(false);
    }

    public void Quit()
    {
        Application.Quit();
    }

    void MajInfosUI()
    {
        infos.text = L.F("infos.id", NetworkManager.Instance.publicKey)
        + "\n" + L.F("infos.version", Application.version);
        if (null != NetworkManager.serverVersion)
        {
            infos.text += "\n" + L.F("infos.server", NetworkManager.serverVersion);
        }
        if (GameServer.IsDev)
        {
            infos.text += "\n" + L.T("infos.dev");
        }
        // stays on screen when the message is closed
        MaintenanceInfos maintenance = CurrentMaintenance();
        if (maintenance != null)
        {
            string reason = maintenance.DisplayReason ?? L.T("infos.maintenance_now");
            if (reason.Length > 120) reason = reason.Substring(0, 117) + "...";
            infos.text += "\n\n" + L.F("infos.maintenance", reason);
            DateTime? end = maintenance.LocalEnd;
            if (end.HasValue)
            {
                infos.text += "\n" + L.F("maintenance.end", L.DateTime(end.Value));
            }
        }
        else if (NetworkManager.serverInfos != null && NetworkManager.serverInfos.UpdateRequired)
        {
            infos.text += "\n\n" + L.F("infos.update", NetworkManager.serverInfos.minClientVersion);
        }
    }

    private IEnumerator CheckForUpdate()
    {
        PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> appUpdateInfoOperation = appUpdateManager.GetAppUpdateInfo();

        yield return appUpdateInfoOperation;

        if (appUpdateInfoOperation.IsSuccessful)
        {
            var appUpdateInfoResult = appUpdateInfoOperation.GetResult();
            Debug.Log(appUpdateInfoResult.UpdateAvailability.ToString());

            if (appUpdateInfoResult.UpdateAvailability == UpdateAvailability.UpdateAvailable)
            {
                Debug.Log(UpdateAvailability.UpdateAvailable.ToString());
            }
            else
            {
                Debug.Log("version app OK");
            }

            var appUpdateOptions = AppUpdateOptions.ImmediateAppUpdateOptions();
            StartCoroutine(StartImmediateUpdate(appUpdateInfoResult, appUpdateOptions));
        }
    }

    IEnumerator StartImmediateUpdate(AppUpdateInfo appUpdateInfoOp_i, AppUpdateOptions appUpdateOptions_i)
    {
        var startUpdateRequest = appUpdateManager.StartUpdate(appUpdateInfoOp_i, appUpdateOptions_i);
        yield return startUpdateRequest;
    }

}

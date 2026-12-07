using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

public class ExpeditionManager : MonoBehaviour
{
    public static ExpeditionManager instance;
    // made here and not in Start: after the scripts are reloaded in play mode, Start does not run again
    public List<Expedition> expeditionList = new List<Expedition>();
    public GameObject expeditionPanelPrefab;
    public GameObject expeditionsPanelGrid;
    public GameObject LootPanelGrid;
    public GameObject LootButtonPrefab;
    public bool isSending;

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    /// <summary>The expeditions recovered after a restart that are not back yet: they come back at their time.</summary>
    private readonly List<Expedition> waiting = new List<Expedition>();

    void Start()
    {
        if (expeditionList == null) expeditionList = new List<Expedition>();
    }

    private void FixedUpdate()
    {
        UpdateExpeditions();
        UpdateWaiting();
    }

    private void UpdateWaiting()
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            if (ServerTime.SecondsUntil(waiting[i].readyAt) > 0f) continue;
            Expedition back = waiting[i];
            waiting.RemoveAt(i);
            ExpeditionReturn(back);
        }
    }

    private void UpdateExpeditions()
    {
        if (expeditionList == null) return;
        List<Expedition> expeditionToRemove = null;
        //traitement des expeditions
        foreach (var expedition in expeditionList)
        {
            bool remove;
            try
            {
                remove = UpdateExpedition(expedition);
            }
            catch (Exception e)
            {
                // an expedition that cannot go on comes back at once with what it found, instead of throwing at each
                // step of the physics and stopping the other expeditions
                Debug.LogError("Expedition " + expedition + " cannot go on, it comes back : " + e);
                remove = true;
                ReturnSafely(expedition);
            }
            if (remove)
            {
                if (expeditionToRemove == null)
                {
                    expeditionToRemove = new List<Expedition>();
                }
                expeditionToRemove.Add(expedition);
            }
        }

        CleanExpeditions(expeditionToRemove);
    }

    /// <summary>Moves an expedition to its next floor once the current one is over; true when it is over.</summary>
    private bool UpdateExpedition(Expedition expedition)
    {
        if (expedition == null) return true;
        if (!expedition.floorOver) return false;

        expedition.currentFloor++;
        //calcul si l'expedition est finie : dernier étage atteint, ou personnage mort en chemin
        if (expedition.failed || expedition.currentFloor > expedition.nbTtotalFloor)
        {
            expedition.over = true;
            ExpeditionReturn(expedition);
            if (expedition.panelRun != null) Destroy(expedition.panelRun);
            return true;
        }

        // si l'expedition n'est pas terminée on continu dans un autre étage
        if (expedition.panelRun != null) Destroy(expedition.panelRun);
        // the place of the expedition in the grid may have been destroyed meanwhile: it takes a free one
        if (expedition.positionInGrid == null)
        {
            expedition.positionInGrid = ExpeditionGridPanel.instance != null ? ExpeditionGridPanel.instance.GetFreeSpot(ExpeditionGridPanel.SIZE_S) : null;
            if (expedition.positionInGrid == null) throw new InvalidOperationException("no free place in the grid of the expeditions");
        }
        expedition.panelRun = Instantiate(expeditionPanelPrefab, expedition.positionInGrid.transform);
        ExpeditionRunPanel runPanel = expedition.panelRun.GetComponent<ExpeditionRunPanel>();
        if (runPanel == null) throw new MissingComponentException("the expedition panel prefab has no ExpeditionRunPanel");
        runPanel.expedition = expedition;
        expedition.floorOver = false;
        runPanel.updateUI();
        return false;
    }

    /// <summary>Brings back an expedition that failed on the way, without letting a second error escape.</summary>
    private void ReturnSafely(Expedition expedition)
    {
        if (expedition == null) return;
        try
        {
            if (!expedition.over)
            {
                expedition.over = true;
                ExpeditionReturn(expedition);
            }
            if (expedition.panelRun != null) Destroy(expedition.panelRun);
        }
        catch (Exception e)
        {
            Debug.LogError("Expedition " + expedition + " could not come back : " + e);
        }
    }

    private void CleanExpeditions(List<Expedition> listToRemove)
    {
        if (listToRemove != null)
        {
            foreach (Expedition expedition in listToRemove)
            {
                expeditionList.Remove(expedition);
            }
        }
    }

    /// <summary>
    /// Asks the API to send an expedition led by a character; it starts here, and onSuccess is called, once the API
    /// accepts it.
    /// </summary>
    public void SendExpedition(Location location, int floor, int? caseId, GameCharacter character, Action onSuccess = null)
    {
        if (expeditionList.Count >= 5) throw new TooMuchExpeditionsException();

        StartCoroutine(PostExpedition(location, floor, caseId, character, onSuccess));
    }

    /// <summary>
    /// After a restart the expeditions under way are lost, but the server still keeps their character busy until
    /// their chest is opened. Such an expedition comes back when the server says it does by itself, as if the player
    /// had not touched the screen (the characters tell how long is left); at once when the server did not tell.
    /// </summary>
    public void RecoverLostExpeditions()
    {
        foreach (GameCharacter character in CharacterManager.Instance.characters)
        {
            if (character.IsAvailable || expeditionList.Any(e => e.expeditionId == character.expeditionId)) continue;
            if (LootPanelGrid.GetComponentsInChildren<LootButton>().Any(b => b.ex != null && b.ex.expeditionId == character.expeditionId)) continue;
            Expedition known = waiting.FirstOrDefault(e => e.expeditionId == character.expeditionId);
            if (known != null)
            {
                known.readyAt = character.expeditionReadyAt;
                continue;
            }

            Expedition lost = new Expedition();
            lost.expeditionId = character.expeditionId;
            lost.expeditionName = "Expédition de " + character.name;
            lost.character = character;
            lost.over = true;
            lost.readyAt = character.expeditionReadyAt;
            if (ServerTime.SecondsUntil(lost.readyAt) > 0f) waiting.Add(lost);
            else ExpeditionReturn(lost);
        }
    }

    private IEnumerator PostExpedition(Location location, int floor, int? caseId, GameCharacter character, Action onSuccess)
    {
        isSending = true;
        Loader.instance.SetLoading(true);
        SendExpeditionRequest body = new SendExpeditionRequest { location = location.name, difficulty = floor, caseId = caseId, character = character.num };
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.sendExpeditionEndPoint, body, (code, text) =>
        {
            status = code;
            response = text;
        });
        Loader.instance.SetLoading(false);
        isSending = false;

        if (status == 402)
        {
            MessagePanel.instance.DisplayMessage("Pas assez d'argent !", "Vous n'avez pas assez d'argent pour envoyer cette expédition.");
            yield break;
        }
        if (status == 409)
        {
            MessagePanel.instance.DisplayMessage("En expédition", character.name + " est déjà en expédition : ouvrez son coffre pour le revoir.");
            CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            yield break;
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage("Erreur !", "Impossible d'envoyer l'expédition, veuillez réessayer ultérieurement !\n" + response);
            yield break;
        }

        SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
        Launch(sent, location, floor, StringGenerator.ExpeditionNameGenerator(), character);
        onSuccess?.Invoke();
    }

    /// <summary>
    /// Asks the API to send a character to an event, for free; the expedition starts here like one of the story, and
    /// onSuccess is called, once the API accepts it.
    /// </summary>
    public void SendEventExpedition(GameEventAPI ev, GameCharacter character, Action onSuccess = null)
    {
        if (expeditionList.Count >= 5) throw new TooMuchExpeditionsException();

        StartCoroutine(PostEventExpedition(ev, character, onSuccess));
    }

    private IEnumerator PostEventExpedition(GameEventAPI ev, GameCharacter character, Action onSuccess)
    {
        isSending = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        string endPoint = String.Format(NetworkManager.eventExpeditionEndPoint, "{0}", Uri.EscapeDataString(ev.code));
        yield return NetworkManager.Instance.PostJson(endPoint, new SendEventExpeditionRequest { character = character.num }, (code, text) =>
        {
            status = code;
            response = text;
        });
        Loader.instance.SetLoading(false);
        isSending = false;

        if (status == 429)
        {
            MessagePanel.instance.DisplayMessage("Déjà fait !", "Vous avez déjà participé à \"" + ev.name + "\" aujourd'hui : revenez demain !");
            yield break;
        }
        if (status == 404)
        {
            MessagePanel.instance.DisplayMessage("Évènement terminé", "\"" + ev.name + "\" n'est plus ouvert.");
            yield break;
        }
        if (status == 409)
        {
            MessagePanel.instance.DisplayMessage("En expédition", character.name + " est déjà en expédition : ouvrez son coffre pour le revoir.");
            CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            yield break;
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage("Erreur !", "Impossible de partir à l'évènement, veuillez réessayer ultérieurement !\n" + response);
            yield break;
        }

        SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
        Launch(sent, EventsWindow.LocationOf(ev), sent.floors > 0 ? sent.floors : ev.floors, ev.name, character);
        onSuccess?.Invoke();
    }

    /// <summary>
    /// Asks the API to send the expedition of the tutorial (see TutorialManager), for free: the server chooses its
    /// location (one of level 1), its floors and what happens on the way. onSuccess is called once it left, even if an
    /// earlier request had already sent it.
    /// </summary>
    public void SendTutorialExpedition(GameCharacter character, Location fallback, Action onSuccess = null)
    {
        if (expeditionList.Count >= 5) throw new TooMuchExpeditionsException();

        StartCoroutine(PostTutorialExpedition(character, fallback, onSuccess));
    }

    private IEnumerator PostTutorialExpedition(GameCharacter character, Location fallback, Action onSuccess)
    {
        isSending = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.tutorialExpeditionEndPoint, new { }, (code, text) =>
        {
            status = code;
            response = text;
        });
        Loader.instance.SetLoading(false);
        isSending = false;

        if (status == 409)
        {
            // already sent: its chest is found again
            MessagePanel.instance.DisplayMessage("Déjà partie", "L'expédition de " + character.name + " est déjà en route.");
            CharacterManager.Instance.Refresh(ok =>
            {
                if (!ok) return;
                RecoverLostExpeditions();
                TutorialManager.OnExpeditionAlreadySent();
                onSuccess?.Invoke();
            });
            yield break;
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage("Erreur !", "Impossible d'envoyer l'expédition, veuillez réessayer ultérieurement !\n" + response);
            yield break;
        }

        SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
        Location location = LocationsDatabase.instance.allLocations.FirstOrDefault(l =>
            string.Equals(l.name, sent.location, StringComparison.OrdinalIgnoreCase)) ?? fallback;
        Expedition expedition = Launch(sent, location, sent.floors, "Expédition de " + character.name, character);
        expedition.tutorial = true;
        onSuccess?.Invoke();
    }

    /// <summary>The expedition the API accepted starts its way here.</summary>
    private Expedition Launch(SendExpeditionResponse sent, Location location, int floor, string name, GameCharacter character)
    {
        Inventory.Instance.CurrentMoney = sent.money;
        Expedition expedition = new Expedition();
        expedition.expeditionId = sent.expeditionId;
        expedition.itemCount = sent.itemCount;
        expedition.expeditionName = name;
        expedition.location = location;
        expedition.nbTtotalFloor = floor;
        expedition.character = character;
        // the obstacles and the fights of the way, already decided by the server
        expedition.run = sent.run;
        if (sent.run != null)
        {
            expedition.maxHp = sent.run.maxHp;
            expedition.hp = sent.run.maxHp;
        }
        // how the character walks: the server refuses to open the chest before the fastest player could
        if (sent.timing != null && sent.timing.walkMs > 0)
        {
            expedition.walkSeconds = sent.timing.walkMs / 1000f;
            expedition.maxBoost = Mathf.Max(1f, sent.timing.maxBoost);
        }
        expedition.readyAt = ServerTime.Parse(sent.readyAt);
        CharacterManager.Instance.MarkBusy(character.num, sent.expeditionId, expedition.readyAt);
        expedition.positionInGrid = ExpeditionGridPanel.instance.GetFreeSpot(ExpeditionGridPanel.SIZE_S);
        expedition.panelRun = Instantiate(expeditionPanelPrefab, expedition.positionInGrid.transform);
        expedition.panelRun.GetComponent<ExpeditionRunPanel>().SetExpedition(expedition);
        expedition.Init();
        expeditionList.Add(expedition);
        SoundManager.Play(Sfx.ExpeditionSend);

        Debug.Log("Expedition send " + expedition);
        return expedition;
    }

    public void ExpeditionReturn(Expedition ex)
    {
        Debug.Log("Expedition returned : " + ex);
        // it is back: its chest waits to be opened, there is no time left to show
        GameCharacter leader = ex.character != null ? CharacterManager.Instance.Get(ex.character.num) : null;
        if (leader != null && leader.expeditionId == ex.expeditionId) leader.expeditionReadyAt = null;
        if (LootButtonPrefab == null || LootPanelGrid == null)
        {
            throw new InvalidOperationException("the loot panel of the scene is missing, the chest of " + ex + " cannot be shown");
        }
        // the defeat was already heard when the character fell
        if (!ex.failed) SoundManager.Play(Sfx.ExpeditionReturn);
        GameObject lootButton = Instantiate(LootButtonPrefab, LootPanelGrid.transform);
        lootButton.GetComponent<LootButton>().ex = ex;
    }

    /// <summary>The cost to display before sending: what is really paid is decided by the engine.</summary>
    public int ComputeCost(int time, Location location)
    {
        // the first level is free, so a player who has no money left can always go on
        if (location.level <= 1) return 0;
        return time * 100 * location.level;
    }
    public Item GenerateItem()
    {
        int randomInt = UnityEngine.Random.Range(1, ItemsDatabase.instance.allItems.Length + 1);
        return ItemsDatabase.instance.allItems.Single(x => x.id == randomInt);
    }
}

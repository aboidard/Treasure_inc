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

    [Header("Boss de raid vaincu : il tombe en poussière")]
    [Tooltip("Durée de l'animation, en secondes : le combat se termine après elle")]
    public float bossDustSeconds = 3f;
    [Tooltip("Distance parcourue par les grains, en unités de l'écran")]
    public Vector2 bossDustWind = new Vector2(280f, 170f);
    [Tooltip("Teinte des grains à la fin de leur vol")]
    public Color bossDustColor = new Color(0.85f, 0.8f, 0.75f);

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    /// <summary>The expeditions under way as the server told them at the last login (see MainMenu).</summary>
    public static List<UnderWayAPI> underWay = new List<UnderWayAPI>();

    /// <summary>
    /// The expeditions recovered after a restart that are not back yet and cannot be shown: they come back at their time.
    /// </summary>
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
        ExpeditionProgress.Save(expedition, DateTime.UtcNow);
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
    public void SendExpedition(Location location, int floor, int? caseId, GameCharacter character, Action onSuccess = null,
        int? treasureMap = null)
    {
        if (!HasRoom(ExpeditionGridPanel.SIZE_S)) throw new TooMuchExpeditionsException();

        StartCoroutine(PostExpedition(location, floor, caseId, character, onSuccess, treasureMap));
    }

    /// <summary>
    /// Whether the grid of the expeditions has room for one more: a place for an expedition, two places one above the
    /// other for a raid.
    /// </summary>
    public bool HasRoom(int size)
    {
        if (ExpeditionGridPanel.instance == null) return expeditionList.Count < 5;
        if (size <= ExpeditionGridPanel.SIZE_S) return ExpeditionGridPanel.instance.isFreeSpot(ExpeditionGridPanel.SIZE_S);
        return ExpeditionGridPanel.instance.GetConsecutiveFreeSpots(size) != null;
    }

    /// <summary>
    /// Whether the grid of the expeditions has room for one more (see HasRoom); if not, the player is told to wait for
    /// an expedition to come back (a raid takes two places).
    /// </summary>
    public bool CheckRoom(int size)
    {
        if (HasRoom(size)) return true;
        MessagePanel.instance.DisplayMessage(L.T("expedition.error.too_many.title"),
            L.T(size > ExpeditionGridPanel.SIZE_S ? "raid.error.room" : "expedition.error.too_many"));
        return false;
    }

    /// <summary>
    /// After a restart the expeditions under way are not on the screen any more, but the server still keeps their
    /// character busy until their chest is opened. Such an expedition goes on from the floor it had reached (see
    /// Resume). When the server did not tell what happens on its way, it only comes back when the server says it does
    /// by itself (the characters tell how long is left); at once when the server did not tell.
    /// </summary>
    public void RecoverLostExpeditions()
    {
        List<GameCharacter> crew = CharacterManager.Instance.characters;
        ExpeditionProgress.KeepOnly(crew.Where(c => !c.IsAvailable).Select(c => c.expeditionId).ToList());
        // the raids first: they need two places of the grid, one above the other
        foreach (GameCharacter character in crew.OrderBy(c => UnderWay(c.expeditionId)?.raid != null ? 0 : 1).ToList())
        {
            if (character.IsAvailable || expeditionList.Any(e => e.expeditionId == character.expeditionId)) continue;
            if (LootPanelGrid.GetComponentsInChildren<LootButton>().Any(b => b.ex != null && b.ex.expeditionId == character.expeditionId)) continue;
            Expedition known = waiting.FirstOrDefault(e => e.expeditionId == character.expeditionId);
            if (known != null)
            {
                known.readyAt = character.expeditionReadyAt;
                continue;
            }

            UnderWayAPI left = UnderWay(character.expeditionId);
            if (left != null && Resume(left, character)) continue;

            Expedition lost = new Expedition();
            lost.expeditionId = character.expeditionId;
            lost.expeditionName = L.F("expedition.of", character.DisplayName);
            lost.character = character;
            // the characters of a raid share its expedition: they come back together
            List<GameCharacter> party = CharacterManager.Instance.characters.FindAll(c => c.expeditionId == character.expeditionId);
            if (party.Count > 1) lost.party = party;
            lost.eventCode = ExpeditionProgress.Get(character.expeditionId)?.eventCode;
            lost.over = true;
            lost.readyAt = character.expeditionReadyAt;
            if (ServerTime.SecondsUntil(lost.readyAt) > 0f) waiting.Add(lost);
            else ExpeditionReturn(lost);
        }
    }

    private static UnderWayAPI UnderWay(string expeditionId)
    {
        return string.IsNullOrEmpty(expeditionId) ? null : underWay.FirstOrDefault(e => e.expeditionId == expeditionId);
    }

    /// <summary>
    /// Shows an expedition again after a restart, at the start of the floor it is on: the one kept on the device
    /// (ExpeditionProgress), so what the player gained by touching the screen is not lost, plus the floors done since
    /// at the pace of a character nobody hurries. Over meanwhile, its chest is there at once. False when it cannot be
    /// shown: nothing to play, or no room.
    /// </summary>
    private bool Resume(UnderWayAPI left, GameCharacter character)
    {
        bool isRaid = left.raid != null;
        if (!isRaid && (left.run == null || left.run.floors == null || left.run.floors.Count == 0)) return false;
        int floors = isRaid ? 1 : left.run.floors.Count;
        if (left.floorsMs == null || left.floorsMs.Count != floors) return false;
        DateTime? readyAt = ServerTime.Parse(left.readyAt);
        if (readyAt == null) return false;

        ExpeditionProgress.Entry saved = ExpeditionProgress.Get(left.expeditionId);
        DateTime now = DateTime.UtcNow;
        int floor = 1;
        DateTime startedAt = readyAt.Value.AddMilliseconds(-left.floorsMs.Sum());
        if (!isRaid && saved != null && saved.floor >= 1 && saved.floor <= floors)
        {
            floor = saved.floor;
            startedAt = new DateTime(saved.startedAt, DateTimeKind.Utc);
        }
        // a clock set back meanwhile
        if (startedAt > now) startedAt = now;
        while (floor <= floors && startedAt.AddMilliseconds(left.floorsMs[floor - 1]) <= now)
        {
            startedAt = startedAt.AddMilliseconds(left.floorsMs[floor - 1]);
            floor++;
        }
        bool back = floor > floors || ServerTime.SecondsUntil(readyAt) <= 0f;

        Expedition expedition = new Expedition();
        expedition.expeditionId = left.expeditionId;
        expedition.itemCount = left.itemCount;
        expedition.expeditionName = saved != null && !string.IsNullOrEmpty(saved.name) ? saved.name
            : L.F("expedition.of", character.DisplayName);
        expedition.location = LocationOf(left, saved);
        expedition.nbTtotalFloor = Mathf.Max(1, left.floors);
        expedition.character = character;
        expedition.readyAt = readyAt;
        if (isRaid)
        {
            expedition.raid = left.raid;
            expedition.party = (left.characters ?? new List<int>()).Select(num => CharacterManager.Instance.Get(num))
                .Where(member => member != null).ToList();
            expedition.character = expedition.party.FirstOrDefault() ?? character;
            if (left.timing != null && left.timing.introMs > 0) expedition.raidIntroSeconds = left.timing.introMs / 1000f;
            expedition.eventCode = saved != null ? saved.eventCode : null;
            expedition.raidElapsedSeconds = (float)(now - startedAt).TotalSeconds;
        }
        else
        {
            expedition.run = left.run;
            expedition.maxHp = left.run.maxHp;
            if (left.timing != null && left.timing.walkMs > 0)
            {
                expedition.walkSeconds = left.timing.walkMs / 1000f;
                expedition.maxBoost = Mathf.Max(1f, left.timing.maxBoost);
            }
        }

        if (back)
        {
            expedition.over = true;
            expedition.failed = isRaid ? !left.raid.win : left.run.dead;
            expedition.floorsCompleted = isRaid ? (left.raid.win ? 1 : 0) : left.run.floorsCompleted;
            ExpeditionReturn(expedition);
            return true;
        }
        if (!HasRoom(isRaid ? ExpeditionGridPanel.SIZE_M : ExpeditionGridPanel.SIZE_S)) return false;
        if (isRaid)
        {
            ShowRaid(expedition);
        }
        else
        {
            expedition.currentFloor = floor;
            expedition.floorsCompleted = floor - 1;
            // the life the character had when it left the floor before
            expedition.hp = floor > 1 ? left.run.floors[floor - 2].hpEnd : left.run.maxHp;
            ShowRun(expedition, startedAt);
        }
        Debug.Log("Expedition resumed at floor " + floor + " : " + expedition);
        return true;
    }

    /// <summary>The place of an expedition left under way: one of the story, or that of an event.</summary>
    private static Location LocationOf(UnderWayAPI left, ExpeditionProgress.Entry saved)
    {
        Location known = LocationsDatabase.instance.allLocations.FirstOrDefault(l =>
            string.Equals(l.name, left.location, StringComparison.OrdinalIgnoreCase));
        if (known != null) return known;
        Location location = ScriptableObject.CreateInstance<Location>();
        location.name = saved != null && saved.location != null ? saved.location : left.location;
        location.level = left.level ?? (saved != null ? saved.level : 1);
        location.biome = saved != null ? saved.biome : null;
        return location;
    }

    private IEnumerator PostExpedition(Location location, int floor, int? caseId, GameCharacter character, Action onSuccess,
        int? treasureMap)
    {
        isSending = true;
        Loader.instance.SetLoading(true);
        SendAttempt attempt = new SendAttempt();
        yield return TrySend(location, floor, caseId, character, treasureMap, attempt);
        Loader.instance.SetLoading(false);
        isSending = false;

        if (attempt.sent)
        {
            onSuccess?.Invoke();
            yield break;
        }
        MessagePanel.instance.DisplayMessage(attempt.title, attempt.text);
        attempt.recover?.Invoke();
    }

    /// <summary>
    /// Asks the API to send several expeditions to the same location, one after the other: each case with the character
    /// of the same rank, the treasure map with the first. It stops at the first refusal: those gone stay gone, and one
    /// message tells how many left and why the next one did not.
    /// </summary>
    /// <param name="onSent">called with the rank of each expedition, as it leaves</param>
    /// <param name="onDone">called at the end with whether they all left</param>
    public void SendExpeditions(Location location, int floor, List<int> caseIds, List<GameCharacter> characters,
        int? treasureMap, Action<int> onSent, Action<bool> onDone)
    {
        StartCoroutine(PostExpeditions(location, floor, caseIds, characters, treasureMap, onSent, onDone));
    }

    private IEnumerator PostExpeditions(Location location, int floor, List<int> caseIds, List<GameCharacter> characters,
        int? treasureMap, Action<int> onSent, Action<bool> onDone)
    {
        // the same loading from the first to the last
        isSending = true;
        Loader.instance.SetLoading(true);
        int total = Mathf.Min(caseIds.Count, characters.Count);
        int sent = 0;
        SendAttempt attempt = null;
        while (sent < total)
        {
            attempt = new SendAttempt();
            if (HasRoom(ExpeditionGridPanel.SIZE_S))
            {
                yield return TrySend(location, floor, caseIds[sent], characters[sent], sent == 0 ? treasureMap : null, attempt);
            }
            else
            {
                attempt.Refuse(L.T("expedition.error.too_many.title"), L.T("expedition.error.too_many"));
            }
            if (!attempt.sent) break;
            onSent?.Invoke(sent);
            sent++;
        }
        Loader.instance.SetLoading(false);
        isSending = false;

        if (sent < total)
        {
            MessagePanel.instance.DisplayMessage(attempt.title, L.F("expedition.group.partial", sent, total) + "\n" + attempt.text);
            attempt.recover?.Invoke();
        }
        onDone?.Invoke(sent == total);
    }

    /// <summary>What became of an expedition the API was asked to send: gone, or refused and why.</summary>
    private class SendAttempt
    {
        public bool sent;
        public string title;
        public string text;
        /// <summary>What to read again after the refusal; null: nothing.</summary>
        public Action recover;

        public void Refuse(string title, string text, Action recover = null)
        {
            this.title = title;
            this.text = text;
            this.recover = recover;
        }
    }

    /// <summary>Asks the API to send an expedition, which starts here once accepted; the caller tells the refusals.</summary>
    private IEnumerator TrySend(Location location, int floor, int? caseId, GameCharacter character, int? treasureMap,
        SendAttempt attempt)
    {
        SendExpeditionRequest body = new SendExpeditionRequest
        {
            location = location.name, difficulty = floor, caseId = caseId, treasureMap = treasureMap, character = character.num
        };
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(NetworkManager.sendExpeditionEndPoint, body, (code, text) =>
        {
            status = code;
            response = text;
        });

        SendExpeditionPanel panel = SendExpeditionPanel.instance;
        if (status == 200)
        {
            attempt.sent = true;
            // the treasure map given to the expedition is spent
            if (treasureMap.HasValue) panel.ForgetTreasureMap(treasureMap.Value);
            try
            {
                SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
                Launch(sent, location, floor, StringGenerator.ExpeditionNameGenerator(), character);
            }
            catch (Exception e)
            {
                // it left all the same: it is found again like after a restart
                Debug.LogException(e);
                CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            }
            yield break;
        }
        // the refusals of the map of the story are told apart by the message of the engine (StoryErrors)
        if (status == 402)
        {
            attempt.Refuse(L.T("error.no_money.title"), L.T("expedition.error.money"));
        }
        else if (status == 409 && StoryErrors.IsCaseBusy(response))
        {
            attempt.Refuse(L.T("story.busy.title"), L.T("story.busy"), panel.LoadMap);
        }
        else if (status == 403 && StoryErrors.IsClosed(response))
        {
            attempt.Refuse(L.T("story.locked.title"), panel.LockedText(), panel.LoadMap);
        }
        else if (status == 403 && StoryErrors.IsHidden(response))
        {
            attempt.Refuse(L.T("story.hidden.title"), L.T("story.hidden"), panel.LoadMap);
        }
        else if (status == 404 && StoryErrors.IsMapMissing(response))
        {
            attempt.Refuse(L.T("story.map.missing.title"), L.T("story.map.missing"),
                () => { if (treasureMap.HasValue) panel.ForgetTreasureMap(treasureMap.Value); });
        }
        else if (status == 400 && StoryErrors.NeedsCase(response))
        {
            attempt.Refuse(L.T("story.choose.title"), L.T("story.choose"));
        }
        else if (status == 409)
        {
            attempt.Refuse(L.T("character.away"), L.F("expedition.error.away", character.DisplayName),
                () => CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); }));
        }
        else
        {
            attempt.Refuse(L.T("error.title"), L.T("expedition.error.failed") + "\n" + response);
        }
    }

    /// <summary>
    /// Asks the API to send a character to an event, for free; the expedition starts here like one of the story, and
    /// onSuccess is called, once the API accepts it.
    /// </summary>
    public void SendEventExpedition(GameEventAPI ev, GameCharacter character, Action onSuccess = null)
    {
        if (!HasRoom(ExpeditionGridPanel.SIZE_S)) throw new TooMuchExpeditionsException();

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
            MessagePanel.instance.DisplayMessage(L.T("events.error.done.title"), L.F("events.error.done", ev.DisplayName));
            yield break;
        }
        if (status == 404)
        {
            MessagePanel.instance.DisplayMessage(L.T("events.error.closed.title"), L.F("events.error.closed", ev.DisplayName));
            yield break;
        }
        if (status == 409)
        {
            MessagePanel.instance.DisplayMessage(L.T("character.away"), L.F("expedition.error.away", character.DisplayName));
            CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            yield break;
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("events.error.failed") + "\n" + response);
            yield break;
        }

        SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
        Launch(sent, EventsWindow.LocationOf(ev), sent.floors > 0 ? sent.floors : ev.floors, ev.DisplayName, character);
        onSuccess?.Invoke();
    }

    /// <summary>
    /// Asks the API to send the expedition of the tutorial (see TutorialManager), for free: the server chooses its
    /// location (one of level 1), its floors and what happens on the way. onSuccess is called once it left, even if an
    /// earlier request had already sent it.
    /// </summary>
    public void SendTutorialExpedition(GameCharacter character, Location fallback, Action onSuccess = null)
    {
        if (!HasRoom(ExpeditionGridPanel.SIZE_S)) throw new TooMuchExpeditionsException();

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
            MessagePanel.instance.DisplayMessage(L.T("expedition.error.sent.title"), L.F("expedition.error.sent", character.DisplayName));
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
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("expedition.error.failed") + "\n" + response);
            yield break;
        }

        SendExpeditionResponse sent = JsonConvert.DeserializeObject<SendExpeditionResponse>(response);
        Location location = LocationsDatabase.instance.allLocations.FirstOrDefault(l =>
            string.Equals(l.name, sent.location, StringComparison.OrdinalIgnoreCase)) ?? fallback;
        Expedition expedition = Launch(sent, location, sent.floors, L.F("expedition.of", character.DisplayName), character);
        expedition.tutorial = true;
        onSuccess?.Invoke();
    }

    /// <summary>
    /// Asks the API to send a party to a raid, for free: the server plays its fight against the boss at once, and the
    /// fight is shown here, over two places of the grid (see RaidPanel). onSuccess is called once the API accepts it.
    /// </summary>
    public void SendRaid(GameEventAPI ev, List<GameCharacter> party, Action onSuccess = null)
    {
        if (!HasRoom(ExpeditionGridPanel.SIZE_M)) throw new TooMuchExpeditionsException();

        StartCoroutine(PostRaid(ev, party, onSuccess));
    }

    private IEnumerator PostRaid(GameEventAPI ev, List<GameCharacter> party, Action onSuccess)
    {
        isSending = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        string endPoint = String.Format(NetworkManager.raidEndPoint, "{0}", Uri.EscapeDataString(ev.code));
        SendRaidRequest body = new SendRaidRequest { characters = party.Select(c => c.num).ToList() };
        yield return NetworkManager.Instance.PostJson(endPoint, body, (code, text) =>
        {
            status = code;
            response = text;
        });
        Loader.instance.SetLoading(false);
        isSending = false;

        if (status == 429)
        {
            MessagePanel.instance.DisplayMessage(L.T("events.error.done.title"), L.F("events.error.done", ev.DisplayName));
            yield break;
        }
        if (status == 404)
        {
            // the event closed, or a character is unknown to the server: the list of the characters is read again
            MessagePanel.instance.DisplayMessage(L.T("events.error.closed.title"), L.F("events.error.closed", ev.DisplayName));
            CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            yield break;
        }
        if (status == 409)
        {
            MessagePanel.instance.DisplayMessage(L.T("character.away"), L.T("raid.error.away"));
            CharacterManager.Instance.Refresh(ok => { if (ok) RecoverLostExpeditions(); });
            yield break;
        }
        if (status == 400)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.F("raid.error.party", Mathf.Max(1, ev.partySize)));
            yield break;
        }
        if (status != 200)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("events.error.failed") + "\n" + response);
            yield break;
        }

        SendRaidResponse sent = JsonConvert.DeserializeObject<SendRaidResponse>(response);
        LaunchRaid(sent, ev, party);
        onSuccess?.Invoke();
    }

    /// <summary>The party the API accepted arrives in front of the boss.</summary>
    private Expedition LaunchRaid(SendRaidResponse sent, GameEventAPI ev, List<GameCharacter> chosen)
    {
        Inventory.Instance.CurrentMoney = sent.money;
        // the party in the order the server placed it: the events of the fight name its characters by this order
        List<GameCharacter> party = new List<GameCharacter>();
        IEnumerable<int> numbers = sent.characters != null && sent.characters.Count > 0
            ? sent.characters : chosen.Select(c => c.num);
        foreach (int num in numbers)
        {
            GameCharacter member = CharacterManager.Instance.Get(num) ?? chosen.FirstOrDefault(c => c.num == num);
            if (member != null) party.Add(member);
        }

        Expedition expedition = new Expedition();
        expedition.expeditionId = sent.expeditionId;
        expedition.itemCount = sent.itemCount;
        expedition.expeditionName = ev.DisplayName;
        expedition.location = EventsWindow.LocationOf(ev);
        expedition.nbTtotalFloor = Mathf.Max(1, sent.floors);
        expedition.party = party;
        expedition.character = party.FirstOrDefault();
        expedition.raid = sent.raid;
        expedition.eventCode = ev.code;
        if (sent.timing != null && sent.timing.introMs > 0) expedition.raidIntroSeconds = sent.timing.introMs / 1000f;
        expedition.readyAt = ServerTime.Parse(sent.readyAt);
        foreach (GameCharacter member in party)
        {
            CharacterManager.Instance.MarkBusy(member.num, sent.expeditionId, expedition.readyAt);
        }
        ShowRaid(expedition);
        ExpeditionFold.Unfold();
        SoundManager.Play(Sfx.ExpeditionSend);

        Debug.Log("Raid send " + expedition);
        return expedition;
    }

    /// <summary>Puts a raid on two places of the grid; its name and place are kept for a restart.</summary>
    private void ShowRaid(Expedition expedition)
    {
        List<GameObject> places = ExpeditionGridPanel.instance.GetConsecutiveFreeSpots(ExpeditionGridPanel.SIZE_M);
        if (places == null) throw new TooMuchExpeditionsException();
        expedition.positionInGrid = places[0];
        expedition.panelRun = RaidPanel.Create(expedition, places[0], places[1]).gameObject;
        expeditionList.Add(expedition);
        ExpeditionProgress.Save(expedition, DateTime.UtcNow);
    }

    /// <summary>Puts an expedition on a place of the grid, at its current floor, which started at this time.</summary>
    private void ShowRun(Expedition expedition, DateTime startedAt)
    {
        expedition.positionInGrid = ExpeditionGridPanel.instance.GetFreeSpot(ExpeditionGridPanel.SIZE_S);
        expedition.panelRun = Instantiate(expeditionPanelPrefab, expedition.positionInGrid.transform);
        expedition.panelRun.GetComponent<ExpeditionRunPanel>().SetExpedition(expedition);
        expedition.Init();
        expeditionList.Add(expedition);
        ExpeditionProgress.Save(expedition, startedAt);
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
        ShowRun(expedition, DateTime.UtcNow);
        ExpeditionFold.Unfold();
        SoundManager.Play(Sfx.ExpeditionSend);

        Debug.Log("Expedition send " + expedition);
        return expedition;
    }

    public void ExpeditionReturn(Expedition ex)
    {
        Debug.Log("Expedition returned : " + ex);
        // it is back: its chest waits to be opened, there is no time left to show
        foreach (GameCharacter member in ex.Members())
        {
            GameCharacter known = CharacterManager.Instance.Get(member.num);
            if (known != null && known.expeditionId == ex.expeditionId) known.expeditionReadyAt = null;
        }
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

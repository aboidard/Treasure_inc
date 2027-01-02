using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// The characters of the user and their equipment, as known by the server: every change goes through the API,
/// which answers the characters afterwards. An equipped item leaves the inventory, and comes back when taken off.
/// The user starts with a few characters and recruits the others by drawing them in a portal (see Recruit).
/// </summary>
public class CharacterManager : MonoBehaviour
{
    private static CharacterManager _Instance;

    public List<GameCharacter> characters = new List<GameCharacter>();
    /// <summary>The portals the characters are summoned from; empty until LoadPortals succeeded.</summary>
    public List<PortalAPI> portals = new List<PortalAPI>();
    /// <summary>The tokens and the guarantees; null until LoadSummons succeeded, and with an older server.</summary>
    public SummonsAPI summons;
    public bool loaded = false;
    public bool isBusy = false;

    public static CharacterManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("CharacterManager").AddComponent<CharacterManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>The portraits of the characters 1, 2, 3..., given by the TeamPanel of the scene (see CharacterArt).</summary>
    public void SetPortraits(List<Sprite> sprites)
    {
        CharacterArt.SetBases(sprites);
        foreach (GameCharacter character in characters)
        {
            character.graphics = CharacterArt.Portrait(character.num);
        }
    }

    public GameCharacter Get(int num)
    {
        return characters.FirstOrDefault(character => character.num == num);
    }

    public bool AnyAvailable()
    {
        // before the characters are known, let the server decide
        return !loaded || characters.Any(character => character.IsAvailable);
    }

    /// <summary>Reads the characters from the server, then calls onDone with true when they were received.</summary>
    public void Refresh(Action<bool> onDone = null)
    {
        StartCoroutine(Request(NetworkManager.Instance.GetJson(NetworkManager.charactersEndPoint, Received), onDone, null,
            response => Apply(JsonConvert.DeserializeObject<List<CharacterAPI>>(response))));
    }

    /// <summary>
    /// Equips an item in the slot of the character; the previous item goes back to the inventory. The item comes from
    /// the inventory, or from the character who wears it: the server refuses while one of the two is on an expedition.
    /// </summary>
    /// <param name="wearer">the other character who wears the item; null when it is in the inventory</param>
    public void Equip(GameCharacter character, int slot, Item item, Action<bool> onDone = null, GameCharacter wearer = null)
    {
        string endPoint = String.Format(NetworkManager.equipItemEndPoint, "{0}", character.num);
        EquipItemRequest body = new EquipItemRequest { slot = slot, itemId = item.id };
        StartCoroutine(Request(NetworkManager.Instance.PostJson(endPoint, body, Received), onDone,
            (status, response) => status == 409 && wearer != null
                ? L.F("equip.error.busy_worn", wearer.DisplayName, character.DisplayName)
                : EquipmentError(status, response),
            response =>
            {
                Apply(JsonConvert.DeserializeObject<List<CharacterAPI>>(response));
                PlayerActions.Counted();
            }));
    }

    /// <summary>Empties the slot of the character: its item goes back to the inventory.</summary>
    public void Unequip(GameCharacter character, int slot, Action<bool> onDone = null)
    {
        string endPoint = String.Format(NetworkManager.unequipItemEndPoint, "{0}", character.num);
        UnequipItemRequest body = new UnequipItemRequest { slot = slot };
        StartCoroutine(Request(NetworkManager.Instance.PostJson(endPoint, body, Received), onDone, EquipmentError,
            response => Apply(JsonConvert.DeserializeObject<List<CharacterAPI>>(response))));
    }

    /// <summary>Reads the portals from the server, then calls onDone with true when they were received.</summary>
    public void LoadPortals(Action<bool> onDone = null)
    {
        StartCoroutine(Request(NetworkManager.Instance.GetJson(NetworkManager.portalsEndPoint, Received), onDone, null,
            response => portals = JsonConvert.DeserializeObject<List<PortalAPI>>(response) ?? new List<PortalAPI>()));
    }

    /// <summary>
    /// Pays for "count" draws in the portal, in gems or in gold. The server chooses the characters: onDone receives
    /// them in the order they were drawn, once the characters and the balance of the user are up to date, or null
    /// when nothing was drawn (the message is already shown).
    /// </summary>
    /// <param name="discounted">the draw of the daily discount: one draw, at the discountCost of the portal</param>
    public void Recruit(PortalAPI portal, int count, bool discounted, Action<RecruitResponse> onDone)
    {
        RecruitRequest body = new RecruitRequest { portal = portal.id, count = count, discount = discounted };
        RecruitResponse drawn = null;
        StartCoroutine(Request(NetworkManager.Instance.PostJson(NetworkManager.recruitEndPoint, body, Received),
            ok => onDone?.Invoke(ok ? drawn : null), RecruitError,
            response =>
            {
                drawn = JsonConvert.DeserializeObject<RecruitResponse>(response);
                Apply(drawn.characters);
                if (drawn.gems.HasValue) Inventory.Instance.CurrentGems = drawn.gems.Value;
                if (drawn.money.HasValue) Inventory.Instance.CurrentMoney = drawn.money.Value;
                if (discounted) summons?.discounts?.Remove(portal.id);
                // the draws count
                PlayerActions.Counted();
            }));
    }

    /// <summary>The server knows the tokens and the exchange: it says how many each portal gives.</summary>
    public bool HasSummons => portals.Any(portal => portal.tokens.HasValue);

    /// <summary>The user still has its draw of the day at the discount in this portal, as far as the server told.</summary>
    public bool HasDiscount(PortalAPI portal) => portal?.discountCost != null && summons?.discounts != null
        && summons.discounts.Contains(portal.id);

    /// <summary>Reads the tokens, the guarantees, the discounts left and the characters to exchange, then calls onDone with true when received.</summary>
    public void LoadSummons(Action<bool> onDone = null)
    {
        StartCoroutine(Request(NetworkManager.Instance.GetJson(NetworkManager.summonsEndPoint, Received), onDone, null,
            response => summons = JsonConvert.DeserializeObject<SummonsAPI>(response)));
    }

    /// <summary>
    /// Once, when the duplicates in excess of the player became tokens: how many. The server tells it until it knows that
    /// the message was shown.
    /// </summary>
    public void TellConversion()
    {
        // an older server has no stars, and nothing to tell
        if (!characters.Any(character => character.stars.HasValue)) return;
        LoadSummons(ok =>
        {
            int converted = ok && summons != null ? summons.convertedTokens : 0;
            if (converted <= 0 || MessagePanel.instance == null) return;
            summons.convertedTokens = 0;
            MessagePanel.instance.DisplayMessage(L.T("awakening.converted.title"),
                L.F("awakening.converted", L.N("count.token", converted)), Sfx.ItemsFound);
            StartCoroutine(Request(NetworkManager.Instance.PostJson(NetworkManager.conversionSeenEndPoint, new object(), Received),
                null, null, response => { }));
        });
    }

    /// <summary>The tokens and the guarantee after draws, once the player has seen them: not before.</summary>
    public void ApplyDraws(string portal, RecruitResponse drawn)
    {
        if (summons == null || !drawn.tokens.HasValue) return;
        summons.tokens = drawn.tokens.Value;
        if (summons.pity == null) summons.pity = new Dictionary<string, int>();
        summons.pity[portal] = drawn.pity ?? 0;
    }

    /// <summary>
    /// Buys one copy of a character with tokens. onDone receives the answer once the characters are up to date, or null
    /// when it was refused (the message is already shown). The tokens of the answer are for the caller to apply, once the
    /// character was shown.
    /// </summary>
    public void Exchange(ExchangeOfferAPI offer, Action<ExchangeResponse> onDone)
    {
        ExchangeRequest body = new ExchangeRequest { num = offer.num, copies = offer.copies };
        ExchangeResponse bought = null;
        StartCoroutine(Request(NetworkManager.Instance.PostJson(NetworkManager.exchangeEndPoint, body, Received),
            ok => onDone?.Invoke(ok ? bought : null), ExchangeError,
            response =>
            {
                bought = JsonConvert.DeserializeObject<ExchangeResponse>(response);
                Apply(bought.characters);
            }));
    }

    /// <summary>The character leads this expedition until its chest is opened.</summary>
    public void MarkBusy(int num, string expeditionId, System.DateTime? readyAt = null)
    {
        GameCharacter character = Get(num);
        if (character == null) return;
        character.expeditionId = expeditionId;
        character.expeditionReadyAt = readyAt;
    }

    /// <summary>The chest of the expedition is opened: its character is available again.</summary>
    public void MarkFree(string expeditionId)
    {
        foreach (GameCharacter character in characters)
        {
            if (character.expeditionId != expeditionId) continue;
            character.expeditionId = null;
            character.expeditionReadyAt = null;
        }
    }

    /// <summary>The character earned experience: its level and its stats are those the server answered.</summary>
    public void ApplyXp(XpGainAPI gain)
    {
        GameCharacter character = gain != null ? Get(gain.character) : null;
        if (character == null) return;
        character.level = Mathf.Max(1, gain.level);
        character.xp = gain.xp;
        character.xpNext = gain.xpNext;
        if (gain.stats != null) character.stats = gain.stats;
    }

    private long lastStatus;
    private string lastResponse;

    private void Received(long status, string response)
    {
        lastStatus = status;
        lastResponse = response;
    }

    /// <param name="errorMessage">the message shown for a status and a response when the request fails; null: no message</param>
    /// <param name="onResponse">reads the response of a successful request</param>
    private IEnumerator Request(IEnumerator call, Action<bool> onDone, Func<long, string, string> errorMessage,
        Action<string> onResponse)
    {
        // one request at a time: the answer of a request replaces every character
        while (isBusy) yield return null;
        isBusy = true;
        Loader.instance.SetLoading(true);
        yield return call;
        Loader.instance.SetLoading(false);
        isBusy = false;

        bool ok = lastStatus == 200;
        if (ok)
        {
            onResponse(lastResponse);
        }
        else if (errorMessage != null)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), errorMessage(lastStatus, lastResponse));
        }
        else
        {
            Debug.LogWarning("Characters request failed (" + lastStatus + ") : " + lastResponse);
        }
        onDone?.Invoke(ok);
    }

    private static string EquipmentError(long status, string response)
    {
        switch (status)
        {
            case 409: return L.T("equip.error.busy");
            case 404: return L.T("error.item_gone");
            case 400: return L.T("equip.error.slot");
            default: return L.T("equip.error.failed") + "\n" + response;
        }
    }

    private string ExchangeError(long status, string response)
    {
        if (status == 402 || status == 404 || status == 409 || status == 410)
        {
            try
            {
                // what changed meanwhile comes with the refusal
                SummonsAPI current = JsonConvert.DeserializeObject<ExchangeResponse>(response)?.summons;
                if (current != null) summons = current;
            }
            catch (JsonException)
            {
                // the message of a proxy: nothing to read in it
            }
        }
        switch (status)
        {
            case 402: return L.T("exchange.error.tokens");
            case 404: return L.T("exchange.error.gone");
            case 409: return L.T("exchange.error.stale");
            case 410: return L.T("exchange.error.max");
            default: return L.T("exchange.error.failed");
        }
    }

    private static string RecruitError(long status, string response)
    {
        switch (status)
        {
            case 402:
                return response != null && response.Contains("\"money\"")
                    ? L.T("recruit.error.gold")
                    : L.T("recruit.error.gems");
            case 404: return L.T("recruit.error.portal");
            case 409: return L.T("recruit.error.discount");
            default: return L.T("recruit.error.failed") + "\n" + response;
        }
    }

    /// <summary>
    /// Replaces the characters by those of the server and keeps the inventory in line: the items that are no
    /// longer worn come back to it, those that are now worn leave it.
    /// </summary>
    private void Apply(List<CharacterAPI> fromServer)
    {
        Dictionary<int, Item> before = characters.SelectMany(character => character.equipment.Values)
            .ToDictionary(item => item.id);

        List<GameCharacter> updated = new List<GameCharacter>();
        foreach (CharacterAPI api in fromServer.OrderBy(c => c.num))
        {
            GameCharacter character = new GameCharacter
            {
                num = api.num,
                name = string.IsNullOrEmpty(api.name) ? L.F("character.unnamed", api.num) : api.name,
                nameEn = api.nameEn,
                namePt = api.namePt,
                rank = string.IsNullOrEmpty(api.rank) ? "D" : api.rank,
                copies = Mathf.Max(1, api.copies),
                stars = api.stars,
                starsAt = api.starsAt,
                nextStarIn = api.nextStarIn,
                tiers = api.tiers,
                level = Mathf.Max(1, api.level),
                xp = api.xp,
                xpNext = api.xpNext,
                stats = api.stats,
                skills = api.skills ?? new List<string>(),
                combat = api.combat,
                graphics = CharacterArt.Portrait(api.num),
                expeditionId = api.expeditionId,
                expeditionReadyAt = ServerTime.Parse(api.expeditionReadyAt),
            };
            foreach (var worn in api.equipment ?? new Dictionary<string, ItemAPI>())
            {
                // the same Item object is kept while it stays equipped
                character.equipment[int.Parse(worn.Key)] = before.TryGetValue(worn.Value.id, out Item known)
                    ? known : Item.CreateItemAPI(worn.Value);
            }
            updated.Add(character);
        }
        characters = updated;
        loaded = true;

        Dictionary<int, Item> after = characters.SelectMany(character => character.equipment.Values)
            .ToDictionary(item => item.id);
        List<Item> inventory = Inventory.Instance.Items;
        inventory.RemoveAll(item => after.ContainsKey(item.id));
        foreach (Item item in before.Values)
        {
            if (!after.ContainsKey(item.id) && !inventory.Any(owned => owned.id == item.id))
            {
                Inventory.Instance.AddItem(item);
            }
        }
    }
}

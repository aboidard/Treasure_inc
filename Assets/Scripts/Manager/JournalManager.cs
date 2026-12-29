using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// The journals of the user, as known by the server. The server counts what the user does: the client only reads them
/// again after an action that may count (PlayerActions.Counted), announces the steps completed since the last reading
/// (NotificationBanner), and asks for the rewards (Claim). An older server has no journal: nothing is shown then.
/// Changed is raised each time they were received.
/// </summary>
public class JournalManager : MonoBehaviour
{
    private static JournalManager _Instance;

    /// <summary>Null until they were received once, and with an older server.</summary>
    private List<JournalAPI> journals;
    public bool isBusy = false;
    public event Action Changed;

    /// <summary>The journals shown to the player since the login, even if the server does not know it yet.</summary>
    private readonly HashSet<string> introduced = new HashSet<string>();
    private bool reading;
    private bool readAgain;
    /// <summary>One more at each login: an answer asked before it is about another player.</summary>
    private int session;

    public static JournalManager Instance
    {
        get
        {
            if (!_Instance)
            {
                _Instance = new GameObject("JournalManager").AddComponent<JournalManager>();
                DontDestroyOnLoad(_Instance.gameObject);
            }
            return _Instance;
        }
    }

    /// <summary>A player has just logged in: nothing is left of the journals of another one.</summary>
    public static void Forget()
    {
        if (!_Instance) return;
        _Instance.StopAllCoroutines();
        _Instance.reading = _Instance.readAgain = _Instance.isBusy = false;
        _Instance.session++;
        _Instance.journals = null;
        _Instance.introduced.Clear();
    }

    /// <summary>A journal; null when the server has none of this id, or did not answer yet.</summary>
    public JournalAPI Get(string id) => journals?.Find(journal => journal.id == id);

    /// <summary>Whether the player knows a journal: before that, its button is hidden and its steps are not announced.</summary>
    public bool IsPresented(JournalAPI journal) => journal.presented || introduced.Contains(journal.id);

    /// <summary>
    /// Reads the journals from the server, without the loading screen nor any message. A reading asked while another one
    /// is under way is made after it, as the first one may have been answered before the action was counted.
    /// </summary>
    public void Refresh()
    {
        if (reading)
        {
            readAgain = true;
            return;
        }
        reading = true;
        StartCoroutine(Read());
    }

    /// <summary>Reads the journals, until the answer.</summary>
    public IEnumerator Reading()
    {
        Refresh();
        while (reading) yield return null;
    }

    private IEnumerator Read()
    {
        int asked = session;
        do
        {
            readAgain = false;
            long status = 0;
            string response = null;
            yield return NetworkManager.Instance.GetJson(NetworkManager.journalsEndPoint, (code, text) =>
            {
                status = code;
                response = text;
            });
            if (asked != session) yield break;
            if (status == 200) Apply(JsonConvert.DeserializeObject<JournalsAPI>(response)?.journals);
            else Debug.LogWarning("Journals request failed (" + status + ")");
        } while (readAgain);
        reading = false;
    }

    /// <summary>The player is being shown this journal: its button appears.</summary>
    public void Introduce(string id)
    {
        introduced.Add(id);
        Changed?.Invoke();
    }

    /// <summary>Tells the server that the player was shown this journal: it is not presented again.</summary>
    public void ConfirmPresented(string id)
    {
        StartCoroutine(NetworkManager.Instance.PostJson(EndPoint(NetworkManager.journalPresentedEndPoint, id),
            new Dictionary<string, object>(), (code, text) =>
            {
                if (code != 200) Debug.LogWarning("Journal " + id + " not noted as presented (" + code + ")");
            }));
    }

    /// <summary>
    /// Takes the reward of a completed step, or the last one: the money, the gems, the materials and the items are added
    /// to those of the user. onDone receives what was given and its items, now in the inventory, or nulls when nothing
    /// was given (the message is already shown).
    /// </summary>
    public void Claim(JournalAPI journal, JournalStepAPI step, Action<JournalClaimResponse, List<Item>> onDone)
    {
        if (isBusy) return;
        StartCoroutine(Claiming(journal, step, onDone));
    }

    private IEnumerator Claiming(JournalAPI journal, JournalStepAPI step, Action<JournalClaimResponse, List<Item>> onDone)
    {
        isBusy = true;
        Loader.instance.SetLoading(true);
        long status = 0;
        string response = null;
        yield return NetworkManager.Instance.PostJson(EndPoint(NetworkManager.claimJournalStepEndPoint, journal.id, step.id),
            new Dictionary<string, object>(), (code, text) =>
            {
                status = code;
                response = text;
            });
        Loader.instance.SetLoading(false);
        isBusy = false;

        if (status != 200)
        {
            Debug.LogWarning("Journal reward refused (" + status + ")");
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T(status == 409 ? "journal.error.claimed" : "quest.error.failed"));
            // what the client shows is not what the server knows
            Refresh();
            onDone?.Invoke(null, null);
            yield break;
        }

        JournalClaimResponse claimed = JsonConvert.DeserializeObject<JournalClaimResponse>(response);
        Inventory.Instance.CurrentMoney = claimed.money;
        Inventory.Instance.CurrentGems = claimed.gems;
        if (claimed.materials != null) Inventory.Instance.Materials = claimed.materials;
        // the materials are shown with the items, but they are only counted
        List<Item> given = RawMaterial.AsItems(claimed.reward?.materials);
        foreach (ItemAPI it in claimed.reward?.items ?? new List<ItemAPI>())
        {
            Item item = Item.CreateItemAPI(it);
            given.Add(item);
            Inventory.Instance.AddItem(item);
        }
        Apply(claimed.journals);
        onDone?.Invoke(claimed, given);
    }

    /// <summary>An end point about some things: "{0}" is left to NetworkManager.</summary>
    private static string EndPoint(string endPoint, params string[] things)
    {
        object[] args = new object[] { "{0}" }.Concat(things.Select(Uri.EscapeDataString)).ToArray();
        return string.Format(endPoint, args);
    }

    private void Apply(List<JournalAPI> fromServer)
    {
        if (fromServer == null) return;
        List<JournalAPI> before = journals;
        journals = fromServer;
        if (before != null) Announce(before);
        Changed?.Invoke();
    }

    /// <summary>A banner for each step completed since the last reading.</summary>
    private void Announce(List<JournalAPI> before)
    {
        foreach (JournalAPI journal in journals)
        {
            JournalAPI known = before.Find(other => other.id == journal.id);
            if (known == null || !IsPresented(journal)) continue;
            HashSet<string> done = new HashSet<string>(known.Steps.Where(step => step.completed).Select(step => step.id));
            foreach (JournalStepAPI step in journal.Steps.Where(step => step.completed && !done.Contains(step.id)))
            {
                string id = journal.id;
                NotificationBanner.Show(new NotificationBanner.Notice
                {
                    title = L.T("journal.step_done"),
                    subtitle = JournalTexts.Step(journal, step),
                    corner = journal.Count,
                    icon = JournalTexts.Icon(journal, step),
                    gift = JournalTexts.MainGift(step.reward),
                    onTouch = () => JournalPanel.Open(id),
                });
            }
        }
    }
}

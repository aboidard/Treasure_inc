using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The button of a journal, after those of the quests, of the gifts and of the news: how many of its steps are done, and
/// a mark while a reward waits. Hidden until the player was shown the journal, once everything is taken, and with a
/// server that has no journal. Laid out in the prefab Resources/Prefabs/JournalButton, which tells its journal.
/// </summary>
public class JournalButton : MonoBehaviour
{
    /// <summary>One button by journal, each with its place on the HUD.</summary>
    private static readonly string[] prefabs = { "Prefabs/JournalButton" };

    private static readonly List<JournalButton> buttons = new List<JournalButton>();

    [Tooltip("The id of the journal, as the server knows it")]
    public string journalId = "tutorial";
    [Tooltip("What is hidden with the button")]
    public GameObject content;
    [Tooltip("The button and its count, for Marius to show")]
    public RectTransform frame;
    public Button button;
    public Text count;
    public RectTransform mark;

    private JournalManager manager;

    /// <summary>The button of a journal on the screen; null while it is hidden.</summary>
    public static RectTransform Shown(string journal)
    {
        JournalButton found = buttons.Find(button => button.journalId == journal);
        return found != null && found.content.activeInHierarchy ? found.frame : null;
    }

    public static void Create(Canvas canvas)
    {
        Transform hud = canvas.transform.Find("HUDPanel");
        foreach (string prefab in prefabs)
        {
            JournalButton model = Resources.Load<JournalButton>(prefab);
            if (model == null || hud == null)
            {
                Debug.LogError("Resources/" + prefab + " or HUDPanel not found : no button for the journal");
                continue;
            }
            Instantiate(model, hud, false).name = model.name;
        }
    }

    private void Awake()
    {
        buttons.Add(this);
        button.onClick.AddListener(() => JournalPanel.Toggle(journalId));
        manager = JournalManager.Instance;
        manager.Changed += Render;
        Render();
    }

    private void OnDestroy()
    {
        buttons.Remove(this);
        // not through Instance, which would create a manager while the game is closing
        if (manager != null) manager.Changed -= Render;
    }

    private void Render()
    {
        JournalAPI journal = manager.Get(journalId);
        bool shown = journal != null && !journal.finished && manager.IsPresented(journal);
        content.SetActive(shown);
        if (!shown) return;
        count.text = journal.Count;
        mark.gameObject.SetActive(journal.claimable > 0 || journal.end != null && journal.end.IsClaimable);
    }

    private void Update()
    {
        if (mark.gameObject.activeInHierarchy) mark.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
    }
}

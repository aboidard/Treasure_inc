using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The button of a journal, after those of the quests, of the gifts and of the news: how many of its steps are done, and
/// a mark while a reward waits. Hidden until the player was shown the journal, once everything is taken, and with a
/// server that has no journal. Laid out in the prefab Resources/Prefabs/JournalButton, which tells its journal.
/// </summary>
public class JournalButton : MonoBehaviour
{
    private const string Prefab = "Prefabs/JournalButton";

    private static JournalButton instance;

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

    /// <summary>The button on the screen; null while it is hidden.</summary>
    public static RectTransform Shown => instance != null && instance.content.activeInHierarchy
        ? instance.frame : null;

    public static void Create(Canvas canvas)
    {
        JournalButton model = Resources.Load<JournalButton>(Prefab);
        Transform hud = canvas.transform.Find("HUDPanel");
        if (model == null || hud == null)
        {
            Debug.LogError("Resources/" + Prefab + " or HUDPanel not found : no button for the journal");
            return;
        }
        JournalButton created = Instantiate(model, hud, false);
        created.name = "JournalButton";
    }

    private void Awake()
    {
        instance = this;
        button.onClick.AddListener(() => JournalPanel.Toggle(journalId));
        manager = JournalManager.Instance;
        manager.Changed += Render;
        Render();
    }

    private void OnDestroy()
    {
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

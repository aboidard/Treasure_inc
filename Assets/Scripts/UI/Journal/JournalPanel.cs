using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A journal: its steps by chapter, each with its reward, and the chest given once all of them are taken. It shows any
/// journal of the server (JournalManager), by its id: nothing here knows what the steps are about.
/// Everything is laid out in the prefab Resources/Prefabs/JournalPanel, with the models of the chapters, of the steps
/// and of the segments of the gauge; the code only copies and fills them. Opened by a JournalButton.
/// </summary>
public class JournalPanel : Panel
{
    private const string Prefab = "Prefabs/JournalPanel";

    public static JournalPanel instance;

    public Text title;

    [Header("The steps")]
    public GameObject stepsPage;
    public Text count;
    [Tooltip("Copied for each step; its child \"Fill\" is shown for a step done")]
    public RectTransform segmentModel;
    public ScrollRect scroll;
    [Tooltip("The title of a chapter: a Text \"Title\" and a Text \"Count\"")]
    public RectTransform chapterModel;
    public JournalRow rowModel;

    [Header("The end: the chest")]
    public GameObject endPage;
    public Text endCount;
    public RectTransform chest;
    public Image glow;
    public Text endTitle;
    [Tooltip("Copied for each thing given: Frame, Frame/Icon, Name and Note")]
    public RectTransform endGiftModel;
    public Text lastWord;
    public Button openButton;

    private string journalId;
    /// <summary>The step whose details are shown; null for none.</summary>
    private string openStep;
    private JournalManager manager;

    /// <summary>Puts the panel of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static JournalPanel Create(GameObject crewPanel)
    {
        JournalPanel model = Resources.Load<JournalPanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no journal");
            return null;
        }
        Transform source = crewPanel.transform;
        JournalPanel created = Instantiate(model, source.parent, false);
        created.name = "JournalPanel";
        created.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        // the panels close each other through this list
        List<Panel> panels = UIManager.instance.panels.ToList();
        panels.Add(created);
        UIManager.instance.panels = panels.ToArray();
        JournalButton.Create(crewPanel.GetComponentInParent<Canvas>().rootCanvas);
        return created;
    }

    /// <summary>The windows that are not in the list of the panels are in front of them: a panel opened then would be hidden.</summary>
    private static bool IsCovered => CharacterChooser.IsOpen || ExpeditionMenu.IsOpen || CrewMenu.IsOpen || EventsWindow.IsOpen
        || NewsWindow.IsOpen || Match3Panel.IsOpen;

    /// <summary>Shows a journal, unless the server does not know it or a window hides the panels.</summary>
    public static void Open(string id)
    {
        if (instance == null || JournalManager.Instance.Get(id) == null || IsCovered) return;
        if (instance.IsOpen() && instance.journalId == id) return;
        if (instance.IsOpen()) instance.Close();
        instance.journalId = id;
        instance.Show();
    }

    /// <summary>The button of a journal: shows it, or closes it.</summary>
    public static void Toggle(string id)
    {
        if (instance != null && instance.IsOpen() && instance.journalId == id) instance.Show();
        else Open(id);
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    protected override void WillStart()
    {
        openButton.GetComponentInChildren<Text>(true).text = L.T("journal.open_chest");
        openButton.onClick.AddListener(() => Claim(Journal, Journal?.end));
        glow.sprite = FxSprites.Soft;
        manager = JournalManager.Instance;
        manager.Changed += OnJournalsChanged;
        manager.Refresh();
    }

    private void OnDestroy()
    {
        // not through Instance, which would create a manager while the game is closing
        if (manager != null) manager.Changed -= OnJournalsChanged;
    }

    private JournalAPI Journal => journalId != null ? JournalManager.Instance.Get(journalId) : null;

    private void OnJournalsChanged()
    {
        if (IsOpen()) Render();
    }

    protected override void WillShow()
    {
        openStep = NextStep()?.id;
        Render();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
        JournalManager.Instance.Refresh();
    }

    private JournalStepAPI NextStep() => Journal?.Steps.FirstOrDefault(step => !step.completed);

    private void Render()
    {
        JournalAPI journal = Journal;
        if (journal == null) return;
        bool over = journal.end != null && journal.end.completed;
        stepsPage.SetActive(!over);
        endPage.SetActive(over);
        title.text = over ? L.T("journal.over") : JournalTexts.Title(journal);
        if (over) RenderEnd(journal);
        else RenderSteps(journal);
    }

    private static string CountText(JournalAPI journal) => L.F("journal.count", journal.completed, journal.total);

    private void RenderSteps(JournalAPI journal)
    {
        count.text = CountText(journal);
        ArenaPanel.Clear(segmentModel);
        for (int i = 0; i < journal.total; i++)
        {
            ArenaPanel.Copy(segmentModel).Find("Fill").gameObject.SetActive(i < journal.completed);
        }

        // the step whose details were shown is done: those of the next one
        if (openStep != null && !journal.Steps.Any(step => step.id == openStep && !step.completed)) openStep = NextStep()?.id;
        ClearList();
        foreach (JournalChapterAPI chapter in journal.chapters)
        {
            RectTransform head = ArenaPanel.Copy(chapterModel);
            head.Find("Title").GetComponent<Text>().text = JournalTexts.Chapter(journal, chapter);
            head.Find("Count").GetComponent<Text>().text = chapter.steps.Count(step => step.completed) + "/" + chapter.steps.Count;
            foreach (JournalStepAPI step in chapter.steps)
            {
                JournalStepAPI shown = step;
                System.Action go = null;
                if (JournalGuide.Exists(journal.id, step.id)) go = () => JournalGuide.Begin(journal.id, shown.id);
                ArenaPanel.Copy(rowModel).Show(journal, step, step.id == openStep, () => Touch(shown), () => Claim(journal, shown), go);
            }
        }
    }

    /// <summary>The chapters and the steps are in one list, with their two models.</summary>
    private void ClearList()
    {
        foreach (Transform child in rowModel.transform.parent)
        {
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            child.gameObject.SetActive(false);
            if (child != rowModel.transform && child != chapterModel) Destroy(child.gameObject);
        }
    }

    private void Touch(JournalStepAPI step)
    {
        openStep = openStep == step.id ? null : step.id;
        Render();
    }

    private void RenderEnd(JournalAPI journal)
    {
        endCount.text = CountText(journal);
        endTitle.text = JournalTexts.Step(journal, journal.end);
        lastWord.text = JournalTexts.LastWord(journal);
        openButton.interactable = !journal.end.claimed;
        ArenaPanel.Clear(endGiftModel);
        foreach (JournalTexts.Gift gift in JournalTexts.Gifts(journal.end.reward))
        {
            RectTransform line = ArenaPanel.Copy(endGiftModel);
            Rarity rarity = gift.item != null ? ArenaPanel.ParseRarity(gift.item.rarity) : gift.gems ? Rarity.Legendary : Rarity.Common;
            line.Find("Frame").GetComponent<Image>().color = Item.getRarityFrameColor(rarity);
            line.Find("Frame/Icon").GetComponent<Image>().sprite = gift.icon;
            line.Find("Name").GetComponent<Text>().text = NameOf(gift);
            line.Find("Note").GetComponent<Text>().text = gift.gems ? JournalTexts.GemsNote(journal)
                : gift.item != null && gift.item.atLeast ? L.T("journal.at_least") : "";
        }
    }

    private static string NameOf(JournalTexts.Gift gift)
    {
        if (gift.gems) return Gems.Amount(gift.count);
        if (gift.item == null) return UIBuilder.Number(gift.count);
        return L.F("journal.gift." + gift.item.kind, Gift.RarityName(gift.item.rarity, false));
    }

    private void Claim(JournalAPI journal, JournalStepAPI step)
    {
        if (journal == null || step == null || JournalManager.Instance.isBusy) return;
        bool last = step == journal.end;
        string name = JournalTexts.Step(journal, step);
        SoundManager.Play(last ? Sfx.ChestRare : Sfx.ChestOpen);
        JournalManager.Instance.Claim(journal, step, (claimed, items) =>
        {
            if (claimed == null) return;
            // nothing is left to read once the chest is open
            if (last && IsOpen()) Close();
            SoundManager.Play(Sfx.Coins);
            LootPanel.instance.ShowItems(name, items, claimed.reward?.gems ?? 0, claimed.reward?.money ?? 0);
        });
    }

    private void Update()
    {
        if (!endPage.activeInHierarchy) return;
        // the chest waits to be opened
        float time = Time.unscaledTime;
        chest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Repeat(time, 2.2f) < 0.4f ? Mathf.Sin(time * 40f) * 4f : 0f);
        glow.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(time * 3f));
    }
}

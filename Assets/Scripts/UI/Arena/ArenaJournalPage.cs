using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The attacks the team of the player suffered while it was away, the latest first.</summary>
public class ArenaJournalPage : ArenaPage
{
    public Text summary;
    public ScrollRect list;
    public ArenaJournalRow rowModel;
    public Button backButton;
    public Button teamButton;

    protected override void WillStart()
    {
        backButton.onClick.AddListener(() => arena.ShowPage(arena.home));
        teamButton.onClick.AddListener(() => arena.ShowTeam(State.locked ? ArenaTeamPage.Mode.Enrolled : ArenaTeamPage.Mode.Enrol));
    }

    public override bool GoBack()
    {
        backButton.onClick.Invoke();
        return true;
    }

    public override void Render()
    {
        ArenaPanel.Clear(rowModel);
        summary.text = L.T("common.loading");
        ArenaManager.Instance.Journal(journal =>
        {
            if (!isActiveAndEnabled) return;
            if (journal == null)
            {
                arena.ShowPage(arena.home);
                return;
            }
            int held = journal.fights.Count(fight => fight.held);
            summary.text = journal.fights.Count == 0 ? L.T("arena.journal.empty")
                : L.Highlight(L.F("arena.journal.held", held, journal.fights.Count)
                    + "\n<y>" + ArenaText.Won(journal.fights.Sum(fight => fight.points)) + "</y>");
            foreach (ArenaSufferedAPI fight in journal.fights) ArenaPanel.Copy(rowModel).Show(fight);
            list.verticalNormalizedPosition = 1f;
        });
    }
}

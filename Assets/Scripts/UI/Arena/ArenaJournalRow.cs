using UnityEngine;
using UnityEngine.UI;

/// <summary>An attack the player suffered.</summary>
public class ArenaJournalRow : MonoBehaviour
{
    public Text title;
    public ArenaTeamRow team;
    public Text when;
    public Image tagFrame;
    public Text tagText;

    public void Show(ArenaSufferedAPI fight)
    {
        title.text = Nickname.Display(fight.nickname);
        team.Show(fight.heroes);
        when.text = ArenaText.Ago(fight.at);
        tagFrame.color = fight.held ? ArenaText.Good : ArenaText.Bad;
        // a defense that holds brings nothing any more after a few in a day
        tagText.text = !fight.held ? L.T("arena.journal.beaten")
            : L.T("arena.journal.repelled") + (fight.points > 0 ? " +" + fight.points : "");
    }
}

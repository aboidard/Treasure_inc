using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The trial team, and the three kinds of dummies to try it on.</summary>
public class ArenaTrainingPage : ArenaPage
{
    public ArenaTeamRow team;
    public Button changeButton;
    [Tooltip("Easy, balanced, hard")]
    public Button[] trainButtons;
    public Button backButton;

    protected override void WillStart()
    {
        changeButton.onClick.AddListener(ChangeTeam);
        for (int i = 0; i < trainButtons.Length; i++)
        {
            string level = ArenaText.Levels[i];
            trainButtons[i].onClick.AddListener(() => arena.Train(level));
        }
        backButton.onClick.AddListener(() =>
        {
            if (State.team != null) arena.ShowPage(arena.home);
            else arena.ShowTeam(ArenaTeamPage.Mode.Enrol);
        });
    }

    public void ChangeTeam()
    {
        arena.ShowTeam(State.locked ? ArenaTeamPage.Mode.Trial : ArenaTeamPage.Mode.Enrol);
    }

    public override bool GoBack()
    {
        backButton.onClick.Invoke();
        return true;
    }

    public override void Render()
    {
        team.Show(Enumerable.Range(0, ArenaDraft.SIZE).Select(ArenaDraft.At)
            .Select(choice => choice == null ? null : CharacterManager.Instance.Get(choice.num)));
        foreach (Button button in trainButtons) button.interactable = ArenaDraft.IsComplete;
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One of the three opponents: a touch on it shows its skills, its button attacks it.</summary>
public class ArenaOpponentCard : MonoBehaviour
{
    public Text title;
    public ArenaTeamRow team;
    public Image levelTag;
    public Text level;
    public Text attackPoints;
    public Button attackButton;
    public Button button;

    private ArenaOpponentAPI opponent;

    public void Prepare(Action<ArenaOpponentAPI> onStudy, Action<ArenaOpponentAPI> onAttack)
    {
        button.onClick.AddListener(() => onStudy(opponent));
        attackButton.onClick.AddListener(() => onAttack(opponent));
    }

    public void Show(ArenaOpponentAPI opponent)
    {
        this.opponent = opponent;
        title.text = opponent.DisplayName;
        team.Show(opponent.heroes);
        level.text = ArenaText.Level(opponent.level);
        levelTag.color = ArenaText.LevelColor(opponent.level);
        attackPoints.text = ArenaText.Won(opponent.points);
    }
}

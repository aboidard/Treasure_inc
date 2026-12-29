using UnityEngine;
using UnityEngine.UI;

/// <summary>The end of an attack: who is still standing, the points, the place, and the chest that was just won.</summary>
public class ArenaResultWindow : MonoBehaviour
{
    public Text title;
    public Text against;
    public ArenaTeamRow team;
    public Text won;
    public ArenaPointsBar points;
    public GameObject chestBox;
    public Image chest;
    public Text chestText;
    public Button button;
    public Text buttonText;

    private ArenaPanel arena;
    /// <summary>The chest to open, 0 for the first one; -1 when none is waiting.</summary>
    private int ready;

    public void Prepare(ArenaPanel arena)
    {
        this.arena = arena;
        points.Prepare(arena.OpenChest);
        button.onClick.AddListener(() =>
        {
            if (ready >= 0) arena.OpenChest(ready);
            else Leave();
        });
        TouchBeside.Closes(gameObject, Leave);
        CloseCross.Ensure((RectTransform)button.transform.parent, Leave);
    }

    public void Show(ArenaAttackAPI attack, string opponent)
    {
        bool win = attack.fight.win;
        title.text = L.T(win ? "raid.victory" : "raid.defeat");
        against.text = opponent == L.T("arena.marius") ? L.T("arena.against_marius") : L.F("arena.against", opponent);
        team.Show(attack.fight.attackers);
        won.text = win ? ArenaText.Won(attack.won) : L.T("arena.lost");
        // before the bar is filled: it takes its size once shown
        gameObject.SetActive(true);

        string rank = ArenaText.Rank(attack.rank, attack.ranked, attack.attacksToRank);
        if (attack.rank.HasValue && attack.rankBefore > attack.rank)
            rank = ArenaText.Ordinal(attack.rank.Value) + " (+" + (attack.rankBefore.Value - attack.rank.Value) + ")";
        points.Show(arena, attack.points, attack.chests, rank);

        ready = attack.chests.FindIndex(one => one.IsReady);
        chestBox.SetActive(ready >= 0);
        if (ready >= 0)
        {
            string rarity = attack.chests[ready].rarity;
            chest.sprite = arena.Chest(rarity);
            chestText.text = L.F("arena.chest_won", Gift.RarityName(rarity, false));
        }
        buttonText.text = L.T(ready >= 0 ? "arena.open" : "arena.continue");
        SoundManager.Play(win && attack.won > 0 ? Sfx.Coins : Sfx.PanelOpen);
    }

    public void Leave()
    {
        gameObject.SetActive(false);
        arena.Reload(() => arena.ShowPage(arena.home));
    }
}

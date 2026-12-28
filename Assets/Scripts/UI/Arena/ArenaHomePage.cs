using UnityEngine;
using UnityEngine.UI;

/// <summary>The first page once the player has a team: its points, its chests, its attacks and its three opponents.</summary>
public class ArenaHomePage : ArenaPage
{
    public Text weekEnds;
    public ArenaPointsBar points;
    [Tooltip("One square per attack of the day")]
    public Image[] attacks;
    public ArenaOpponentCard[] opponents;
    [Tooltip("In place of the opponents when no attack is left")]
    public Text noAttack;
    public Button trainButton;
    public Button teamButton;
    public Button journalButton;
    public GameObject badge;
    public Text badgeText;
    public Button rankingButton;

    private static readonly Color leftColor = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
    private static readonly Color usedColor = new Color32(0x0C, 0x3D, 0x54, 0xFF);

    private bool loading;

    protected override void WillStart()
    {
        points.Prepare(chest => arena.OpenChest(chest));
        foreach (ArenaOpponentCard card in opponents) card.Prepare(arena.study.Open, arena.Attack);
        trainButton.onClick.AddListener(() => arena.ShowPage(arena.training));
        teamButton.onClick.AddListener(() => arena.ShowTeam(State.locked ? ArenaTeamPage.Mode.Enrolled : ArenaTeamPage.Mode.Enrol));
        journalButton.onClick.AddListener(() => arena.ShowPage(arena.journal));
        rankingButton.onClick.AddListener(() => arena.ShowPage(arena.ranking));
    }

    public override void Render()
    {
        loading = false;
        points.Show(arena, State.points, State.chests, ArenaText.Rank(State.rank, State.ranked, State.attacksToRank));
        for (int i = 0; i < attacks.Length; i++)
        {
            attacks[i].gameObject.SetActive(i < State.attacksPerDay);
            attacks[i].color = i < State.attacksLeft ? leftColor : usedColor;
        }
        for (int i = 0; i < opponents.Length; i++)
        {
            bool known = i < State.opponents.Count;
            opponents[i].gameObject.SetActive(known);
            if (known) opponents[i].Show(State.opponents[i]);
        }
        badge.SetActive(State.unseen > 0);
        badgeText.text = State.unseen > 99 ? "99+" : State.unseen.ToString();
        Update();
    }

    private void Update()
    {
        if (State == null || loading) return;
        weekEnds.text = L.F("arena.week_ends", Quest.Duration(ArenaManager.Instance.WeekLeft));
        noAttack.gameObject.SetActive(State.opponents.Count == 0);
        noAttack.text = L.F("arena.no_attack", Quest.Duration(ArenaManager.Instance.DayLeft));
        if (ArenaManager.Instance.DayLeft > 0f) return;
        // a new day: attacks again, other opponents, and maybe another week
        loading = true;
        arena.Reload(() => arena.ShowPage(this));
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>The ranking of the week and its prizes.</summary>
public class ArenaRankingPage : ArenaPage
{
    public Text subtitle;
    [Tooltip("How many attacks are missing to be ranked, or that nobody is")]
    public Text notice;
    public ScrollRect list;
    public ArenaRankingRow rowModel;
    [Tooltip("From the first one to the last share")]
    public ArenaPrizeRow[] prizes;
    public Button backButton;

    protected override void WillStart()
    {
        backButton.onClick.AddListener(() => arena.ShowPage(arena.home));
    }

    public override bool GoBack()
    {
        backButton.onClick.Invoke();
        return true;
    }

    public override void Render()
    {
        ArenaPanel.Clear(rowModel);
        foreach (ArenaPrizeRow prize in prizes) prize.gameObject.SetActive(false);
        subtitle.text = L.T("common.loading");
        notice.text = "";
        ArenaManager.Instance.Ranking(ranking =>
        {
            if (!isActiveAndEnabled) return;
            if (ranking == null) arena.ShowPage(arena.home);
            else Show(ranking);
        });
    }

    private void Show(ArenaRankingAPI ranking)
    {
        subtitle.text = L.F("arena.week_ends", Quest.Duration(ranking.weekEndsIn))
            + (ranking.rank.HasValue ? "" : "\n" + ArenaText.Rank(null, ranking.ranked, ranking.attacksToRank));
        notice.text = ranking.players.Count == 0 ? L.T("arena.ranking.empty") : "";
        int mine = -1;
        for (int i = 0; i < ranking.players.Count; i++)
        {
            ArenaPanel.Copy(rowModel).Show(ranking.players[i]);
            if (ranking.players[i].me) mine = i;
        }
        for (int i = 0; i < prizes.Length && i < ranking.prizes.Count; i++)
        {
            prizes[i].gameObject.SetActive(true);
            prizes[i].Show(arena, ranking.prizes[i]);
        }
        // the player in the middle of the list, when it is further down
        Canvas.ForceUpdateCanvases();
        float hidden = list.content.rect.height - list.viewport.rect.height;
        float row = ranking.players.Count == 0 ? 0f : list.content.rect.height / ranking.players.Count;
        float top = mine < 0 ? 0f : (mine + 0.5f) * row - list.viewport.rect.height / 2f;
        list.verticalNormalizedPosition = hidden <= 0f ? 1f : 1f - Mathf.Clamp01(top / hidden);
    }
}

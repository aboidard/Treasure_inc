using UnityEngine;
using UnityEngine.UI;

/// <summary>A player of the ranking; the row of the player itself stands out.</summary>
public class ArenaRankingRow : MonoBehaviour
{
    public Image frame;
    public Text rank;
    public Image portrait;
    public Text title;
    public Text points;

    public void Show(ArenaPlayerAPI player)
    {
        rank.text = UIBuilder.Number(player.rank);
        portrait.sprite = CharacterArt.Portrait(player.hero);
        title.text = player.me ? L.T("arena.you") : Nickname.Display(player.nickname);
        points.text = UIBuilder.Number(player.points);
        if (player.rank <= 3) SkinText.Set(rank, SkinColor.Highlight);
        if (!player.me) return;
        SkinImage.Set(frame, SkinSprite.TitlePlate);
        foreach (Text text in new[] { rank, title, points }) SkinText.Set(text, SkinColor.TextOnTitlePlate);
    }
}

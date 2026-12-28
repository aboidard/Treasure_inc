using UnityEngine;
using UnityEngine.UI;

/// <summary>A player of the ranking; the row of the player itself is white.</summary>
public class ArenaRankingRow : MonoBehaviour
{
    public Image frame;
    public Text rank;
    public Image portrait;
    public Text title;
    public Text points;

    private static readonly Color podiumColor = new Color32(0xFF, 0xE2, 0x6B, 0xFF);
    private static readonly Color mineFrame = new Color32(0xEE, 0xEE, 0xEE, 0xFF);
    private static readonly Color mineText = new Color32(0x32, 0x32, 0x32, 0xFF);

    public void Show(ArenaPlayerAPI player)
    {
        rank.text = UIBuilder.Number(player.rank);
        portrait.sprite = CharacterArt.Portrait(player.hero);
        title.text = player.me ? L.T("arena.you") : Nickname.Display(player.nickname);
        points.text = UIBuilder.Number(player.points);
        if (player.rank <= 3) rank.color = podiumColor;
        if (!player.me) return;
        frame.color = mineFrame;
        rank.color = title.color = points.color = mineText;
    }
}

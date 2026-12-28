using UnityEngine;
using UnityEngine.UI;

/// <summary>What Monday brings to a part of the ranking; a gold frame marks that of the player.</summary>
public class ArenaPrizeRow : MonoBehaviour
{
    public GameObject mineFrame;
    public Text who;
    public Image chest;
    public Text items;
    public Text gems;

    public void Show(ArenaPanel arena, ArenaPrizeAPI prize)
    {
        mineFrame.SetActive(prize.mine);
        who.text = prize.percent.HasValue ? L.F("arena.top", prize.percent.Value) : ArenaText.Ordinal(1);
        chest.sprite = arena.Chest(prize.rarity);
        items.text = prize.items + " " + Gift.RarityName(prize.rarity, prize.items > 1);
        gems.text = UIBuilder.Number(prize.gems);
    }
}

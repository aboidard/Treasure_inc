using UnityEngine;
using UnityEngine.UI;

/// <summary>A character of a portal and its chance: a copy of the model of the prefab SummonRatesPanel, filled by the code.</summary>
public class SummonRateRow : MonoBehaviour
{
    [Tooltip("Tinted with the color of the rank")]
    public Image portraitFrame;
    public Image portrait;
    public Text rank;
    public Text characterName;
    public Text rate;

    public void Fill(CharacterAPI character)
    {
        Color rankColor = CharacterRank.Color(character.rank);
        portraitFrame.color = new Color(rankColor.r, rankColor.g, rankColor.b, portraitFrame.color.a);
        portrait.sprite = CharacterArt.Portrait(character.num);
        portrait.enabled = portrait.sprite != null;
        rank.text = CharacterRank.Colored(character.rank);
        characterName.text = L.CharacterName(character.num, character.name, character.nameEn, character.namePt);
        rate.text = SummonRatesPanel.Percent(character.rate);
        gameObject.SetActive(true);
    }
}

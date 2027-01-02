using UnityEngine;
using UnityEngine.UI;

/// <summary>A character in its frame, on the page of the team: its portrait, its level and its skills as squares.</summary>
public class ArenaHeroView : MonoBehaviour
{
    public Image portrait;
    public Text level;
    [Tooltip("One square per skill, gold when it is chosen; may be empty")]
    public Image[] skills;
    public StarRow stars;
    [Tooltip("Shown while the character waits for a place")]
    public GameObject picked;
    public Button button;

    private static Color ChosenColor => UISkins.Current.highlight;
    private static Color MissingColor => UISkins.Current.groove;

    /// <param name="character">null for an empty place</param>
    public void Show(GameCharacter character, int skillCount, bool isPicked)
    {
        portrait.enabled = character != null;
        if (character != null) portrait.sprite = character.graphics;
        level.text = character != null ? L.F("arena.level_short", character.level) : "";
        if (stars != null) stars.Show(character);
        AwakenedFrame.Set(portrait, character != null && character.IsAwakened);
        for (int i = 0; i < skills.Length; i++)
        {
            skills[i].enabled = character != null;
            skills[i].color = i < skillCount ? ChosenColor : MissingColor;
        }
        if (picked != null) picked.SetActive(isPicked);
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>A character in its frame, on the page of the team: its portrait, its level and its skills as squares.</summary>
public class ArenaHeroView : MonoBehaviour
{
    public Image portrait;
    public Text level;
    [Tooltip("One square per skill, gold when it is chosen; may be empty")]
    public Image[] skills;
    [Tooltip("Shown while the character waits for a place")]
    public GameObject picked;
    public Button button;

    private static readonly Color chosenColor = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
    private static readonly Color missingColor = new Color32(0x0C, 0x3D, 0x54, 0xFF);

    /// <param name="character">null for an empty place</param>
    public void Show(GameCharacter character, int skillCount, bool isPicked)
    {
        portrait.enabled = character != null;
        if (character != null) portrait.sprite = character.graphics;
        level.text = character != null ? L.F("arena.level_short", character.level) : "";
        for (int i = 0; i < skills.Length; i++)
        {
            skills[i].enabled = character != null;
            skills[i].color = i < skillCount ? chosenColor : missingColor;
        }
        if (picked != null) picked.SetActive(isPicked);
    }
}

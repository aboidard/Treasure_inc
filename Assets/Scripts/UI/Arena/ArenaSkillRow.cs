using UnityEngine;
using UnityEngine.UI;

/// <summary>A skill to take to the arena: its name, what it does there and where it comes from.</summary>
public class ArenaSkillRow : MonoBehaviour
{
    [Tooltip("The gold frame of a chosen skill")]
    public GameObject chosenFrame;
    public Image square;
    public Text title;
    public Text effect;
    public Image tagFrame;
    public Text tagText;
    public Button button;

    private static readonly Color ownColor = new Color32(0x74, 0x38, 0x9C, 0xFF);
    private static readonly Color itemColor = new Color32(0xA0, 0x5F, 0x16, 0xFF);
    private static Color ChosenColor => UISkins.Current.highlight;
    private static Color EmptyColor => UISkins.Current.inset;

    public void Show(string skill, bool fromItem, string tag, bool chosen)
    {
        title.text = Equipment.SkillName(skill);
        effect.text = ArenaText.SkillEffect(skill, fromItem);
        tagText.text = tag;
        tagFrame.color = fromItem ? itemColor : ownColor;
        square.color = chosen ? ChosenColor : EmptyColor;
        chosenFrame.SetActive(chosen);
    }
}

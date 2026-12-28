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

    private static readonly Color ownColor = new Color32(0x2C, 0x67, 0xB5, 0xFF);
    private static readonly Color itemColor = new Color32(0xA0, 0x5F, 0x16, 0xFF);
    private static readonly Color chosenColor = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
    private static readonly Color emptyColor = new Color32(0x0C, 0x3D, 0x54, 0xFF);

    public void Show(string skill, bool fromItem, string tag, bool chosen)
    {
        title.text = Equipment.SkillName(skill);
        effect.text = ArenaText.SkillEffect(skill, fromItem);
        tagText.text = tag;
        tagFrame.color = fromItem ? itemColor : ownColor;
        square.color = chosen ? chosenColor : emptyColor;
        chosenFrame.SetActive(chosen);
    }
}

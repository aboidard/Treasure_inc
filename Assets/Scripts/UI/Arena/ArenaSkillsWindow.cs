using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The skills of a character of the team: two to choose, or those it was enrolled with, only shown.</summary>
public class ArenaSkillsWindow : MonoBehaviour
{
    public Image portrait;
    public Text title;
    public Text subtitle;
    public Text count;
    public ScrollRect list;
    public ArenaSkillRow rowModel;
    public Text empty;
    public Button moveButton;
    public Button okButton;
    public Text okText;

    private ArenaPanel arena;
    private GameCharacter character;
    /// <summary>The place of the character in the draft; -1 when its skills are only shown.</summary>
    private int place;
    private List<ArenaSkill> usable;
    private List<string> chosen;

    public void Prepare(ArenaPanel arena)
    {
        this.arena = arena;
        moveButton.onClick.AddListener(() =>
        {
            Close();
            arena.team.Move(character);
        });
        okButton.onClick.AddListener(Close);
        TouchBeside.Closes(gameObject, Close);
        CloseCross.Ensure((RectTransform)okButton.transform.parent, Close);
    }

    /// <summary>Lets the player choose the skills of the character standing in this place of the draft.</summary>
    public void Choose(int place, GameCharacter character)
    {
        this.place = place;
        usable = ArenaDraft.Usable(character);
        chosen = ArenaDraft.At(place).skills.ToList();
        empty.text = L.T("arena.skills.none");
        Open(character);
        subtitle.text = L.T("arena.skills.choose");
    }

    /// <summary>Shows the skills a character was enrolled with.</summary>
    public void Look(ArenaMemberAPI member)
    {
        place = -1;
        // kept until Monday, even when the item they came from is no longer worn
        empty.text = L.T("arena.skills.nothing");
        usable = member.skills.Select(skill => new ArenaSkill { id = skill.id, fromItem = skill.FromItem }).ToList();
        chosen = member.skills.Select(skill => skill.id).ToList();
        Open(CharacterManager.Instance.Get(member.num));
        subtitle.text = L.T("arena.team.enrolled");
    }

    private void Open(GameCharacter character)
    {
        this.character = character;
        portrait.sprite = character.graphics;
        title.text = character.DisplayName;
        moveButton.gameObject.SetActive(place >= 0);
        okText.text = L.T(place >= 0 ? "arena.ok" : "arena.back");
        gameObject.SetActive(true);
        Render();
        list.verticalNormalizedPosition = 1f;
        SoundManager.Play(Sfx.PanelOpen);
    }

    private void Render()
    {
        count.text = chosen.Count + "/" + ArenaDraft.SKILLS;
        empty.gameObject.SetActive(usable.Count == 0);
        ArenaPanel.Clear(rowModel);
        foreach (ArenaSkill skill in usable)
        {
            ArenaSkillRow row = ArenaPanel.Copy(rowModel);
            row.Show(skill.id, skill.fromItem, skill.Tag, chosen.Contains(skill.id));
            row.button.interactable = place >= 0;
            row.button.onClick.AddListener(() => Toggle(skill.id));
        }
    }

    /// <summary>A third skill takes the place of the one chosen first.</summary>
    private void Toggle(string skill)
    {
        if (!chosen.Remove(skill))
        {
            if (chosen.Count >= ArenaDraft.SKILLS) chosen.RemoveAt(0);
            chosen.Add(skill);
        }
        ArenaDraft.SetSkills(place, chosen.ToList());
        Render();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        arena.team.Render();
    }
}

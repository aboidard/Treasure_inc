using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The five characters of the player, two in front and three behind, and the others below. A touch on a character of the
/// team opens its skills; a touch on another one, then on a place, puts it there.
/// </summary>
public class ArenaTeamPage : ArenaPage
{
    public enum Mode
    {
        /// <summary>The team is made up, to be enrolled.</summary>
        Enrol,
        /// <summary>The team is enrolled until Monday: only shown.</summary>
        Enrolled,
        /// <summary>A team for the dummies, while another one is enrolled.</summary>
        Trial,
    }

    public Mode mode = Mode.Enrol;

    public Text title;
    public Text subtitle;
    public Text heroesTitle;
    [Tooltip("The two in front, then the three behind")]
    public ArenaHeroView[] places;
    public Text hint;
    [Tooltip("The other characters: their title and their list")]
    public GameObject othersBox;
    public ArenaHeroView otherModel;
    public Button tryButton;
    public Text warning;
    public Button mainButton;
    public Text mainText;
    public Button backButton;

    /// <summary>The character waiting for a place; null when none.</summary>
    private GameCharacter picked;

    protected override void WillStart()
    {
        for (int i = 0; i < places.Length; i++)
        {
            int place = i;
            places[i].button.onClick.AddListener(() => TouchPlace(place));
        }
        tryButton.onClick.AddListener(() => arena.ShowPage(arena.training));
        mainButton.onClick.AddListener(Validate);
        backButton.onClick.AddListener(() => arena.ShowPage(arena.home));
    }

    private void OnDisable()
    {
        picked = null;
    }

    public override void Render()
    {
        bool enrolled = mode == Mode.Enrolled;
        bool trial = mode == Mode.Trial;
        bool complete = enrolled || ArenaDraft.IsComplete;
        int owned = CharacterManager.Instance.characters.Count;
        bool few = !enrolled && owned < ArenaDraft.SIZE;

        title.text = L.T(trial ? "arena.trial" : "arena.my_team");
        subtitle.text = L.T(trial ? "arena.trial.subtitle" : enrolled ? "arena.team.enrolled"
            : State.team != null ? "arena.team.previous" : "arena.team.subtitle");
        for (int i = 0; i < places.Length; i++)
        {
            GameCharacter character;
            int skills;
            if (enrolled)
            {
                character = CharacterManager.Instance.Get(State.team[i].num);
                skills = State.team[i].skills.Count;
            }
            else
            {
                ArenaChoice choice = ArenaDraft.At(i);
                character = choice == null ? null : CharacterManager.Instance.Get(choice.num);
                skills = choice == null ? 0 : choice.skills.Count;
            }
            places[i].Show(character, skills, picked != null && character == picked);
        }
        hint.text = L.Highlight(few ? L.F("arena.team.few", owned)
            : picked != null ? L.F("arena.team.place", picked.DisplayName)
            : L.T(enrolled ? "arena.team.look" : "arena.team.hint"));

        ArenaPanel.Clear(otherModel);
        List<GameCharacter> others = enrolled ? new List<GameCharacter>() : CharacterManager.Instance.characters
            .Where(character => ArenaDraft.PlaceOf(character.num) < 0)
            .OrderByDescending(character => character.level).ThenBy(character => character.num).ToList();
        othersBox.SetActive(others.Count > 0);
        foreach (GameCharacter character in others)
        {
            ArenaHeroView view = ArenaPanel.Copy(otherModel);
            view.Show(character, 0, character == picked);
            view.button.onClick.AddListener(() => TouchOther(character));
        }

        tryButton.gameObject.SetActive(mode == Mode.Enrol);
        tryButton.interactable = complete;
        warning.text = enrolled || trial ? "" : L.T("arena.team.warning");
        mainText.text = L.T(enrolled ? "arena.back" : trial ? "arena.ok" : "arena.enrol");
        mainButton.interactable = complete;
        // the first team has nowhere to go back to
        backButton.gameObject.SetActive(mode == Mode.Enrol && State.team != null);
    }

    /// <summary>Waits for the place this character of the team moves to (see ArenaSkillsWindow).</summary>
    public void Move(GameCharacter character)
    {
        picked = character;
        Render();
    }

    private void TouchPlace(int place)
    {
        if (mode == Mode.Enrolled)
        {
            arena.skills.Look(State.team[place]);
            return;
        }
        if (picked != null)
        {
            ArenaDraft.Put(picked, place);
            picked = null;
            SoundManager.Play(Sfx.Equip);
            Render();
            return;
        }
        ArenaChoice choice = ArenaDraft.At(place);
        if (choice != null) arena.skills.Choose(place, CharacterManager.Instance.Get(choice.num));
    }

    private void TouchOther(GameCharacter character)
    {
        int empty = Enumerable.Range(0, ArenaDraft.SIZE).Where(i => ArenaDraft.At(i) == null).DefaultIfEmpty(-1).First();
        if (empty >= 0)
        {
            ArenaDraft.Put(character, empty);
            SoundManager.Play(Sfx.Equip);
        }
        else picked = picked == character ? null : character;
        Render();
    }

    public override bool GoBack()
    {
        if (mode == Mode.Trial) arena.ShowPage(arena.training);
        else if (State.team != null) arena.ShowPage(arena.home);
        else return false;
        return true;
    }

    private void Validate()
    {
        if (mode == Mode.Enrolled) arena.ShowPage(arena.home);
        else if (mode == Mode.Trial) arena.ShowPage(arena.training);
        else arena.confirm.Ask(L.T("arena.enrol.title"), L.T("arena.enrol.text"), L.T("arena.enrol"), Enrol);
    }

    private void Enrol()
    {
        ArenaManager.Instance.Enrol(ArenaDraft.Team, ok =>
        {
            if (!arena.IsShown) return;
            if (ok)
            {
                SoundManager.Play(Sfx.RankStamp);
                arena.ShowPage(arena.home);
            }
            // chosen on another phone, or a character that changed: show what the server knows
            else arena.Reload(() => arena.ShowPage(State.locked ? (ArenaPage)arena.home : this));
        });
    }
}

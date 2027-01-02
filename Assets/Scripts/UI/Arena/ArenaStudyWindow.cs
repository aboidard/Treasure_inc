using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The team of an opponent with its skills, before attacking it.</summary>
public class ArenaStudyWindow : MonoBehaviour
{
    public Text title;
    [Tooltip("The two in front, then the three behind")]
    public Image[] portraits;
    public Text[] names;
    public Text[] skills;
    public StarRow[] stars;
    public Button backButton;
    public Button attackButton;
    public Text attackText;

    private ArenaPanel arena;
    private ArenaOpponentAPI opponent;

    public void Prepare(ArenaPanel arena)
    {
        this.arena = arena;
        backButton.onClick.AddListener(Close);
        TouchBeside.Closes(gameObject, Close);
        CloseCross.Ensure((RectTransform)backButton.transform.parent, Close);
        attackButton.onClick.AddListener(() => arena.Attack(opponent));
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void Open(ArenaOpponentAPI opponent)
    {
        ArenaManager.Instance.Study(opponent, studied =>
        {
            if (!arena.IsShown) return;
            if (studied != null) Show(studied);
            else arena.Reload(() => arena.ShowPage(arena.home));
        });
    }

    private void Show(ArenaOpponentAPI studied)
    {
        opponent = studied;
        title.text = studied.DisplayName;
        for (int i = 0; i < portraits.Length; i++)
        {
            ArenaRivalAPI hero = studied.heroes[i];
            portraits[i].sprite = CharacterArt.Portrait(hero.num);
            stars[i].Show(hero.stars ?? 0, hero.stars.HasValue ? hero.maxStars ?? 0 : 0);
            AwakenedFrame.Set(portraits[i], hero.IsAwakened);
            names[i].text = hero.DisplayName + "   " + L.F("arena.level_short", hero.level);
            List<string> known = hero.skills.Where(Equipment.IsKnownSkill).Select(Equipment.SkillName).ToList();
            skills[i].text = known.Count > 0 ? string.Join(", ", known) : L.T("arena.skills.nothing");
        }
        attackText.text = L.T("arena.attack") + " +" + studied.points;
        gameObject.SetActive(true);
        SoundManager.Play(Sfx.PanelOpen);
    }
}

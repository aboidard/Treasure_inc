using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The five portraits of a team, small, side by side: too small for stars, a character fully awakened has its gold frame.</summary>
public class ArenaTeamRow : MonoBehaviour
{
    public Image[] portraits;

    private static readonly Color fallenColor = new Color(1f, 1f, 1f, 0.35f);

    public void Show(IEnumerable<ArenaHeroAPI> heroes)
    {
        List<ArenaHeroAPI> shown = heroes.ToList();
        Show(shown.Select(hero => CharacterArt.Portrait(hero.num)), shown.Select(hero => hero.IsAwakened));
    }

    /// <summary>Characters of the player; null for an empty place.</summary>
    public void Show(IEnumerable<GameCharacter> characters)
    {
        List<GameCharacter> shown = characters.ToList();
        Show(shown.Select(character => character?.graphics), shown.Select(character => character != null && character.IsAwakened));
    }

    private void Show(IEnumerable<Sprite> sprites, IEnumerable<bool> awakened)
    {
        List<Sprite> shown = sprites.ToList();
        List<bool> framed = awakened.ToList();
        for (int i = 0; i < portraits.Length; i++)
        {
            portraits[i].enabled = i < shown.Count && shown[i] != null;
            if (portraits[i].enabled) portraits[i].sprite = shown[i];
            portraits[i].color = Color.white;
            AwakenedFrame.Set(portraits[i], portraits[i].enabled && framed[i]);
        }
    }

    /// <summary>The team after a fight: those who fell are faded.</summary>
    public void Show(List<ArenaFighterAPI> fighters)
    {
        Show(fighters.Cast<ArenaHeroAPI>());
        for (int i = 0; i < portraits.Length && i < fighters.Count; i++)
        {
            if (fighters[i].hpEnd <= 0) portraits[i].color = fallenColor;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The five portraits of a team, small, side by side.</summary>
public class ArenaTeamRow : MonoBehaviour
{
    public Image[] portraits;

    private static readonly Color fallenColor = new Color(1f, 1f, 1f, 0.35f);

    public void Show(IEnumerable<ArenaHeroAPI> heroes) => Show(heroes.Select(hero => CharacterArt.Portrait(hero.num)));

    public void Show(IEnumerable<Sprite> sprites)
    {
        List<Sprite> shown = sprites.ToList();
        for (int i = 0; i < portraits.Length; i++)
        {
            portraits[i].enabled = i < shown.Count && shown[i] != null;
            if (portraits[i].enabled) portraits[i].sprite = shown[i];
            portraits[i].color = Color.white;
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

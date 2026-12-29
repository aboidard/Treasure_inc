using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class Chest : Event
{
    public Image lootImage;
    public Animator animator;
    public List<Item> loot = new List<Item>();
    public int size;
    /// <summary>What an open chest shows, by the best rarity of its items: see ChestContent.</summary>
    public Sprite[] contentSprites;
    // as the server told it: the best rarity of the items of the chest, null when it is empty
    private string content;
    private bool contentKnown;

    public override void Start()
    {
        lootImage.enabled = false;
    }

    /// <summary>What the chest holds, as the server told it when the expedition was sent (see ExpeditionFloorAPI.chest).</summary>
    public void SetContent(string bestRarity)
    {
        content = bestRarity;
        contentKnown = true;
    }

    public override bool Reach()
    {
        animator.SetBool("Open", true);
        // a chest whose content is not known (an older server) shows the content of the prefab
        if (contentKnown) ChestContent.Show(lootImage, contentSprites, content);
        else lootImage.enabled = true;
        ExpeditionFold.Play(contentKnown ? ChestContent.Sound(content) : Sfx.ChestOpen);
        return true;
    }

    public override List<Item> GetReward()
    {
        return loot;
    }

    public override void SetRewards(List<Item> loot)
    {
        this.loot.AddRange(loot);
    }
}

/// <summary>
/// What an open chest shows: nothing when it is empty, otherwise the sprite of the best rarity of its items, from
/// common to legendary (chests_32x32_2, _5, _8, _11 and _14). The server only tells this rarity before the chest of
/// the expedition is opened: the items are drawn when the expedition is sent.
/// </summary>
public static class ChestContent
{
    private static readonly string[] rarities = { "common", "uncommon", "rare", "epic", "legendary" };

    /// <summary>The rank of a rarity, from 0 (common) to 4 (legendary); -1 for none.</summary>
    public static int Rank(string rarity)
    {
        if (string.IsNullOrEmpty(rarity)) return -1;
        // an unknown rarity still means the chest holds something
        return Math.Max(0, Array.IndexOf(rarities, rarity.ToLowerInvariant()));
    }

    /// <summary>The best of these rarities; null when there is none.</summary>
    public static string Best(IEnumerable<string> found)
    {
        string best = null;
        foreach (string rarity in found)
        {
            if (Rank(rarity) > Rank(best)) best = rarity;
        }
        return best;
    }

    private static readonly Sfx[] sounds = { Sfx.ChestCommon, Sfx.ChestUncommon, Sfx.ChestRare, Sfx.ChestEpic, Sfx.ChestLegendary };

    /// <summary>The sound of a chest opening: plain when it is empty, more magical and longer as its best rarity rises.</summary>
    public static Sfx Sound(string bestRarity)
    {
        int rank = Rank(bestRarity);
        return rank < 0 ? Sfx.ChestEmpty : sounds[Math.Min(rank, sounds.Length - 1)];
    }

    /// <summary>Shows the content of a chest on its image, hidden when the chest is empty.</summary>
    public static void Show(Image image, Sprite[] sprites, string bestRarity)
    {
        int rank = Rank(bestRarity);
        image.enabled = rank >= 0;
        if (rank >= 0 && sprites != null && sprites.Length > 0)
        {
            image.sprite = sprites[Math.Min(rank, sprites.Length - 1)];
        }
    }
}

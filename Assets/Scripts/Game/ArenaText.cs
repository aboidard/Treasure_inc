using System;
using UnityEngine;

/// <summary>The few texts and colors of the arena that several of its screens show.</summary>
public static class ArenaText
{
    public static readonly string[] Levels = { "easy", "balanced", "hard" };

    // the background of a tag, under a white text: the same in every skin
    private static readonly Color[] levelColors =
    {
        new Color32(0x2E, 0x8B, 0x37, 0xFF), new Color32(0xC4, 0x7A, 0x12, 0xFF), new Color32(0xC8, 0x22, 0x2B, 0xFF),
    };

    public static readonly Color Good = levelColors[0];
    public static readonly Color Bad = levelColors[2];

    public static string Level(string level) => L.T("arena.level." + level);

    public static Color LevelColor(string level) => levelColors[Mathf.Clamp(Array.IndexOf(Levels, level), 0, 2)];

    /// <summary>"1er", "7e"; "1st", "22nd".</summary>
    public static string Ordinal(int rank)
    {
        int last = rank % 100 / 10 == 1 ? 0 : rank % 10;
        bool special = L.Language == "fr" ? rank == 1 : last >= 1 && last <= 3;
        return L.F("arena.ordinal." + (special ? last.ToString() : "other"), UIBuilder.Number(rank));
    }

    /// <summary>"7e sur 48", or how many attacks are missing to be ranked.</summary>
    public static string Rank(int? rank, int ranked, int attacksToRank) => rank.HasValue
        ? L.F("arena.rank", Ordinal(rank.Value), UIBuilder.Number(ranked))
        : L.N("arena.to_rank", Mathf.Max(1, attacksToRank));

    public static string Points(int points) => L.Highlight(L.N("arena.points", points));

    /// <summary>"+20 points".</summary>
    public static string Won(int points) => "+" + L.N("arena.won", points);

    /// <summary>"il y a 3 h".</summary>
    public static string Ago(DateTime utc)
    {
        TimeSpan ago = DateTime.UtcNow - utc.ToUniversalTime();
        if (ago.TotalDays >= 1) return L.F("arena.ago.d", (int)ago.TotalDays);
        if (ago.TotalHours >= 1) return L.F("arena.ago.h", (int)ago.TotalHours);
        return L.F("arena.ago.m", Mathf.Max(1, (int)ago.TotalMinutes));
    }

    /// <summary>What a skill does in the arena, where its numbers are not those of the expeditions.</summary>
    public static string SkillEffect(string skill, bool fromItem)
    {
        string key = "skill." + Equipment.SkillFamily(skill) + "_" + Equipment.SkillLevel(skill) + ".arena";
        return L.Highlight(L.T(key + (fromItem ? "_item" : ""), L.T(key, "")));
    }
}

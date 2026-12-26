using System.Collections.Generic;

/// <summary>
/// The quests of the user as the API answers them: a daily board and a weekly one. The server draws the quests,
/// counts their progress and gives their rewards; the client only writes their sentence (see Quest.Describe).
/// </summary>
[System.Serializable]
public class QuestsAPI
{
    /// <summary>How many completed quests wait for their reward to be taken.</summary>
    public int claimable { get; set; }
    public QuestBoardAPI daily { get; set; }
    public QuestBoardAPI weekly { get; set; }
}

[System.Serializable]
public class QuestBoardAPI
{
    /// <summary>The day ("2026-11-16") or the week ("2026-W47") of the board.</summary>
    public string period { get; set; }
    /// <summary>Seconds left, when the answer was made, before the board is replaced by a new one.</summary>
    public long resetIn { get; set; }
    public List<QuestAPI> quests { get; set; }
    /// <summary>
    /// The daily bonus ("daily_bonus"), only on the daily board: a quest like the others, whose progress is how many
    /// of the daily quests are completed. It is claimed like the others and pays gems. Null on the weekly board.
    /// </summary>
    public QuestAPI bonus { get; set; }
}

[System.Serializable]
public class QuestAPI
{
    public string id { get; set; }
    /// <summary>What the quest counts: see Quest.Describe.</summary>
    public string metric { get; set; }
    public int goal { get; set; }
    /// <summary>From 0 to goal.</summary>
    public int progress { get; set; }
    public bool completed { get; set; }
    /// <summary>True once the reward was taken.</summary>
    public bool claimed { get; set; }
    public QuestRewardAPI reward { get; set; }

    public bool IsClaimable => completed && !claimed;
}

[System.Serializable]
public class QuestRewardAPI
{
    public int money { get; set; }
    /// <summary>How many items the quest gives.</summary>
    public int items { get; set; }
    public int gems { get; set; }
    /// <summary>The minutes of experience bonus the quest gives, used as soon as it is claimed; 0 for none.</summary>
    public int xpBoostMinutes { get; set; }
}

/// <summary>The answer to a claimed quest: what it gave, and the state of the user afterwards.</summary>
[System.Serializable]
public class QuestClaimResponse
{
    public string quest { get; set; }
    /// <summary>The balances of the user afterwards.</summary>
    public int money { get; set; }
    public int gems { get; set; }
    public QuestClaimRewardAPI reward { get; set; }
    public QuestsAPI quests { get; set; }
    /// <summary>The experience bonus of the user afterwards; null without one.</summary>
    public XpBoostAPI xpBoost { get; set; }
}

[System.Serializable]
public class QuestClaimRewardAPI
{
    public int money { get; set; }
    public int gems { get; set; }
    public List<ItemAPI> items { get; set; }
    public int xpBoostMinutes { get; set; }
}

public static class Quest
{
    /// <summary>The id of the daily bonus, claimed like a quest.</summary>
    public const string BonusId = "daily_bonus";

    /// <summary>The sentence of a quest, from what it counts and how many times.</summary>
    public static string Describe(QuestAPI quest)
    {
        string goal = UIBuilder.Number(quest.goal);
        switch (quest.metric)
        {
            case "expeditions": return L.F("quest.expeditions", goal);
            case "floors": return L.F("quest.floors", goal);
            case "clears": return L.F("quest.clears", goal);
            case "monsters": return L.F("quest.monsters", goal);
            case "items": return L.F("quest.items", goal);
            case "equipment": return L.F("quest.equipment", goal);
            case "recruits": return L.F("quest.recruits", goal);
            case "sales": return L.F("quest.sales", goal);
            case "digs": return L.F("quest.digs", goal);
            case "quests": return L.F("quest.quests", goal);
            // a quest added to the server after this version of the game
            default: return L.F("quest.unknown", quest.metric, goal);
        }
    }

    public static string Reward(QuestRewardAPI reward)
    {
        if (reward == null) return "";
        List<string> parts = new List<string>();
        if (reward.money > 0) parts.Add(Coins.Amount(reward.money));
        if (reward.gems > 0) parts.Add(Gems.Amount(reward.gems));
        if (reward.items > 0) parts.Add(L.N("count.item", reward.items));
        if (reward.xpBoostMinutes > 0) parts.Add(XpBoostReward(reward.xpBoostMinutes));
        return string.Join(" + ", parts);
    }

    /// <summary>"Bonus XP x1,5 (30 min)": the experience bonus a quest gives.</summary>
    public static string XpBoostReward(int minutes)
    {
        return L.F("xp_boost.reward", XpBoost.FactorText, Duration(minutes * 60f));
    }

    /// <summary>"3 j 4 h", "5 h 12 min", "12 min" or "45 s".</summary>
    public static string Duration(float seconds)
    {
        int left = (int)System.Math.Max(0, System.Math.Ceiling(seconds));
        if (left >= 86400) return L.F("duration.dh", left / 86400, left % 86400 / 3600);
        if (left >= 3600) return L.F("duration.hm", left / 3600, left % 3600 / 60);
        if (left >= 60) return L.F("duration.m", left / 60);
        return L.F("duration.s", left);
    }
}

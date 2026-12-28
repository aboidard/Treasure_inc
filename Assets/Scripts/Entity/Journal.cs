using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The journals of the user as the API answers them: lists of steps, each done once, in any order, and a last reward
/// once all of them are taken. The server counts and gives; the client finds the texts, the icon and the guide of a step
/// by the ids of its journal and its own (JournalTexts, JournalGuide).
/// </summary>
[System.Serializable]
public class JournalsAPI
{
    public List<JournalAPI> journals { get; set; }
}

[System.Serializable]
public class JournalAPI
{
    public string id { get; set; }
    /// <summary>The player was shown this journal once.</summary>
    public bool presented { get; set; }
    /// <summary>Everything is taken, the last reward too.</summary>
    public bool finished { get; set; }
    public int completed { get; set; }
    public int total { get; set; }
    /// <summary>How many rewards wait to be taken.</summary>
    public int claimable { get; set; }
    public List<JournalChapterAPI> chapters { get; set; }
    /// <summary>The last reward, completed once every other one is taken.</summary>
    public JournalStepAPI end { get; set; }

    public IEnumerable<JournalStepAPI> Steps => chapters.SelectMany(chapter => chapter.steps);

    public string Count => completed + "/" + total;
}

[System.Serializable]
public class JournalChapterAPI
{
    public string id { get; set; }
    public List<JournalStepAPI> steps { get; set; }
}

[System.Serializable]
public class JournalStepAPI
{
    public string id { get; set; }
    public int goal { get; set; }
    /// <summary>From 0 to goal.</summary>
    public int progress { get; set; }
    public bool completed { get; set; }
    /// <summary>True once the reward was taken.</summary>
    public bool claimed { get; set; }
    public JournalRewardAPI reward { get; set; }

    public bool IsClaimable => completed && !claimed;
}

[System.Serializable]
public class JournalRewardAPI
{
    public int money { get; set; }
    public int gems { get; set; }
    public MaterialsAPI materials { get; set; }
    public List<JournalItemAPI> items { get; set; }
}

/// <summary>An item a reward will give, before it is given.</summary>
[System.Serializable]
public class JournalItemAPI
{
    /// <summary>"treasure_map", "xp_potion", "shield" or "equipment".</summary>
    public string kind { get; set; }
    /// <summary>"common"... "legendary"; the lowest one when atLeast.</summary>
    public string rarity { get; set; }
    public bool atLeast { get; set; }
    /// <summary>Its sprite; null when it is drawn as it is given.</summary>
    public int? graphics { get; set; }
}

/// <summary>The answer to a reward taken: what it gave, and the state of the user afterwards.</summary>
[System.Serializable]
public class JournalClaimResponse
{
    public string journal { get; set; }
    public string step { get; set; }
    /// <summary>The balances of the user afterwards.</summary>
    public int money { get; set; }
    public int gems { get; set; }
    public MaterialsAPI materials { get; set; }
    public JournalGivenAPI reward { get; set; }
    public List<JournalAPI> journals { get; set; }
}

[System.Serializable]
public class JournalGivenAPI
{
    public int money { get; set; }
    public int gems { get; set; }
    public MaterialsAPI materials { get; set; }
    public List<ItemAPI> items { get; set; }
}

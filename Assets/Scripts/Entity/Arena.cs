using System;
using System.Collections.Generic;

/// <summary>The arena of the player, as the server sends it. The power of a team is never in it: the engine keeps it.</summary>
[Serializable]
public class ArenaAPI
{
    public bool open { get; set; }
    /// <summary>Seconds before Monday.</summary>
    public int weekEndsIn { get; set; }
    /// <summary>Seconds before the attacks are given back.</summary>
    public int dayEndsIn { get; set; }
    /// <summary>The team that attacks and defends, the two in front first; null before the first one.</summary>
    public List<ArenaMemberAPI> team { get; set; }
    /// <summary>The team cannot change any more before Monday.</summary>
    public bool locked { get; set; }
    public int attacksLeft { get; set; }
    public int attacksPerDay { get; set; }
    public int points { get; set; }
    public List<ArenaChestAPI> chests { get; set; }
    /// <summary>Null until the player attacked enough to be ranked.</summary>
    public int? rank { get; set; }
    public int ranked { get; set; }
    public int attacksToRank { get; set; }
    /// <summary>The attacks suffered since the journal was last read.</summary>
    public int unseen { get; set; }
    /// <summary>Empty without a team, or when no attack is left today.</summary>
    public List<ArenaOpponentAPI> opponents { get; set; }
}

/// <summary>A character of a team, its own or of someone else.</summary>
[Serializable]
public class ArenaHeroAPI
{
    /// <summary>0 for a dummy.</summary>
    public int num { get; set; }
    public string name { get; set; }
    public string nameEn { get; set; }
    public string namePt { get; set; }
    public int level { get; set; }
    /// <summary>The stars lit; null for a dummy, for a team enrolled before the stars, and from an older server.</summary>
    public int? stars { get; set; }
    /// <summary>The stars it can have.</summary>
    public int? maxStars { get; set; }

    public bool IsAwakened => stars.HasValue && maxStars > 0 && stars >= maxStars;
    public string DisplayName => L.CharacterName(num, name, nameEn, namePt);
}

/// <summary>A character of the team of the player, with the skills it was given.</summary>
[Serializable]
public class ArenaMemberAPI : ArenaHeroAPI
{
    public List<ArenaSkillAPI> skills { get; set; }
}

[Serializable]
public class ArenaSkillAPI
{
    public string id { get; set; }
    /// <summary>"character" or "item": the numbers of the skill depend on it.</summary>
    public string source { get; set; }

    public bool FromItem => source == "item";
}

[Serializable]
public class ArenaChestAPI
{
    public const string READY = "ready";
    public const string OPENED = "opened";

    public int points { get; set; }
    public string rarity { get; set; }
    /// <summary>"locked", "ready" or "opened".</summary>
    public string state { get; set; }

    public bool IsReady => state == READY;
    public bool IsOpened => state == OPENED;
}

[Serializable]
public class ArenaOpponentAPI
{
    /// <summary>What names this opponent to the server; it says nothing of who it is.</summary>
    public string token { get; set; }
    /// <summary>"easy", "balanced" or "hard".</summary>
    public string level { get; set; }
    public int points { get; set; }
    public string nickname { get; set; }
    /// <summary>A team of Marius, for want of a player of the right strength.</summary>
    public bool marius { get; set; }
    public List<ArenaRivalAPI> heroes { get; set; }

    public string DisplayName => marius ? L.T("arena.marius") : Nickname.Display(nickname);
}

/// <summary>A character of an opponent; its skills are only sent when the opponent is studied.</summary>
[Serializable]
public class ArenaRivalAPI : ArenaHeroAPI
{
    public List<string> skills { get; set; }
}

/// <summary>What an attack gave, then the state of the player afterwards, and the fight to play.</summary>
[Serializable]
public class ArenaAttackAPI
{
    public string level { get; set; }
    public int won { get; set; }
    public int attacksLeft { get; set; }
    public int points { get; set; }
    public List<ArenaChestAPI> chests { get; set; }
    public int? rank { get; set; }
    public int ranked { get; set; }
    public int attacksToRank { get; set; }
    public int? rankBefore { get; set; }
    public ArenaFightAPI fight { get; set; }
}

[Serializable]
public class ArenaTrainingAPI
{
    public string level { get; set; }
    public ArenaFightAPI fight { get; set; }
}

/// <summary>A fight played by the server: 0 to 4 are those who attack, 5 to 9 those who defend, two in front first.</summary>
[Serializable]
public class ArenaFightAPI
{
    public bool win { get; set; }
    /// <summary>Milliseconds.</summary>
    public int duration { get; set; }
    public bool timeUp { get; set; }
    public List<ArenaFighterAPI> attackers { get; set; }
    public List<ArenaFighterAPI> defenders { get; set; }
    public List<ArenaEventAPI> events { get; set; }
}

[Serializable]
public class ArenaFighterAPI : ArenaHeroAPI
{
    public int maxHp { get; set; }
    public int hpEnd { get; set; }
}

/// <summary>Something that happened in a fight; the types are those of the raids (see RaidEventAPI).</summary>
[Serializable]
public class ArenaEventAPI
{
    public int t { get; set; }
    public string type { get; set; }
    public int by { get; set; }
    public int target { get; set; }
    /// <summary>The family of the skill it comes from; null for a plain hit.</summary>
    public string skill { get; set; }
    public int amount { get; set; }
    public bool crit { get; set; }
    /// <summary>The life of the target afterwards.</summary>
    public int hp { get; set; }
}

[Serializable]
public class ArenaOpenedAPI
{
    public List<ItemAPI> items { get; set; }
    public List<ArenaChestAPI> chests { get; set; }
}

[Serializable]
public class ArenaJournalAPI
{
    public int unseen { get; set; }
    public List<ArenaSufferedAPI> fights { get; set; }
}

/// <summary>An attack the team of the player suffered.</summary>
[Serializable]
public class ArenaSufferedAPI
{
    public string nickname { get; set; }
    /// <summary>UTC.</summary>
    public DateTime at { get; set; }
    public bool held { get; set; }
    public int points { get; set; }
    public List<ArenaHeroAPI> heroes { get; set; }
}

[Serializable]
public class ArenaRankingAPI
{
    public int weekEndsIn { get; set; }
    public int points { get; set; }
    public int? rank { get; set; }
    public int ranked { get; set; }
    public int attacksToRank { get; set; }
    public List<ArenaPlayerAPI> players { get; set; }
    public List<ArenaPrizeAPI> prizes { get; set; }
}

[Serializable]
public class ArenaPlayerAPI
{
    public int rank { get; set; }
    public string nickname { get; set; }
    /// <summary>Number of the character that stands for the player.</summary>
    public int hero { get; set; }
    public int points { get; set; }
    public bool me { get; set; }
}

[Serializable]
public class ArenaPrizeAPI
{
    /// <summary>The share of the ranked players it goes to, in percent; null for the first one alone.</summary>
    public int? percent { get; set; }
    public int items { get; set; }
    public string rarity { get; set; }
    public int gems { get; set; }
    /// <summary>What the player would get if the week ended now.</summary>
    public bool mine { get; set; }
}

/// <summary>A team as the server wants it: five characters, the two in front first.</summary>
[Serializable]
public class ArenaTeamRequest
{
    public List<ArenaChoice> heroes { get; set; }
    /// <summary>The dummies to train with; null to enrol the team.</summary>
    [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
    public string level { get; set; }
}

[Serializable]
public class ArenaChoice
{
    public int num { get; set; }
    public List<string> skills { get; set; }
}

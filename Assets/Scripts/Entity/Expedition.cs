using System.Collections.Generic;
using UnityEngine;

public class Expedition
{
    public string expeditionId;
    public string expeditionName;
    public Location location;
    public List<CrewMember> crewMembers = new List<CrewMember>();
    /// <summary>The character leading the expedition: the one shown in the mini game, busy until the chest is opened.</summary>
    public GameCharacter character;
    public int itemCount;
    public int nbTtotalFloor;
    public int currentFloor = 1;
    public int floorsCompleted = 0;
    public GameObject panelRun;
    public GameObject positionInGrid;
    public bool over = false;
    public bool floorOver = false;
    /// <summary>
    /// What happens to the character on the way, as decided by the server when the expedition was sent: the
    /// obstacles of each floor and its fights. Null for an expedition recovered after a restart from a server that
    /// does not tell it again at login.
    /// </summary>
    public ExpeditionRunAPI run;
    /// <summary>The life of the character, kept from a floor to the next.</summary>
    public int hp;
    public int maxHp;
    /// <summary>True once the character died: the expedition comes back at once, with what it found before.</summary>
    public bool failed = false;
    /// <summary>
    /// How the character walks, as the server said: the walk to the chest of a floor lasts walkSeconds, down to
    /// walkSeconds / maxBoost when the player touches the screen. The server refuses to open the chest earlier.
    /// </summary>
    public float walkSeconds = ExpeditionTimingAPI.DEFAULT_WALK_MS / 1000f;
    public float maxBoost = ExpeditionTimingAPI.DEFAULT_MAX_BOOST;
    /// <summary>When the expedition comes back by itself (UTC); null when the server did not tell.</summary>
    public System.DateTime? readyAt;
    /// <summary>True for the expedition of the tutorial (see TutorialManager): Marius explains its obstacles.</summary>
    public bool tutorial;
    /// <summary>
    /// A raid: the fight of its party against a boss, as the server played it (see RaidPanel); null for an expedition.
    /// </summary>
    public RaidAPI raid;
    /// <summary>The code of the event of a raid, to send its party there again; null when it is not known.</summary>
    public string eventCode;
    /// <summary>The characters of a raid, in the order they stand; character is the first of them.</summary>
    public List<GameCharacter> party;
    /// <summary>How long the party of a raid takes to arrive.</summary>
    public float raidIntroSeconds = RaidTimingAPI.DEFAULT_INTRO_MS / 1000f;
    /// <summary>How long ago the raid started, when it is shown again after a restart; 0 for one that just left.</summary>
    public float raidElapsedSeconds;

    public bool IsRaid => raid != null;

    /// <summary>The characters it keeps busy: the party of a raid, the character leading an expedition.</summary>
    public List<GameCharacter> Members()
    {
        if (party != null && party.Count > 0) return party;
        return character != null ? new List<GameCharacter> { character } : new List<GameCharacter>();
    }

    /// <summary>What the server planned for the current floor; null when it planned nothing.</summary>
    public ExpeditionFloorAPI CurrentFloor
    {
        get
        {
            if (run == null || run.floors == null || currentFloor < 1 || currentFloor > run.floors.Count) return null;
            return run.floors[currentFloor - 1];
        }
    }

    public void Init()
    {
        ExpeditionRunPanel runPanel = panelRun != null ? panelRun.GetComponent<ExpeditionRunPanel>() : null;
        if (runPanel != null) runPanel.updateUI();
    }

    public override string ToString()
    {
        return "\"" + expeditionName + "\" (" + (location != null ? location.name : "?") + ") : " + itemCount + " objets";
    }

    public bool IsOver()
    {
        if (panelRun == null) return over;
        RaidPanel raidPanel = panelRun.GetComponent<RaidPanel>();
        if (raidPanel != null) return raidPanel.endMiniGame;
        return panelRun.GetComponent<ExpeditionRunPanel>().endMiniGame;
    }

    /// <summary>
    /// The best rarity of the items the character brings back, null when it brings back nothing; unknown (false)
    /// for an expedition the server told nothing of the chests (recovered after a restart, or an older server).
    /// </summary>
    public bool BestLoot(out string best)
    {
        best = null;
        if (raid != null)
        {
            best = raid.chest;
            return true;
        }
        if (run == null || run.floors == null) return false;
        List<string> chests = new List<string>();
        foreach (ExpeditionFloorAPI floor in run.floors) chests.Add(floor.chest);
        best = ChestContent.Best(chests);
        return true;
    }

    /// <summary>The loot found so far: it grows with the floors, up to the items of the chest on the last floor.</summary>
    public int LootFound()
    {
        return itemCount * floorsCompleted / nbTtotalFloor;
    }
}

[System.Serializable]
public class DigCaseRequest
{
    public string location { get; set; }
    public int caseId { get; set; }
    public int cost { get; set; }
}

[System.Serializable]
public class DigCaseResponse
{
    public int rarity { get; set; }
    public int money { get; set; }
}

[System.Serializable]
public class SendExpeditionRequest
{
    public string location { get; set; }
    public int difficulty { get; set; }
    public int? caseId { get; set; }
    /// <summary>The id of a treasure map of the inventory given to the expedition; null: none.</summary>
    public int? treasureMap { get; set; }
    /// <summary>Number of the character leading the expedition.</summary>
    public int character { get; set; }
}

[System.Serializable]
public class SendExpeditionResponse
{
    public string expeditionId { get; set; }
    public int money { get; set; }
    public int itemCount { get; set; }
    /// <summary>The experience the character will earn when the chest is opened.</summary>
    public int xp { get; set; }
    /// <summary>What happens to the character on the way; null from a server older than the fights.</summary>
    public ExpeditionRunAPI run { get; set; }
    /// <summary>How many floors the expedition goes down; 0 from a server older than the events.</summary>
    public int floors { get; set; }
    /// <summary>When the expedition comes back by itself (ISO-8601, UTC); null from an older server.</summary>
    public string readyAt { get; set; }
    /// <summary>The earliest its chest can be opened, by a player touching the screen all the way.</summary>
    public string fastestAt { get; set; }
    /// <summary>How the character walks; null from an older server.</summary>
    public ExpeditionTimingAPI timing { get; set; }
    /// <summary>Where the expedition of the tutorial goes, chosen by the server; null otherwise.</summary>
    public string location { get; set; }
}

/// <summary>
/// An expedition whose chest is not opened yet, as the server tells it at login: what it answered when it left (the run
/// of an expedition or the fight of a raid), so that it is shown again after a restart.
/// </summary>
[System.Serializable]
public class UnderWayAPI
{
    public string expeditionId { get; set; }
    public int? character { get; set; }
    public List<int> characters { get; set; }
    public int itemCount { get; set; }
    public int floors { get; set; }
    public string readyAt { get; set; }
    public string location { get; set; }
    /// <summary>The level of an event; null for a location of the story, which has its own.</summary>
    public int? level { get; set; }
    public ExpeditionRunAPI run { get; set; }
    public RaidAPI raid { get; set; }
    public UnderWayTimingAPI timing { get; set; }
    /// <summary>How long each floor lasts without touching the screen, in milliseconds (a raid has one).</summary>
    public List<long> floorsMs { get; set; }
}

/// <summary>The times of an expedition (ExpeditionTimingAPI) or those of a raid (RaidTimingAPI).</summary>
[System.Serializable]
public class UnderWayTimingAPI
{
    public int walkMs { get; set; }
    public float maxBoost { get; set; }
    public int introMs { get; set; }
    public int endMs { get; set; }
}

/// <summary>How the character of an expedition walks to the chest of each floor, as the server decides it.</summary>
[System.Serializable]
public class ExpeditionTimingAPI
{
    public const int DEFAULT_WALK_MS = 7500;
    public const float DEFAULT_MAX_BOOST = 3f;

    /// <summary>The walk from the start of a floor to its chest, without touching the screen.</summary>
    public int walkMs { get; set; }
    /// <summary>How many times faster the character walks at most when the screen is touched.</summary>
    public float maxBoost { get; set; }
}

/// <summary>The times the server sends: ISO-8601, in UTC.</summary>
public static class ServerTime
{
    /// <summary>The time in UTC; null when there is none or it cannot be read.</summary>
    public static System.DateTime? Parse(string value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        if (!System.DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
                out System.DateTime time))
        {
            return null;
        }
        return time;
    }

    /// <summary>The seconds left before this time; 0 once it is past or unknown.</summary>
    public static float SecondsUntil(System.DateTime? time)
    {
        return time == null ? 0f : Mathf.Max(0f, (float)(time.Value - System.DateTime.UtcNow).TotalSeconds);
    }
}

[System.Serializable]
public class SendEventExpeditionRequest
{
    /// <summary>Number of the character leading the expedition.</summary>
    public int character { get; set; }
}

/// <summary>What the chest of an event gives, besides what an expedition of the story brings back.</summary>
[System.Serializable]
public class GameEventRewardsAPI
{
    public int gems { get; set; }
    public int money { get; set; }
    public int items { get; set; }
    /// <summary>The chest also holds one item of at least this rarity ("rare"...) when the end is reached; null: none.</summary>
    public string minRarity { get; set; }
}

/// <summary>An event open now, as the API describes it to a player.</summary>
[System.Serializable]
public class GameEventAPI
{
    public string code { get; set; }
    public string name { get; set; }
    /// <summary>The English text written in the administration; null when none (or from an older server).</summary>
    public string nameEn { get; set; }
    /// <summary>The Portuguese one, likewise.</summary>
    public string namePt { get; set; }
    public string description { get; set; }
    /// <summary>The English text written in the administration; null when none (or from an older server).</summary>
    public string descriptionEn { get; set; }
    /// <summary>The Portuguese one, likewise.</summary>
    public string descriptionPt { get; set; }
    /// <summary>The name and the description in the language of the game.</summary>
    public string DisplayName => L.Admin(name, nameEn, namePt);
    public string DisplayDescription => L.Admin(description, descriptionEn, descriptionPt);
    /// <summary>A sprite of Resources/Events, or the URL of a picture.</summary>
    public string image { get; set; }
    /// <summary>The difficulty, from 1 (easy) to 3 (hard).</summary>
    public int level { get; set; }
    /// <summary>Where the expedition happens, whatever the level: "mine", "garden" or "lac"; null from an older server.</summary>
    public string biome { get; set; }
    public int floors { get; set; }
    public GameEventRewardsAPI rewards { get; set; }
    public int maxPerDay { get; set; }
    public int runsToday { get; set; }
    /// <summary>How many expeditions the player may still send there today; null without a daily limit.</summary>
    public int? remainingToday { get; set; }
    /// <summary>ISO-8601; null when the event does not end.</summary>
    public string end { get; set; }
    /// <summary>"expedition" (one character goes down the floors) or "raid" (a party fights a boss); null from an older server.</summary>
    public string kind { get; set; }
    /// <summary>How many different characters a raid asks for; 1 for an expedition.</summary>
    public int partySize { get; set; }
    /// <summary>The boss of a raid (see BossArt); null for an expedition.</summary>
    public string boss { get; set; }

    public const string RAID = "raid";
    public bool IsRaid => kind == RAID;
}

/// <summary>The party sent to a raid: the numbers of its characters, all different, in the order they stand.</summary>
[System.Serializable]
public class SendRaidRequest
{
    public List<int> characters { get; set; }
}

/// <summary>A party that left for a raid: its fight is already played by the server, the client only shows it.</summary>
[System.Serializable]
public class SendRaidResponse
{
    public string expeditionId { get; set; }
    public List<int> characters { get; set; }
    public int money { get; set; }
    /// <summary>How many items the chest holds: none when the boss won.</summary>
    public int itemCount { get; set; }
    /// <summary>The experience each character of the party earns when the chest is opened.</summary>
    public int xp { get; set; }
    public RaidAPI raid { get; set; }
    public int floors { get; set; }
    public string readyAt { get; set; }
    public string fastestAt { get; set; }
    public string location { get; set; }
    public RaidTimingAPI timing { get; set; }
}

/// <summary>How long the client shows the party arriving, then the end of the fight.</summary>
[System.Serializable]
public class RaidTimingAPI
{
    public const int DEFAULT_INTRO_MS = 3000;

    public int introMs { get; set; }
    public int endMs { get; set; }
}

/// <summary>The fight of a raid, as the server played it: its events are shown at their time.</summary>
[System.Serializable]
public class RaidAPI
{
    public RaidBossAPI boss { get; set; }
    /// <summary>The characters, in the order they stand: the events name them by their index here.</summary>
    public List<RaidHeroAPI> party { get; set; }
    public bool win { get; set; }
    public int duration { get; set; }
    public int bossHp { get; set; }
    public List<RaidEventAPI> events { get; set; }
    /// <summary>The best rarity of the items of the chest, null when it is empty.</summary>
    public string chest { get; set; }
}

[System.Serializable]
public class RaidBossAPI
{
    /// <summary>Which boss it is: see BossArt for its look.</summary>
    public string kind { get; set; }
    public string name { get; set; }
    public int hp { get; set; }
    public int attack { get; set; }
    public int defense { get; set; }
    public int interval { get; set; }
    /// <summary>Every how many attacks it charges its big blow.</summary>
    public int smashEvery { get; set; }
    /// <summary>How long it charges it, in milliseconds.</summary>
    public int chargeMs { get; set; }
    /// <summary>Below this share of its life, in percent, it gets angry.</summary>
    public int ragePercent { get; set; }
    /// <summary>How long a character it fetters cannot attack, in milliseconds; 0 when it never does.</summary>
    public int fetterMs { get; set; }
}

[System.Serializable]
public class RaidHeroAPI
{
    public int character { get; set; }
    public int maxHp { get; set; }
    public int hpEnd { get; set; }
}

[System.Serializable]
public class RaidEventAPI
{
    public const string HIT = "hit";
    public const string HEAL = "heal";
    public const string DODGE = "dodge";
    public const string SKILL = "skill";
    /// <summary>A character fell: it is out of the fight.</summary>
    public const string DOWN = "down";
    /// <summary>The boss starts charging its big blow.</summary>
    public const string CHARGE = "charge";
    /// <summary>The big blow falls: the hits on each character follow.</summary>
    public const string SMASH = "smash";
    /// <summary>The boss gets angry: faster and stronger until the end.</summary>
    public const string RAGE = "rage";
    /// <summary>The boss fetters a character: it cannot attack for amount milliseconds.</summary>
    public const string FETTER = "fetter";
    /// <summary>The boss shuts itself in its shell for amount milliseconds: it hardly feels the hits.</summary>
    public const string SHELL = "shell";
    /// <summary>The boss comes out of its shell, dazed for amount milliseconds: it feels the hits more.</summary>
    public const string UNSHELL = "unshell";
    public const string CHARACTER = "c";

    /// <summary>Milliseconds since the fight started.</summary>
    public int t { get; set; }
    public string type { get; set; }
    /// <summary>"c" for a character, "m" for the boss.</summary>
    public string by { get; set; }
    /// <summary>The index in the party of the character concerned: who acts, or who the boss hits; null for the boss alone.</summary>
    public int? hero { get; set; }
    public string skill { get; set; }
    public int amount { get; set; }
    public bool crit { get; set; }
    /// <summary>The life of that character afterwards.</summary>
    public int? hp { get; set; }
    public int bossHp { get; set; }

    public bool ByCharacter => by == CHARACTER;
}

[System.Serializable]
public class GameEventsAPI
{
    public List<GameEventAPI> events { get; set; }
}

[System.Serializable]
public class BalanceAPI
{
    public int money { get; set; }
    public int gems { get; set; }
}

/// <summary>
/// The way of a character through its expedition, as sent by the API: the client only shows it. The floors stop
/// where the character died, when it did.
/// </summary>
[System.Serializable]
public class ExpeditionRunAPI
{
    public int maxHp { get; set; }
    public int floorsCompleted { get; set; }
    public bool dead { get; set; }
    public List<ExpeditionFloorAPI> floors { get; set; }
}

[System.Serializable]
public class ExpeditionFloorAPI
{
    /// <summary>What stands in the way, in the order it is met.</summary>
    public List<EncounterAPI> encounters { get; set; }
    /// <summary>The life recovered at the end of the floor.</summary>
    public int healed { get; set; }
    /// <summary>The life of the character when it leaves the floor; 0 when it died there.</summary>
    public int hpEnd { get; set; }
    /// <summary>
    /// The best rarity of the items of the floor's chest ("common"... "legendary"), null when it is empty: all the
    /// client knows of them before the chest of the expedition is opened.
    /// </summary>
    public string chest { get; set; }
}

/// <summary>A barricade, a monster or the guardian of the chest of a floor.</summary>
[System.Serializable]
public class EncounterAPI
{
    public const string BARRICADE = "barricade";
    public const string MONSTER = "monster";
    public const string GUARDIAN = "guardian";

    public string type { get; set; }
    /// <summary>Where it stands, from the start of the floor (0) to its chest (100).</summary>
    public int position { get; set; }
    /// <summary>The solidity of a barricade, the life of a monster.</summary>
    public int hp { get; set; }
    /// <summary>How long the character is stopped, in milliseconds.</summary>
    public int duration { get; set; }
    /// <summary>Null for a barricade.</summary>
    public MonsterAPI monster { get; set; }
    /// <summary>Null for a barricade.</summary>
    public FightAPI fight { get; set; }

    public bool IsBarricade => type == BARRICADE;
    public bool IsGuardian => type == GUARDIAN;
}

[System.Serializable]
public class MonsterAPI
{
    /// <summary>Which monster it is: see MonsterArt for its look.</summary>
    public string kind { get; set; }
    public string name { get; set; }
    public int hp { get; set; }
    public int attack { get; set; }
    public int defense { get; set; }
    public int interval { get; set; }
}

/// <summary>A fight, already played by the server: its events are shown at their time.</summary>
[System.Serializable]
public class FightAPI
{
    public bool win { get; set; }
    public int duration { get; set; }
    public int hpStart { get; set; }
    public int hpEnd { get; set; }
    public List<FightEventAPI> events { get; set; }
}

[System.Serializable]
public class FightEventAPI
{
    public const string HIT = "hit";
    public const string HEAL = "heal";
    public const string DODGE = "dodge";
    public const string SKILL = "skill";
    public const string CHARACTER = "c";

    /// <summary>Milliseconds since the fight started.</summary>
    public int t { get; set; }
    public string type { get; set; }
    /// <summary>"c" for the character, "m" for the monster.</summary>
    public string by { get; set; }
    /// <summary>The id of the skill of the character it comes from; null for a plain hit.</summary>
    public string skill { get; set; }
    public int amount { get; set; }
    public bool crit { get; set; }
    /// <summary>The life of the character afterwards.</summary>
    public int hp { get; set; }
    public int monsterHp { get; set; }

    public bool ByCharacter => by == CHARACTER;
}

[System.Serializable]
public class OpenChestRequest
{
    public string expeditionId { get; set; }
}

/// <summary>The content of a chest: its items, and what the expedition brought to its character (null: nobody led it).</summary>
[System.Serializable]
public class OpenChestResponse
{
    public List<ItemAPI> items { get; set; }
    /// <summary>An expedition of the story: what it did to its case of the map; null otherwise.</summary>
    public StoryOutcomeAPI map { get; set; }
    public XpGainAPI xp { get; set; }
    /// <summary>How many floors the expedition had; 0 from a server older than the fights.</summary>
    public int floors { get; set; }
    /// <summary>How many of them the character finished: fewer than floors when it died on the way.</summary>
    public int floorsCompleted { get; set; }
    /// <summary>The gems and the money of an event's chest (0 for the story).</summary>
    public int gems { get; set; }
    public int money { get; set; }
    /// <summary>The balances afterwards; null from a server older than the events.</summary>
    public BalanceAPI balance { get; set; }
    /// <summary>A raid: what each character of its party earned (xp is the first); null otherwise.</summary>
    public List<XpGainAPI> xps { get; set; }
    /// <summary>A raid: the characters of its party; null otherwise.</summary>
    public List<int> characters { get; set; }
}
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>A skill a character can take to the arena: its own, or that of an item it wears.</summary>
public class ArenaSkill
{
    public string id;
    /// <summary>It comes from an item: its numbers are smaller.</summary>
    public bool fromItem;
    /// <summary>The slot of that item; 0 when it is not known, or for a skill of the character itself.</summary>
    public int slot;

    public string Tag => slot > 0 ? Equipment.SlotName(slot) : L.T(fromItem ? "arena.skills.item" : "arena.skills.own");
}

/// <summary>
/// The team the player is making up: five places, the two in front first, and two skills for each character. It is
/// what the dummies are tried with, and what is enrolled. It is kept on the device, apart from the enrolled team.
/// </summary>
public static class ArenaDraft
{
    public const int SIZE = 5;
    public const int FRONT = 2;
    public const int SKILLS = 2;
    private const string Pref = "arenaDraft";

    private static ArenaChoice[] places;

    /// <summary>Who stands in a place; null when nobody does.</summary>
    public static ArenaChoice At(int place) => places[place];

    public static bool IsComplete => places != null && places.All(place => place != null);

    public static List<ArenaChoice> Team => places.ToList();

    /// <summary>The place of a character; -1 when it is not in the team.</summary>
    public static int PlaceOf(int num) => Array.FindIndex(places, place => place != null && place.num == num);

    public static void Forget() => places = null;

    /// <summary>
    /// Takes the draft back where it was left, or else the enrolled team, or else the five strongest characters. What
    /// the player no longer has, a character or a skill, is left out.
    /// </summary>
    public static void Load(List<ArenaMemberAPI> enrolled)
    {
        List<ArenaChoice> wanted = places?.ToList() ?? Read() ?? enrolled?.Select(member => new ArenaChoice
        {
            num = member.num,
            skills = member.skills.Select(skill => skill.id).ToList(),
        }).ToList();
        places = new ArenaChoice[SIZE];
        for (int i = 0; wanted != null && i < SIZE && i < wanted.Count; i++)
        {
            ArenaChoice choice = wanted[i];
            GameCharacter character = choice == null ? null : CharacterManager.Instance.Get(choice.num);
            if (character == null || PlaceOf(choice.num) >= 0) continue;
            List<string> usable = Usable(character).Select(skill => skill.id).ToList();
            places[i] = new ArenaChoice
            {
                num = choice.num,
                skills = (choice.skills ?? new List<string>()).Where(usable.Contains).Distinct().Take(SKILLS).ToList(),
            };
        }
        if (places.All(place => place == null)) Suggest();
    }

    /// <summary>The five strongest characters, the two with the most life in front.</summary>
    private static void Suggest()
    {
        List<GameCharacter> best = CharacterManager.Instance.characters
            .OrderByDescending(character => character.Power).ThenBy(character => character.num).Take(SIZE)
            .OrderByDescending(character => character.combat != null ? character.combat.hp : 0).ToList();
        for (int i = 0; i < best.Count; i++) places[i] = New(best[i]);
    }

    private static ArenaChoice New(GameCharacter character) => new ArenaChoice
    {
        num = character.num,
        skills = Usable(character).Take(SKILLS).Select(skill => skill.id).ToList(),
    };

    /// <summary>
    /// Puts a character in a place. One that was already in the team changes places with who stands there; another one
    /// takes the place over.
    /// </summary>
    public static void Put(GameCharacter character, int place)
    {
        int from = PlaceOf(character.num);
        ArenaChoice moved = from >= 0 ? places[from] : New(character);
        if (from >= 0) places[from] = places[place];
        places[place] = moved;
        Save();
    }

    public static void SetSkills(int place, List<string> skills)
    {
        places[place].skills = skills;
        Save();
    }

    /// <summary>
    /// The skills of a character and of what it wears, each family once: its own hides that of an item, as in the
    /// engine, which refuses any other.
    /// </summary>
    public static List<ArenaSkill> Usable(GameCharacter character)
    {
        IEnumerable<ArenaSkill> own = character.skills.Where(Equipment.IsKnownSkill)
            .Select(id => new ArenaSkill { id = id });
        IEnumerable<ArenaSkill> worn = character.equipment.OrderBy(item => item.Key).Where(item => item.Value != null)
            .SelectMany(item => Equipment.Skills(item.Value.stats).Select(id => new ArenaSkill { id = id, fromItem = true, slot = item.Key }));
        List<ArenaSkill> usable = Best(own);
        usable.AddRange(Best(worn).Where(skill =>
            usable.All(mine => Equipment.SkillFamily(mine.id) != Equipment.SkillFamily(skill.id))));
        return usable;
    }

    /// <summary>The highest level of each family.</summary>
    private static List<ArenaSkill> Best(IEnumerable<ArenaSkill> skills) => skills
        .GroupBy(skill => Equipment.SkillFamily(skill.id))
        .Select(family => family.OrderByDescending(skill => Equipment.SkillLevel(skill.id)).First()).ToList();

    private static void Save()
    {
        PlayerPrefs.SetString(PlayerProfile.Key(Pref), JsonConvert.SerializeObject(places));
        PlayerPrefs.Save();
    }

    private static List<ArenaChoice> Read()
    {
        try
        {
            return JsonConvert.DeserializeObject<List<ArenaChoice>>(PlayerPrefs.GetString(PlayerProfile.Key(Pref), ""));
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

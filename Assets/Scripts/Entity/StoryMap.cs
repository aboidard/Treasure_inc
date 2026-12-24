using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The map of a region of the story, as the engine keeps it for the player (getMap): a grid of cases under a fog of
/// war. A case is numbered row * columns + column, from 0 at the top left; at first only the village is revealed, and
/// a case done to its end reveals its four neighbours.
/// </summary>
public class StoryMapAPI
{
    public string region { get; set; }
    public int columns { get; set; }
    public int rows { get; set; }
    public int village { get; set; }
    /// <summary>False while the region is locked: unlockProgress cases out of unlockCompleted finished in unlockAfter.</summary>
    public bool unlocked { get; set; } = true;
    public string unlockAfter { get; set; }
    public int unlockProgress { get; set; }
    public int unlockCompleted { get; set; }
    public List<StoryCaseAPI> cases { get; set; }

    public StoryCaseAPI Case(int id)
    {
        return cases == null ? null : cases.FirstOrDefault(c => c.@case == id);
    }
}

/// <summary>
/// A case of the map. A case under the fog only tells its number. passes: how many expeditions were done to their
/// end there; lootPercent: the share of the base items it still gives; exploring: an expedition under way explores
/// it; rarity: what the scout found there (null: no scout since the last expedition).
/// </summary>
public class StoryCaseAPI
{
    public int @case { get; set; }
    public bool revealed { get; set; }
    public bool completed { get; set; }
    public int passes { get; set; }
    public int lootPercent { get; set; } = 100;
    public bool exploring { get; set; }
    public int? rarity { get; set; }

    /// <summary>
    /// Finished: done to its end and its vein run down to the floor. It has the green check, and counts in the bar of
    /// the location.
    /// </summary>
    public bool IsFinished => revealed && completed && lootPercent <= LocationGridButton.VeinFloor;
}

/// <summary>What an expedition of the story did to its case, told when its chest is opened.</summary>
public class StoryOutcomeAPI
{
    public string region { get; set; }
    public int @case { get; set; }
    /// <summary>Done to its end: the character finished every floor.</summary>
    public bool completed { get; set; }
    /// <summary>The cases it revealed, hidden until then.</summary>
    public List<int> revealed { get; set; }
    public int passes { get; set; }
}

/// <summary>
/// The treasure maps of the story mode: one of each rarity but common, whose sprites follow those of the skins
/// (ids 325 to 328, see TreasureMapArt). Given to an expedition when it is sent, a map adds an item of its rarity to
/// its chest. Never renumber them: the engine knows them (TreasureMaps).
/// </summary>
public static class TreasureMap
{
    public const int FirstId = 325;
    public static readonly Rarity[] Rarities = { Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary };

    public static bool IsMapSprite(int graphicsId)
    {
        return graphicsId >= FirstId && graphicsId < FirstId + Rarities.Length;
    }

    public static bool IsMap(Item item)
    {
        return item != null && !item.IsEquipable && IsMapSprite(item.graphicsId)
            && item.name != null && item.name.StartsWith("item.treasure_map.");
    }

    /// <summary>The treasure maps of the inventory, the rarest first.</summary>
    public static List<Item> InInventory()
    {
        if (Inventory.Instance == null || Inventory.Instance.Items == null) return new List<Item>();
        return Inventory.Instance.Items.Where(IsMap).OrderByDescending(i => (int)i.rarity).ThenBy(i => i.id).ToList();
    }
}

/// <summary>Where an item of a chest comes from, when a bonus brought it (the "origin" the engine gives).</summary>
public static class ItemOrigin
{
    public const string Scout = "scout";
    public const string Character = "character";
    public const string TreasureMap = "treasure_map";
}

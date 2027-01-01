using System;
using System.Collections.Generic;

// What the API sends and receives for the games of the mine (the match 3).

/// <summary>
/// The materials of the user, or a part of them, by key ("ore_1", "cloth_7"... see RawMaterial): they are counted, they
/// are not items.
/// </summary>
[Serializable]
public class MaterialsAPI : Dictionary<string, int>
{
    public int Of(string key) => TryGetValue(key, out int count) ? count : 0;

    public void Take(IDictionary<string, int> taken)
    {
        foreach (KeyValuePair<string, int> material in taken) this[material.Key] = Math.Max(0, Of(material.Key) - material.Value);
    }
}

[Serializable]
public class StartMineRequest
{
    public int character { get; set; }
}

[Serializable]
public class MineStartAPI
{
    /// <summary>The id of the game, given back at its end.</summary>
    public string mine { get; set; }
    public int character { get; set; }
    /// <summary>The number of minutes over which the chests get better; 0 from an older server.</summary>
    public int depths { get; set; }
    /// <summary>What each size of convoy carries (the server calls them boats, see MineConvoyView); null from an older server.</summary>
    public MineCargoAPI cargo { get; set; }
}

[Serializable]
public class MineCargoAPI
{
    /// <summary>The room an item takes in the carts; a unit of ore or plant takes 1.</summary>
    public int itemLoad { get; set; }
    /// <summary>From the smallest to the biggest.</summary>
    public List<MineBoatAPI> boats { get; set; }

    /// <summary>The place in the list of the smallest size that carries this load.</summary>
    public int BoatFor(int load)
    {
        int found = boats.FindIndex(boat => !boat.maxLoad.HasValue || load <= boat.maxLoad.Value);
        return found >= 0 ? found : boats.Count - 1;
    }
}

[Serializable]
public class MineBoatAPI
{
    /// <summary>"rowboat", "sloop", "brig" or "galleon".</summary>
    public string name { get; set; }
    /// <summary>Null for the last one: it carries everything.</summary>
    public int? maxLoad { get; set; }
    /// <summary>What it makes of the prices, in percent.</summary>
    public int rate { get; set; }
}

/// <summary>What the player collected in a game; the server draws the items of the chests.</summary>
[Serializable]
public class FinishMineRequest
{
    public int plants { get; set; }
    public int ore { get; set; }
    public int monsters { get; set; }
    public int chests { get; set; }
    /// <summary>The chests opened in each minute of the game, from the first one: the deeper, the better.</summary>
    public List<int> chestDepths { get; set; }
}

/// <summary>A game that is over: what came back, what the carts cost, and what stayed at the bottom.</summary>
[Serializable]
public class MineResultAPI
{
    public List<ItemAPI> items { get; set; }
    /// <summary>All the ore and all the plants brought back; loot has the detail.</summary>
    public int ore { get; set; }
    public int plant { get; set; }
    /// <summary>What was brought back of each ore and plant, drawn by the server.</summary>
    public MaterialsAPI loot { get; set; }
    public int monsters { get; set; }
    public int chests { get; set; }
    public MineBillAPI bill { get; set; }
    /// <summary>What bringing everything back would have cost.</summary>
    public int fullPrice { get; set; }
    public MineLeftAPI left { get; set; }
    /// <summary>The gold of the user once the bill is paid.</summary>
    public int money { get; set; }
    /// <summary>All the materials of the user now.</summary>
    public MaterialsAPI materials { get; set; }
}

[Serializable]
public class MineBillAPI
{
    public List<MineBillLineAPI> lines { get; set; }
    public int subtotal { get; set; }
    /// <summary>"rowboat", "sloop", "brig" or "galleon".</summary>
    public string boat { get; set; }
    /// <summary>What the number of carts makes of the subtotal, in percent.</summary>
    public int rate { get; set; }
    public int total { get; set; }
}

[Serializable]
public class MineBillLineAPI
{
    /// <summary>"rarity" (value: the rarity of these items) or "material".</summary>
    public string kind { get; set; }
    public string value { get; set; }
    public int count { get; set; }
    public int price { get; set; }
    public int total { get; set; }
}

[Serializable]
public class MineLeftAPI
{
    public List<ItemAPI> items { get; set; }
    public int ore { get; set; }
    public int plant { get; set; }
}

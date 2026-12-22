using System;
using System.Collections.Generic;

// What the API sends and receives for the games of the mine (the match 3).

/// <summary>The raw materials of the user, or a part of them: they are counted, they are not items.</summary>
[Serializable]
public class MaterialsAPI
{
    public int ore { get; set; }
    public int plant { get; set; }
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
}

/// <summary>What the player collected in a game; the server draws the items of the chests.</summary>
[Serializable]
public class FinishMineRequest
{
    public int plants { get; set; }
    public int ore { get; set; }
    public int monsters { get; set; }
    public int chests { get; set; }
}

/// <summary>A game that is over: what came back, what the boat cost, and what stayed on the quay.</summary>
[Serializable]
public class MineResultAPI
{
    public List<ItemAPI> items { get; set; }
    public int ore { get; set; }
    public int plant { get; set; }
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
    /// <summary>What the boat makes of the subtotal, in percent.</summary>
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

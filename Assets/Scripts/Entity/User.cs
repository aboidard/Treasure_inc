using Newtonsoft.Json;

/// <summary>The user, with its nickname (see NicknameAPI; null from an older server).</summary>
[System.Serializable]
public class User : NicknameAPI
{
    public int id { get; set; }
    [JsonProperty("public_key")]
    public string publicKey { get; set; }
    [JsonProperty("private_key")]
    public string privateKey { get; set; }
    [JsonProperty("createdat")]
    public string created { get; set; }
    [JsonProperty("updatedat")]
    public string updated { get; set; }
    [JsonProperty("lastLogin")]
    public string lastLogin { get; set; }
    public int money { get; set; }
    /// <summary>The premium currency: it pays the summons.</summary>
    public int gems { get; set; }
    /// <summary>The expeditions left under way; null from an older server, or for a new player.</summary>
    public System.Collections.Generic.List<UnderWayAPI> expeditions { get; set; }
    /// <summary>The experience bonus under way at login; null without one.</summary>
    public XpBoostAPI xpBoost { get; set; }
    /// <summary>The ore and the plants; null from an older server, or for a new player.</summary>
    public MaterialsAPI materials { get; set; }
    /// <summary>The arena is open; false from an older server.</summary>
    public bool arena { get; set; }

}
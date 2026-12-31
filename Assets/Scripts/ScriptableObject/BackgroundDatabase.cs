using UnityEngine;

public class BackgroundDatabase : MonoBehaviour
{
    public GameObject[] mine;
    public GameObject[] garden;
    public GameObject[] lac;
    public GameObject[] volcan;
    /// <summary>The cave of the raids (Prefabs/LevelBackdround/raid); RaidPanel instantiates it.</summary>
    public GameObject raid;
    public static BackgroundDatabase instance;
    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    /// <summary>
    /// The biome of a difficulty level (that of the location, or of the event): 1 the mine, 2 the garden,
    /// 3 the lake, 4 (Vulkarak) and above the volcano. An unknown level is the mine.
    /// </summary>
    public static Biome BiomeForLevel(int level)
    {
        if (level >= 4) return Biome.VOLCAN;
        if (level == 3) return Biome.LAC;
        if (level == 2) return Biome.GARDEN;
        return Biome.MINE;
    }

    /// <summary>The biome of a location: that of its event when it is one, otherwise that of its level.</summary>
    public static Biome BiomeOf(Location location)
    {
        if (location == null) return Biome.MINE;
        return location.biome ?? BiomeForLevel(location.level);
    }

    /// <summary>A biome sent by the server ("mine", "garden", "lac", "volcan"), whatever its case; null when unknown.</summary>
    public static Biome? ParseBiome(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        // a number is not a biome name, even when the enum has such a value
        return System.Enum.TryParse(name.Trim(), true, out Biome biome) && !char.IsDigit(name.Trim()[0])
            ? biome : (Biome?)null;
    }

    public GameObject PickBackground(Biome type)
    {
        GameObject[] pool = type switch
        {
            Biome.GARDEN => garden,
            Biome.LAC => lac,
            Biome.VOLCAN => volcan,
            _ => mine,
        };
        // Biome sans fond (ex. INFERNO) : on retombe sur la mine.
        if (pool == null || pool.Length == 0)
            pool = mine;
        return pool[Random.Range(0, pool.Length)];
    }
}
public enum Biome
{
    GARDEN,
    MINE,
    LAC,
    INFERNO,
    VOLCAN
}

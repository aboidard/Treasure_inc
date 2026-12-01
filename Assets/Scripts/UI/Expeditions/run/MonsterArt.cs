using System.Collections.Generic;
using UnityEngine;

/// <summary>Loads the pixel-art sprites used for monsters and barricades during an expedition.</summary>
public static class MonsterArt
{
    public const string BARRICADE = "barricade";

    private const string unknown = "slime";
    private const string resourcePath = "Sprites/Monsters/";
    private static readonly Dictionary<string, float> scales = new Dictionary<string, float>
    {
        { "rat", 0.6f },
        { "bat", 0.7f },
        { "goblin", 1f },
        { "spider", 0.75f },
        { "slime", 0.7f },
        { "skeleton", 0.9f },
        { "mummy", 0.95f },
        { "ghost", 0.9f },
        { "troll", 1.1f },
        { "golem", 1.1f },
        { BARRICADE, 0.7f },
    };
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static float Scale(string kind)
    {
        return kind != null && scales.TryGetValue(kind, out float scale) ? scale : scales[unknown];
    }

    public static Sprite Sprite(string kind)
    {
        if (string.IsNullOrEmpty(kind)) kind = unknown;
        if (sprites.TryGetValue(kind, out Sprite sprite)) return sprite;

        sprite = Resources.Load<Sprite>(resourcePath + kind);
        if (sprite == null)
        {
            if (kind != unknown)
            {
                Debug.LogWarning("Unknown monster kind or missing sprite: " + kind);
                sprite = Sprite(unknown);
                sprites[kind] = sprite;
                return sprite;
            }

            Debug.LogError("Missing monster sprite: " + resourcePath + unknown);
            return null;
        }

        sprites[kind] = sprite;
        return sprite;
    }
}

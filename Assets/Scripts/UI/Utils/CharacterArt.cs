using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The portraits of the characters, by their number. The three characters every user starts with take theirs from
/// the TeamPanel of the scene (see SetBases); the others from Resources/CharacterPortraits (see CharacterPortraits).
/// Giving a new character its portrait: add the front frame of its sprite sheet at the end of that asset.
/// </summary>
public static class CharacterArt
{
    private const string PortraitsResource = "CharacterPortraits";

    private static List<Sprite> bases = new List<Sprite>();
    private static Sprite[] others;
    private static Sprite[] profiles;
    private static CharacterEyes[] eyes;

    /// <summary>The portraits of the characters 1, 2, 3...: the art of the scene.</summary>
    public static void SetBases(List<Sprite> sprites)
    {
        bases = sprites ?? new List<Sprite>();
    }

    /// <summary>The portrait of a character; null until the art is known (see SetBases).</summary>
    public static Sprite Portrait(int num)
    {
        if (bases.Count == 0 || num < 1) return null;
        if (num <= bases.Count) return bases[num - 1];

        int index = num - bases.Count - 1;
        Sprite[] portraits = Others();
        if (index < portraits.Length && portraits[index] != null) return portraits[index];
        // a character newer than the art of the client: one of the bases rather than nothing
        return bases[index % bases.Count];
    }

    /// <summary>A character seen from the side, looking to the right; its portrait when there is none.</summary>
    public static Sprite Profile(int num)
    {
        Others();
        bool known = profiles != null && num >= 1 && num <= profiles.Length && profiles[num - 1] != null;
        return known ? profiles[num - 1] : Portrait(num);
    }

    /// <summary>The eyes of a character on its portrait; null for a character newer than the art of the client.</summary>
    public static CharacterEyes Eyes(int num)
    {
        Others();
        return eyes != null && num >= 1 && num <= eyes.Length ? eyes[num - 1] : null;
    }

    private static readonly Dictionary<Sprite, Sprite> busts = new Dictionary<Sprite, Sprite>();

    /// <summary>The top of a portrait, its head and shoulders, in a square: the small icon of a character.</summary>
    public static Sprite Bust(Sprite portrait)
    {
        if (portrait == null) return null;
        if (busts.TryGetValue(portrait, out Sprite bust) && bust != null) return bust;
        Rect r = portrait.textureRect;
        float side = Mathf.Min(r.width, r.height * 0.5f);
        Rect top = new Rect(r.x + (r.width - side) / 2f, r.yMax - side, side, side);
        bust = Sprite.Create(portrait.texture, top, new Vector2(0.5f, 0.5f), portrait.pixelsPerUnit);
        busts[portrait] = bust;
        return bust;
    }

    private static Sprite[] Others()
    {
        if (others == null)
        {
            CharacterPortraits asset = Resources.Load<CharacterPortraits>(PortraitsResource);
            if (asset == null) Debug.LogWarning("Resources/" + PortraitsResource + " not found: no portrait for the recruited characters");
            others = asset != null && asset.portraits != null ? asset.portraits : new Sprite[0];
            profiles = asset != null ? asset.profiles : null;
            eyes = asset != null ? asset.eyes : null;
        }
        return others;
    }
}

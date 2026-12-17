using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The sprites of the treasure maps (TreasureMap), added after the skins of ItemArt in ItemManager.sprites: the
/// uncommon map has the id TreasureMap.FirstId (325), then rare, epic and legendary. The same picture for all,
/// Resources/Sprites/TreasureMap (16 x 16 pixel art); its rarity shows by the color of the frame of the item, as for
/// the others. Without that picture, a parchment is drawn by code, its seal of the color of the rarity.
/// </summary>
public static class TreasureMapArt
{
    private const int size = 16;

    // P: parchment, D: its shadow, R: the rolls, X: the cross, -: the path, S: the seal (color of the rarity)
    private static readonly string[] shape =
    {
        "................",
        ".RRRRRRRRRRRRRR.",
        ".RDDDDDDDDDDDDR.",
        "..PPPPPPPPPPPP..",
        "..PP-PPPPPPPPP..",
        "..PPP-PPPPXPXP..",
        "..PPPP-PPPPXPP..",
        "..PPPPP--PXPXP..",
        "..PPPPPPP-PPPP..",
        "..PPPPPPPP-PPP..",
        "..PPPPPPPPPPSS..",
        "..PPPPPPPPPSSSS.",
        "..PPPPPPPPPPSS..",
        ".RDDDDDDDDDDDDR.",
        ".RRRRRRRRRRRRRR.",
        "................",
    };

    private static List<Sprite> sprites;

    /// <summary>The maps, in the order of their ids: the first one is the sprite TreasureMap.FirstId.</summary>
    public static List<Sprite> Sprites
    {
        get
        {
            if (sprites == null || sprites.Count == 0 || sprites[0] == null) sprites = Build();
            return sprites;
        }
    }

    /// <summary>The picture of the treasure maps, in Resources.</summary>
    private const string Picture = "Sprites/TreasureMap";

    private static List<Sprite> Build()
    {
        int count = TreasureMap.Rarities.Length;
        Sprite picture = Resources.Load<Sprite>(Picture);
        if (picture != null)
        {
            List<Sprite> same = new List<Sprite>();
            for (int i = 0; i < count; i++) same.Add(picture);
            return same;
        }
        Texture2D texture = new Texture2D(count * size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        List<Sprite> built = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            Color seal = Item.getRarityColor(TreasureMap.Rarities[i]);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // the first row of a texture is its bottom
                    texture.SetPixel(i * size + x, size - 1 - y, ColorOf(shape[y][x], seal));
                }
            }
            built.Add(Sprite.Create(texture, new Rect(i * size, 0, size, size), new Vector2(0.5f, 0.5f), 100f));
        }
        texture.Apply();
        return built;
    }

    private static Color ColorOf(char c, Color seal)
    {
        switch (c)
        {
            case 'P': return new Color32(236, 214, 160, 255);
            case 'D': return new Color32(196, 164, 104, 255);
            case 'R': return new Color32(140, 98, 52, 255);
            case 'X': return new Color32(200, 30, 30, 255);
            case '-': return new Color32(120, 90, 60, 255);
            case 'S': return seal;
            default: return new Color(0f, 0f, 0f, 0f);
        }
    }
}

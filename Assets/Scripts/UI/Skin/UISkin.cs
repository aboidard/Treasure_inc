using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What a picture of the interface is for. Saved as numbers in the scenes and the skins: only add at the end.</summary>
public enum SkinSprite
{
    Panel = 0,
    /// <summary>The main button, and the open tab.</summary>
    Button = 1,
    ButtonDisabled = 2,
    ButtonSecondary = 3,
    TabClosed = 4,
    ScrollHandle = 5,
    TitlePlate = 6,
    /// <summary>The line of a list, a framed box.</summary>
    Row = 7,
    /// <summary>The hollow background of a list or of a picture.</summary>
    Inset = 8,
    /// <summary>The frame of an item, white: tinted with the color of its rarity.</summary>
    RarityFrame = 9,
    Yes = 10,
    No = 11,
    Sell = 12,
    Check = 13,
    Previous = 14,
    Next = 15,
    Nav = 16,
    DecoTitlePlate = 17,
    DecoEye = 18,
    DecoTeethTop = 19,
    DecoTeethBottom = 20,
}

/// <summary>What a color of the interface is for. Saved as numbers in the scenes: only add at the end.</summary>
public enum SkinColor
{
    TextOnPanel = 0,
    TextSecondary = 1,
    TextOnButton = 2,
    TextOnButtonSecondary = 3,
    TextOnButtonDisabled = 4,
    TextOnTabOpen = 5,
    TextOnTabClosed = 6,
    TextOnTitlePlate = 7,
    Highlight = 8,
    Error = 9,
    Row = 10,
    Inset = 11,
    TextShadow = 12,
    Sky = 13,
    /// <summary>What went well, what goes up.</summary>
    Good = 14,
    /// <summary>What is written on a SkinSprite.Row.</summary>
    TextOnRow = 15,
}

/// <summary>
/// A look of the interface: its pictures (PNG of the project, one folder per skin under Assets/Skins) and its colors.
/// The skins are in Resources/Skins; UISkins knows the current one, and SkinImage, SkinText and SkinButton apply it.
/// See "Skins de l'interface" in the README to add one.
/// </summary>
[CreateAssetMenu(fileName = "skin", menuName = "Treasure Inc/Skin de l'interface")]
public class UISkin : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public SkinSprite role;
        [Tooltip("None: a plain rectangle of the tint")]
        public Sprite sprite;
        public Image.Type type = Image.Type.Sliced;
        public Color tint = Color.white;
    }

    [Serializable]
    public class RarityColors
    {
        public Color common = Color.white, uncommon = Color.white, rare = Color.white, epic = Color.white, legendary = Color.white;

        public Color Of(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return uncommon;
                case Rarity.Rare: return rare;
                case Rarity.Epic: return epic;
                case Rarity.Legendary: return legendary;
                default: return common;
            }
        }
    }

    [Tooltip("Kept on the device to remember the choice: never change it")]
    public string id;
    [Tooltip("Key of its name in strings.csv")]
    public string nameKey;
    [Tooltip("Place among the skins; the first one offered to the players is the default one")]
    public int order;
    [Tooltip("Only in the editor and in the development builds")]
    public bool developmentOnly;

    public Entry[] sprites = new Entry[0];

    [Header("Texts")]
    public Color textOnPanel = Color.white;
    [Tooltip("On the line of a list, or in a framed box")]
    public Color textOnRow = Color.white;
    public Color textSecondary = Color.white;
    public Color textOnButton = Color.black;
    public Color textOnButtonSecondary = Color.white;
    public Color textOnButtonDisabled = Color.gray;
    public Color textOnTabOpen = Color.black;
    public Color textOnTabClosed = Color.white;
    public Color textOnTitlePlate = Color.black;
    public Color highlight = Color.yellow;
    public Color good = Color.green;
    public Color error = Color.red;
    public Color textShadow = Color.black;

    [Header("Backgrounds")]
    public Color row = Color.gray;
    public Color inset = Color.black;
    [Tooltip("The background of the scene, behind everything")]
    public Color sky = Color.black;

    [Header("Rarities")]
    public RarityColors rarityText = new RarityColors();
    public RarityColors rarityFrame = new RarityColors();

    /// <summary>The picture of a role; null when the skin has none (a decoration it does without).</summary>
    public Entry Find(SkinSprite role)
    {
        foreach (Entry entry in sprites)
        {
            if (entry.role == role) return entry;
        }
        return null;
    }

    public Color Of(SkinColor role)
    {
        switch (role)
        {
            case SkinColor.TextOnRow: return textOnRow;
            case SkinColor.TextSecondary: return textSecondary;
            case SkinColor.TextOnButton: return textOnButton;
            case SkinColor.TextOnButtonSecondary: return textOnButtonSecondary;
            case SkinColor.TextOnButtonDisabled: return textOnButtonDisabled;
            case SkinColor.TextOnTabOpen: return textOnTabOpen;
            case SkinColor.TextOnTabClosed: return textOnTabClosed;
            case SkinColor.TextOnTitlePlate: return textOnTitlePlate;
            case SkinColor.Highlight: return highlight;
            case SkinColor.Good: return good;
            case SkinColor.Error: return error;
            case SkinColor.Row: return row;
            case SkinColor.Inset: return inset;
            case SkinColor.TextShadow: return textShadow;
            case SkinColor.Sky: return sky;
            default: return textOnPanel;
        }
    }

    /// <summary>A color for the rich texts: "#ffd257".</summary>
    public static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);
}

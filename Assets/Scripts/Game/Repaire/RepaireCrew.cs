using System;
using UnityEngine;

/// <summary>The sprite sheets of the characters shown in the hideout, found by the portrait of the character.</summary>
[CreateAssetMenu(fileName = "RepaireCrew", menuName = "ScriptableObject/RepaireCrew")]
public class RepaireCrew : ScriptableObject
{
    public const int Front = 0;
    public const int Left = 1;
    public const int Right = 2;
    public const int Back = 3;
    private const int columns = 3;

    [Serializable]
    public class Sheet
    {
        [Tooltip("The name of the sheet, in import/crew: that of the portrait without its number")]
        public string name;
        [Tooltip("Three steps per line: front, left, right, back")]
        public Sprite[] cells;
        [Tooltip("The head on a pillow")]
        public Sprite sleeper;

        /// <param name="step">0, 1 (standing) or 2</param>
        public Sprite Cell(int row, int step) => cells[row * columns + step];
    }

    public Sheet[] sheets;

    /// <summary>Null when the character has only a portrait.</summary>
    public Sheet Find(Sprite portrait)
    {
        if (portrait == null) return null;
        int number = portrait.name.LastIndexOf('_');
        string name = number > 0 ? portrait.name.Substring(0, number) : portrait.name;
        foreach (Sheet sheet in sheets) if (sheet.name == name) return sheet;
        return null;
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gold of the game: its icon (the three piles of coins the HUD shows next to the gold of the user) and its
/// amounts, "1 500" followed by the icon. The icon is drawn inside the text by CoinIcons: a text that holds an amount
/// is written with Coins.Write, or given to CoinIcons.Show once written.
/// </summary>
public static class Coins
{
    /// <summary>The place kept in a text for the icon: no-break spaces, so that it stays next to its number.</summary>
    public const string Mark = "\u00a0\u00a0\u00a0\u00a0\u00a0\u00a0";

    private static Sprite icon;

    public static Sprite Icon
    {
        get
        {
            if (icon == null) icon = Resources.Load<Sprite>("Sprites/coins");
            return icon;
        }
    }

    /// <summary>"1 500" and the place of the icon, never cut between two lines.</summary>
    public static string Amount(int gold) => UIBuilder.Number(gold).Replace(' ', '\u00a0') + Mark;

    /// <summary>Writes a text and draws the icon after each amount of gold it holds.</summary>
    public static void Write(Text text, string content)
    {
        text.text = content;
        CoinIcons.Show(text);
    }
}

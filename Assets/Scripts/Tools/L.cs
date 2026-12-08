using System.Collections.Generic;
using System.Globalization;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// The texts of the game, in the language of the device (English when the game does not speak it). They are written
/// in Assets/Localization/strings.csv, then imported into the string table "Texts" (menu "Treasure Inc").
/// </summary>
public static class L
{
    public const string TABLE = "Texts";

    // the language the server and the scenes still write in: FromSource looks texts up by it
    private const string SOURCE_LOCALE = "fr";

    private static Dictionary<string, string> keysBySource;

    /// <summary>The text of a key; missing (the key itself when null) if no table has it.</summary>
    public static string T(string key, string missing = null)
    {
        StringTableEntry entry = Entry(key);
        return entry != null ? entry.LocalizedValue : missing ?? key;
    }

    /// <summary>The text of a key with its {0}, {1}... replaced.</summary>
    public static string F(string key, params object[] args) => string.Format(T(key), args);

    /// <summary>Between a name and what it describes: French puts a space before the colon.</summary>
    public static string Colon => Language == "fr" ? " : " : ": ";

    /// <summary>After an exclamation, the French way (" !") or the English one ("!").</summary>
    public static string Bang => Language == "fr" ? " !" : "!";

    public static string Language => LocalizationSettings.SelectedLocale.Identifier.Code;

    /// <summary>The culture of the language of the game, for the numbers and the dates.</summary>
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Language == "fr" ? "fr-FR" : "en-US");

    /// <summary>The key of the form of a count: key + ".one" or ".other" (French counts 0 as one).</summary>
    public static string Plural(string key, int count)
    {
        bool one = count == 1 || (count == 0 && Language == "fr");
        return key + (one ? ".one" : ".other");
    }

    /// <summary>A count with its noun, e.g. N("count.item", 3): "3 items".</summary>
    public static string N(string key, int count) => F(Plural(key, count), UIBuilder.Number(count));

    /// <summary>An amount of gold: "1 500 coins".</summary>
    public static string Money(int amount) => N("count.coin", amount);

    /// <summary>A number with decimals, written as the language writes them ("1,5" in French).</summary>
    public static string Decimal(double value, string format) => value.ToString(format, Culture);

    /// <summary>A date and time in the format of the language (key "format.datetime").</summary>
    public static string DateTime(System.DateTime value) => value.ToString(T("format.datetime"), Culture);

    /// <summary>
    /// The translation of a French text written elsewhere (a scene, the server); the text itself when strings.csv does
    /// not have it. To be replaced by keys, little by little.
    /// </summary>
    public static string FromSource(string french)
    {
        if (string.IsNullOrEmpty(french) || Language == SOURCE_LOCALE) return french;
        if (keysBySource == null) keysBySource = ReadSources();
        return keysBySource.TryGetValue(french.Trim(), out string key) ? T(key, french) : french;
    }

    private static StringTableEntry Entry(string key)
    {
        // waits for the tables when they are not loaded yet (they are local to the application)
        return LocalizationSettings.StringDatabase.GetTableEntry(TABLE, key).Entry;
    }

    private static Dictionary<string, string> ReadSources()
    {
        var keys = new Dictionary<string, string>();
        Locale source = LocalizationSettings.AvailableLocales.GetLocale(SOURCE_LOCALE);
        StringTable table = LocalizationSettings.StringDatabase.GetTable(TABLE, source);
        foreach (StringTableEntry entry in table.Values)
        {
            keys[entry.Value.Trim()] = table.SharedData.GetKey(entry.KeyId);
        }
        return keys;
    }
}

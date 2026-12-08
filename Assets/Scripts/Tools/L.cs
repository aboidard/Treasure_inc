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

    /// <summary>
    /// A text written in the administration: its English version when the game is in English and there is one,
    /// otherwise the translation of the French one by strings.csv, otherwise the French one.
    /// </summary>
    public static string Admin(string french, string english) =>
        Language == "en" && !string.IsNullOrWhiteSpace(english) ? english.Trim() : FromSource(french);

    /// <summary>
    /// The name of an item made by the engine: a noun and an adjective agreeing with it ("babiole terne"), both keys
    /// of strings.csv ("noun.*", "adj.*", the feminine in "adj.*.f"), put in the order of the language (key
    /// "item.name"). Any other name (tutorial, forge) is looked up whole; unknown, it is shown as it is.
    /// </summary>
    public static string ItemName(string french)
    {
        if (string.IsNullOrEmpty(french) || Language == SOURCE_LOCALE) return french;
        if (keysBySource == null) keysBySource = ReadSources();
        string name = french.Trim();
        if (keysBySource.ContainsKey(name)) return FromSource(name);
        // the longest noun first: "hache de guerre" before "hache"
        foreach (KeyValuePair<string, string> noun in nounsBySource)
        {
            if (!name.StartsWith(noun.Key + " ")) continue;
            if (adjectivesBySource.TryGetValue(name.Substring(noun.Key.Length + 1), out string adjective))
                return F("item.name", T(noun.Value), T(adjective));
        }
        return french;
    }

    /// <summary>The name of a monster sent by the engine: "Squelette", or "Squelette, gardien du coffre".</summary>
    public static string MonsterName(string french)
    {
        if (string.IsNullOrEmpty(french) || Language == SOURCE_LOCALE) return french;
        string guardian = T("monster.guardian");
        string suffix = Table(SOURCE_LOCALE).GetEntry("monster.guardian")?.Value.Replace("{0}", "") ?? "\u0000";
        return french.EndsWith(suffix)
            ? string.Format(guardian, FromSource(french.Substring(0, french.Length - suffix.Length)))
            : FromSource(french);
    }

    /// <summary>The keys of strings.csv that start with this prefix, e.g. "expedition.noun.".</summary>
    public static List<string> Keys(string prefix)
    {
        var keys = new List<string>();
        foreach (SharedTableData.SharedTableEntry entry in Table(SOURCE_LOCALE).SharedData.Entries)
        {
            if (entry.Key.StartsWith(prefix)) keys.Add(entry.Key);
        }
        return keys;
    }

    /// <summary>The text with its first letter in capital.</summary>
    public static string Capitalized(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], Culture) + text.Substring(1);

    private static StringTableEntry Entry(string key)
    {
        // waits for the tables when they are not loaded yet (they are local to the application)
        return LocalizationSettings.StringDatabase.GetTableEntry(TABLE, key).Entry;
    }

    private static StringTable Table(string language)
    {
        Locale locale = LocalizationSettings.AvailableLocales.GetLocale(language);
        return LocalizationSettings.StringDatabase.GetTable(TABLE, locale);
    }

    // the nouns and adjectives of the names of items, by their French text; the longest nouns first
    private static List<KeyValuePair<string, string>> nounsBySource;
    private static Dictionary<string, string> adjectivesBySource;

    private static Dictionary<string, string> ReadSources()
    {
        var keys = new Dictionary<string, string>();
        var nouns = new List<KeyValuePair<string, string>>();
        adjectivesBySource = new Dictionary<string, string>();
        StringTable table = Table(SOURCE_LOCALE);
        foreach (StringTableEntry entry in table.Values)
        {
            string key = table.SharedData.GetKey(entry.KeyId);
            string text = entry.Value.Trim();
            // the words of the generated names are not whole texts: "rare" is also a rarity
            if (key.StartsWith("noun.")) nouns.Add(new KeyValuePair<string, string>(text, key));
            else if (key.StartsWith("adj.")) adjectivesBySource[text] = key;
            else if (!key.StartsWith("expedition.noun.") && !key.StartsWith("expedition.adj.")) keys[text] = key;
        }
        nouns.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
        nounsBySource = nouns;
        return keys;
    }
}

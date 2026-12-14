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

    // the language the server and the scenes are written in; FromSource looks the texts of the scenes up by it
    private const string SOURCE_LOCALE = "fr";

    private static Dictionary<string, string> keysBySource;

    /// <summary>The text of a key; missing (the key itself when null) if no table has it.</summary>
    public static string T(string key, string missing = null)
    {
        StringTableEntry entry = Entry(key);
        return entry != null ? entry.LocalizedValue : missing ?? key;
    }

    /// <summary>
    /// The numbers that matter of a text are between <y> and </y> in strings.csv: they become yellow (rich text).
    /// </summary>
    public static string Highlight(string text) =>
        string.IsNullOrEmpty(text) ? text : text.Replace("<y>", "<color=#FFD54A>").Replace("</y>", "</color>");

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
    /// The translation of a French text written in a scene; the text itself when strings.csv does not have it. Never
    /// for a text of the server: the administration changes them at any time (see Admin and CharacterName).
    /// </summary>
    public static string FromSource(string french)
    {
        if (string.IsNullOrEmpty(french) || Language == SOURCE_LOCALE) return french;
        if (keysBySource == null) keysBySource = ReadSources();
        return keysBySource.TryGetValue(french.Trim(), out string key) ? T(key, french) : french;
    }

    /// <summary>
    /// A text written in the administration: its English version when the game is in English and there is one,
    /// otherwise the French one. The French words are never used to find a translation: they change at any time.
    /// </summary>
    public static string Admin(string french, string english) =>
        Language != SOURCE_LOCALE && !string.IsNullOrWhiteSpace(english) ? english.Trim() : french;

    /// <summary>
    /// The name of a character. In French, the one of the administration. Otherwise its English name written there,
    /// or else the one strings.csv has for its number: renaming it in French changes nothing in the other languages.
    /// </summary>
    public static string CharacterName(int num, string french, string english)
    {
        if (Language == SOURCE_LOCALE) return french;
        if (!string.IsNullOrWhiteSpace(english)) return english.Trim();
        return T("character." + num + ".name", french);
    }

    /// <summary>
    /// The name of an item, from the keys of strings.csv the engine sends: a noun ("noun.babiole") and the adjective
    /// agreeing with it ("adj.terne", "adj.insignifiant.f" for a feminine noun), put in the order of the language
    /// (key "item.name"); with no adjective, a whole name ("item.tutorial.map.name").
    /// </summary>
    public static string ItemName(string name, string adjective) =>
        string.IsNullOrEmpty(adjective) ? T(name) : F("item.name", T(name), T(adjective));

    /// <summary>
    /// The name of a monster, found by its kind ("skeleton"): "Skeleton", or "Skeleton, guardian of the chest". The
    /// name sent by the engine is shown in French, and for a kind strings.csv does not know.
    /// </summary>
    public static string MonsterName(string kind, bool guardian, string french)
    {
        if (Language == SOURCE_LOCALE) return french;
        string name = T("monster." + kind, "");
        if (name.Length == 0) return french;
        return guardian ? F("monster.guardian", name) : name;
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

    private static Dictionary<string, string> ReadSources()
    {
        var keys = new Dictionary<string, string>();
        StringTable table = Table(SOURCE_LOCALE);
        foreach (StringTableEntry entry in table.Values)
        {
            string key = table.SharedData.GetKey(entry.KeyId);
            string text = entry.Value.Trim();
            // the words of the names are not whole texts: "rare" is also a rarity
            if (!key.StartsWith("noun.") && !key.StartsWith("adj.")
                && !key.StartsWith("expedition.noun.") && !key.StartsWith("expedition.adj.")) keys[text] = key;
        }
        return keys;
    }
}

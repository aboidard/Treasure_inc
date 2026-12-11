using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// Builds the localization assets from Assets/Localization/strings.csv, the only file to edit: the settings, one
/// locale per column and the string table. Menu "Treasure Inc", or in batch mode with
/// -executeMethod LocalizationImport.Import
/// </summary>
public static class LocalizationImport
{
    private const string FOLDER = "Assets/Localization";
    private const string CSV = FOLDER + "/strings.csv";
    private const string DEFAULT_LANGUAGE = "en";

    [MenuItem("Treasure Inc/Importer les textes (strings.csv)")]
    public static void Import()
    {
        string[] languages = File.ReadLines(CSV, Encoding.UTF8).First().Split(',').Skip(1).Select(c => c.Trim()).ToArray();
        LocalizationSettings settings = Settings();
        List<Locale> locales = languages.Select(LocaleOf).ToList();
        Locale english = locales.Single(l => l.Identifier.Code == DEFAULT_LANGUAGE);

        // the device language, English when the game does not speak it
        // (left as they are when already so: rewriting them changes the settings file at each import)
        List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
        // in the editor, the language chosen there comes first (EditorLocaleSelector)
        bool ready = selectors.Count == 3 && selectors[0] is EditorLocaleSelector && selectors[1] is SystemLocaleSelector
            && selectors[2] is SpecificLocaleSelector specific && specific.LocaleId == english.Identifier;
        if (!ready)
        {
            selectors.Clear();
            selectors.Add(new EditorLocaleSelector());
            selectors.Add(new SystemLocaleSelector());
            selectors.Add(new SpecificLocaleSelector { LocaleId = english.Identifier });
        }
        LocalizationSettings.ProjectLocale = english;

        // a text missing in a language is shown in English
        settings.GetStringDatabase().UseFallback = true;
        foreach (Locale locale in locales.Where(l => l != english))
        {
            if (locale.Metadata.GetMetadata<FallbackLocale>() == null) locale.Metadata.AddMetadata(new FallbackLocale(english));
            EditorUtility.SetDirty(locale);
        }

        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(L.TABLE)
            ?? LocalizationEditorSettings.CreateStringTableCollection(L.TABLE, FOLDER + "/Tables", locales);
        foreach (Locale locale in locales)
        {
            if (collection.GetTable(locale.Identifier) == null) collection.AddNewTable(locale.Identifier);
        }

        var columns = new List<CsvColumns> { new KeyIdColumns { KeyFieldName = "key", IncludeId = false, IncludeSharedComments = false } };
        columns.AddRange(languages.Select(code => new LocaleColumns { LocaleIdentifier = code, FieldName = code, IncludeComments = false }));
        using (var reader = new StreamReader(CSV, Encoding.UTF8))
        {
            Csv.ImportInto(reader, collection, columns, removeMissingEntries: true);
        }
        foreach (StringTable table in collection.StringTables)
        {
            LocalizationEditorSettings.SetPreloadTableFlag(table, true);
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(settings);

        // the tables are Addressables: they must be built with the application, or it has no text
        AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.GetSettings(true);
        addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
        EditorUtility.SetDirty(addressables);

        AssetDatabase.SaveAssets();
        Debug.Log("[i18n] " + collection.SharedData.Entries.Count + " textes importés : " + string.Join(", ", languages));
    }

    private static LocalizationSettings Settings()
    {
        LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (settings != null) return settings;
        Directory.CreateDirectory(FOLDER);
        settings = ScriptableObject.CreateInstance<LocalizationSettings>();
        AssetDatabase.CreateAsset(settings, FOLDER + "/LocalizationSettings.asset");
        LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        return settings;
    }

    private static Locale LocaleOf(string code)
    {
        Locale locale = LocalizationEditorSettings.GetLocale(code);
        if (locale != null) return locale;
        locale = Locale.CreateLocale(code);
        AssetDatabase.CreateAsset(locale, FOLDER + "/" + code + ".asset");
        LocalizationEditorSettings.AddLocale(locale);
        return locale;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class CasinoText
{
    public const string DefaultCatalog = "CasinoEnglish";
    public const string DefaultFont = "BoldPixels";

    [Serializable] sealed class Entry { public string key; public string text; }
    [Serializable] sealed class Catalog { public Entry[] entries; }
    static readonly Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);

    public static void Load(TextAsset overrides)
    {
        entries.Clear();
        TextAsset defaults = Resources.Load<TextAsset>(DefaultCatalog);
        Read(defaults);
        if (overrides && overrides != defaults) Read(overrides);
    }

    static void Read(TextAsset asset)
    {
        if (!asset) return;
        try
        {
            var catalog = JsonUtility.FromJson<Catalog>(asset.text);
            if (catalog?.entries == null) return;
            foreach (Entry entry in catalog.entries)
                if (entry != null && !string.IsNullOrWhiteSpace(entry.key) && entry.text != null)
                    entries[entry.key] = entry.text;
        }
        catch (ArgumentException exception)
        {
            Debug.LogWarning("Unable to read the text catalog " + asset.name + ": " + exception.Message);
        }
    }

    public static string T(string key) => entries.TryGetValue(key, out string text) ? text : key;

    public static string T(string key, params object[] values)
    {
        string text = T(key);
        try { return string.Format(CultureInfo.InvariantCulture, text, values); }
        catch (FormatException) { return text; }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Texts of the interface in the player's language, from the UI and SkillTree string tables.
/// A text that is missing there is shown as it is written in the code.
/// </summary>
public static class GameText
{
    private static readonly Dictionary<(string, string), string> Found = new();
    private static readonly CultureInfo Turkish = new("tr-TR");
    private static Locale foundIn;

    /// <summary>Looks in the UI table: area "settings" and text "Field of View" have the key settings.fieldOfView.</summary>
    public static string Get(string area, string text) => Find("UI", area, text) ?? text;

    /// <summary>For entries whose key is not made from their text.</summary>
    public static string GetEntry(string table, string key, string otherwise) => Find(table, key, null) ?? otherwise;

    public static bool Has(string area, string text) => Find("UI", area, text) != null;

    /// <summary>Translates what follows the number: "+10 Heal".</summary>
    public static string GetNumbered(string area, string text)
    {
        Match match = Regex.Match(text, @"^([+\-\d.,]*\s*)(.*)$");
        return match.Groups[1].Value + Get(area, match.Groups[2].Value);
    }

    /// <summary>Capitals of the current language: Turkish i becomes İ.</summary>
    public static string Upper(string text) =>
        LocalizationSettings.SelectedLocale != null && LocalizationSettings.SelectedLocale.Identifier.Code.StartsWith("tr")
            ? text.ToUpper(Turkish) : text.ToUpperInvariant();

    public static string Key(string area, string text)
    {
        var key = new StringBuilder(area).Append('.');
        bool isFirst = true, isWordStart = true;
        bool isCapitals = text == text.ToUpperInvariant();
        foreach (char c in text)
        {
            if (!char.IsLetterOrDigit(c)) { isWordStart = true; continue; }
            key.Append(isWordStart && !isFirst ? char.ToUpperInvariant(c) : isFirst || isCapitals ? char.ToLowerInvariant(c) : c);
            isFirst = isWordStart = false;
        }

        return key.ToString();
    }

    private static string Find(string table, string area, string text)
    {
        Locale locale = LocalizationSettings.SelectedLocale;
        if (locale == null) return null;
        if (locale != foundIn)
        {
            Found.Clear();
            foundIn = locale;
        }

        if (Found.TryGetValue((area, text), out string value)) return value;
        string entry = LocalizationSettings.StringDatabase.GetTable(table)?.GetEntry(text == null ? area : Key(area, text))?.Value;
        return Found[(area, text)] = string.IsNullOrEmpty(entry) || entry == "TBD" ? null : entry;
    }
}

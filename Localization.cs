using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace DarkwoodCustomizer;

// Loads the mod's own text from the localization folder next to the plugin dll.
// English is always loaded as the base so a missing translation falls back to it.
internal static class Localization
{
    private const char Separator = '\u001f';

    public const string AutoLanguageValue = "Detect from game";

    public static readonly string[] LanguageOptions =
    [
        AutoLanguageValue,
        "English", "中文", "Deutsch", "Español", "Suomi", "Français", "Magyar", "Italiano", "Polski",
        "Português (Brasil)", "Русский", "Türkçe"
    ];

    private static readonly Dictionary<string, string> LanguageOptionCodes = new(StringComparer.Ordinal)
    {
        ["English"] = "en",
        ["中文"] = "zh",
        ["Deutsch"] = "de",
        ["Español"] = "es",
        ["Suomi"] = "fi",
        ["Français"] = "fr",
        ["Magyar"] = "hu",
        ["Italiano"] = "it",
        ["Polski"] = "pl",
        ["Português (Brasil)"] = "pt_br",
        ["Русский"] = "ru",
        ["Türkçe"] = "tr"
    };

    private static readonly string[] ChineseFontCandidates =
    [
        "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "NSimSun",
        "Noto Sans CJK SC", "Noto Sans SC", "Source Han Sans SC", "WenQuanYi Micro Hei",
        "PingFang SC", "Arial Unicode MS"
    ];

    private static Dictionary<string, string> _baseStrings = new();
    private static Dictionary<string, string> _selectedStrings = new();
    private static readonly HashSet<string> MissingLogged = new();
    private static Font _chineseFont;
    private static bool _chineseFontFailed;
    private static bool _fontLogged;

    public static string CurrentLanguage { get; private set; } = "en";

    public static bool IsChineseLanguage =>
        CurrentLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    public static string LocalizationDirectory
    {
        get
        {
            try
            {
                var assemblyPath = typeof(Localization).Assembly.Location;
                if (!string.IsNullOrEmpty(assemblyPath))
                    return Path.Combine(Path.GetDirectoryName(assemblyPath) ?? Paths.PluginPath, "localization");
            }
            catch
            {
                // Fall back to the plugin folder below
            }

            return Path.Combine(Paths.PluginPath, PluginInfo.PluginName, "localization");
        }
    }

    public static void Initialize()
    {
        Reload();
    }

    public static void Reload()
    {
        MissingLogged.Clear();
        _baseStrings = new Dictionary<string, string>();
        _selectedStrings = new Dictionary<string, string>();

        var directory = LocalizationDirectory;
        if (!Directory.Exists(directory))
        {
            Plugin.Log?.LogError($"Localization folder not found at {directory}, using English text keys");
            CurrentLanguage = "en";
            return;
        }

        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(directory, "*.json"))
            files[NormalizeCode(Path.GetFileNameWithoutExtension(file))] = file;

        if (!files.TryGetValue("en", out var englishPath))
        {
            Plugin.Log?.LogError($"localization/en.json not found in {directory}");
        }
        else if (TryLoadFile(englishPath, out var englishJson))
        {
            Flatten(englishJson, "", _baseStrings);
        }

        var requestedLanguage = DetectLanguageCode();
        if (string.IsNullOrEmpty(requestedLanguage)) requestedLanguage = "en";
        var resolvedLanguage = requestedLanguage;
        if (!files.ContainsKey(resolvedLanguage))
        {
            var separator = resolvedLanguage.IndexOf('_');
            if (separator > 0)
            {
                var baseLanguage = resolvedLanguage.Substring(0, separator);
                if (files.ContainsKey(baseLanguage)) resolvedLanguage = baseLanguage;
            }
        }

        if (!files.ContainsKey(resolvedLanguage))
        {
            if (resolvedLanguage != "en")
                Plugin.Log?.LogWarning(
                    $"No localization file for language '{resolvedLanguage}' found in {directory}, falling back to English");
            resolvedLanguage = "en";
        }

        CurrentLanguage = resolvedLanguage;
        if (CurrentLanguage != "en" && files.TryGetValue(CurrentLanguage, out var selectedPath))
        {
            if (TryLoadFile(selectedPath, out var selectedJson))
            {
                Flatten(selectedJson, "", _selectedStrings);
            }
            else
            {
                Plugin.Log?.LogWarning($"Failed to load localization/{Path.GetFileName(selectedPath)}, falling back to English");
                CurrentLanguage = "en";
            }
        }

        if (CurrentLanguage == "en") _selectedStrings = _baseStrings;

        RefreshConfigEntries();
        CustomUiPatch.OnLanguageChanged();
        Plugin.Log?.LogInfo($"Localization loaded: {CurrentLanguage} ({_selectedStrings.Count} entries)");
    }

    public static string OptionLabel(string value)
    {
        return value == AutoLanguageValue ? T(value) : value;
    }

    private static string DetectLanguageCode()
    {
        var selected = Plugin.ModLanguage?.Value;
        if (!string.IsNullOrEmpty(selected) && selected != AutoLanguageValue &&
            LanguageOptionCodes.TryGetValue(selected, out var selectedCode))
            return selectedCode;

        string gameCode = null;
        try
        {
            gameCode = Language.CurrentLanguage().ToString();
        }
        catch (Exception e)
        {
            LogDebug("Failed to read game language: " + e.Message);
        }

        if (string.IsNullOrEmpty(gameCode) || gameCode == "N")
            try
            {
                gameCode = GameSettings.GetString("M2H_lastLanguage", "");
            }
            catch
            {
                // Ignore, English is the fallback below
            }

        var normalized = NormalizeCode(gameCode);
        if (string.IsNullOrEmpty(normalized) || normalized == "n") return "en";
        // Keep region variants such as PT_BR as pt_br so Reload can try the exact file before the base language.
        return normalized;
    }

    private static string NormalizeCode(string code)
    {
        return string.IsNullOrEmpty(code) ? "" : code.Trim().Replace('-', '_').ToLowerInvariant();
    }

    private static bool TryLoadFile(string path, out JObject json)
    {
        json = null;
        try
        {
            json = JObject.Parse(File.ReadAllText(path));
            return true;
        }
        catch (Exception e)
        {
            Plugin.Log?.LogError($"Failed to parse localization file {path}: {e.Message}");
            return false;
        }
    }

    private static void Flatten(JToken token, string prefix, Dictionary<string, string> target)
    {
        switch (token)
        {
            case JObject obj:
                foreach (var property in obj.Properties())
                {
                    var path = string.IsNullOrEmpty(prefix) ? property.Name : prefix + Separator + property.Name;
                    Flatten(property.Value, path, target);
                }

                break;
            case JValue { Type: JTokenType.String } value:
                target[prefix] = value.Value<string>();
                break;
        }
    }

    private static string Lookup(string fullPath, bool logMissing)
    {
        if (_selectedStrings.TryGetValue(fullPath, out var selected)) return selected;
        if (_baseStrings.TryGetValue(fullPath, out var english))
        {
            if (_selectedStrings != _baseStrings && CurrentLanguage != "en" && logMissing && MissingLogged.Add(fullPath))
                LogDebug($"Localization key missing for {CurrentLanguage}, using English: {fullPath.Replace(Separator, '/')}");
            return english;
        }

        if (logMissing && MissingLogged.Add(fullPath))
            Plugin.Log?.LogWarning($"Localization key not found in English file: {fullPath.Replace(Separator, '/')}");
        return null;
    }

    private static string ConfigPath(string section, string key, string field)
    {
        return string.Join(Separator.ToString(), "config", section, key, field);
    }

    private static string DescriptionPath(string category, string property)
    {
        return string.Join(Separator.ToString(), "descriptions", category, property);
    }

    // UI text lookup, the key is the English text itself so missing keys still show readable English.
    public static string T(string key)
    {
        return Lookup(string.Join(Separator.ToString(), "strings", key), true) ?? key;
    }

    public static string F(string key, params object[] args)
    {
        return string.Format(CultureInfo.InvariantCulture, T(key), args);
    }

    public static string ConfigName(string section, string key)
    {
        return Lookup(ConfigPath(section, key, "name"), true) ?? key;
    }

    public static string ConfigDescription(string section, string key)
    {
        return Lookup(ConfigPath(section, key, "description"), true) ?? "";
    }

    // The .cfg comments stay in English so config files are stable regardless of the game language.
    public static string EnglishConfigDescription(string section, string key)
    {
        return _baseStrings.TryGetValue(ConfigPath(section, key, "description"), out var description) ? description : "";
    }

    public static string SectionName(string section)
    {
        return Lookup(string.Join(Separator.ToString(), "sections", section), true) ?? section;
    }

    public static string TabName(string name)
    {
        if (_selectedStrings.ContainsKey(string.Join(Separator.ToString(), "strings", name)) ||
            _baseStrings.ContainsKey(string.Join(Separator.ToString(), "strings", name))) return T(name);
        return SectionName(name);
    }

    // Returns null when the property has no description, the info bar then shows its no description text.
    public static string Description(string category, string property)
    {
        return Lookup(DescriptionPath(category, property), false);
    }

    public static void ApplyConfigAttributes(ConfigurationManagerAttributes attributes, string section, string key)
    {
        attributes.DispName = ConfigName(section, key);
        attributes.Description = ConfigDescription(section, key);
        attributes.Category = SectionName(section);
    }

    public static void RefreshConfigEntries()
    {
        if (!Plugin.Instance) return;
#pragma warning disable CS0618 // Type or member is obsolete
        foreach (var entry in Plugin.Instance.Config.GetConfigEntries())
#pragma warning restore CS0618 // Type or member is obsolete
        {
            var attributes = entry.Description?.Tags?.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
            if (attributes != null) ApplyConfigAttributes(attributes, entry.Definition.Section, entry.Definition.Key);
        }
    }

    // Unity's default IMGUI font has no Chinese glyphs, so Chinese uses a dynamic font from the system.
    public static Font UiFont => IsChineseLanguage ? GetChineseFont() : null;

    private static Font GetChineseFont()
    {
        if (_chineseFont != null) return _chineseFont;
        if (_chineseFontFailed) return null;
        try
        {
            var installed = Font.GetOSInstalledFontNames() ?? [];
            var names = new List<string>();
            foreach (var candidate in ChineseFontCandidates)
                if (installed.Any(name => string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase)) &&
                    !names.Contains(candidate))
                    names.Add(candidate);
            foreach (var name in installed)
                if (!names.Contains(name) &&
                    (name.IndexOf("Noto Sans CJK", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("Noto Sans SC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("YaHei", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("SimSun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("SimHei", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("WenQuanYi", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     name.IndexOf("PingFang", StringComparison.OrdinalIgnoreCase) >= 0))
                    names.Add(name);

            var requestedFonts = names.Count > 0 ? names.ToArray() : ChineseFontCandidates;
            _chineseFont = Font.CreateDynamicFontFromOSFont(requestedFonts, 14);
            if (_chineseFont != null && _chineseFont.fontNames != null && _chineseFont.fontNames.Length > 0)
            {
                if (!_fontLogged)
                {
                    _fontLogged = true;
                    Plugin.Log?.LogInfo("Localization UI font: " + string.Join(", ", _chineseFont.fontNames));
                }

                return _chineseFont;
            }

            _chineseFontFailed = true;
            Plugin.Log?.LogWarning("No Chinese capable OS font found for the custom UI, Chinese text may not render");
        }
        catch (Exception e)
        {
            _chineseFontFailed = true;
            Plugin.Log?.LogWarning("Failed to create a Chinese UI font: " + e.Message);
        }

        return null;
    }

    private static void LogDebug(string message)
    {
        if (Plugin.LogDebug != null && Plugin.LogDebug.Value) Plugin.Log?.LogInfo(message);
    }
}

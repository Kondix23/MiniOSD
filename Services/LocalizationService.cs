using System.Globalization;
using MiniOSD.Models;
using MiniOSD.Services.Localization;

namespace MiniOSD.Services;

public static class LocalizationService
{
    public const string AutoCode = "auto";

    public static readonly IReadOnlyList<LocalizationStrings> AllLanguages =
    [
        LanguagesA.English,
        LanguagesA.Polish,
        LanguagesA.Spanish,
        LanguagesA.Italian,
        LanguagesA.German,
        LanguagesA.French,
        LanguagesB.Japanese,
        LanguagesB.ChineseSimplified,
        LanguagesB.Czech,
        LanguagesB.Slovak,
        LanguagesB.Hungarian,
        LanguagesC.Latvian,
        LanguagesC.Lithuanian,
        LanguagesC.Estonian,
        LanguagesC.Finnish,
        LanguagesC.Swedish,
        LanguagesC.Norwegian
    ];

    private static readonly Dictionary<string, LocalizationStrings> ByCode =
        AllLanguages.ToDictionary(l => l.Code, StringComparer.OrdinalIgnoreCase);

    public static LocalizationStrings Current { get; private set; } = Resolve(AutoCode);

    public static event Action? LanguageChanged;

    public static string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Equals(AutoCode, StringComparison.OrdinalIgnoreCase))
            return AutoCode;

        if (ByCode.TryGetValue(code.Trim(), out var exact))
            return exact.Code;

        return MapCultureCode(code.Trim()) ?? AutoCode;
    }

    public static LocalizationStrings Resolve(string? configuredCode)
    {
        if (!string.IsNullOrWhiteSpace(configuredCode) &&
            !configuredCode.Equals(AutoCode, StringComparison.OrdinalIgnoreCase) &&
            ByCode.TryGetValue(configuredCode.Trim(), out var explicitLang))
        {
            return explicitLang;
        }

        var uiCulture = CultureInfo.CurrentUICulture;
        string? mapped = MapCultureCode(uiCulture.Name) ?? MapCultureCode(uiCulture.TwoLetterISOLanguageName);
        if (mapped is not null && ByCode.TryGetValue(mapped, out var autoLang))
            return autoLang;

        return LanguagesA.English;
    }

    public static void Apply(string? configuredCode, bool notify = true)
    {
        var next = Resolve(configuredCode);
        bool changed = !ReferenceEquals(Current, next);
        Current = next;

        if (notify && changed)
            LanguageChanged?.Invoke();
    }

    public static string Format(string template, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, template, args);

    private static string? MapCultureCode(string cultureName)
    {
        string lower = cultureName.ToLowerInvariant();
        if (lower.StartsWith("zh")) return "zh-Hans";
        if (lower.StartsWith("nb") || lower.StartsWith("nn") || lower == "no") return "nb";

        string prefix = lower.Length >= 2 ? lower[..2] : lower;
        return prefix switch
        {
            "pl" => "pl",
            "en" => "en",
            "es" => "es",
            "it" => "it",
            "de" => "de",
            "fr" => "fr",
            "ja" => "ja",
            "cs" => "cs",
            "sk" => "sk",
            "hu" => "hu",
            "lv" => "lv",
            "lt" => "lt",
            "et" => "et",
            "fi" => "fi",
            "sv" => "sv",
            _ => null
        };
    }
}

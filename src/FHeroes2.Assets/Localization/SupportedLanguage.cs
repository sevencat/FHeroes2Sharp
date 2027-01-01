namespace FHeroes2.Assets.Localization;

/// <summary>
/// The languages fheroes2 supports, the equivalent of <c>fheroes2::SupportedLanguage</c>
/// (fheroes2 <c>src/fheroes2/game/game_language.h:27-54</c>). Numeric values match the C++ enum.
/// </summary>
public enum SupportedLanguage : byte
{
    /// <summary>Default language for all versions of the game.</summary>
    English = 0,

    French,
    Polish,
    German,
    Russian,
    Italian,
    Czech,
    Spanish,

    // All languages listed below are original to fheroes2.
    Belarusian,
    Bulgarian,
    Danish,
    Dutch,
    Esperanto,
    Greek,
    Hungarian,
    Norwegian,
    Portuguese,
    Romanian,
    Slovak,
    Swedish,
    Turkish,
    Ukrainian,
    Vietnamese,
}

/// <summary>
/// Font code pages, the equivalent of <c>fheroes2::CodePage</c> (game_language.h:56-68).
/// </summary>
public enum CodePage : byte
{
    None,
    Ascii,
    Cp1250,
    Cp1251,
    Cp1252,
    Cp1253,
    Cp1254,
    Cp1258,
    Iso8859_16,
    Iso8859_3,
}

/// <summary>
/// Language lookup helpers, the equivalent of <c>src/fheroes2/gui/ui_language.cpp:41-361</c>:
/// the name/abbreviation maps, <c>getCodePage</c>, <c>getLanguageName</c> and the resource
/// language detection from the CRC-32 of <c>FONT.ICN</c>.
/// </summary>
public static class Languages
{
    /// <summary>
    /// CRC-32 of <c>FONT.ICN</c> for the original localizations (ui_language.cpp:41-47). When
    /// the archive font is one of these the resource language is that language.
    /// </summary>
    private static readonly (uint Crc, SupportedLanguage Language)[] LanguageCRC32 =
    [
        (0x406967B9, SupportedLanguage.French),    // GoG version
        (0x04745D1D, SupportedLanguage.German),    // GoG version
        (0x88774771, SupportedLanguage.Polish),    // GoG version
        (0xDB10FFD8, SupportedLanguage.Russian),   // XXI Vek version
        (0xD5CF8AF3, SupportedLanguage.Russian),   // Buka version
        (0x219B3124, SupportedLanguage.Italian),
        (0x1CEBD099, SupportedLanguage.Czech),     // CD Projekt
    ];

    /// <summary>Lower-case abbreviation and name lookups (ui_language.cpp:50-72), non-translatable.</summary>
    private static readonly Dictionary<string, SupportedLanguage> LanguageName = new(StringComparer.Ordinal)
    {
        ["pl"] = SupportedLanguage.Polish, ["polish"] = SupportedLanguage.Polish,
        ["de"] = SupportedLanguage.German, ["german"] = SupportedLanguage.German,
        ["fr"] = SupportedLanguage.French, ["french"] = SupportedLanguage.French,
        ["ru"] = SupportedLanguage.Russian, ["russian"] = SupportedLanguage.Russian,
        ["it"] = SupportedLanguage.Italian, ["italian"] = SupportedLanguage.Italian,
        ["cs"] = SupportedLanguage.Czech, ["czech"] = SupportedLanguage.Czech,
        ["nb"] = SupportedLanguage.Norwegian, ["norwegian"] = SupportedLanguage.Norwegian,
        ["be"] = SupportedLanguage.Belarusian, ["belarusian"] = SupportedLanguage.Belarusian,
        ["uk"] = SupportedLanguage.Ukrainian, ["ukrainian"] = SupportedLanguage.Ukrainian,
        ["bg"] = SupportedLanguage.Bulgarian, ["bulgarian"] = SupportedLanguage.Bulgarian,
        ["es"] = SupportedLanguage.Spanish, ["spanish"] = SupportedLanguage.Spanish,
        ["pt"] = SupportedLanguage.Portuguese, ["portuguese"] = SupportedLanguage.Portuguese,
        ["sv"] = SupportedLanguage.Swedish, ["swedish"] = SupportedLanguage.Swedish,
        ["tr"] = SupportedLanguage.Turkish, ["turkish"] = SupportedLanguage.Turkish,
        ["ro"] = SupportedLanguage.Romanian, ["romanian"] = SupportedLanguage.Romanian,
        ["nl"] = SupportedLanguage.Dutch, ["dutch"] = SupportedLanguage.Dutch,
        ["hu"] = SupportedLanguage.Hungarian, ["hungarian"] = SupportedLanguage.Hungarian,
        ["da"] = SupportedLanguage.Danish, ["danish"] = SupportedLanguage.Danish,
        ["sk"] = SupportedLanguage.Slovak, ["slovak"] = SupportedLanguage.Slovak,
        ["vi"] = SupportedLanguage.Vietnamese, ["vietnamese"] = SupportedLanguage.Vietnamese,
        ["el"] = SupportedLanguage.Greek, ["greek"] = SupportedLanguage.Greek,
        ["eo"] = SupportedLanguage.Esperanto, ["esperanto"] = SupportedLanguage.Esperanto,
    };

    /// <summary>
    /// <c>getLanguageName</c> (ui_language.cpp:162-218): the translatable display name of the
    /// language, looked up through the current <paramref name="text"/> catalog.
    /// </summary>
    public static string GetLanguageName(SupportedLanguage language, GameText text) => text.GetText(language switch
    {
        SupportedLanguage.English => "English",
        SupportedLanguage.French => "French",
        SupportedLanguage.Polish => "Polish",
        SupportedLanguage.German => "German",
        SupportedLanguage.Russian => "Russian",
        SupportedLanguage.Italian => "Italian",
        SupportedLanguage.Czech => "Czech",
        SupportedLanguage.Spanish => "Spanish",
        SupportedLanguage.Belarusian => "Belarusian",
        SupportedLanguage.Bulgarian => "Bulgarian",
        SupportedLanguage.Danish => "Danish",
        SupportedLanguage.Dutch => "Dutch",
        SupportedLanguage.Esperanto => "Esperanto",
        SupportedLanguage.Greek => "Greek",
        SupportedLanguage.Hungarian => "Hungarian",
        SupportedLanguage.Norwegian => "Norwegian",
        SupportedLanguage.Portuguese => "Portuguese",
        SupportedLanguage.Romanian => "Romanian",
        SupportedLanguage.Slovak => "Slovak",
        SupportedLanguage.Swedish => "Swedish",
        SupportedLanguage.Turkish => "Turkish",
        SupportedLanguage.Ukrainian => "Ukrainian",
        SupportedLanguage.Vietnamese => "Vietnamese",
        _ => "English",
    });

    /// <summary>
    /// <c>getLanguageAbbreviation</c> (ui_language.cpp:220-278): English is the empty string.
    /// </summary>
    public static string GetLanguageAbbreviation(SupportedLanguage language) => language switch
    {
        SupportedLanguage.English => string.Empty,
        SupportedLanguage.French => "fr",
        SupportedLanguage.Polish => "pl",
        SupportedLanguage.German => "de",
        SupportedLanguage.Russian => "ru",
        SupportedLanguage.Italian => "it",
        SupportedLanguage.Czech => "cs",
        SupportedLanguage.Norwegian => "nb",
        SupportedLanguage.Belarusian => "be",
        SupportedLanguage.Bulgarian => "bg",
        SupportedLanguage.Ukrainian => "uk",
        SupportedLanguage.Romanian => "ro",
        SupportedLanguage.Spanish => "es",
        SupportedLanguage.Swedish => "sv",
        SupportedLanguage.Portuguese => "pt",
        SupportedLanguage.Turkish => "tr",
        SupportedLanguage.Dutch => "nl",
        SupportedLanguage.Hungarian => "hu",
        SupportedLanguage.Danish => "da",
        SupportedLanguage.Slovak => "sk",
        SupportedLanguage.Vietnamese => "vi",
        SupportedLanguage.Greek => "el",
        SupportedLanguage.Esperanto => "eo",
        _ => string.Empty,
    };

    /// <summary>
    /// <c>getLanguageFromAbbreviation</c> (ui_language.cpp:280-298): an empty string is English
    /// and unknown abbreviations fall back to English as well.
    /// </summary>
    public static SupportedLanguage GetLanguageFromAbbreviation(string abbreviation)
    {
        ArgumentNullException.ThrowIfNull(abbreviation);

        if (abbreviation.Length == 0)
        {
            return SupportedLanguage.English;
        }

        return LanguageName.TryGetValue(abbreviation.ToLowerInvariant(), out SupportedLanguage language) ? language : SupportedLanguage.English;
    }

    /// <summary>
    /// <c>getResourceLanguage</c> (ui_language.cpp:88-113): the language of the archive fonts.
    /// <paramref name="fontCrc32"/> is the CRC-32 of the <c>FONT.ICN</c> body; when it is null the
    /// archive was not available and English is assumed.
    /// </summary>
    public static SupportedLanguage GetResourceLanguage(uint? fontCrc32)
    {
        if (fontCrc32 is not uint crc)
        {
            return SupportedLanguage.English;
        }

        foreach ((uint known, SupportedLanguage language) in LanguageCRC32)
        {
            if (known == crc)
            {
                return language;
            }
        }

        return SupportedLanguage.English;
    }

    /// <summary><c>getCodePage</c> (ui_language.cpp:318-361).</summary>
    public static CodePage GetCodePage(SupportedLanguage language) => language switch
    {
        SupportedLanguage.English => CodePage.Ascii,
        SupportedLanguage.Czech or SupportedLanguage.Hungarian or SupportedLanguage.Polish or SupportedLanguage.Slovak => CodePage.Cp1250,
        SupportedLanguage.Belarusian or SupportedLanguage.Bulgarian or SupportedLanguage.Russian or SupportedLanguage.Ukrainian => CodePage.Cp1251,
        SupportedLanguage.Danish or SupportedLanguage.Dutch or SupportedLanguage.French or SupportedLanguage.German or SupportedLanguage.Italian
            or SupportedLanguage.Norwegian or SupportedLanguage.Portuguese or SupportedLanguage.Spanish or SupportedLanguage.Swedish => CodePage.Cp1252,
        SupportedLanguage.Greek => CodePage.Cp1253,
        SupportedLanguage.Turkish => CodePage.Cp1254,
        SupportedLanguage.Vietnamese => CodePage.Cp1258,
        SupportedLanguage.Romanian => CodePage.Iso8859_16,
        SupportedLanguage.Esperanto => CodePage.Iso8859_3,
        _ => CodePage.Ascii,
    };

    /// <summary>
    /// The language list order of <c>getSupportedLanguages</c> (ui_language.cpp:115-160): the
    /// languages that may be offered by the language dialog, in the order the reference tries
    /// them. <see cref="GetSupportedLanguages"/> filters this list by available catalogs.
    /// </summary>
    public static readonly SupportedLanguage[] PossibleLanguages =
    [
        SupportedLanguage.English, SupportedLanguage.French, SupportedLanguage.Polish, SupportedLanguage.German, SupportedLanguage.Russian,
        SupportedLanguage.Italian, SupportedLanguage.Czech, SupportedLanguage.Spanish, SupportedLanguage.Belarusian, SupportedLanguage.Bulgarian,
        SupportedLanguage.Danish, SupportedLanguage.Dutch, SupportedLanguage.Esperanto, SupportedLanguage.Greek, SupportedLanguage.Hungarian,
        SupportedLanguage.Norwegian, SupportedLanguage.Portuguese, SupportedLanguage.Romanian, SupportedLanguage.Slovak, SupportedLanguage.Swedish,
        SupportedLanguage.Turkish, SupportedLanguage.Ukrainian, SupportedLanguage.Vietnamese,
    ];

    /// <summary>
    /// <c>getSupportedLanguages</c> (ui_language.cpp:115-160): English first, then the languages
    /// grouped by code page for which a translation catalog exists. <paramref name="hasCatalog"/>
    /// reports whether a language has a catalog (the reference calls
    /// <c>Settings::setGameLanguage</c> which loads the catalog).
    /// </summary>
    public static List<SupportedLanguage> GetSupportedLanguages(SupportedLanguage resourceLanguage, Func<SupportedLanguage, bool> hasCatalog)
    {
        ArgumentNullException.ThrowIfNull(hasCatalog);

        Dictionary<CodePage, List<SupportedLanguage>> grouped = [];
        if (resourceLanguage != SupportedLanguage.English)
        {
            CodePage codePage = GetCodePage(resourceLanguage);
            if (!grouped.TryGetValue(codePage, out List<SupportedLanguage>? list))
            {
                list = [];
                grouped[codePage] = list;
            }

            list.Add(resourceLanguage);
        }

        // possibleLanguages in ui_language.cpp:124-131 (English is not in the set: it is the default).
        SupportedLanguage[] possible =
        [
            SupportedLanguage.French, SupportedLanguage.Polish, SupportedLanguage.German, SupportedLanguage.Russian, SupportedLanguage.Italian,
            SupportedLanguage.Norwegian, SupportedLanguage.Belarusian, SupportedLanguage.Bulgarian, SupportedLanguage.Ukrainian, SupportedLanguage.Romanian,
            SupportedLanguage.Spanish, SupportedLanguage.Portuguese, SupportedLanguage.Swedish, SupportedLanguage.Turkish, SupportedLanguage.Dutch,
            SupportedLanguage.Hungarian, SupportedLanguage.Czech, SupportedLanguage.Danish, SupportedLanguage.Slovak, SupportedLanguage.Vietnamese,
            SupportedLanguage.Greek, SupportedLanguage.Esperanto,
        ];

        foreach (SupportedLanguage language in possible)
        {
            if (language == resourceLanguage)
            {
                continue;
            }

            CodePage codePage = GetCodePage(language);
            if (!grouped.TryGetValue(codePage, out List<SupportedLanguage>? list))
            {
                list = [];
                grouped[codePage] = list;
            }

            list.Add(language);
        }

        List<SupportedLanguage> valid = [SupportedLanguage.English];
        foreach (CodePage codePage in grouped.Keys.OrderBy(k => (int)k))
        {
            foreach (SupportedLanguage language in grouped[codePage])
            {
                if (hasCatalog(language))
                {
                    valid.Add(language);
                }
            }
        }

        return valid;
    }
}

using FHeroes2.Core.Localization;

namespace FHeroes2.Assets.Localization;

/// <summary>
/// Runtime localization facade: caches loaded <see cref="MoCatalog"/> by language name, keeps the
/// current catalog and implements the lookup rules of <c>Translation::gettext</c> /
/// <c>Translation::ngettext</c> (<c>src/engine/translations.cpp:568-735</c>).
/// </summary>
/// <remarks>
/// A translation lookup uses the whole msgid (including the <c>context|</c> prefix); a miss
/// falls back to the English text with the context stripped (<c>stripContext</c>). The catalog
/// language is derived from the language name (<c>langToLocale</c>), and the plural form is
/// chosen by the per-locale formula in <c>Translation::ngettext</c>.
/// </remarks>
public sealed class GameText
{
    private readonly Dictionary<string, MoCatalog?> _cache = new(StringComparer.Ordinal);
    private MoCatalog? _current;

    /// <summary>Creates an empty instance with English (no translation) as the current language.</summary>
    public GameText()
    {
    }

    /// <summary>
    /// Creates an instance and immediately selects <paramref name="languageName"/>. The optional
    /// <paramref name="catalogLoader"/> replaces the default file search (used by tests).
    /// </summary>
    public GameText(string languageName, string? searchDirectory = null, Func<string, byte[]>? catalogLoader = null)
    {
        SetLanguage(languageName, searchDirectory, catalogLoader);
    }

    /// <summary>Language name that is currently selected, or <c>null</c> for English.</summary>
    public string? CurrentLanguage { get; private set; }

    /// <summary>Whether the current language has a valid loaded catalog.</summary>
    public bool HasTranslation => _current is not null;

    /// <summary>Number of entries in the current catalog (0 for English).</summary>
    public int EntryCount => _current?.Count ?? 0;

    /// <summary>
    /// Selects a language by name. An empty name resets to English (<c>Translation::reset</c>,
    /// translations.cpp:613-616). Otherwise the cached catalog is reused, or the file
    /// <c><paramref name="searchDirectory"/>/&lt;languageName&gt;.mo</c> is loaded; a missing or
    /// invalid file leaves English active while the language is remembered as invalid
    /// (settings.cpp:591-621).
    /// </summary>
    public bool SetLanguage(string languageName, string? searchDirectory = null, Func<string, byte[]>? catalogLoader = null)
    {
        ArgumentNullException.ThrowIfNull(languageName);

        if (languageName.Length == 0)
        {
            Reset();
            return true;
        }

        if (_cache.TryGetValue(languageName, out MoCatalog? cached))
        {
            if (cached is not null)
            {
                _current = cached;
                CurrentLanguage = languageName;
            }

            return cached is not null;
        }

        MoCatalog? loaded;
        if (catalogLoader is not null)
        {
            byte[] image = catalogLoader(languageName);
            loaded = MoCatalog.TryLoad(image, languageName);
        }
        else
        {
            string fileName = languageName + ".mo";
            string? path = FindTranslationFile(fileName, searchDirectory);
            loaded = path is null ? null : MoCatalog.TryLoad(path, languageName);
        }

        _cache[languageName] = loaded;

        if (loaded is not null)
        {
            _current = loaded;
            CurrentLanguage = languageName;
            return true;
        }

        return false;
    }

    /// <summary>Resets to English (<c>Translation::reset</c>, translations.cpp:613-616).</summary>
    public void Reset()
    {
        _current = null;
        CurrentLanguage = null;
    }

    /// <summary>
    /// <c>Translation::gettext</c> (<c>src/engine/translations.cpp:618-643</c>): looks up the
    /// singular form (index 0) and otherwise returns the msgid without its context prefix.
    /// </summary>
    public string GetText(string msgid)
    {
        if (_current is null)
        {
            return MoCatalog.StripContext(msgid);
        }

        return _current.NGetText(msgid, 0) ?? MoCatalog.StripContext(msgid);
    }

    /// <summary>
    /// <c>Translation::gettext</c> for the message with only its context stripped
    /// (<c>Translation::getNonTranslated</c>, translations.cpp:645-648).
    /// </summary>
    public static string GetNonTranslated(string msgid) => MoCatalog.StripContext(msgid);

    /// <summary>
    /// <c>Translation::ngettext</c> (<c>src/engine/translations.cpp:651-735</c>): selects the
    /// plural form index from the locale formula and returns the translation form, falling back to
    /// <paramref name="singular"/> for <paramref name="n"/> == 1 and <paramref name="plural"/>
    /// otherwise with the context stripped.
    /// </summary>
    public string NGetText(string singular, string plural, long n)
    {
        if (_current is null)
        {
            return MoCatalog.StripContext(n == 1 ? singular : plural);
        }

        int index = PluralFormIndex(_current.Locale, n);
        string? result = index >= 0 ? _current.NGetText(singular, index) : null;
        return result ?? MoCatalog.StripContext(n == 1 ? singular : plural);
    }

    /// <summary>
    /// The plural form formula of <c>Translation::ngettext</c> (translations.cpp:659-723): returns
    /// the plural form index for locale <paramref name="locale"/> and count <paramref name="n"/>,
    /// or -1 when the locale has no formula (English falls back to singular/plural selection).
    /// </summary>
    public static int PluralFormIndex(LocaleType locale, long n)
    {
        long mod10 = n % 10;
        long mod100 = n % 100;

        return locale switch
        {
            LocaleType.Af or LocaleType.Bg or LocaleType.Da or LocaleType.De or LocaleType.Eo
                or LocaleType.Es or LocaleType.Et or LocaleType.Eu or LocaleType.Fi or LocaleType.Gl
                or LocaleType.He or LocaleType.Hu or LocaleType.Id or LocaleType.It or LocaleType.La
                or LocaleType.Nb or LocaleType.Nl or LocaleType.Sv or LocaleType.Tr => n != 1 ? 1 : 0,
            LocaleType.El or LocaleType.Fr or LocaleType.Pt => n > 1 ? 1 : 0,
            LocaleType.Ar => n == 0 ? 0 : n == 1 ? 1 : n == 2 ? 2 : mod100 >= 3 && mod100 <= 10 ? 3 : mod100 >= 11 && mod100 <= 99 ? 4 : 5,
            LocaleType.Ro => n == 1 ? 0 : n == 0 || (n != 1 && mod100 >= 1 && mod100 <= 19) ? 1 : 2,
            LocaleType.Sl => mod100 == 1 ? 0 : mod100 == 2 ? 1 : mod100 == 3 || mod100 == 4 ? 2 : 3,
            LocaleType.Sr => n == 1 ? 3 : mod10 == 1 && mod100 != 11 ? 0 : mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20) ? 1 : 2,
            LocaleType.Cs or LocaleType.Sk => n == 1 ? 0 : n >= 2 && n <= 4 ? 1 : 2,
            LocaleType.Hr or LocaleType.Lv or LocaleType.Ru => mod10 == 1 && mod100 != 11 ? 0 : mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20) ? 1 : 2,
            LocaleType.Lt => mod10 == 1 && mod100 != 11 ? 0 : mod10 >= 2 && (mod100 < 10 || mod100 >= 20) ? 1 : 2,
            LocaleType.Mk => n == 1 || mod10 == 1 ? 0 : 1,
            LocaleType.Pl => n == 1 ? 0 : mod10 >= 2 && mod10 <= 4 && (mod100 < 10 || mod100 >= 20) ? 1 : 2,
            LocaleType.Be or LocaleType.Uk => mod10 == 1 && mod100 != 11 ? 0 : mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14) ? 1 : 2,
            _ => -1,
        };
    }

    /// <summary>
    /// <c>Translation::StringLower</c> (<c>src/engine/translations.cpp:737-755</c>): locale aware
    /// lowercasing. German is returned unchanged; CP1250/CP1251 catalogs use the custom LUT of
    /// translations.cpp:68-129; everything else uses the invariant lowercase.
    /// </summary>
    public string StringLower(string value)
    {
        if (_current is not null)
        {
            if (_current.Locale == LocaleType.De)
            {
                return value;
            }

            if (_current.Encoding is "CP1250" or "CP1251")
            {
                byte[] bytes = System.Text.Encoding.Latin1.GetBytes(value);
                for (int i = 0; i < bytes.Length; ++i)
                {
                    bytes[i] = LowercaseLut[bytes[i]];
                }

                return System.Text.Encoding.Latin1.GetString(bytes);
            }
        }

        return AsciiLower(value);
    }

    /// <summary>
    /// <c>StringReplaceWithLowercase</c> (<c>src/engine/translations.cpp:757-800</c>): replaces
    /// every <paramref name="pattern"/> in <paramref name="workString"/> with the lowercase
    /// <paramref name="patternReplacement"/>, except for the first word of a sentence (which keeps
    /// its case; only the words after the first space are lowercased).
    /// </summary>
    public string StringReplaceWithLowercase(string workString, string pattern, string patternReplacement)
    {
        if (pattern is null)
        {
            return workString;
        }

        int position = workString.IndexOf(pattern, StringComparison.Ordinal);
        while (position >= 0)
        {
            char prevWordEnd = '\0';
            for (int i = position - 1; i >= 0; --i)
            {
                if (!char.IsWhiteSpace(workString[i]))
                {
                    prevWordEnd = workString[i];
                    break;
                }
            }

            int spacePosition = patternReplacement.IndexOf(' ');
            string replacement;
            if (position == 0 || prevWordEnd is '.' or '?' or '!')
            {
                replacement = spacePosition < 0
                    ? patternReplacement
                    : patternReplacement[..spacePosition] + StringLower(patternReplacement[spacePosition..]);
            }
            else
            {
                replacement = StringLower(patternReplacement);
            }

            workString = workString[..position] + replacement + workString[(position + pattern.Length)..];
            position = workString.IndexOf(pattern, position + replacement.Length, StringComparison.Ordinal);
        }

        return workString;
    }

    /// <summary>
    /// Finds <paramref name="fileName"/> the way <c>Settings::setGameLanguage</c> does
    /// (settings.cpp:608-612): <c>translations/</c> below the asset roots, or
    /// <c>files/lang/</c>; the last hit wins. <c>zh_CN</c> is not one of the reference locales;
    /// <c>langToLocale</c> maps it to English, so it uses the default (n != 1) plural formula,
    /// which matches the catalog's <c>Plural-Forms: nplurals=1; plural=0;</c> because the
    /// zh_CN translations repeat the same text for every form.
    /// </summary>
    private static string? FindTranslationFile(string fileName, string? searchDirectory)
    {
        if (searchDirectory is not null)
        {
            string direct = Path.Combine(searchDirectory, fileName);
            if (File.Exists(direct))
            {
                return direct;
            }
        }

        string? selected = null;
        foreach (string prefix in new[] { "translations", Path.Combine("files", "lang") })
        {
            foreach (string hit in AssetLocator.FindFiles(prefix, fileName))
            {
                if (hit.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    selected = hit;
                }
            }
        }

        return selected;
    }

    /// <summary>
    /// ASCII-only lowercasing, equivalent to <c>::StringLower</c> for the single-byte code pages
    /// used by the fheroes2 catalogs (translations.cpp:753).
    /// </summary>
    private static string AsciiLower(string value)
    {
        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; ++i)
        {
            char c = chars[i];
            if (c is >= 'A' and <= 'Z')
            {
                chars[i] = (char)(c + 32);
            }
        }

        return new string(chars);
    }

    /// <summary>Custom lowercasing lookup table (translations.cpp:68-129).</summary>
    private static readonly byte[] LowercaseLut = BuildLowercaseLut();

    private static byte[] BuildLowercaseLut()
    {
        byte[] lut = new byte[256];
        for (int i = 0; i < 256; ++i)
        {
            lut[i] = (byte)i;
        }

        for (byte c = (byte)'A'; c <= (byte)'Z'; ++c)
        {
            lut[c] = (byte)(c + 32);
        }

        // CP1250/CP1251 block (translations.cpp:113-128). The table is shared between the two
        // code pages; identical entries in the LUT are written once.
        byte[][] rows =
        {
            new byte[] { 0x90, 0x83, 0x82, 0x83, 0x84, 0x85, 0x86, 0x87, 0x88, 0x89, 0x9A, 0x8B, 0x9C, 0x9D, 0x9E, 0x9F },
            new byte[] { 0x90, 0x91, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97, 0x98, 0x99, 0x9A, 0x9B, 0x9C, 0x9D, 0x9E, 0x9F },
            new byte[] { 0xA0, 0xA2, 0xA2, 0xB3, 0xA4, 0xB9, 0xA6, 0xA7, 0xB8, 0xA9, 0xBA, 0xAB, 0xAC, 0xAD, 0xAE, 0xBF },
            new byte[] { 0xB0, 0xB1, 0xB3, 0xB3, 0xB4, 0xB5, 0xB6, 0xB7, 0xB8, 0xB9, 0xBA, 0xBB, 0xBE, 0xBE, 0xBE, 0xBF },
            new byte[] { 0xE0, 0xE1, 0xE2, 0xE3, 0xE4, 0xE5, 0xE6, 0xE7, 0xE8, 0xE9, 0xEA, 0xEB, 0xEC, 0xED, 0xEE, 0xEF },
            new byte[] { 0xF0, 0xF1, 0xF2, 0xF3, 0xF4, 0xF5, 0xF6, 0xF7, 0xF8, 0xF9, 0xFA, 0xFB, 0xFC, 0xFD, 0xFE, 0xFF },
            new byte[] { 0xE0, 0xE1, 0xE2, 0xE3, 0xE4, 0xE5, 0xE6, 0xE7, 0xE8, 0xE9, 0xEA, 0xEB, 0xEC, 0xED, 0xEE, 0xEF },
            new byte[] { 0xF0, 0xF1, 0xF2, 0xF3, 0xF4, 0xF5, 0xF6, 0xF7, 0xF8, 0xF9, 0xFA, 0xFB, 0xFC, 0xFD, 0xFE, 0xFF },
        };
        for (int row = 0; row < rows.Length; ++row)
        {
            for (int col = 0; col < 16; ++col)
            {
                lut[0x80 + row * 16 + col] = rows[row][col];
            }
        }

        return lut;
    }
}

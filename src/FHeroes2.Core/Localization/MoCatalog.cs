using System.Buffers.Binary;
using System.Text;

namespace FHeroes2.Core.Localization;

/// <summary>
/// Locale identifiers used to select the plural formula, matching <c>LocaleType</c> in
/// fheroes2 <c>src/engine/translations.cpp:132-173</c>.
/// </summary>
public enum LocaleType
{
    En,
    Af,
    Ar,
    Be,
    Bg,
    Ca,
    Cs,
    Da,
    De,
    El,
    Eo,
    Es,
    Et,
    Eu,
    Fi,
    Fr,
    Gl,
    He,
    Hr,
    Hu,
    Id,
    It,
    La,
    Lt,
    Lv,
    Mk,
    Nb,
    Nl,
    Pl,
    Pt,
    Ro,
    Ru,
    Sk,
    Sl,
    Sr,
    Sv,
    Tr,
    Uk,
    Vi,
}

/// <summary>
/// One GNU gettext MO catalog. The lookup is done by the CRC-32 (IEEE, reflected, finalized)
/// of the msgid, not by a string hash, exactly like <c>MOFile</c>
/// (<c>src/engine/translations.cpp:300-562</c>).
/// </summary>
/// <remarks>
/// Only UTF-8 catalogs are read: the MO store keeps UTF-8 bytes and returns them as .NET strings,
/// so single-byte reference catalogs (CP1250/CP1251/CP1252/…) are not converted and the custom
/// lowercase LUT of translations.cpp:68-129 is still applied for CP1250/CP1251.
/// </remarks>
public sealed class MoCatalog
{
    // GNU gettext magic 0x950412de stored in the byte order of the file. MOFile::load reads the
    // first four bytes with getLE32 (translations.cpp:390-408): "de 12 04 95" yields 0x950412de
    // and selects little-endian, "95 04 12 de" yields 0xde120495 and selects big-endian.
    private const uint MagicLittleEndian = 0x950412DEu;
    private const uint MagicBigEndian = 0xDE120495u;
    private const char ContextSeparator = '|';

    private readonly Dictionary<uint, string[]> _translations = new();
    private string _encoding = string.Empty;
    private string _headerCharset = string.Empty;

    /// <summary>
    /// Character set extracted from the header entry by <c>getCharsetFromHeader</c>. In the reference
    /// the header line has the form <c>Content-Type: text/plain; charset=UTF-8</c> and the value
    /// returned is the remainder of the line after <c>charset=</c> (translations.cpp:311-332), so
    /// this may include anything that follows (for example <c>; format=flowed</c>).
    /// </summary>
    public string HeaderCharset => _headerCharset;

    private MoCatalog(LocaleType locale)
    {
        Locale = locale;
    }

    /// <summary>Locale of the catalog (derived from the language name, <c>langToLocale</c> at translations.cpp:174-296).</summary>
    public LocaleType Locale { get; }

    /// <summary>Character set taken from the header entry's <c>Content-Type</c> line (translations.cpp:516-535).</summary>
    public string Encoding => _encoding;

    /// <summary>Number of distinct msgid hashes stored in the catalog.</summary>
    public int Count => _translations.Count;

    /// <summary>
    /// Loads a catalog from a file path; returns <c>null</c> if the file does not exist or is invalid.
    /// Mirrors <c>MOFile::load</c> (<c>src/engine/translations.cpp:372-540</c>).
    /// </summary>
    public static MoCatalog? TryLoad(string fileName, string languageName)
    {
        byte[]? data;
        try
        {
            data = File.Exists(fileName) ? File.ReadAllBytes(fileName) : null;
        }
        catch (IOException)
        {
            return null;
        }

        return data is null ? null : TryLoad(data, languageName);
    }

    /// <summary>
    /// Parses a MO image. Returns <c>null</c> on a wrong magic number, non-zero major version,
    /// empty string table, truncated data or an empty translation set (translations.cpp:380-456).
    /// </summary>
    public static MoCatalog? TryLoad(ReadOnlySpan<byte> image, string languageName)
    {
        if (image.Length < 28)
        {
            return null;
        }

        // getLE32 followed by setBigendian(true) for 0xde120495 / setBigendian(false) for 0x950412de
        // (translations.cpp:390-408): the rest of the file is then read in that byte order.
        uint magic = BinaryPrimitives.ReadUInt32LittleEndian(image);
        bool bigEndian;
        switch (magic)
        {
            case MagicLittleEndian:
                bigEndian = false;
                break;
            case MagicBigEndian:
                bigEndian = true;
                break;
            default:
                return null;
        }

        // After the magic the revision is read as two 16-bit values in the stream byte order:
        // get16() for the major version and a skip of 2 bytes for the minor version.
        if (ReadUInt16(image, 4, bigEndian) != 0)
        {
            return null;
        }

        return LoadBody(image, bigEndian, languageName);
    }

    private static MoCatalog? LoadBody(ReadOnlySpan<byte> image, bool bigEndian, string languageName)
    {
        MoCatalog catalog = new(LanguageToLocale(languageName));

        // minor version at offset 6 is skipped (translations.cpp:423-428).
        uint stringsCount = ReadUInt32(image, 8, bigEndian);
        if (stringsCount == 0)
        {
            return null;
        }

        uint originalStringsTableOffset = ReadUInt32(image, 12, bigEndian);
        uint translationsTableOffset = ReadUInt32(image, 16, bigEndian);

        for (uint i = 0; i < stringsCount; ++i)
        {
            if (!TryReadTableEntry(image, originalStringsTableOffset, i, bigEndian, out uint origLen, out uint origOff)
                || (ulong)origOff + origLen > (ulong)image.Length)
            {
                return null;
            }

            if (origLen == 0)
            {
                // Empty original string (the header entry) is skipped here and parsed below.
                continue;
            }

            if (!TryReadTableEntry(image, translationsTableOffset, i, bigEndian, out uint tranLen, out uint tranOff))
            {
                return null;
            }

            if (tranLen == 0)
            {
                continue;
            }

            if ((ulong)tranOff + tranLen > (ulong)image.Length)
            {
                return null;
            }

            ReadOnlySpan<byte> origSpan = image.Slice((int)origOff, (int)origLen);
            ReadOnlySpan<byte> tranSpan = image.Slice((int)tranOff, (int)tranLen);

            uint key = Crc32(origSpan);
            string[] plurals = SplitZeroTerminated(System.Text.Encoding.UTF8.GetString(tranSpan));
            if (!catalog._translations.TryAdd(key, plurals))
            {
                // Hash collision: the first entry wins (translations.cpp:493-496 logs and keeps the old one).
            }
        }

        if (catalog._translations.Count == 0)
        {
            return null;
        }

        // Header: the empty msgid sorts first; its msgstr carries the charset (translations.cpp:503-535).
        if (!TryReadTableEntry(image, translationsTableOffset, 0, bigEndian, out uint headerLen, out uint headerOff)
            || (ulong)headerOff + headerLen > (ulong)image.Length)
        {
            return null;
        }

        string header = System.Text.Encoding.UTF8.GetString(image.Slice((int)headerOff, (int)headerLen));
        foreach (string line in header.Split('\n'))
        {
            if (TryGetCharsetFromHeader(line, out string charset))
            {
                catalog._encoding = charset;
                catalog._headerCharset = charset;
                break;
            }
        }

        return catalog;
    }

    /// <summary>
    /// Looks up a translation: <paramref name="translationIndex"/> selects the plural form
    /// (0 for msgstr). Returns <c>null</c> when the msgid is missing, the index is out of range
    /// or the form is empty. Mirrors <c>MOFile::ngettext</c> (translations.cpp:346-369).
    /// </summary>
    public string? NGetText(string msgid, int translationIndex)
    {
        if (!_translations.TryGetValue(Crc32(System.Text.Encoding.UTF8.GetBytes(msgid)), out string[]? forms))
        {
            return null;
        }

        if (translationIndex < 0 || translationIndex >= forms.Length)
        {
            return null;
        }

        string translated = forms[translationIndex];
        return translated.Length == 0 ? null : translated;
    }

    /// <summary>Returns the UTF-8 bytes of the translation, or null (used for byte-exact callers).</summary>
    public byte[]? NGetTextUtf8Bytes(string msgid, int translationIndex)
    {
        string? text = NGetText(msgid, translationIndex);
        return text is null ? null : System.Text.Encoding.UTF8.GetBytes(text);
    }

    /// <summary>
    /// <c>getCharsetFromHeader</c> (<c>src/engine/translations.cpp:311-332</c>): extracts the value
    /// after <c>charset=</c> from a <c>Content-Type:</c> header line.
    /// </summary>
    public static bool TryGetCharsetFromHeader(string header, out string charset)
    {
        const string hdrEntry = "Content-Type:";
        const string charsetDirective = "charset=";

        charset = string.Empty;
        // translations.cpp:315-317: "if ( hdr.size() <= hdrEntry.size() + charsetDirective.size() ) return false;".
        // The reference compares the line length with 12 + 8 = 20, so a Content-Type line shorter
        // than 21 characters keeps the charset empty; the condition is ported verbatim.
        if (header.Length <= hdrEntry.Length + charsetDirective.Length)
        {
            return false;
        }

        if (!header.StartsWith(hdrEntry, StringComparison.Ordinal))
        {
            return false;
        }

        int pos = header.IndexOf(charsetDirective, StringComparison.Ordinal);
        if (pos < 0)
        {
            return false;
        }

        charset = header[(pos + charsetDirective.Length)..];
        return true;
    }

    /// <summary>
    /// <c>stripContext</c> (<c>src/engine/translations.cpp:334-339</c>): drops the <c>context|</c>
    /// prefix from a msgid, returning the text after the first <c>|</c>, or the input unchanged.
    /// </summary>
    public static string StripContext(string msgid)
    {
        int pos = msgid.IndexOf(ContextSeparator);
        return pos < 0 ? msgid : msgid[(pos + 1)..];
    }

    /// <summary>
    /// CRC-32b over the raw msgid bytes (<c>crc32b</c>, <c>src/engine/translations.cpp:300-309</c>):
    /// reflected polynomial 0xEDB88320, initial 0xFFFFFFFF, final XOR.
    /// </summary>
    public static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in bytes)
        {
            crc = (crc >> 8) ^ Crc32Table[(crc ^ b) & 0xFF];
        }

        return ~crc;
    }

    private static readonly uint[] Crc32Table = BuildCrc32Table();

    private static uint[] BuildCrc32Table()
    {
        uint[] table = new uint[256];
        for (uint i = 0; i < 256; ++i)
        {
            uint crc = i;
            for (int bit = 0; bit < 8; ++bit)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }

            table[i] = crc;
        }

        return table;
    }

    /// <summary>
    /// <c>langToLocale</c> (<c>src/engine/translations.cpp:174-296</c>): maps a language code or
    /// English name to its locale; unknown names fall back to <see cref="LocaleType.En"/>.
    /// </summary>
    public static LocaleType LanguageToLocale(string languageName)
    {
        return languageName switch
        {
            "af" or "afrikaans" => LocaleType.Af,
            "ar" or "arabic" => LocaleType.Ar,
            "be" or "belarusian" => LocaleType.Be,
            "bg" or "bulgarian" => LocaleType.Bg,
            "ca" or "catalan" => LocaleType.Ca,
            "cs" or "czech" => LocaleType.Cs,
            "da" or "danish" => LocaleType.Da,
            "de" or "german" => LocaleType.De,
            "el" or "greek" => LocaleType.El,
            "eo" or "esperanto" => LocaleType.Eo,
            "es" or "spanish" => LocaleType.Es,
            "et" or "estonian" => LocaleType.Et,
            "eu" or "basque" => LocaleType.Eu,
            "fi" or "finnish" => LocaleType.Fi,
            "fr" or "french" => LocaleType.Fr,
            "gl" or "galician" => LocaleType.Gl,
            "he" or "hebrew" => LocaleType.He,
            "hr" or "croatian" => LocaleType.Hr,
            "hu" or "hungarian" => LocaleType.Hu,
            "id" or "indonesian" => LocaleType.Id,
            "it" or "italian" => LocaleType.It,
            "la" or "latin" => LocaleType.La,
            "lt" or "lithuanian" => LocaleType.Lt,
            "lv" or "latvian" => LocaleType.Lv,
            "mk" or "macedonian" => LocaleType.Mk,
            "nb" or "norwegian" => LocaleType.Nb,
            "nl" or "dutch" => LocaleType.Nl,
            "pl" or "polish" => LocaleType.Pl,
            "pt" or "portuguese" => LocaleType.Pt,
            "ro" or "romanian" => LocaleType.Ro,
            "ru" or "russian" => LocaleType.Ru,
            "sk" or "slovak" => LocaleType.Sk,
            "sl" or "slovenian" => LocaleType.Sl,
            "sr" or "serbian" => LocaleType.Sr,
            "sv" or "swedish" => LocaleType.Sv,
            "tr" or "turkish" => LocaleType.Tr,
            "uk" or "ukrainian" => LocaleType.Uk,
            "vi" or "vietnamese" => LocaleType.Vi,
            _ => LocaleType.En,
        };
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset, bool bigEndian)
    {
        return bigEndian
            ? BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2))
            : BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset, 2));
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset, bool bigEndian)
    {
        return bigEndian
            ? BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4))
            : BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset, 4));
    }

    private static bool TryReadTableEntry(ReadOnlySpan<byte> image, uint tableOffset, uint index, bool bigEndian, out uint length, out uint offset)
    {
        ulong entry = (ulong)tableOffset + (ulong)index * 8UL;
        if (entry + 8UL > (ulong)image.Length)
        {
            length = 0;
            offset = 0;
            return false;
        }

        length = ReadUInt32(image, (int)entry, bigEndian);
        offset = ReadUInt32(image, (int)entry + 4, bigEndian);
        return true;
    }

    /// <summary>Splits a msgstr on embedded <c>'\0'</c> bytes (<c>StringSplit</c>, translations.cpp:494).</summary>
    private static string[] SplitZeroTerminated(string value)
    {
        return value.Split('\0');
    }
}

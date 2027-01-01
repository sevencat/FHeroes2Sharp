using System.Buffers.Binary;
using System.Text;

namespace FHeroes2.Core.Localization;

/// <summary>
/// Minimal GNU gettext PO parser and MO writer used to compile the runtime catalogs shipped with
/// the port (C#-only helper; the reference ships prebuilt <c>.mo</c> files produced by
/// <c>msgfmt</c> in <c>files/lang/Makefile</c>, and only the .po sources are tracked in the
/// repository). The output is a revision 0 MO file written in the standard msgid/msgstr order
/// with the header entry first; entries are emitted in PO order so a hand written catalog keeps
/// the gettext header layout.
/// </summary>
public static class MoWriter
{
    // GNU MO magic 0x950412de written in the byte order of the rest of the file; a big-endian
    // catalog starts with the bytes "95 04 12 de" (read by MOFile::load as 0xde120495 LE32).
    private const uint MagicLittleEndian = 0x950412DEu;

    /// <summary>
    /// Compiles a PO source (UTF-8) to a MO image. Plural msgstr[i] lines become NUL-separated
    /// forms of the single msgstr (the format <c>MOFile::load</c> expects via <c>StringSplit</c>).
    /// </summary>
    public static byte[] Compile(string poSource, bool bigEndian = false)
    {
        List<PoEntry> entries = Parse(poSource);
        return Write(entries, bigEndian);
    }

    /// <summary>Compiles a PO file into a MO file at <paramref name="moFileName"/>.</summary>
    public static void CompileFile(string poFileName, string moFileName)
    {
        string po = File.ReadAllText(poFileName, Encoding.UTF8);
        File.WriteAllBytes(moFileName, Compile(po));
    }

    internal sealed record PoEntry(string MsgId, string[] MsgStr);

    internal static List<PoEntry> Parse(string poSource)
    {
        List<PoEntry> entries = new();
        string[] lines = poSource.Split('\n');

        string? msgId = null;
        bool isPlural = false;
        SortedDictionary<int, StringBuilder> msgStrs = new();
        int activeIndex = -1;

        void Flush()
        {
            if (msgId is not null && msgStrs.Count > 0)
            {
                string[] forms = new string[msgStrs.Keys.Max() + 1];
                Array.Fill(forms, string.Empty);
                foreach (KeyValuePair<int, StringBuilder> pair in msgStrs)
                {
                    forms[pair.Key] = pair.Value.ToString();
                }

                entries.Add(new PoEntry(msgId, forms));
            }

            msgId = null;
            isPlural = false;
            msgStrs.Clear();
            activeIndex = -1;
        }

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                Flush();
                continue;
            }

            if (line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("msgid ", StringComparison.Ordinal))
            {
                Flush();
                msgId = Unquote(line[6..]);
            }
            else if (line.StartsWith("msgid_plural ", StringComparison.Ordinal))
            {
                isPlural = true;
            }
            else if (line.StartsWith("msgstr", StringComparison.Ordinal))
            {
                int idx = 0;
                int restStart = 6;
                if (line.Length > 6 && line[6] == '[')
                {
                    int close = line.IndexOf(']', 6);
                    idx = int.Parse(line[7..close], System.Globalization.CultureInfo.InvariantCulture);
                    restStart = close + 1;
                }

                activeIndex = idx;
                msgStrs[idx] = new StringBuilder(Unquote(line[restStart..]));
                _ = isPlural;
            }
            else if (line.StartsWith('"') && activeIndex >= 0)
            {
                msgStrs[activeIndex].Append(Unquote(line));
            }
        }

        Flush();
        return entries;
    }

    private static byte[] Write(List<PoEntry> entries, bool bigEndian)
    {
        List<(byte[] Id, byte[] Str)> pairs = new(entries.Count);
        foreach (PoEntry entry in entries)
        {
            byte[] id = Encoding.UTF8.GetBytes(entry.MsgId);
            if (id.Length == 0)
            {
                // The header entry (empty msgid) is parsed separately by MOFile::load: skipped here.
                continue;
            }

            byte[] str = Encoding.UTF8.GetBytes(string.Join('\0', entry.MsgStr));
            if (str.Length == 0)
            {
                continue;
            }

            pairs.Add((id, str));
        }

        // The header entry always stays at table slot 0 (empty msgid sorts first in gettext);
        // the remaining entries follow in PO order.
        int stringsCount = pairs.Count + 1;
        const int headerSize = 28;
        int originalTableOffset = headerSize;
        int translationsTableOffset = originalTableOffset + stringsCount * 8;
        int cursor = translationsTableOffset + stringsCount * 8;

        byte[][] ids = new byte[stringsCount][];
        byte[][] strs = new byte[stringsCount][];
        // Slot 0 holds the header (empty msgid); the real msgstr is the header text.
        ids[0] = Array.Empty<byte>();
        strs[0] = Encoding.UTF8.GetBytes(BuildHeader(entries));
        for (int i = 0; i < pairs.Count; ++i)
        {
            ids[i + 1] = pairs[i].Id;
            strs[i + 1] = pairs[i].Str;
        }

        int[] origOffsets = new int[stringsCount];
        int[] tranOffsets = new int[stringsCount];
        for (int i = 0; i < stringsCount; ++i)
        {
            origOffsets[i] = cursor;
            cursor += ids[i].Length + 1;
        }

        for (int i = 0; i < stringsCount; ++i)
        {
            tranOffsets[i] = cursor;
            cursor += strs[i].Length + 1;
        }

        byte[] output = new byte[cursor];
        // revision: (major << 16) | minor, both 0 (translations.cpp:409-428 requires major == 0).
        // The first byte is the magic number, so the header is written field by field.
        // MOFile::load reads the first four bytes with getLE32 (translations.cpp:390-408): the bytes
        // "de 12 04 95" yield 0x950412de and select the little-endian parser, the bytes "95 04 12 de"
        // yield 0xde120495 and select the big-endian one. The magic value is 0x950412de in the byte
        // order of the file, so a big-endian catalog starts with "95 04 12 de".
        WriteUInt32(output, 0, MagicLittleEndian, bigEndian);
        WriteUInt32(output, 4, 0u, bigEndian);
        WriteUInt32(output, 8, (uint)stringsCount, bigEndian);
        WriteUInt32(output, 12, (uint)originalTableOffset, bigEndian);
        WriteUInt32(output, 16, (uint)translationsTableOffset, bigEndian);
        WriteUInt32(output, 20, 0u, bigEndian);
        WriteUInt32(output, 24, 0u, bigEndian);

        for (int i = 0; i < stringsCount; ++i)
        {
            int origPos = originalTableOffset + i * 8;
            WriteUInt32(output, origPos, (uint)ids[i].Length, bigEndian);
            WriteUInt32(output, origPos + 4, (uint)origOffsets[i], bigEndian);

            int tranPos = translationsTableOffset + i * 8;
            WriteUInt32(output, tranPos, (uint)strs[i].Length, bigEndian);
            WriteUInt32(output, tranPos + 4, (uint)tranOffsets[i], bigEndian);

            ids[i].CopyTo(output, origOffsets[i]);
            strs[i].CopyTo(output, tranOffsets[i]);
        }

        return output;
    }

    /// <summary>
    /// Builds the header entry: the PO header (empty msgid) when present, otherwise a minimal
    /// <c>Content-Type</c> line so <c>MOFile::load</c> can read the charset
    /// (translations.cpp:503-535).
    /// </summary>
    private static string BuildHeader(List<PoEntry> entries)
    {
        foreach (PoEntry entry in entries)
        {
            if (entry.MsgId.Length == 0 && entry.MsgStr.Length > 0 && entry.MsgStr[0].Length > 0)
            {
                return entry.MsgStr[0];
            }
        }

        // (gettext style, long enough for getCharsetFromHeader which requires > 20 characters)
        return "Content-Type: text/plain; charset=UTF-8; format=flowed\n";
    }

    private static void WriteUInt32(byte[] output, int offset, uint value, bool bigEndian)
    {
        if (bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(output.AsSpan(offset, 4), value);
        }
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(offset, 4), value);
        }
    }

    private static string Unquote(string value)
    {
        string trimmed = value.Trim();
        if (trimmed.Length < 2 || trimmed[0] != '"' || trimmed[^1] != '"')
        {
            return string.Empty;
        }

        string inner = trimmed[1..^1];
        StringBuilder builder = new(inner.Length);
        for (int i = 0; i < inner.Length; ++i)
        {
            char c = inner[i];
            if (c != '\\' || i + 1 >= inner.Length)
            {
                builder.Append(c);
                continue;
            }

            char next = inner[++i];
            builder.Append(next switch
            {
                'n' => '\n',
                't' => '\t',
                'r' => '\r',
                '"' => '"',
                '\\' => '\\',
                _ => next,
            });
        }

        return builder.ToString();
    }
}

using System.Buffers.Binary;
using System.IO.Compression;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// Reader of the Heroes 2 Data (H2D) file format, the equivalent of <c>fheroes2::H2DReader</c>
/// (fheroes2 <c>src/engine/h2d_file.h:38-92</c>, <c>h2d_file.cpp:47-102</c>) and of the
/// <c>readImageFromH2D</c> helper (h2d_file.cpp:178-219). The format stores zlib-compressed
/// blobs addressed by name; fheroes2 uses it for data files that are not part of the original
/// game (<c>files/data/resurrection.h2d</c>).
/// </summary>
public sealed class H2DReader
{
    private const int MinFileSize = 4 + 4 + 4 + 4 + 5 + 1;

    private static readonly byte[] MagicSequence = [(byte)'H', (byte)'2', (byte)'D', 3];

    /// <summary>Description of one entry: offset and compressed size inside the file.</summary>
    public readonly record struct EntryInfo(int Offset, int Size, string Info);

    private readonly Dictionary<string, EntryInfo> _entries = new(StringComparer.Ordinal);
    private byte[]? _data;
    private string? _path;

    /// <summary><c>H2DReader::open</c> (h2d_file.cpp:47-88): returns false when the file cannot be opened or is not an H2D file.</summary>
    public bool Open(string path)
    {
        _entries.Clear();
        _data = null;
        _path = path;

        byte[] data;
        try
        {
            data = File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        if (data.Length < MinFileSize)
        {
            return false;
        }

        if (data[0] != MagicSequence[0] || data[1] != MagicSequence[1] || data[2] != MagicSequence[2] || data[3] != MagicSequence[3])
        {
            return false;
        }

        int cursor = 4;
        uint fileCount = ReadLE32(data, ref cursor);
        if (fileCount == 0)
        {
            return false;
        }

        for (uint i = 0; i < fileCount; ++i)
        {
            if (cursor + 8 > data.Length)
            {
                return false;
            }

            uint offset = ReadLE32(data, ref cursor);
            uint size = ReadLE32(data, ref cursor);
            string name = ReadString(data, ref cursor);
            string extraInfo = ReadString(data, ref cursor);

            if (size == 0 || (long)offset + size > data.Length || name.Length == 0)
            {
                continue;
            }

            _entries.TryAdd(name, new EntryInfo((int)offset, (int)size, extraInfo));
        }

        _data = data;
        return true;
    }

    /// <summary><c>H2DReader::getFile</c> (h2d_file.cpp:90-101): the decompressed blob or an empty array.</summary>
    public byte[] GetFile(string fileName)
    {
        if (_data is null || !_entries.TryGetValue(fileName, out EntryInfo info))
        {
            return [];
        }

        ReadOnlySpan<byte> compressed = _data.AsSpan(info.Offset, info.Size);
        try
        {
            using MemoryStream input = new(compressed.ToArray());
            using ZLibStream zlib = new(input, CompressionMode.Decompress);
            using MemoryStream output = new();
            zlib.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    /// <summary><c>H2DReader::getAllFileNames</c> (h2d_file.cpp:103-112).</summary>
    public SortedSet<string> GetAllFileNames() => new(_entries.Keys, StringComparer.Ordinal);

    /// <summary>Path of the opened file (diagnostics).</summary>
    public string? Path => _path;

    /// <summary>
    /// <c>fheroes2::readImageFromH2D</c> (h2d_file.cpp:178-219): the sprite layout is
    /// <c>int32 width, int32 height, int32 x, int32 y, uint8 singleLayer, pixels[, transform]</c>.
    /// </summary>
    public bool ReadImage(string name, out Sprite image)
    {
        image = new Sprite(0, 0);
        const int imageInfoLength = 4 + 4 + 4 + 4 + 1;

        byte[] data = GetFile(name);
        if (data.Length < imageInfoLength + 1)
        {
            // Empty or invalid image.
            return false;
        }

        int cursor = 0;
        int width = (int)ReadLE32(data, ref cursor);
        int height = (int)ReadLE32(data, ref cursor);
        int x = (int)ReadLE32(data, ref cursor);
        int y = (int)ReadLE32(data, ref cursor);
        if (cursor >= data.Length)
        {
            return false;
        }

        bool isSingleLayer = data[cursor++] != 0;

        // h2d_file.cpp:195-199: size_t arithmetic; a mismatching size means an invalid image.
        long size = (long)width * height;
        if (size * (isSingleLayer ? 1 : 2) + imageInfoLength != data.Length)
        {
            return false;
        }

        Sprite result = new(0, 0);
        if (isSingleLayer)
        {
            result.DisableTransformLayer();
        }

        result.Resize(width, height);
        Array.Copy(data, imageInfoLength, result.Image.Pixels, 0, (int)size);
        if (!isSingleLayer && result.Transform is not null)
        {
            Array.Copy(data, imageInfoLength + (int)size, result.Transform, 0, (int)size);
        }

        result.SetPosition(x, y);
        image = result;
        return true;
    }

    private static uint ReadLE32(byte[] data, ref int cursor)
    {
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(cursor, 4));
        cursor += 4;
        return value;
    }

    private static string ReadString(byte[] data, ref int cursor)
    {
        if (cursor + 4 > data.Length)
        {
            cursor = data.Length;
            return string.Empty;
        }

        uint length = ReadLE32(data, ref cursor);
        if ((long)cursor + length > data.Length)
        {
            cursor = data.Length;
            return string.Empty;
        }

        string value = System.Text.Encoding.Latin1.GetString(data, cursor, (int)length);
        cursor += (int)length;
        return value;
    }
}

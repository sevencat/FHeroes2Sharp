using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

/// <summary>
/// Unit tests for <see cref="H2DReader"/> (h2d_file.cpp:47-219). A small H2D file is built in
/// memory with the same layout the reference H2DWriter::write produces (h2d_file.cpp:114-176):
/// 'H2D' + version 3, the file count, then per entry offset, size, name and extra info, followed
/// by the zlib compressed blobs.
/// </summary>
public sealed class H2DFileTests
{
    [Fact]
    public void ReadImage_SingleLayerImage_IsDecoded()
    {
        byte[] payload = BuildImageBlob(4, 3, 7, -2, singleLayer: true, pixels: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], transform: null);
        using MemoryStream stream = new();
        byte[] file = BuildH2D([("single.image", payload, "info")]);

        H2DReader reader = new();
        Assert.True(reader.Open(WriteTemp(file)));

        Assert.True(reader.ReadImage("single.image", out Sprite sprite));
        Assert.Equal(4, sprite.Width);
        Assert.Equal(3, sprite.Height);
        Assert.Equal(7, sprite.OffsetX);
        Assert.Equal(-2, sprite.OffsetY);
        Assert.True(sprite.IsSingleLayer);
        Assert.Null(sprite.Transform);
        Assert.Equal((byte)1, sprite.Image[0, 0]);
        Assert.Equal((byte)12, sprite.Image[3, 2]);
    }

    [Fact]
    public void ReadImage_TwoLayerImage_CopiesBothLayers()
    {
        byte[] pixels = [10, 20, 30, 40];
        byte[] transform = [0, 1, 2, 1];
        byte[] payload = BuildImageBlob(2, 2, 0, 0, singleLayer: false, pixels, transform);
        byte[] file = BuildH2D([("two.image", payload, "")]);

        H2DReader reader = new();
        Assert.True(reader.Open(WriteTemp(file)));

        Assert.True(reader.ReadImage("two.image", out Sprite sprite));
        Assert.False(sprite.IsSingleLayer);
        Assert.NotNull(sprite.Transform);
        Assert.Equal((byte)30, sprite.Image[0, 1]);
        Assert.Equal((byte)2, sprite.Transform![2]);
    }

    [Fact]
    public void ReadImage_MissingName_OrInvalidBlob_ReturnsFalse()
    {
        byte[] valid = BuildImageBlob(1, 1, 0, 0, true, [9], null);
        byte[] broken = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3]; // 16 bytes, no valid header
        byte[] file = BuildH2D([("ok.image", valid, ""), ("broken.image", broken, "")]);

        H2DReader reader = new();
        Assert.True(reader.Open(WriteTemp(file)));

        Assert.False(reader.ReadImage("missing.image", out Sprite missing));
        Assert.True(missing.Width == 0 && missing.Height == 0);
        Assert.False(reader.ReadImage("broken.image", out _));
    }

    [Fact]
    public void Open_RejectsWrongMagicAndEmptyFile()
    {
        H2DReader reader = new();

        string wrongMagic = WriteTemp([(byte)'H', (byte)'2', (byte)'D', 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        Assert.False(reader.Open(wrongMagic));

        string empty = WriteTemp([]);
        Assert.False(reader.Open(empty));

        Assert.False(reader.Open(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.h2d")));
    }

    [Fact]
    public void GetAllFileNames_ListsEveryValidEntry()
    {
        byte[] payload = BuildImageBlob(1, 1, 0, 0, true, [0], null);
        byte[] file = BuildH2D([("b.image", payload, ""), ("a.image", payload, "x"), ("c.image", payload, "")]);

        H2DReader reader = new();
        Assert.True(reader.Open(WriteTemp(file)));
        Assert.Equal(["a.image", "b.image", "c.image"], reader.GetAllFileNames());
        Assert.Equal(3, reader.GetAllFileNames().Count);
        Assert.NotEmpty(reader.GetFile("a.image"));
    }

    [Fact]
    public void RealH2DFile_ContainsTheOptionIcons()
    {
        string? path = FindRealH2D();
        if (path is null)
        {
            return;
        }

        H2DReader reader = new();
        Assert.True(reader.Open(path));
        SortedSet<string> names = reader.GetAllFileNames();
        Assert.Contains("hotkeys_option_icon.image", names);
        Assert.Contains("graphics_option_icon.image", names);
        Assert.Contains("monocle.image", names);
        Assert.True(reader.ReadImage("hotkeys_option_icon.image", out Sprite icon));
        Assert.True(icon.Width > 0 && icon.Height > 0);
    }

    [Fact]
    public void RealH2D_EveryEntryDecompressesAndTheHeaderMatchesTheFile()
    {
        // M3.1 acceptance: the H2D reader (h2d_file.cpp) reads the real resurrection.h2d:
        // the entry table is validated against the raw file (H2D version 3, LE32 offset and
        // size per entry, names and extra info read as length prefixed strings) and every
        // stored blob decompresses.
        string? path = FindRealH2D();
        if (path is null)
        {
            return;
        }

        byte[] file = File.ReadAllBytes(path);
        Assert.True(file.Length > 8);
        Assert.Equal((byte)'H', file[0]);
        Assert.Equal((byte)'2', file[1]);
        Assert.Equal((byte)'D', file[2]);
        Assert.Equal(3, file[3]);
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(4));
        Assert.True(count > 0);

        // Parse the raw entry table independently of H2DReader and collect the expected names.
        List<(string Name, uint Offset, uint Size)> rawEntries = [];
        int cursor = 8;
        for (uint i = 0; i < count && cursor + 8 <= file.Length; ++i)
        {
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor));
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor + 4));
            cursor += 8;
            string name = ReadRawString(file, ref cursor);
            string info = ReadRawString(file, ref cursor);
            if (size == 0 || offset + size > file.Length || name.Length == 0)
            {
                continue;
            }

            rawEntries.Add((name, offset, size));
            _ = info;
        }

        H2DReader reader = new();
        Assert.True(reader.Open(path));
        SortedSet<string> names = reader.GetAllFileNames();

        // h2d_file.cpp:84 try_emplace keeps the first entry of a duplicated name.
        HashSet<string> unique = [];
        foreach ((string name, _, _) in rawEntries)
        {
            unique.Add(name);
        }

        Assert.Equal(unique.Count, names.Count);
        foreach (string expected in unique)
        {
            Assert.Contains(expected, names);
        }

        // Every entry decompresses to the zlib blob stored at its offset (h2d_file.cpp:90-101).
        int checkedEntries = 0;
        foreach ((string name, uint offset, uint size) in rawEntries)
        {
            byte[] raw = file.AsSpan((int)offset, (int)size).ToArray();
            byte[] decompressed = reader.GetFile(name);
            byte[] expected = DecompressZlib(raw);
            if (decompressed.Length == 0)
            {
                Assert.Empty(expected);
            }
            else
            {
                Assert.Equal(expected, decompressed);
            }

            ++checkedEntries;
        }

        Assert.Equal(rawEntries.Count, checkedEntries);
    }

    private static string ReadRawString(byte[] file, ref int cursor)
    {
        if (cursor + 4 > file.Length)
        {
            cursor = file.Length;
            return string.Empty;
        }

        int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor));
        cursor += 4;
        if (length < 0 || cursor + length > file.Length)
        {
            cursor = file.Length;
            return string.Empty;
        }

        string value = Encoding.Latin1.GetString(file, cursor, length);
        cursor += length;
        return value;
    }

    private static byte[] DecompressZlib(byte[] data)
    {
        try
        {
            using MemoryStream input = new(data);
            using ZLibStream zlib = new(input, CompressionMode.Decompress);
            using MemoryStream output = new();
            zlib.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return [];
        }
    }

    private static string? FindRealH2D()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "files", "data", "resurrection.h2d");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static byte[] BuildImageBlob(int width, int height, int x, int y, bool singleLayer, byte[] pixels, byte[]? transform)
    {
        byte[] blob = new byte[(4 * 4) + 1 + pixels.Length + (singleLayer ? 0 : transform!.Length)];
        BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(0), width);
        BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(4), height);
        BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(8), x);
        BinaryPrimitives.WriteInt32LittleEndian(blob.AsSpan(12), y);
        blob[16] = singleLayer ? (byte)1 : (byte)0;
        pixels.CopyTo(blob, 17);
        if (!singleLayer)
        {
            transform!.CopyTo(blob, 17 + pixels.Length);
        }

        return blob;
    }

    private static byte[] BuildH2D((string Name, byte[] Payload, string Info)[] entries)
    {
        byte[][] compressed = new byte[entries.Length][];
        for (int i = 0; i < entries.Length; ++i)
        {
            using MemoryStream output = new();
            using (ZLibStream zlib = new(output, CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(entries[i].Payload);
            }

            compressed[i] = output.ToArray();
        }

        // Header size: 4 + 4 + count * (4 + 4 + 4 + name length + 4 + info length).
        int headerSize = 8;
        foreach ((string name, _, string info) in entries)
        {
            headerSize += 4 + 4 + 4 + name.Length + 4 + info.Length;
        }

        int totalSize = headerSize + compressed.Sum(c => c.Length);
        byte[] file = new byte[totalSize];
        file[0] = (byte)'H';
        file[1] = (byte)'2';
        file[2] = (byte)'D';
        file[3] = 3;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), (uint)entries.Length);

        int cursor = 8;
        int dataCursor = headerSize;
        for (int i = 0; i < entries.Length; ++i)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(cursor), (uint)dataCursor);
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(cursor + 4), (uint)compressed[i].Length);
            cursor += 8;
            cursor = WriteString(file, cursor, entries[i].Name);
            cursor = WriteString(file, cursor, entries[i].Info);
            compressed[i].CopyTo(file, dataCursor);
            dataCursor += compressed[i].Length;
        }

        return file;
    }

    private static int WriteString(byte[] buffer, int cursor, string value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(cursor), (uint)value.Length);
        Encoding.Latin1.GetBytes(value, buffer.AsSpan(cursor + 4, value.Length));
        return cursor + 4 + value.Length;
    }

    private static string WriteTemp(byte[] bytes)
    {
        string path = Path.Combine(Path.GetTempPath(), $"fh2-h2d-{Guid.NewGuid():N}.h2d");
        File.WriteAllBytes(path, bytes);
        return path;
    }
}

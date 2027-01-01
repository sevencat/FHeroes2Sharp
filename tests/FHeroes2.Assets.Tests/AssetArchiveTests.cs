using System.Buffers.Binary;
using System.Text;
using FHeroes2.Assets.Agg;

namespace FHeroes2.Assets.Tests;

public sealed class AssetArchiveTests
{
    [Fact]
    public void Open_ReadsSyntheticArchive()
    {
        byte[] archiveBytes = BuildArchive(("KB.PAL", [1, 2, 3]), ("HEROES.ICN", [9, 8, 7, 6, 5]));
        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive archive = AssetArchive.Open(path)!;

            Assert.Equal(2, archive.Count);
            Assert.Equal([1, 2, 3], archive.Read("KB.PAL"));
            Assert.Equal([9, 8, 7, 6, 5], archive.Read("HEROES.ICN"));
            Assert.Null(archive.TryRead("MISSING.ICN"));
            Assert.Empty(archive.Read("MISSING.ICN"));
            Assert.Equal(["HEROES.ICN", "KB.PAL"], archive.Entries.Select(entry => entry.Name));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_CorruptedHash_ReturnsNull()
    {
        byte[] archiveBytes = BuildArchive(("KB.PAL", [1, 2, 3]));

        // Flip the first byte of the stored 32 bit name hash.
        archiveBytes[2] ^= 0xFF;

        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive? archive = AssetArchive.Open(path);
            Assert.Null(archive);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_TruncatedFile_ReturnsNull()
    {
        string path = WriteTempArchive([0x10, 0x00]);

        try
        {
            using AssetArchive? archive = AssetArchive.Open(path);
            Assert.Null(archive);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_DuplicateNames_ReturnsNull()
    {
        // Two identical names: the reference counts the entries of its map and refuses the archive.
        byte[] archiveBytes = BuildArchive(("KB.PAL", [1]), ("KB.PAL", [2]));
        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive? archive = AssetArchive.Open(path);
            Assert.Null(archive);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_MissingFile_ReturnsNull()
    {
        Assert.Null(AssetArchive.Open(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.agg")));
    }

    [Fact]
    public void Read_ZeroSizeEntry_ReturnsEmpty()
    {
        byte[] archiveBytes = BuildArchive(("EMPTY.BIN", []), ("DATA.BIN", [7]));
        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive archive = AssetArchive.Open(path)!;

            Assert.Equal(2, archive.Count);
            Assert.Empty(archive.Read("EMPTY.BIN"));
            Assert.Equal([7], archive.Read("DATA.BIN"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Entries_KeepTheSortedOrderOfTheReferenceMap()
    {
        byte[] archiveBytes = BuildArchive(("Z.BIN", [1]), ("A.BIN", [2]), ("M.BIN", [3]));
        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive archive = AssetArchive.Open(path)!;

            // std::map<std::string, ..., std::less<>> enumerates lexicographically, not in file order.
            Assert.Equal(["A.BIN", "M.BIN", "Z.BIN"], archive.Entries.Select(entry => entry.Name));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_RefusesATooSmallFileForItsEntryCount()
    {
        // The reference rejects an archive when count * (12 + 15) >= file size, so a 27 byte file
        // announcing one entry is refused.
        byte[] archiveBytes = new byte[27];
        BinaryPrimitives.WriteUInt16LittleEndian(archiveBytes, 1);

        string path = WriteTempArchive(archiveBytes);

        try
        {
            using AssetArchive? archive = AssetArchive.Open(path);
            Assert.Null(archive);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Open_RealArchive_Heroes2Agg()
    {
        string? path = GameData.FindArchive("Heroes2.agg");
        if (path is null)
        {
            return;
        }

        using AssetArchive archive = AssetArchive.Open(path)!;

        Assert.Equal(1434, archive.Count);

        byte[] palette = archive.Read("KB.PAL");
        Assert.Equal(768, palette.Length);
        Assert.True(palette.Max(b => b) <= 63);

        // A 640x480 single sprite.
        byte[] heroes = archive.Read("HEROES.ICN");
        Assert.Equal(288082, heroes.Length);
    }

    [Fact]
    public void Open_RealArchive_Heroes2xAgg()
    {
        string? path = GameData.FindArchive("Heroes2x.agg");
        if (path is null)
        {
            return;
        }

        using AssetArchive archive = AssetArchive.Open(path)!;

        Assert.Equal(52, archive.Count);
    }

    /// <summary>Builds a minimal but valid AGG container using the documented layout.</summary>
    private static byte[] BuildArchive(params (string Name, byte[] Data)[] entries)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);

        writer.Write((ushort)entries.Length);

        uint offset = (uint)(2 + (entries.Length * 12));
        foreach ((string name, byte[] data) in entries)
        {
            writer.Write(AggFileNameHash.Compute(name));
            writer.Write(offset);
            writer.Write((uint)data.Length);
            offset += (uint)data.Length;
        }

        foreach ((string _, byte[] data) in entries)
        {
            writer.Write(data);
        }

        foreach ((string name, byte[] _) in entries)
        {
            byte[] field = new byte[AssetArchive.MaxFileNameSize];
            Encoding.ASCII.GetBytes(name, field.AsSpan(0, Math.Min(name.Length, field.Length)));
            writer.Write(field);
        }

        writer.Flush();
        return stream.ToArray();
    }

    private static string WriteTempArchive(byte[] content)
    {
        string path = Path.Combine(Path.GetTempPath(), $"fheroes2-test-{Guid.NewGuid():N}.agg");
        File.WriteAllBytes(path, content);
        return path;
    }
}

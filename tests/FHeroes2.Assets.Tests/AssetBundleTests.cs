using System.Buffers.Binary;
using System.Text;
using FHeroes2.Assets.Agg;

namespace FHeroes2.Assets.Tests;

[Collection("GameDataEnvironment")]
public sealed class AssetBundleTests
{
    /// <summary>Writes a tiny valid archive named <paramref name="name"/> into <paramref name="directory"/>.</summary>
    private static string WriteArchive(string directory, string name, params (string EntryName, byte[] Data)[] entries)
    {
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, name);
        File.WriteAllBytes(path, BuildArchive(entries));
        return path;
    }

    private static byte[] BuildArchive((string EntryName, byte[] Data)[] entries)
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

    /// <summary>Points FHEROES2_DATA at <paramref name="directory"/> for the duration of a test.</summary>
    private static IDisposable WithDataDirectory(string directory)
    {
        string? previous = Environment.GetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable);
        Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, directory);
        return new EnvironmentRestorer(previous);
    }

    private sealed class EnvironmentRestorer : IDisposable
    {
        private readonly string? _previous;

        public EnvironmentRestorer(string? previous) => _previous = previous;

        public void Dispose() => Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, _previous);
    }

    private static string CreateTempRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"fh2-bundle-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public void Open_UsesTheExpansionArchiveFirstAndTheBaseAsFallback()
    {
        string root = CreateTempRoot();

        try
        {
            WriteArchive(Path.Combine(root, "data"), "heroes2.agg", ("SHARED.BIN", [1, 2, 3]), ("BASE.BIN", [9]));
            WriteArchive(Path.Combine(root, "data"), "heroes2x.agg", ("SHARED.BIN", [7, 7, 7]), ("EXPANSION.BIN", [4, 4]));

            using (WithDataDirectory(root))
            using (AssetBundle? bundle = AssetBundle.Open())
            {
                Assert.NotNull(bundle);
                Assert.True(bundle!.HasExpansion);
                Assert.Equal(2, bundle.ExpansionEntryCount);

                // agg.cpp:45-50: the expansion entry shadows the base entry of the same name.
                Assert.Equal([7, 7, 7], bundle.GetDataFromAggFile("SHARED.BIN"));

                // agg.cpp:51: the base archive is the fallback when the expansion has no such entry.
                Assert.Equal([9], bundle.GetDataFromAggFile("BASE.BIN"));

                // The missing name yields an empty payload, like the reference.
                Assert.Empty(bundle.GetDataFromAggFile("MISSING.BIN"));

                // ignoreExpansion skips the expansion archive (agg.cpp:45).
                Assert.Equal([1, 2, 3], bundle.GetDataFromAggFile("SHARED.BIN", ignoreExpansion: true));
                Assert.Equal([9], bundle.GetDataFromAggFile("BASE.BIN", ignoreExpansion: true));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_WithoutExpansionArchive_ReportsNoPriceOfLoyalty()
    {
        string root = CreateTempRoot();

        try
        {
            WriteArchive(Path.Combine(root, "data"), "heroes2.agg", ("BASE.BIN", [9]));

            using (WithDataDirectory(root))
            using (AssetBundle? bundle = AssetBundle.Open())
            {
                Assert.NotNull(bundle);
                Assert.False(bundle!.HasExpansion);
                Assert.False(bundle.IsPoLResourceFilePresent());
                Assert.Null(bundle.ExpansionArchivePath);
                Assert.Equal([9], bundle.GetDataFromAggFile("BASE.BIN"));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_MatchesTheArchiveNamesCaseInsensitively()
    {
        string root = CreateTempRoot();

        try
        {
            // The reference compares the lower-cased path (agg.cpp:79-84), so the real archive
            // files named Heroes2.agg / Heroes2x.agg must be found.
            WriteArchive(Path.Combine(root, "data"), "Heroes2.agg", ("A.BIN", [1]));
            WriteArchive(Path.Combine(root, "data"), "Heroes2x.agg", ("B.BIN", [2]));

            using (WithDataDirectory(root))
            using (AssetBundle? bundle = AssetBundle.Open())
            {
                Assert.NotNull(bundle);
                Assert.True(bundle!.HasExpansion);
                Assert.Equal([1], bundle.GetDataFromAggFile("A.BIN"));
                Assert.Equal([2], bundle.GetDataFromAggFile("B.BIN"));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_ReturnsNullWhenNoArchiveIsPresent()
    {
        string root = CreateTempRoot();

        try
        {
            Directory.CreateDirectory(Path.Combine(root, "data"));

            using (WithDataDirectory(root))
            {
                Assert.Null(AssetBundle.Open());
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_ReturnsNullWhenTheBaseArchiveIsCorrupt()
    {
        string root = CreateTempRoot();

        try
        {
            string directory = Path.Combine(root, "data");
            Directory.CreateDirectory(directory);

            // A file with the right name but an invalid header: open() must fail.
            File.WriteAllBytes(Path.Combine(directory, "heroes2.agg"), [0x01, 0x00, 0x02, 0x03]);

            using (WithDataDirectory(root))
            {
                Assert.Null(AssetBundle.Open());
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_CorruptExpansionIsTreatedAsMissing()
    {
        string root = CreateTempRoot();

        try
        {
            string directory = Path.Combine(root, "data");
            WriteArchive(directory, "heroes2.agg", ("BASE.BIN", [9]));
            File.WriteAllBytes(Path.Combine(directory, "heroes2x.agg"), [0x01, 0x00, 0x02, 0x03]);

            using (WithDataDirectory(root))
            using (AssetBundle? bundle = AssetBundle.Open())
            {
                Assert.NotNull(bundle);
                Assert.False(bundle!.HasExpansion);
                Assert.Equal([9], bundle.GetDataFromAggFile("BASE.BIN"));
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Open_RealArchives_FromTheReferenceBuild()
    {
        string? archive = GameData.FindArchive("Heroes2.agg");
        if (archive is null)
        {
            return;
        }

        string dataDirectory = Path.GetDirectoryName(Path.GetDirectoryName(archive)!)!;
        using (WithDataDirectory(dataDirectory))
        using (AssetBundle? bundle = AssetBundle.Open())
        {
            Assert.NotNull(bundle);
            Assert.True(bundle!.HasExpansion);
            Assert.Equal(1434, bundle.BaseEntryCount);
            Assert.Equal(52, bundle.ExpansionEntryCount);

            // KB.PAL lives only in the base archive and is 768 bytes.
            Assert.Equal(768, bundle.GetDataFromAggFile("KB.PAL").Length);

            // GROUND32.TIL lives only in the base archive, 432 tiles of 32x32.
            Assert.Equal(442374, bundle.GetDataFromAggFile("GROUND32.TIL").Length);

            // HEROES.ICN exists in both archives with different payloads: the expansion copy
            // (287946 bytes) must shadow the base copy (288082 bytes), agg.cpp:45-50.
            Assert.Equal(287946, bundle.GetDataFromAggFile("HEROES.ICN").Length);
            Assert.Equal(288082, bundle.GetDataFromAggFile("HEROES.ICN", ignoreExpansion: true).Length);

            // A Price of Loyalty resource (PORT0060.ICN) exists only in the expansion archive:
            // it must come from there, and it must be gone when the expansion is ignored.
            byte[] fromExpansion = bundle.GetDataFromAggFile("PORT0060.ICN");
            Assert.NotEmpty(fromExpansion);
            Assert.Empty(bundle.GetDataFromAggFile("PORT0060.ICN", ignoreExpansion: true));
        }
    }
}

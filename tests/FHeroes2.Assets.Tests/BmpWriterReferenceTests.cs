using FHeroes2.Assets.Cursor;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Tests;

/// <summary>
/// Byte for byte comparison of the BMP files written by <see cref="BmpWriter"/> with the files
/// written by <c>fheroes2::Save</c> (SDL_SaveBMP) through the reference exporter.
/// </summary>
public sealed class BmpWriterReferenceTests
{
    private static byte[]? ReadArchiveEntry(string entryName)
    {
        string? archive = GameData.FindArchive("Heroes2.agg");
        if (archive is null)
        {
            return null;
        }

        using Agg.AssetArchive? agg = Agg.AssetArchive.Open(archive);
        return agg?.TryRead(entryName);
    }

    private static Palette LoadGamePalette()
    {
        byte[]? palette = ReadArchiveEntry("KB.PAL");
        if (palette is null || palette.Length != Palette.RawPaletteSize)
        {
            throw new InvalidDataException("KB.PAL is missing from the archive.");
        }

        return Palette.FromGamePalette(palette);
    }

    [Fact]
    public void EncodeSprite_MatchesTheReferenceExporterCursorFile()
    {
        byte[]? data = ReadArchiveEntry("ADVMBW01.BMP");
        string? archive = GameData.FindArchive("Heroes2.agg");
        string? reference = ReferenceExporter.Find();
        if (data is null || archive is null || reference is null)
        {
            return;
        }

        Sprite? cursor = MonoCursorFile.TryDecode(data);
        Assert.NotNull(cursor);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-bmpw-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!ReferenceExporter.Run(reference, ["cursor", archive, "ADVMBW01.BMP", outputDirectory, "23"]))
            {
                return;
            }

            byte[] expected = File.ReadAllBytes(Path.Combine(outputDirectory, "ADVMBW01.bmp"));
            byte[] actual = BmpWriter.EncodeSprite(cursor!, LoadGamePalette(), background: 23);

            Assert.Equal(expected.Length, actual.Length);
            Assert.True(expected.AsSpan().SequenceEqual(actual));
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void EncodeIndexed_MatchesTheReferenceExporterEffectFile()
    {
        string? archive = GameData.FindArchive("Heroes2.agg");
        string? reference = ReferenceExporter.Find();
        if (archive is null || reference is null)
        {
            return;
        }

        // A single tile decoded to a plain PixelBuffer.
        byte[]? til = ReadArchiveEntry("GROUND32.TIL");
        if (til is null)
        {
            return;
        }

        FHeroes2.Assets.Til.TilFile? tiles = FHeroes2.Assets.Til.TilFile.TryParse(til);
        Assert.NotNull(tiles);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-bmpw-til-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!ReferenceExporter.Run(reference, ["til", archive, "GROUND32.TIL", outputDirectory]))
            {
                return;
            }

            // fheroes2::Save( tile, path ) saves the image layer as it is.
            byte[] expected = File.ReadAllBytes(Path.Combine(outputDirectory, "GROUND32_000.bmp"));
            byte[] actual = BmpWriter.EncodeIndexed(tiles!.Images[0].Image, LoadGamePalette());

            Assert.Equal(expected.Length, actual.Length);
            Assert.True(expected.AsSpan().SequenceEqual(actual));
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }
}

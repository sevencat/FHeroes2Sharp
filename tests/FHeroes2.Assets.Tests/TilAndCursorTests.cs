using FHeroes2.Assets.Cursor;
using FHeroes2.Assets.Til;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Tests;

public sealed class TilAndCursorTests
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

    /// <summary>Reads an 8 bit indexed BMP written by fheroes2::Save (SDL_SaveBMP).</summary>
    private static byte[] ReadIndexedBmp(byte[] bmp, out int width, out int height)
    {
        width = BitConverter.ToInt32(bmp, 18);
        height = BitConverter.ToInt32(bmp, 22);
        int bitsPerPixel = BitConverter.ToUInt16(bmp, 28);
        Assert.Equal(8, bitsPerPixel);

        int pixelOffset = BitConverter.ToInt32(bmp, 10);
        int rowSize = (((width * bitsPerPixel) + 31) / 32) * 4;

        // SDL_SaveBMP writes bottom-up rows; flip them so the result is top-down like the decoder.
        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            int bmpRow = height - 1 - y;
            Buffer.BlockCopy(bmp, pixelOffset + (bmpRow * rowSize), pixels, y * width, width);
        }

        return pixels;
    }

    [Fact]
    public void Ground32Til_HasTheExpectedGridAndEveryTileMatchesTheReferenceExporter()
    {
        byte[]? data = ReadArchiveEntry("GROUND32.TIL");
        if (data is null)
        {
            return;
        }

        TilFile? til = TilFile.TryParse(data);
        Assert.NotNull(til);
        Assert.Equal(432, til!.Count);
        Assert.Equal(32, til.Width);
        Assert.Equal(32, til.Height);
        Assert.All(til.Images, tile => Assert.True(tile.IsSingleLayer));

        string? reference = ReferenceExporter.Find();
        if (reference is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-til-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!ReferenceExporter.Run(reference, ["til", GameData.FindArchive("Heroes2.agg")!, "GROUND32.TIL", outputDirectory]))
            {
                return;
            }

            // All 432 tiles must match pixel for pixel.
            Assert.Equal(432, Directory.GetFiles(outputDirectory, "GROUND32_*.bmp").Length);

            for (int index = 0; index < til.Count; ++index)
            {
                byte[] bmp = File.ReadAllBytes(Path.Combine(outputDirectory, $"GROUND32_{index:D3}.bmp"));
                byte[] referencePixels = ReadIndexedBmp(bmp, out int width, out int height);
                Assert.Equal(32, width);
                Assert.Equal(32, height);

                byte[] actual = til.Images[index].Image.Pixels;
                Assert.Equal(referencePixels, actual);
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void StonTil_HasTheExpectedGrid()
    {
        byte[]? data = ReadArchiveEntry("STON.TIL");
        if (data is null)
        {
            return;
        }

        TilFile? til = TilFile.TryParse(data);
        Assert.NotNull(til);
        Assert.Equal(36, til!.Count);
        Assert.Equal(32, til.Width);
        Assert.Equal(32, til.Height);
    }

    [Fact]
    public void TryParse_InvalidHeaders_ReturnNull()
    {
        // game_assets.cpp:5842-5845: count/width/height must be positive and the grid must match the size.
        Assert.Null(TilFile.TryParse([]));
        Assert.Null(TilFile.TryParse(new byte[5]));

        // count = 0, width = 1, height = 1, no pixels.
        Assert.Null(TilFile.TryParse([0, 0, 1, 0, 1, 0]));

        // count = 1, width = 32, height = 32 but a wrong body size.
        byte[] wrongSize = new byte[6 + (32 * 32)];
        wrongSize[0] = 1;
        wrongSize[2] = 32;
        wrongSize[4] = 32;
        Assert.NotNull(TilFile.TryParse(wrongSize));
        Assert.Null(TilFile.TryParse(wrongSize[..(wrongSize.Length - 1)]));
    }

    [Fact]
    public void AdventureMapCursor_DecodesAndMatchesTheReferenceExporter()
    {
        byte[]? data = ReadArchiveEntry("ADVMBW01.BMP");
        if (data is null)
        {
            return;
        }

        Sprite? cursor = MonoCursorFile.TryDecode(data);
        Assert.NotNull(cursor);
        Assert.Equal(32, cursor!.Width);
        Assert.Equal(32, cursor.Height);
        Assert.True(cursor.HasTransformLayer);

        string? reference = ReferenceExporter.Find();
        if (reference is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-cursor-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            // fh2_reference cursor writes fheroes2::Save( cursor, path, background = 23 ), which
            // composites the sprite over palette index 23: a transform 0 pixel copies the image
            // layer, transform 1 leaves the background visible (image_tool.cpp:140-153).
            if (!ReferenceExporter.Run(reference, ["cursor", GameData.FindArchive("Heroes2.agg")!, "ADVMBW01.BMP", outputDirectory, "23"]))
            {
                return;
            }

            byte[] bmp = File.ReadAllBytes(Path.Combine(outputDirectory, "ADVMBW01.bmp"));
            byte[] referencePixels = ReadIndexedBmp(bmp, out int width, out int height);
            Assert.Equal(32, width);
            Assert.Equal(32, height);

            byte[] pixels = cursor.Image.Pixels;
            byte[] transform = cursor.Transform!;
            int mismatches = 0;
            for (int index = 0; index < pixels.Length; ++index)
            {
                byte expected = transform[index] == 0 ? pixels[index] : (byte)23;
                if (expected != referencePixels[index])
                {
                    ++mismatches;
                }
            }

            Assert.Equal(0, mismatches);
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void MonoCursorFile_DecodesTheThreePixelCodes()
    {
        // 2x2 header: black color 5, skipped byte 0, width 2, height 2.
        // Pixels: 1 (white), 2 (black), 0 (transparent), 3 (transparent).
        byte[] data = [5, 0, 2, 0, 2, 0, 1, 2, 0, 3];

        Sprite? cursor = MonoCursorFile.TryDecode(data);
        Assert.NotNull(cursor);

        Assert.Equal(MonoCursorFile.WhiteColor, cursor!.Image.Pixels[0]);
        Assert.Equal(5, cursor.Image.Pixels[1]);
        Assert.Equal(0, cursor.Image.Pixels[2]);
        Assert.Equal(0, cursor.Image.Pixels[3]);

        Assert.Equal(0, cursor.Transform![0]);
        Assert.Equal(0, cursor.Transform![1]);
        Assert.Equal(1, cursor.Transform![2]);
        Assert.Equal(1, cursor.Transform![3]);
    }

    [Fact]
    public void MonoCursorFile_RejectsInvalidEntries()
    {
        // image_tool.cpp:441-455: shorter than the header or a size mismatch.
        Assert.Null(MonoCursorFile.TryDecode([1, 2, 3]));
        Assert.Null(MonoCursorFile.TryDecode([0, 0, 2, 0, 2, 0, 1, 2, 0])); // 3 pixels instead of 4
    }
}

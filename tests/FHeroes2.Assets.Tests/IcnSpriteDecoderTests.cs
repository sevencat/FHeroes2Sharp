using System.Diagnostics;
using System.Security.Cryptography;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Tests;

/// <summary>
/// Tests for the ICN sprite decoder. The integration tests compare the decoded pixels with the
/// output of the C++ reference exporter (tools/reference/fh2_reference.cpp) when it is built.
/// </summary>
public sealed class IcnSpriteDecoderTests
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

    [Fact]
    public void Decode_HeroesIcn_MatchesTheReferenceExporter()
    {
        byte[]? data = ReadArchiveEntry("HEROES.ICN");
        if (data is null)
        {
            return;
        }

        IcnSpriteFile? icn = IcnSpriteFile.TryParse(data);
        Assert.NotNull(icn);

        // HEROES.ICN is a single, fully opaque, screen sized sprite.
        Assert.Equal(1, icn!.Count);
        Assert.Equal(640, icn.Headers[0].Width);
        Assert.Equal(480, icn.Headers[0].Height);
        Assert.False(icn.Sprites[0].HasTransformLayer);

        string? reference = ReferenceExporter.Find();
        if (reference is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-icn-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!ReferenceExporter.Run(reference, ["icn", GameData.FindArchive("Heroes2.agg")!, "HEROES.ICN", outputDirectory]))
            {
                return;
            }

            byte[] bmp = File.ReadAllBytes(Path.Combine(outputDirectory, "HEROES_000.bmp"));
            byte[] referencePixels = ReadIndexedBmp(bmp, 640, 480);

            // A single layer sprite is saved as it is (fheroes2::Save( image, path )), so the BMP
            // pixels are the image layer in bottom-up row order.
            PixelBuffer image = icn.Sprites[0].Image;
            int mismatches = 0;
            for (int y = 0; y < 480; ++y)
            {
                int bmpRow = 479 - y;
                for (int x = 0; x < 640; ++x)
                {
                    if (image[x, y] != referencePixels[(bmpRow * 640) + x])
                    {
                        ++mismatches;
                    }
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
    public void Decode_AdvmcoIcn_MatchesTheReferenceExporterGeometry()
    {
        byte[]? data = ReadArchiveEntry("ADVMCO.ICN");
        string? reference = ReferenceExporter.Find();
        if (data is null || reference is null)
        {
            return;
        }

        IcnSpriteFile? icn = IcnSpriteFile.TryParse(data);
        Assert.NotNull(icn);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-icn-advmco-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            // The exporter prints one tab separated line per sprite:
            // index, WxH, X,Y, mono|color, single|transform, path (six tab separated fields).
            List<string> lines = ReferenceExporter.Capture(
                reference,
                ["icn", GameData.FindArchive("Heroes2.agg")!, "ADVMCO.ICN", outputDirectory]);
            List<string> spriteLines = lines.Where(line => line.Contains('\t')).ToList();
            Assert.Equal(icn!.Count, spriteLines.Count);

            foreach (string line in spriteLines)
            {
                string[] fields = line.Split('\t');
                int index = int.Parse(fields[0]);
                string[] size = fields[1].Split('x');
                IcnHeader header = icn.Headers[index];
                Sprite sprite = icn.Sprites[index];

                Assert.Equal(int.Parse(size[0]), header.Width);
                Assert.Equal(int.Parse(size[1]), header.Height);
                Assert.Equal(header.IsMonochromatic ? "mono" : "color", fields[3]);
                Assert.Equal(sprite.HasTransformLayer ? "transform" : "single", fields[4]);
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void Decode_TilAndSprites_ProduceTheSameDimensionsAsTheHeader()
    {
        byte[]? data = ReadArchiveEntry("ADVMCO.ICN");
        if (data is null)
        {
            return;
        }

        IcnSpriteFile? icn = IcnSpriteFile.TryParse(data);
        Assert.NotNull(icn);
        Assert.True(icn!.Count > 0);

        for (int index = 0; index < icn.Count; ++index)
        {
            IcnHeader header = icn.Headers[index];
            Sprite sprite = icn.Sprites[index];
            Assert.Equal(header.Width, sprite.Width);
            Assert.Equal(header.Height, sprite.Height);
            Assert.Equal(header.OffsetX, sprite.OffsetX);
            Assert.Equal(header.OffsetY, sprite.OffsetY);
        }
    }

    [Fact]
    public void TryParse_EmptyBody_ReturnsNull()
    {
        // game_assets.cpp:683-691: an empty body or a zero count/blockSize is not a valid entry.
        Assert.Null(IcnSpriteFile.TryParse([]));
        Assert.Null(IcnSpriteFile.TryParse([0, 0, 0, 0, 0, 0]));
    }

    [Fact]
    public void TryParse_ZeroCountOrBlockSize_ReturnsNull()
    {
        byte[] zeroCount = new byte[6 + 13];
        // count = 0, blockSize = 1
        zeroCount[2] = 1;
        Assert.Null(IcnSpriteFile.TryParse(zeroCount));

        byte[] zeroBlock = new byte[6 + 13];
        // count = 1, blockSize = 0
        zeroBlock[0] = 1;
        Assert.Null(IcnSpriteFile.TryParse(zeroBlock));
    }

    [Fact]
    public void Read_Header_DecodesLittleEndianFields()
    {
        // IcnHeader: offsetX, offsetY (int16), width, height (uint16), animationFrames (uint8),
        // offsetData (uint32), agg_file.cpp:105-114.
        byte[] data =
        [
            0xFE, 0xFF, // offsetX = -2
            0x05, 0x00, // offsetY = 5
            0x40, 0x01, // width = 320
            0xC8, 0x00, // height = 200
            0x20,       // animationFrames = 0x20 (mono)
            0x78, 0x56, 0x34, 0x12, // offsetData = 0x12345678
        ];

        IcnHeader header = IcnHeader.Read(data, 0);

        Assert.Equal(-2, header.OffsetX);
        Assert.Equal(5, header.OffsetY);
        Assert.Equal(320, header.Width);
        Assert.Equal(200, header.Height);
        Assert.Equal(0x20, header.AnimationFrames);
        Assert.Equal(0x12345678u, header.OffsetData);
        Assert.True(header.IsMonochromatic);
    }

    [Fact]
    public void Decode_ColorStream_HandlesLiteralRunAndTransparentRun()
    {
        // 4x2 sprite: row 0 has 2 literal pixels then a transparent run of 2, row 1 all zero.
        byte[] stream =
        [
            0x02, 0x05, 0x09, // 2 literal pixels: 5, 9
            0x82,             // 0x81..0xBF: skip 2 transparent pixels (2 + 0x80)
            0x00,             // end of row 0
            0x00,             // end of row 1 (all transparent)
            0x80,             // end of image
        ];

        IcnHeader header = new(0, 0, 4, 2, 0, 0);
        Sprite sprite = IcnSpriteDecoder.Decode(stream, 0, stream.Length, header);

        Assert.True(sprite.HasTransformLayer);
        Assert.Equal(5, sprite.Image[0, 0]);
        Assert.Equal(9, sprite.Image[1, 0]);
        Assert.Equal(0, sprite.Image[2, 0]);

        // Black pixels got transform 0, the transparent ones keep the reset value 1.
        Assert.Equal(0, sprite.Transform![0]);
        Assert.Equal(0, sprite.Transform![1]);
        Assert.Equal(1, sprite.Transform![2]);
    }

    [Fact]
    public void Decode_MonochromaticStream_WritesOnlyTheTransformLayer()
    {
        // 4x1 monochromatic sprite (animationFrames bit 0x20): 2 black pixels and 2 transparent.
        byte[] stream =
        [
            0x02, // 2 black pixels
            0x82, // 2 transparent pixels
            0x00, // end of row
            0x80, // end of image
        ];

        IcnHeader header = new(0, 0, 4, 1, 0x20, 0);
        Sprite sprite = IcnSpriteDecoder.Decode(stream, 0, stream.Length, header);

        Assert.True(sprite.HasTransformLayer);

        // image layer stays zeroed (image_tool.cpp:289-295).
        Assert.All(sprite.Image.Pixels, value => Assert.Equal(0, value));

        // transform: first two pixels are 0 (black), the rest stay 1 (transparent).
        Assert.Equal(0, sprite.Transform![0]);
        Assert.Equal(0, sprite.Transform![1]);
        Assert.Equal(1, sprite.Transform![2]);
        Assert.Equal(1, sprite.Transform![3]);
    }

    [Fact]
    public void Decode_RunLengthEncodedColor_RepeatsThePixel()
    {
        // 0xC1: next byte is the count, then the color (image_tool.cpp:404-411).
        byte[] stream =
        [
            0x03,             // 3 literals
            0x01, 0x02, 0x03,
            0xC1, 0x02, 0x0A, // 2 pixels of color 0x0A
            0x00,
            0x80,
        ];

        IcnHeader header = new(0, 0, 5, 1, 0, 0);
        Sprite sprite = IcnSpriteDecoder.Decode(stream, 0, stream.Length, header);

        Assert.Equal(1, sprite.Image[0, 0]);
        Assert.Equal(2, sprite.Image[1, 0]);
        Assert.Equal(3, sprite.Image[2, 0]);
        Assert.Equal(0x0A, sprite.Image[3, 0]);
        Assert.Equal(0x0A, sprite.Image[4, 0]);
    }

    [Fact]
    public void Decode_TransformSegment_SetsTheTransformLayer()
    {
        // 0xC0: transform layer segment, count from the low 2 bits, type from bits 2..5 + 2.
        byte[] stream =
        [
            0x01, 0x07, // 1 literal pixel (image 7)
            0xC0, 0x45, // transform: count = 1 (0x45 & 3), type = ((0x45 & 0x3C) >> 2) + 2 = 3
            0x00,       // end of row
            0x80,       // end of image
        ];

        IcnHeader header = new(0, 0, 2, 1, 0, 0);
        Sprite sprite = IcnSpriteDecoder.Decode(stream, 0, stream.Length, header);

        Assert.True(sprite.HasTransformLayer);
        Assert.Equal(0, sprite.Transform![0]);
        Assert.Equal(3, sprite.Transform![1]);
    }

    [Fact]
    public void Decode_NoTransformBytes_DisablesTheTransformLayer()
    {
        // A fully literal sprite never touches the transform layer: the decoder drops it at the
        // end (image_tool.cpp:418-420). The 0x80 check at image_tool.cpp:354-356 only keeps the
        // layer when the last row ended exactly at its right edge, so no trailing 0x00 is sent.
        byte[] stream =
        [
            0x04, 0x01, 0x02, 0x03, 0x04, // 4 literal pixels, posX == width
            0x80,                         // end of image
        ];

        IcnHeader header = new(0, 0, 4, 1, 0, 0);
        Sprite sprite = IcnSpriteDecoder.Decode(stream, 0, stream.Length, header);

        Assert.False(sprite.HasTransformLayer);
        Assert.Null(sprite.Transform);
    }

    private static byte[] ReadIndexedBmp(byte[] bmp, int width, int height)
    {
        // 8 bit indexed BMP: 14 byte file header, 40 byte info header, 1024 byte palette,
        // bottom-up rows, each row padded to 4 bytes.
        const int pixelOffset = 14 + 40 + 1024;
        int rowSize = ((width * 8) + 31) / 32 * 4;
        Assert.Equal(pixelOffset + (rowSize * height), bmp.Length);

        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            Buffer.BlockCopy(bmp, pixelOffset + (y * rowSize), pixels, y * width, width);
        }

        return pixels;
    }
}

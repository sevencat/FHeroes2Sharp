using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

/// <summary>
/// M4.3a tests for <c>fheroes2::AlphaBlit</c> (image.cpp:961-1105) and
/// <c>fheroes2::DivideImageBySquares</c> (image.cpp:2127-2180).
/// </summary>
[Collection("GamePalette")]
public sealed class AlphaBlitTests
{
    private static void SetSyntheticPalette()
    {
        // A synthetic 6 bit palette: entry i has (r,g,b) = (i, i ^ 63, (i * 3) & 63).
        byte[] rawPalette = new byte[768];
        for (int i = 0; i < 256; ++i)
        {
            rawPalette[(i * 3) + 0] = (byte)(i & 63);
            rawPalette[(i * 3) + 1] = (byte)((i ^ 63) & 63);
            rawPalette[(i * 3) + 2] = (byte)((i * 3) & 63);
        }

        ImageOps.SetRgbGamePalette(rawPalette);
    }

    [Fact]
    public void AlphaBlit_ZeroAlpha_IsNoOp()
    {
        SetSyntheticPalette();

        Sprite input = new(2, 1);
        input.DisableTransformLayer();
        input.Image[0, 0] = 10;
        input.Image[1, 0] = 11;

        Sprite output = new(2, 1);
        output.DisableTransformLayer();
        output.Image[0, 0] = 20;
        output.Image[1, 0] = 21;

        ImageOps.AlphaBlit(input, output, 0);

        Assert.Equal((byte)20, output.Image[0, 0]);
        Assert.Equal((byte)21, output.Image[1, 0]);
    }

    [Fact]
    public void AlphaBlit_FullAlpha_MatchesBlit()
    {
        SetSyntheticPalette();

        Sprite input = new(3, 2);
        input.Image[0, 0] = 1;
        input.Image[1, 0] = 2;
        input.Image[2, 0] = 3;
        input.Image[0, 1] = 4;
        input.Image[1, 1] = 5;
        input.Image[2, 1] = 6;
        input.Transform![0] = 0;
        input.Transform[1] = 1;
        input.Transform[2] = 2;
        input.Transform[3] = 0;
        input.Transform[4] = 3;
        input.Transform[5] = 0;

        Sprite expected = new(4, 3);
        Sprite actual = new(4, 3);

        // image.cpp:981-985: alpha 255 calls Blit() with the given flip flag.
        ImageOps.Blit(input, 0, 0, expected, 1, 1, 3, 2, true);
        ImageOps.AlphaBlit(input, 0, 0, actual, 1, 1, 3, 2, 255, true);

        Assert.Equal(expected.Image.Pixels, actual.Image.Pixels);
        Assert.Equal(expected.Transform, actual.Transform);
    }

    [Fact]
    public void AlphaBlit_SingleLayer_BlendsWithGamePalette()
    {
        SetSyntheticPalette();

        // Entry 10 has r = 10; entry 20 has r = 20 * 3? Use a controlled palette so the expected
        // blend is exactly known.
        byte[] palette = new byte[768];
        palette[(10 * 3) + 0] = 60;
        palette[(10 * 3) + 1] = 30;
        palette[(10 * 3) + 2] = 0;
        palette[(20 * 3) + 0] = 0;
        palette[(20 * 3) + 1] = 0;
        palette[(20 * 3) + 2] = 60;
        ImageOps.SetRgbGamePalette(palette);

        Sprite input = new(1, 1);
        input.DisableTransformLayer();
        input.Image[0, 0] = 10;

        Sprite output = new(1, 1);
        output.DisableTransformLayer();
        output.Image[0, 0] = 20;

        ImageOps.AlphaBlit(input, output, 128);

        // image.cpp:1010-1016: red = 60*128 + 0*127 = 7680 -> 30; green = 30*128 = 3840 -> 15;
        // blue = 0*128 + 60*127 = 7620 -> 29; then GetPALColorId( 30, 15, 29 ).
        Assert.Equal(ColorConversionTable.GetPalColorId(30, 15, 29), output.Image[0, 0]);
    }

    [Fact]
    public void AlphaBlit_TransformLayer_SkipsTransparentAndTransformsDestination()
    {
        byte[] palette = new byte[768];
        for (int i = 0; i < 256; ++i)
        {
            palette[(i * 3) + 0] = 20;
            palette[(i * 3) + 1] = 20;
            palette[(i * 3) + 2] = 20;
        }

        palette[(30 * 3) + 0] = 0;
        ImageOps.SetRgbGamePalette(palette);

        Sprite input = new(2, 1);
        input.Image[0, 0] = 10;
        input.Image[1, 0] = 11;
        input.Transform![0] = 1; // transparent -> pixel is skipped (image.cpp:1005)
        input.Transform[1] = 2; // transform command -> use transformTable[2 * 256 + dest]

        Sprite output = new(2, 1);
        output.Image[0, 0] = 30;
        output.Image[1, 0] = 30;
        output.Transform![0] = 0;
        output.Transform![1] = 0;

        ImageOps.AlphaBlit(input, output, 128);

        // First pixel skipped: destination keeps its colour.
        Assert.Equal((byte)30, output.Image[0, 0]);

        // Second pixel: inValue = transformTable[2 * 256 + 30] (image.cpp:1042-1044), then the
        // transformed source colour is blended with the destination colour (0, 20, 20) at alpha
        // 128/127 and mapped back through GetPALColorId (image.cpp:1046-1050).
        byte transformed = PaletteTransformTable.All[(2 * PaletteTransformTable.TransformSize) + 30];
        Assert.NotEqual(1, transformed);
        uint red = ((uint)palette[(transformed * 3) + 0] * 128) + ((uint)palette[(30 * 3) + 0] * 127);
        uint green = ((uint)palette[(transformed * 3) + 1] * 128) + ((uint)palette[(30 * 3) + 1] * 127);
        uint blue = ((uint)palette[(transformed * 3) + 2] * 128) + ((uint)palette[(30 * 3) + 2] * 127);
        Assert.Equal(
            ColorConversionTable.GetPalColorId((byte)(red / 255u), (byte)(green / 255u), (byte)(blue / 255u)),
            output.Image[1, 0]);
    }

    [Fact]
    public void AlphaBlit_FlipAndClipping_UsesReversedColumns()
    {
        byte[] palette = new byte[768];
        palette[(10 * 3) + 0] = 60;
        palette[(20 * 3) + 0] = 0;
        palette[(30 * 3) + 0] = 30;
        ImageOps.SetRgbGamePalette(palette);

        Sprite input = new(3, 1);
        input.DisableTransformLayer();
        input.Image[0, 0] = 10;
        input.Image[1, 0] = 20;
        input.Image[2, 0] = 30;

        Sprite output = new(2, 1);
        output.DisableTransformLayer();
        output.Image[0, 0] = 20;
        output.Image[1, 0] = 20;

        // Output is only 2 pixels wide: Verify clips width to 2 (image.cpp:1063-1067) and flip
        // reads columns 2 and 1 (image.cpp:997-1001).
        ImageOps.AlphaBlit(input, 0, 0, output, 0, 0, 3, 1, 128, true);

        // x=0 uses input pixel 30 (r=30), dest 20 (r=0): red = 30*128/255 = 15;
        // x=1 uses input pixel 20 (r=0), dest 20 (r=0): red = 0.
        Assert.Equal(ColorConversionTable.GetPalColorId(15, 0, 0), output.Image[0, 0]);
        Assert.Equal(ColorConversionTable.GetPalColorId(0, 0, 0), output.Image[1, 0]);
    }

    [Fact]
    public void DivideImageBySquares_SmallSprite_ProducesSingleSquare()
    {
        Sprite sprite = new(32, 32);
        List<Point> ids = [];
        List<ImageOps.DividedImageInfo> info = [];

        ImageOps.DivideImageBySquares(new Point(0, 0), sprite, 32, ids, info);

        Point id = Assert.Single(ids);
        ImageOps.DividedImageInfo part = Assert.Single(info);
        Assert.Equal(new Point(0, 0), id);
        Assert.Equal(new Point(0, 0), part.ImageOffset);
        Assert.Equal(new Rect(0, 0, 32, 32), part.Area);
    }

    [Fact]
    public void DivideImageBySquares_LargerSprite_SplitsIntoAllCoveredTiles()
    {
        Sprite sprite = new(50, 40);
        List<Point> ids = [];
        List<ImageOps.DividedImageInfo> info = [];

        // image.cpp:2138-2180 with spriteOffset (16, 30), squareSize 32:
        // relative (16, 30), step (3, 3).
        ImageOps.DivideImageBySquares(new Point(16, 30), sprite, 32, ids, info);

        Assert.Equal(9, ids.Count);
        Assert.Equal(9, info.Count);

        Assert.Equal(new Point(0, 0), ids[0]);
        Assert.Equal(new ImageOps.DividedImageInfo(new Point(16, 30), new Rect(0, 0, 16, 2)), info[0]);

        Assert.Equal(new Point(1, 0), ids[1]);
        Assert.Equal(new ImageOps.DividedImageInfo(new Point(0, 30), new Rect(16, 0, 32, 2)), info[1]);

        Assert.Equal(new Point(2, 0), ids[2]);
        Assert.Equal(new ImageOps.DividedImageInfo(new Point(0, 30), new Rect(48, 0, 2, 2)), info[2]);

        Assert.Equal(new Point(0, 1), ids[3]);
        Assert.Equal(new ImageOps.DividedImageInfo(new Point(16, 0), new Rect(0, 2, 16, 32)), info[3]);
    }

    [Fact]
    public void DivideImageBySquares_NegativeOffset_StartsAtPreviousTile()
    {
        Sprite sprite = new(40, 40);
        List<Point> ids = [];
        List<ImageOps.DividedImageInfo> info = [];

        // image.cpp:2140-2146: negative offsets with a remainder decrease the starting tile ID.
        ImageOps.DivideImageBySquares(new Point(-10, -5), sprite, 32, ids, info);

        Assert.Equal(6, ids.Count);
        Assert.Equal(new Point(-1, -1), ids[0]);
        Assert.Equal(new ImageOps.DividedImageInfo(new Point(22, 27), new Rect(0, 0, 10, 5)), info[0]);
    }

    [Fact]
    public void DivideImageBySquares_EmptyOrInvalidInput_ProducesNothing()
    {
        List<Point> ids = [];
        List<ImageOps.DividedImageInfo> info = [];

        ImageOps.DivideImageBySquares(new Point(0, 0), new Sprite(0, 0), 32, ids, info);
        Assert.Empty(ids);
        Assert.Empty(info);

        // squareSize <= 0 is an assertion failure in the reference (image.cpp:2133-2136); the
        // managed port bails out without touching the output lists.
        ImageOps.DivideImageBySquares(new Point(0, 0), new Sprite(5, 5), 0, ids, info);
        Assert.Empty(ids);
        Assert.Empty(info);
    }
}

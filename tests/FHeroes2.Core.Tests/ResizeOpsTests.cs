using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

/// <summary>
/// Unit tests for the image resizing functions of <c>src/engine/image.cpp</c>: nearest-neighbour
/// <c>Resize</c> (image.cpp:2762-2872) and bilinear <c>SubpixelResize</c> (image.cpp:2986-3236),
/// plus <c>setTransformLayerTransparent</c> (game_assets.cpp:617-630).
/// </summary>
[Collection("GamePalette")]
public sealed class ResizeOpsTests
{
    [Fact]
    public void ResizeImage_NearestNeighbour_CopiesCornerSamples()
    {
        Sprite input = new(2, 2);
        input.Image[0, 0] = 10;
        input.Image[1, 0] = 20;
        input.Image[0, 1] = 30;
        input.Image[1, 1] = 40;
        input.DisableTransformLayer();

        Sprite output = new(4, 4);
        ImageOps.ResizeImage(input, output);

        Assert.Equal((byte)10, output.Image[0, 0]);
        Assert.Equal((byte)10, output.Image[1, 0]);
        Assert.Equal((byte)20, output.Image[2, 0]);
        Assert.Equal((byte)20, output.Image[3, 0]);
        Assert.Equal((byte)30, output.Image[0, 2]);
        Assert.Equal((byte)40, output.Image[3, 3]);
    }

    [Fact]
    public void ResizeImage_SameSize_CopiesPixels()
    {
        Sprite input = new(3, 2);
        for (int i = 0; i < 6; ++i)
        {
            input.Image.Pixels[i] = (byte)(i + 1);
        }

        input.DisableTransformLayer();

        Sprite output = new(3, 2);
        ImageOps.ResizeImage(input, output);
        Assert.Equal((byte)1, output.Image[0, 0]);
        Assert.Equal((byte)4, output.Image[0, 1]);
        Assert.Equal((byte)6, output.Image[2, 1]);
    }

    [Fact]
    public void ResizeImage_ZeroSizeOutput_DoesNothing()
    {
        Sprite input = new(2, 2);
        input.Image.Pixels[0] = 5;
        Sprite output = new(0, 0);
        ImageOps.ResizeImage(input, output);
        Assert.Equal(0, output.Width);
    }

    [Fact]
    public void SetTransformLayerTransparent_ClampsValuesAboveOne()
    {
        Sprite sprite = new(2, 2);
        sprite.Transform![0] = 0;
        sprite.Transform[1] = 1;
        sprite.Transform[2] = 2;
        sprite.Transform[3] = 200;

        ImageOps.SetTransformLayerTransparent(sprite);

        Assert.Equal((byte)0, sprite.Transform![0]);
        Assert.Equal((byte)1, sprite.Transform[1]);
        Assert.Equal((byte)1, sprite.Transform[2]);
        Assert.Equal((byte)1, sprite.Transform[3]);
    }

    [Fact]
    public void SetTransformLayerTransparent_SingleLayer_IsNoOp()
    {
        Sprite sprite = new(2, 2);
        sprite.DisableTransformLayer();
        ImageOps.SetTransformLayerTransparent(sprite);
        Assert.True(sprite.IsSingleLayer);
    }

    [Fact]
    public void SubpixelResize_WithGamePalette_InterpolatesBetweenTwoColors()
    {
        // A synthetic 6 bit palette: entry i has red = i (0..63), green/blue = 0, except that
        // 63 is pure red and 0 is black. The blend is checked through the conversion table.
        byte[] rawPalette = new byte[768];
        for (int i = 0; i < 256; ++i)
        {
            rawPalette[(i * 3) + 0] = (byte)(i & 63);
            rawPalette[(i * 3) + 1] = 0;
            rawPalette[(i * 3) + 2] = 0;
        }

        ImageOps.SetRgbGamePalette(rawPalette);

        Sprite input = new(2, 1);
        input.Image[0, 0] = 0;
        input.Image[1, 0] = 63;
        input.DisableTransformLayer();

        Sprite output = new(4, 1);
        ImageOps.SubpixelResize(input, output);

        // image.cpp:3018-3047: corner alignment, stepX = ( 2 - 1 ) / ( 4 - 1 ) = 1/3. The input
        // pixels are black and pure red (red 63). The corner alignment gives x=0 black, x=1 is
        // 1/3 of the way to red (red 21), x=2 is 2/3 (red 42) and x=3 copies the last input
        // pixel (63). The table maps (0,0,0), (21,0,0) and (42,0,0) to the same index 36, and
        // the direct copy of the last pixel is verified as index 0.
        Assert.Equal(ColorConversionTable.GetPalColorId(0, 0, 0), output.Image[0, 0]);
        Assert.Equal(ColorConversionTable.GetPalColorId(21, 0, 0), output.Image[1, 0]);
        Assert.Equal(ColorConversionTable.GetPalColorId(42, 0, 0), output.Image[2, 0]);
        Assert.Equal((byte)0, output.Image[3, 0]);
    }

    [Fact]
    public void SubpixelResize_TransparentSource_KeepsTransparentPixels()
    {
        // A 2x1 sprite where the left pixel is opaque black (transform 0) and the right one is
        // transparent (transform 1): image.cpp:352-380 makes an output pixel transparent when
        // its non-transparent weight is below 0.5.
        byte[] rawPalette = new byte[768];
        for (int i = 0; i < 256; ++i)
        {
            rawPalette[(i * 3) + 0] = 20;
            rawPalette[(i * 3) + 1] = 20;
            rawPalette[(i * 3) + 2] = 20;
        }

        rawPalette[(1 * 3) + 0] = 0;
        rawPalette[(1 * 3) + 1] = 0;
        rawPalette[(1 * 3) + 2] = 0;
        ImageOps.SetRgbGamePalette(rawPalette);
        byte blackId = ColorConversionTable.GetPalColorId(0, 0, 0);

        Sprite input = new(2, 1);
        input.Image[0, 0] = 1;
        input.Image[1, 0] = 1;
        input.Transform![0] = 0;
        input.Transform[1] = 1;

        Sprite output = new(4, 1);
        ImageOps.SubpixelResize(input, output);

        // image.cpp:352-380: x=0 copies the opaque pixel, x=1 has weight 2/3 (>= 0.5) and is
        // drawn with the normalised colour re-mapped through the conversion table, x=2 has
        // weight 1/3 (< 0.5) and becomes transparent, x=3 has weight 0 and is transparent too.
        Assert.Equal((byte)0, output.Transform![0]);
        Assert.Equal(ColorConversionTable.GetPalColorId(0, 0, 0), output.Image[0, 0]);
        Assert.Equal((byte)0, output.Transform[1]);
        Assert.Equal(ColorConversionTable.GetPalColorId(0, 0, 0), output.Image[1, 0]);
        Assert.Equal((byte)1, output.Transform[2]);
        Assert.Equal(blackId, output.Image[2, 0]);
        Assert.Equal((byte)1, output.Transform[3]);
    }
}

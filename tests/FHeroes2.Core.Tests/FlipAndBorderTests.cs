using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

/// <summary>
/// M4.3b tests for <c>fheroes2::Flip</c> (image.cpp:2398-2544) and
/// <c>fheroes2::DrawBorder</c> (image.cpp:1831-1999).
/// </summary>
public sealed class FlipAndBorderTests
{
    [Fact]
    public void Flip_HorizontalVerticalAndBoth_MirrorPixels()
    {
        Sprite input = new(3, 2);
        input.DisableTransformLayer();
        // 0 1 2
        // 3 4 5
        for (int i = 0; i < 6; ++i)
        {
            input.Image[i % 3, i / 3] = (byte)i;
        }

        Sprite horizontal = new(3, 2);
        horizontal.DisableTransformLayer();
        ImageOps.Flip(input, 0, 0, horizontal, 0, 0, 3, 2, true, false);
        Assert.Equal(new byte[] { 2, 1, 0, 5, 4, 3 }, horizontal.Image.Pixels);

        Sprite vertical = new(3, 2);
        vertical.DisableTransformLayer();
        ImageOps.Flip(input, 0, 0, vertical, 0, 0, 3, 2, false, true);
        Assert.Equal(new byte[] { 3, 4, 5, 0, 1, 2 }, vertical.Image.Pixels);

        Sprite both = new(3, 2);
        both.DisableTransformLayer();
        ImageOps.Flip(input, 0, 0, both, 0, 0, 3, 2, true, true);
        Assert.Equal(new byte[] { 5, 4, 3, 2, 1, 0 }, both.Image.Pixels);

        Sprite copy = new(3, 2);
        copy.DisableTransformLayer();
        ImageOps.Flip(input, 0, 0, copy, 0, 0, 3, 2, false, false);
        Assert.Equal(input.Image.Pixels, copy.Image.Pixels);
    }

    [Fact]
    public void Flip_TransformLayerSemantics()
    {
        Sprite input = new(2, 1);
        input.Image[0, 0] = 7;
        input.Image[1, 0] = 8;
        input.Transform![0] = 0;
        input.Transform[1] = 1;

        // Double layer input into single layer output: only visible pixels are written
        // (image.cpp:2450-2453).
        Sprite single = new(2, 1);
        single.DisableTransformLayer();
        single.Image[0, 0] = 99;
        single.Image[1, 0] = 99;
        ImageOps.Flip(input, 0, 0, single, 0, 0, 2, 1, true, false);
        // Flipped: destination pixel 0 reads source pixel 1 (transparent -> untouched),
        // destination pixel 1 reads source pixel 0 (visible -> 7).
        Assert.Equal((byte)99, single.Image[0, 0]);
        Assert.Equal((byte)7, single.Image[1, 0]);

        // Single layer input into double layer output: transform 0 everywhere
        // (image.cpp:2434-2442).
        Sprite source = new(2, 1);
        source.DisableTransformLayer();
        source.Image[0, 0] = 4;
        source.Image[1, 0] = 5;
        Sprite output = new(2, 1);
        output.Transform![0] = 1;
        output.Transform[1] = 1;
        ImageOps.Flip(source, 0, 0, output, 0, 0, 2, 1, true, false);
        Assert.Equal(new byte[] { 5, 4 }, output.Image.Pixels);
        Assert.Equal(new byte[] { 0, 0 }, output.Transform);
    }

    [Fact]
    public void DrawBorder_SetsTheOuterPixelRing()
    {
        Sprite image = new(5, 4);
        image.DisableTransformLayer();
        ImageOps.DrawBorder(image, 0xAB);

        for (int y = 0; y < 4; ++y)
        {
            for (int x = 0; x < 5; ++x)
            {
                bool isBorder = x == 0 || y == 0 || x == 4 || y == 3;
                Assert.Equal(isBorder ? (byte)0xAB : (byte)0, image.Image[x, y]);
            }
        }

        // Transparent transform layer pixels that were set become visible (transform 0).
        Sprite dual = new(3, 3);
        dual.Reset();
        ImageOps.DrawBorder(dual, 0x11);
        Assert.Equal((byte)0x11, dual.Image[1, 0]);
        Assert.Equal((byte)0, dual.Transform![1]);
        Assert.Equal((byte)1, dual.Transform![4]);
    }
}

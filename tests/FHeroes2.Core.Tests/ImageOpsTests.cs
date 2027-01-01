using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

/// <summary>
/// Tests for the image and transform layer operations of fheroes2 <c>src/engine/image.cpp</c>:
/// pixels, bounds clamping, the transform layer semantics of <c>Blit</c>, <c>Copy</c>, <c>Fill</c>,
/// <c>DrawLine</c> and the transform table application.
/// </summary>
public sealed class ImageOpsTests
{
    private static Sprite SpriteWithTransform(int width, int height, byte fill = 0)
    {
        Sprite sprite = new(width, height);
        sprite.Reset();
        sprite.Image.Fill(fill);
        return sprite;
    }

    private static Sprite SingleLayerSprite(int width, int height, byte fill = 0)
    {
        Sprite sprite = new(width, height);
        sprite.DisableTransformLayer();
        sprite.Image.Fill(fill);
        return sprite;
    }

    [Fact]
    public void Verify_ClipsTheRectangleToTheImageBounds()
    {
        Sprite sprite = SingleLayerSprite(10, 8);

        int x = -2;
        int y = -1;
        int width = 5;
        int height = 4;

        Assert.True(ImageOps.Verify(sprite, ref x, ref y, ref width, ref height));
        Assert.Equal(0, x);
        Assert.Equal(0, y);
        Assert.Equal(3, width);
        Assert.Equal(3, height);
    }

    [Fact]
    public void Verify_ReturnsFalseWhenTheRectangleIsCompletelyOutside()
    {
        Sprite sprite = SingleLayerSprite(10, 8);
        int x = -5;
        int y = -5;
        int width = 3;
        int height = 3;

        Assert.False(ImageOps.Verify(sprite, ref x, ref y, ref width, ref height));
    }

    [Fact]
    public void Blit_SingleLayerInputCopiesPixels()
    {
        Sprite input = SingleLayerSprite(2, 2);
        input.Image.Fill(7);
        Sprite output = SpriteWithTransform(4, 4, 1);

        ImageOps.Blit(input, 0, 0, output, 1, 1, 2, 2);

        Assert.Equal(7, output.Image[1, 1]);
        Assert.Equal(7, output.Image[2, 2]);

        // The copy made the pixels visible: transform 0 on the copied part.
        Assert.Equal(0, output.Transform![(1 * 4) + 1]);
        Assert.Equal(1, output.Transform![0]);
    }

    [Fact]
    public void Blit_TransformZeroCopiesPixelsAndTransformOneSkips()
    {
        Sprite input = SpriteWithTransform(2, 1);
        input.Image.Pixels[0] = 9;
        input.Image.Pixels[1] = 11;
        input.Transform![0] = 0;
        input.Transform![1] = 1;

        Sprite output = SpriteWithTransform(4, 1, 3);

        ImageOps.Blit(input, 0, 0, output, 0, 0, 2, 1);

        Assert.Equal(9, output.Image.Pixels[0]);
        Assert.Equal(3, output.Image.Pixels[1]); // skipped
        Assert.Equal(0, output.Transform![0]);
        Assert.Equal(1, output.Transform![1]); // untouched
    }

    [Fact]
    public void Blit_TransformAboveOneConvertsTheDestinationColorThroughTheTable()
    {
        // Table 2 is the strongest shadow ramp; a transform 2 pixel maps the destination color
        // through PaletteTransformTable.Get( 2 ).
        Sprite input = SpriteWithTransform(1, 1, 0);
        input.Transform![0] = 2;

        Sprite output = SingleLayerSprite(2, 1, 200);

        ImageOps.Blit(input, 0, 0, output, 0, 0, 1, 1);

        Assert.Equal(PaletteTransformTable.Apply(2, 200), output.Image.Pixels[0]);
        Assert.Equal(200, output.Image.Pixels[1]);
    }

    [Fact]
    public void Copy_MakesThePixelsOfASingleLayerInputVisible()
    {
        Sprite input = SingleLayerSprite(2, 2, 5);
        Sprite output = SpriteWithTransform(2, 2, 0);
        output.Transform![0] = 1;

        ImageOps.Copy(input, 0, 0, output, 0, 0, 2, 2);

        Assert.Equal(5, output.Image[0, 0]);
        Assert.All(output.Transform!.AsSpan(0, 4).ToArray(), value => Assert.Equal(0, value));
    }

    [Fact]
    public void Fill_SetsTheRegionAndClearsTheTransformLayer()
    {
        Sprite sprite = SpriteWithTransform(4, 4, 2);

        ImageOps.Fill(sprite, 1, 1, 2, 2, 9);

        Assert.Equal(9, sprite.Image[1, 1]);
        Assert.Equal(9, sprite.Image[2, 2]);
        Assert.Equal(2, sprite.Image[0, 0]);
        Assert.Equal(0, sprite.Transform![(1 * 4) + 1]);
        Assert.Equal(1, sprite.Transform![0]); // unchanged outside the filled area
    }

    [Fact]
    public void FillTransform_SetsTheTransformLayerAndZeroesTheImage()
    {
        Sprite sprite = SpriteWithTransform(2, 1, 9);

        ImageOps.FillTransform(sprite, 0, 0, 2, 1, 3);

        Assert.Equal(3, sprite.Transform![0]);
        Assert.Equal(3, sprite.Transform![1]);
        Assert.Equal(0, sprite.Image.Pixels[0]);
    }

    [Fact]
    public void SetPixel_SetsThePixelAndMakesItVisible()
    {
        Sprite sprite = SpriteWithTransform(2, 2, 0);
        sprite.Transform![3] = 1;

        ImageOps.SetPixel(sprite, 1, 1, 7);

        Assert.Equal(7, sprite.Image[1, 1]);
        Assert.Equal(0, sprite.Transform[3]);
    }

    [Fact]
    public void SetPixel_IgnoresOutOfBoundsPoints()
    {
        Sprite sprite = SpriteWithTransform(2, 2, 0);

        ImageOps.SetPixel(sprite, -1, 0, 7);
        ImageOps.SetPixel(sprite, 2, 0, 7);
        ImageOps.SetPixel(sprite, 0, 2, 7);

        Assert.All(sprite.Image.Pixels, value => Assert.Equal(0, value));
    }

    [Fact]
    public void ApplyTransform_ChangesThePixelsThroughTheTableWhenTransformIsZero()
    {
        Sprite sprite = SingleLayerSprite(2, 1, 200);

        ImageOps.ApplyTransform(sprite, 0, 0, 1, 1, 2);

        Assert.Equal(PaletteTransformTable.Apply(2, 200), sprite.Image.Pixels[0]);
        Assert.Equal(200, sprite.Image.Pixels[1]);
    }

    [Fact]
    public void ApplyTransform_SkipsPixelsWithANonZeroTransformLayerEntry()
    {
        Sprite sprite = SpriteWithTransform(2, 1, 200);
        sprite.Transform![0] = 0;
        sprite.Transform![1] = 1;

        ImageOps.ApplyTransform(sprite, 0, 0, 2, 1, 2);

        Assert.Equal(PaletteTransformTable.Apply(2, 200), sprite.Image.Pixels[0]);
        Assert.Equal(200, sprite.Image.Pixels[1]);
    }

    [Fact]
    public void ApplyPalette_ConvertsEveryPixelOfAnImage()
    {
        PixelBuffer buffer = new(3, 2);
        buffer.Fill(10);

        ImageOps.ApplyPalette(buffer, PaletteId.YellowFont);

        Assert.All(buffer.Pixels.ToArray(), pixel => Assert.Equal(114, pixel));
    }

    [Fact]
    public void ApplyPalette_RejectsTablesOfTheWrongSize()
    {
        PixelBuffer buffer = new(1, 1);

        Assert.Throws<ArgumentException>(() => ImageOps.ApplyPalette(buffer, new byte[16]));
    }

    [Fact]
    public void DrawLine_HorizontalLine()
    {
        Sprite sprite = SingleLayerSprite(5, 3, 0);

        ImageOps.DrawLine(sprite, new Point(0, 1), new Point(4, 1), 9);

        Assert.Equal(9, sprite.Image[0, 1]);
        Assert.Equal(9, sprite.Image[2, 1]);
        Assert.Equal(9, sprite.Image[4, 1]);
        Assert.Equal(0, sprite.Image[4, 0]);
    }

    [Fact]
    public void DrawLine_DiagonalLine()
    {
        Sprite sprite = SingleLayerSprite(4, 4, 0);

        ImageOps.DrawLine(sprite, new Point(0, 0), new Point(3, 3), 5);

        Assert.Equal(5, sprite.Image[0, 0]);
        Assert.Equal(5, sprite.Image[1, 1]);
        Assert.Equal(5, sprite.Image[2, 2]);
        Assert.Equal(5, sprite.Image[3, 3]);
        Assert.Equal(0, sprite.Image[1, 0]);
    }

    [Fact]
    public void DrawLine_TastesBresenhamStartValue()
    {
        // The reference starts ns at dx / 2 (integer division), so a line from (0,0) to (2,1)
        // visits (0,0), (1,0) and (2,1).
        Sprite sprite = SingleLayerSprite(3, 2, 0);

        ImageOps.DrawLine(sprite, new Point(0, 0), new Point(2, 1), 4);

        Assert.Equal(4, sprite.Image[0, 0]);
        Assert.Equal(4, sprite.Image[1, 0]);
        Assert.Equal(4, sprite.Image[2, 1]);
        Assert.Equal(0, sprite.Image[1, 1]);
    }

    [Fact]
    public void DrawRect_DrawsTheFourEdges()
    {
        Sprite sprite = SingleLayerSprite(6, 6, 0);

        ImageOps.DrawRect(sprite, new Rect(1, 1, 4, 4), 8);

        Assert.Equal(8, sprite.Image[1, 1]);
        Assert.Equal(8, sprite.Image[4, 1]);
        Assert.Equal(8, sprite.Image[1, 4]);
        Assert.Equal(8, sprite.Image[4, 4]);
        Assert.Equal(0, sprite.Image[2, 2]);
    }

    [Fact]
    public void SetPixel_ListOverload()
    {
        Sprite sprite = SpriteWithTransform(3, 3, 0);

        ImageOps.SetPixel(sprite, [new Point(0, 0), new Point(2, 2), new Point(5, 5)], 6);

        Assert.Equal(6, sprite.Image[0, 0]);
        Assert.Equal(6, sprite.Image[2, 2]);
        Assert.Equal(0, sprite.Transform![0]);
    }
}

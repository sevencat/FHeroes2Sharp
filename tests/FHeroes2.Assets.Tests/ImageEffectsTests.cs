using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Tests;

/// <summary>
/// The 8 dialog effect cases of <c>fh2_reference effects</c> (tools/reference/fh2_reference.cpp,
/// <c>exportEffects</c>), rendered by <see cref="ImageOps"/> and compared pixel by pixel with the
/// BMP files the reference exporter writes.
/// </summary>
public sealed class ImageEffectsTests
{
    private const int EffectCanvasWidth = 96;
    private const int EffectCanvasHeight = 64;
    private const int EffectSourceWidth = 37;
    private const int EffectSourceHeight = 21;

    // The synthetic canvas is single layer, like a display (fh2_reference.cpp:196-209).
    private static Sprite MakeEffectCanvas()
    {
        Sprite canvas = new(EffectCanvasWidth, EffectCanvasHeight);
        canvas.DisableTransformLayer();

        for (int y = 0; y < EffectCanvasHeight; ++y)
        {
            for (int x = 0; x < EffectCanvasWidth; ++x)
            {
                canvas.Image.Pixels[(y * EffectCanvasWidth) + x] = (byte)((x * 11) + (y * 17) + 40);
            }
        }

        return canvas;
    }

    // The synthetic source sprite with a transform layer (fh2_reference.cpp:211-226).
    private static Sprite MakeEffectSource()
    {
        Sprite source = new(EffectSourceWidth, EffectSourceHeight);

        for (int y = 0; y < EffectSourceHeight; ++y)
        {
            for (int x = 0; x < EffectSourceWidth; ++x)
            {
                int offset = (y * EffectSourceWidth) + x;
                source.Image.Pixels[offset] = (byte)((x * 29) + (y * 7) + 3);
                source.Transform![offset] = (byte)(((x + y) % 5) == 0 ? 1 : 0);
            }
        }

        return source;
    }

    /// <summary>Renders the 8 cases and returns them by the file name the exporter uses.</summary>
    private static List<(string Name, Sprite Canvas)> RenderAll()
    {
        Sprite source = MakeEffectSource();
        List<(string Name, Sprite Canvas)> results = [];

        Sprite canvas = MakeEffectCanvas();
        ImageOps.ApplyTransform(canvas, 8, 6, 40, 30, 3);
        results.Add(("01-transform.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.AddGradientShadow(source, canvas, new Point(20, 18), new Point(-5, 5));
        results.Add(("02-shadow-sprite.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.AddGradientShadowForArea(canvas, new Point(30, 10), 50, 36, 16);
        results.Add(("03-shadow-area.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.CreateDitheringTransition(source, 0, 0, canvas, 20, 20, 20, 16, true, false);
        results.Add(("04-transition-vertical.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.CreateDitheringTransition(source, 2, 3, canvas, 24, 22, 21, 17, true, true);
        results.Add(("05-transition-vertical-odd-reverse.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.CreateDitheringTransition(source, 4, 5, canvas, 18, 14, 24, 18, false, false);
        results.Add(("06-transition-horizontal.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.CreateDitheringTransition(source, 6, 7, canvas, 22, 16, 25, 19, false, true);
        results.Add(("07-transition-horizontal-odd-reverse.bmp", canvas));

        canvas = MakeEffectCanvas();
        ImageOps.CreateDitheringTransition(source, 0, 0, canvas, 80, 50, 40, 20, true, false);
        results.Add(("08-transition-clipped.bmp", canvas));

        return results;
    }

    [Fact]
    public void Effects_MatchTheReferenceExporterPixelForPixel()
    {
        string? reference = ReferenceExporter.Find();
        string? archive = GameData.FindArchive("Heroes2.agg");
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-effects-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!ReferenceExporter.Run(reference, ["effects", archive, outputDirectory]))
            {
                return;
            }

            List<(string Name, Sprite Canvas)> rendered = RenderAll();
            Assert.Equal(8, rendered.Count);

            foreach ((string name, Sprite canvas) in rendered)
            {
                byte[] bmp = File.ReadAllBytes(Path.Combine(outputDirectory, name));
                byte[] expected = BmpTestHelper.ReadIndexedBmp(bmp, out int width, out int height);
                Assert.Equal(EffectCanvasWidth, width);
                Assert.Equal(EffectCanvasHeight, height);

                Assert.True(
                    expected.AsSpan().SequenceEqual(canvas.Image.Pixels),
                    $"'{name}' differs from the reference exporter output.");
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }
}

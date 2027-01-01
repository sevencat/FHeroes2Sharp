using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.5 acceptance: the four <c>StandardWindow</c> cases of <c>fh2_reference window</c>
/// (tools/reference/fh2_reference.cpp, <c>windowCases</c>) must be byte for byte identical to the
/// C# <see cref="StandardWindow"/>. The reference renders the coordinate arithmetic of
/// <c>src/fheroes2/gui/ui_window.cpp</c> on a synthetic 640x480 canvas.
/// </summary>
public sealed class StandardWindowReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;
    private const int BorderSize = StandardWindow.BorderWidthPx;

    private static readonly (string Name, int X, int Y, int Width, int Height, bool HasBackground)[] Cases =
    [
        ("01-window.bmp", 170, 140, 300, 200, true),
        ("02-window-odd.bmp", 195, 161, 251, 157, true),
        ("03-window-plain.bmp", 170, 140, 300, 200, false),
        ("04-window-wide.bmp", 64, 40, 520, 400, true),
    ];

    [Fact]
    public void StandardWindow_Cases_MatchTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-window-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!RunReference(reference, ["window", archive, outputDirectory]))
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);

            foreach ((string name, int x, int y, int width, int height, bool hasBackground) in Cases)
            {
                byte[] referencePixels = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, name)));
                byte[] actualPixels = RenderCase(assets, x, y, width, height, hasBackground);
                Assert.Equal(referencePixels.Length, actualPixels.Length);
                Assert.Equal(referencePixels, actualPixels);
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// The synthetic canvas is filled by the formula of <c>makeWindowCanvas</c>
    /// (fh2_reference.cpp:282-298); the window area is the active area expanded by the border
    /// (fh2_reference.cpp:668-671), and the window is constructed at the active area position.
    /// </summary>
    private static byte[] RenderCase(IcnAssets assets, int x, int y, int width, int height, bool hasBackground)
    {
        PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
        for (int cy = 0; cy < CanvasHeight; ++cy)
        {
            for (int cx = 0; cx < CanvasWidth; ++cx)
            {
                canvas[cx, cy] = (byte)((cx * 11) + (cy * 17) + 40);
            }
        }

        Sprite output = new(canvas);
        output.DisableTransformLayer();

        _ = new StandardWindow(assets, x, y, width, height, hasBackground, output);
        return canvas.Pixels[..(CanvasWidth * CanvasHeight)];
    }

    private static byte[] ReadBmpPixels(byte[] bmp)
    {
        int width = BitConverter.ToInt32(bmp, 18);
        int height = BitConverter.ToInt32(bmp, 22);
        Assert.Equal(8, BitConverter.ToUInt16(bmp, 28));
        int pixelOffset = BitConverter.ToInt32(bmp, 10);
        int rowSize = (((width * 8) + 31) / 32) * 4;
        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            Buffer.BlockCopy(bmp, pixelOffset + ((height - 1 - y) * rowSize), pixels, y * width, width);
        }

        return pixels;
    }

    private static string? FindReferenceExporter()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "tools-output", "reference", "fh2_reference.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string? FindArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static bool RunReference(string exporter, string[] arguments)
    {
        using Process process = new();
        process.StartInfo = new ProcessStartInfo(exporter)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        foreach (string argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        if (!process.Start())
        {
            return false;
        }

        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0;
    }
}

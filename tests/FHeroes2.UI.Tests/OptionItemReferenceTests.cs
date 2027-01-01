using FHeroes2.Assets;
using FHeroes2.Assets.H2D;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using System.Diagnostics;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.6b acceptance: the 17 option rows of <c>ui_option_item.cpp</c> drawn by <see cref="UiOptionItem"/>
/// must be byte for byte identical to <c>fh2_reference options</c>
/// (tools/reference/fh2_reference.cpp, <c>optionCases</c>). The reference drives the fheroes2
/// sources themselves (ui_option_item.cpp, ui_text.cpp, ui_font.cpp, image.cpp, game_assets.cpp,
/// h2d_file.cpp).
/// </summary>
[Collection("GlobalUiState")]
public sealed class OptionItemReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    // Must stay in sync with optionCases of fh2_reference.cpp and OptionProbe.OptionCases.
    private static readonly (string Name, int X, int Y, int TextMaxWidth, string Kind, int Value)[] Cases =
    [
        ("options-01-scroll-off.bmp", 53, 31, 113, "scroll", (int)AdventureMapScrollSpeed.None),
        ("options-02-scroll-slow.bmp", 53, 31, 113, "scroll", (int)AdventureMapScrollSpeed.Slow),
        ("options-03-scroll-normal.bmp", 53, 31, 113, "scroll", (int)AdventureMapScrollSpeed.Normal),
        ("options-04-scroll-fast.bmp", 53, 31, 113, "scroll", (int)AdventureMapScrollSpeed.Fast),
        ("options-05-scroll-very-fast.bmp", 53, 31, 113, "scroll", (int)AdventureMapScrollSpeed.VeryFast),
        ("options-06-interface-dynamic.bmp", 20, 31, 87, "interface", (int)InterfaceType.Dynamic),
        ("options-07-interface-good.bmp", 112, 31, 87, "interface", (int)InterfaceType.Good),
        ("options-08-interface-evil.bmp", 204, 31, 87, "interface", (int)InterfaceType.Evil),
        ("options-09-cursor-color.bmp", 171, 141, 87, "cursor", 0),
        ("options-10-cursor-monochrome.bmp", 171, 141, 87, "cursor", 1),
        ("options-11-hotkeys.bmp", 53, 141, 87, "hotkeys", 0),
        ("options-12-audio.bmp", 20, 31, 87, "audio", 0),
        ("options-13-graphics.bmp", 112, 31, 87, "graphics", 0),
        ("options-14-language.bmp", 20, 31, 113, "language", 0),
        ("options-15-language-german.bmp", 20, 31, 113, "language-german", 0),
        ("options-16-textsupport-off.bmp", 171, 251, 87, "textsupport", 0),
        ("options-17-textsupport-on.bmp", 171, 251, 87, "textsupport", 1),
    ];

    [Fact]
    public void OptionRows_Cases_MatchTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        string? h2d = archive is null ? null : Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(archive)!)!, "files", "data", "resurrection.h2d");
        if (reference is null || archive is null || h2d is null || !File.Exists(h2d))
        {
            return;
        }

        // UiOptionItem reads the translated texts through UiText.Current; use a fresh catalog
        // so a test that changed the global state cannot leak into this one.
        GameText previousText = UiText.Current;
        UiText.Current = new GameText();
        H2DImages.OpenFile(h2d);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-options-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!RunReference(reference, ["options", archive, outputDirectory]))
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);
            byte[] kbPal = bundle!.GetDataFromAggFile("KB.PAL");
            Assert.Equal(768, kbPal.Length);

            // The option icons use the 6-bit game palette for the subpixel resize (image.cpp:3049).
            ImageOps.SetRgbGamePalette(kbPal);

            foreach ((string name, int x, int y, int textMaxWidth, string kind, int value) in Cases)
            {
                byte[] referencePixels = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, name)));
                byte[] actualPixels = RenderCase(assets, x, y, textMaxWidth, kind, value);
                Assert.Equal(referencePixels.Length, actualPixels.Length);
                Assert.Equal(referencePixels, actualPixels);
            }
        }
        finally
        {
            UiText.Current = previousText;
            H2DImages.Reset();
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// Mirrors <c>exportOptions</c> of fh2_reference.cpp: the canvas is tiled with STONEBAK frame
    /// 0, then the option row is drawn at optionRoi = (x, y, 65, 65).
    /// </summary>
    private static byte[] RenderCase(IcnAssets assets, int x, int y, int textMaxWidth, string kind, int value)
    {
        PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
        Sprite display = new(canvas);
        display.DisableTransformLayer();

        Sprite stone = assets.GetImage(IcnFiles.StoneBak, 0);
        for (int ty = 0; ty < CanvasHeight; ty += stone.Height)
        {
            for (int tx = 0; tx < CanvasWidth; tx += stone.Width)
            {
                ImageOps.Copy(stone, 0, 0, display, tx, ty, Math.Min(stone.Width, CanvasWidth - tx), Math.Min(stone.Height, CanvasHeight - ty));
            }
        }

        Rect optionRoi = new(x, y, 65, 65);
        switch (kind)
        {
            case "scroll":
                UiOptionItem.DrawScrollSpeed(assets, display, optionRoi, value);
                break;
            case "interface":
                UiOptionItem.DrawInterfaceType(assets, display, optionRoi, (InterfaceType)value, textMaxWidth);
                break;
            case "cursor":
                UiOptionItem.DrawCursorType(assets, display, optionRoi, value != 0, textMaxWidth);
                break;
            case "hotkeys":
                UiOptionItem.DrawHotKeyOptions(assets, display, optionRoi, textMaxWidth);
                break;
            case "audio":
                UiOptionItem.DrawAudioOptions(assets, display, optionRoi, textMaxWidth);
                break;
            case "graphics":
                UiOptionItem.DrawGraphics(assets, display, optionRoi, textMaxWidth);
                break;
            case "language":
                UiOptionItem.DrawLanguage(assets, display, optionRoi, string.Empty, textMaxWidth);
                break;
            case "language-german":
                UiOptionItem.DrawLanguage(assets, display, optionRoi, "de", textMaxWidth);
                break;
            case "textsupport":
                UiOptionItem.DrawTextSupportModeOptions(assets, display, optionRoi, value != 0, textMaxWidth);
                break;
            default:
                Assert.Fail($"Unknown option case kind '{kind}'.");
                break;
        }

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

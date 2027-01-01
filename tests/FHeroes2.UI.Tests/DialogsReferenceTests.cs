using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.6d acceptance: the language selection dialog (dialog_language_selection.cpp getLanguage),
/// the resolution dialog (dialog_resolution.cpp getNewResolution) and the hot keys dialog
/// (dialog_hotkeys.cpp openHotkeysDialog) drawn by <see cref="LanguageSelectionDialog"/>,
/// <see cref="ResolutionDialog"/> and <see cref="HotkeysDialog"/> must be byte for byte
/// identical to <c>fh2_reference dialogs</c> (dialog-language.bmp, dialog-resolution.bmp,
/// dialog-hotkeys.bmp and dialogs.txt with the layout ROIs).
/// </summary>
[Collection("GlobalUiState")]
public sealed class DialogsReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    private static readonly SupportedLanguage[] LanguageCase =
    [
        SupportedLanguage.English, SupportedLanguage.French, SupportedLanguage.German,
        SupportedLanguage.Polish, SupportedLanguage.Russian, SupportedLanguage.Italian,
    ];

    private static readonly ResolutionInfo[] ResolutionCase =
    [
        new ResolutionInfo(640, 480), new ResolutionInfo(800, 600), new ResolutionInfo(1024, 768),
    ];

    [Fact]
    public void ThreeListDialogs_MatchTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        string? h2d = archive is null ? null : Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(archive)!)!, "files", "data", "resurrection.h2d");
        if (reference is null || archive is null || h2d is null || !File.Exists(h2d))
        {
            return;
        }

        GameText previousText = UiText.Current;
        UiText.Current = new GameText();

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-dialogs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            Assert.True(RunReference(reference, ["dialogs", archive, outputDirectory]), "the reference exporter 'dialogs' command failed");
            Assert.True(File.Exists(Path.Combine(outputDirectory, "dialog-hotkeys.bmp")));

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);
            byte[] kbPal = bundle!.GetDataFromAggFile("KB.PAL");
            Assert.Equal(768, kbPal.Length);
            ImageOps.SetRgbGamePalette(kbPal);

            Settings settings = new(new GameText());
            settings.SetGameLanguage(string.Empty);
            bool isEvilInterface = settings.IsEvilInterfaceEnabled();

            // Language selection dialog.
            {
                (PixelBuffer canvas, Sprite display) = NewCanvas(assets);
                LanguageSelectionDialog.Layout layout = LanguageSelectionDialog.DrawDialog(assets, display, LanguageCase,
                    SupportedLanguage.English, true, isEvilInterface);
                byte[] expected = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, "dialog-language.bmp")));
                Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);

                string layoutText =
                    $"[language]\n" +
                    $"active={layout.ActiveArea.X},{layout.ActiveArea.Y},{layout.ActiveArea.Width},{layout.ActiveArea.Height}\n" +
                    $"list={layout.ListRoi.X},{layout.ListRoi.Y},{layout.ListRoi.Width},{layout.ListRoi.Height}\n" +
                    $"selected={layout.SelectedLanguageRoi.X},{layout.SelectedLanguageRoi.Y},{layout.SelectedLanguageRoi.Width},{layout.SelectedLanguageRoi.Height}\n";
                string referenceText = File.ReadAllText(Path.Combine(outputDirectory, "dialogs.txt"));
                Assert.Contains(layoutText, referenceText);
            }

            // Resolution dialog.
            {
                (PixelBuffer canvas, Sprite display) = NewCanvas(assets);
                ResolutionDialog.Layout layout = ResolutionDialog.DrawDialog(assets, display, ResolutionCase, ResolutionCase[0], isEvilInterface);
                byte[] expected = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, "dialog-resolution.bmp")));
                Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);

                string layoutText =
                    $"[resolution]\n" +
                    $"active={layout.ActiveArea.X},{layout.ActiveArea.Y},{layout.ActiveArea.Width},{layout.ActiveArea.Height}\n" +
                    $"list={layout.ListRoi.X},{layout.ListRoi.Y},{layout.ListRoi.Width},{layout.ListRoi.Height}\n" +
                    $"selected={layout.SelectedResolutionRoi.X},{layout.SelectedResolutionRoi.Y},{layout.SelectedResolutionRoi.Width},{layout.SelectedResolutionRoi.Height}\n";
                string referenceText = File.ReadAllText(Path.Combine(outputDirectory, "dialogs.txt"));
                Assert.Contains(layoutText, referenceText);
            }

            // Hot keys dialog (the categories start with "All Categories" selected, the list with
            // the first event selected).
            {
                (PixelBuffer canvas, Sprite display) = NewCanvas(assets);
                List<(HotKeyEvent Event, HotKeyCategory Category)> events = HotKeys.GetAllHotKeyEvents(settings);
                HotkeysDialog.Layout layout = HotkeysDialog.DrawDialog(assets, display, settings, events, null, -1, isEvilInterface);
                byte[] expected = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, "dialog-hotkeys.bmp")));
                Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);

                string layoutText =
                    $"[hotkeys]\n" +
                    $"active={layout.ActiveArea.X},{layout.ActiveArea.Y},{layout.ActiveArea.Width},{layout.ActiveArea.Height}\n" +
                    $"list={layout.ListRoi.X},{layout.ListRoi.Y},{layout.ListRoi.Width},{layout.ListRoi.Height}\n" +
                    $"category={layout.CategoryRoi.X},{layout.CategoryRoi.Y},{layout.CategoryRoi.Width},{layout.CategoryRoi.Height}\n" +
                    $"hotkey={layout.HotKeyRoi.X},{layout.HotKeyRoi.Y},{layout.HotKeyRoi.Width},{layout.HotKeyRoi.Height}\n" +
                    $"categoryWidth={layout.CategoryWidth}\n" +
                    $"keyDescriptionWidth={layout.KeyDescriptionWidth}\n" +
                    $"hotKeyWidth={layout.HotKeyWidth}\n";
                string referenceText = File.ReadAllText(Path.Combine(outputDirectory, "dialogs.txt"));
                Assert.EndsWith(layoutText, referenceText);
            }
        }
        finally
        {
            UiText.Current = previousText;
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>Mirrors the canvas of fh2_reference dialogs: STONEBAK tiled on 640x480.</summary>
    private static (PixelBuffer Canvas, Sprite Display) NewCanvas(IcnAssets assets)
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

        return (canvas, display);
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

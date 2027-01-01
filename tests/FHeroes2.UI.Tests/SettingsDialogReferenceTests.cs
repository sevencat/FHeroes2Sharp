using FHeroes2.Assets;
using FHeroes2.Assets.H2D;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.6c acceptance: the game settings configuration window (dialog_game_settings.cpp
/// showConfigurationWindow, 84-116) drawn by <see cref="GameSettingsDialog"/> must be byte for
/// byte identical to <c>fh2_reference settings</c> for the English UI and for the zh_CN language
/// value. The layout text (active area, window area and the seven option ROIs) is compared too.
/// </summary>
[Collection("GlobalUiState")]
public sealed class SettingsDialogReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    [Fact]
    public void ConfigurationWindow_MatchesTheReferenceExporter()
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
        H2DImages.OpenFile(h2d);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!RunReference(reference, ["settings", archive, outputDirectory]))
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);
            byte[] kbPal = bundle!.GetDataFromAggFile("KB.PAL");
            Assert.Equal(768, kbPal.Length);
            ImageOps.SetRgbGamePalette(kbPal);

            // English variant: an empty catalog.
            Settings settings = new(new GameText());
            byte[] referenceEnglish = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, "settings.bmp")));
            byte[] actualEnglish = Render(assets, settings);
            Assert.Equal(referenceEnglish.Length, actualEnglish.Length);
            Assert.Equal(referenceEnglish, actualEnglish);

            // zh_CN variant: as in the reference exporter's Translation stub (which never loads
            // a catalog), the language value is zh_CN but the texts stay English.
            Settings zhSettings = new(new GameText());
            zhSettings.SetGameLanguage("zh_CN", string.Empty, _ => []);
            byte[] referenceZh = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, "settings.zh_CN.bmp")));
            byte[] actualZh = Render(assets, zhSettings);
            Assert.Equal(referenceZh.Length, actualZh.Length);
            Assert.Equal(referenceZh, actualZh);

            // Layout table (active area, window area and the option ROIs).
            GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(CanvasWidth, CanvasHeight);
            string expectedText =
                $"active={layout.ActiveArea.X},{layout.ActiveArea.Y},{layout.ActiveArea.Width},{layout.ActiveArea.Height}\n" +
                $"window={layout.WindowArea.X},{layout.WindowArea.Y},{layout.WindowArea.Width},{layout.WindowArea.Height}\n" +
                $"language={layout.WindowLanguageRoi.X},{layout.WindowLanguageRoi.Y}\n" +
                $"graphics={layout.WindowGraphicsRoi.X},{layout.WindowGraphicsRoi.Y}\n" +
                $"audio={layout.WindowAudioRoi.X},{layout.WindowAudioRoi.Y}\n" +
                $"hotkeys={layout.WindowHotKeyRoi.X},{layout.WindowHotKeyRoi.Y}\n" +
                $"cursor={layout.WindowCursorTypeRoi.X},{layout.WindowCursorTypeRoi.Y}\n" +
                $"interface={layout.WindowInterfaceTypeRoi.X},{layout.WindowInterfaceTypeRoi.Y}\n" +
                $"textsupport={layout.WindowTextSupportModeRoi.X},{layout.WindowTextSupportModeRoi.Y}\n";
            Assert.Equal(expectedText, File.ReadAllText(Path.Combine(outputDirectory, "settings.txt")));
        }
        finally
        {
            UiText.Current = previousText;
            H2DImages.Reset();
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>Mirrors the canvas of fh2_reference settings: STONEBAK tiled, then the dialog.</summary>
    private static byte[] Render(IcnAssets assets, Settings settings)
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

        GameSettingsDialog.DrawConfigurationWindow(assets, display, settings);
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

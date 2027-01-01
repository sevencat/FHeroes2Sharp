using FHeroes2.Assets;
using FHeroes2.Assets.H2D;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Draws the game settings configuration window (dialog_game_settings.cpp showConfigurationWindow,
/// 84-116) on a 640x480 STONEBAK canvas for the English UI and for zh_CN and saves it as an 8 bit
/// indexed BMP; the files and the layout text stay identical to the <c>settings</c> command of
/// tools/reference/fh2_reference.cpp.
/// </summary>
internal static class SettingsProbe
{
    public static int Run(string outputDirectory, string archivePath, string? h2dPath)
    {
        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archivePath);
        if (bundle is null)
        {
            Console.Error.WriteLine($"error: unable to open '{archivePath}'.");
            return 1;
        }

        IcnAssets assets = new(bundle);
        byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
        if (kbPal.Length != 768)
        {
            Console.Error.WriteLine("error: KB.PAL is missing from the archive.");
            return 1;
        }

        ImageOps.SetRgbGamePalette(kbPal);
        Palette palette = Palette.FromGamePalette(kbPal);

        if (h2dPath is not null)
        {
            H2DImages.OpenFile(h2dPath);
        }

        Directory.CreateDirectory(outputDirectory);

        GameText previousText = UiText.Current;
        try
        {
            // English variant: an empty catalog (Translation::reset()).
            Settings settings = new(new GameText());
            RenderVariant(assets, settings, new GameText(), "settings.bmp", outputDirectory, palette);

            // zh_CN variant: the reference exporter's Translation stub never loads a catalog
            // (fh2_probe_engine_stubs.cpp setLanguage returns false), so the reference renders
            // the untranslated English texts while the language value stays "zh_CN". The probe
            // mirrors exactly that: the settings remember zh_CN, the active catalog is empty.
            Settings zhSettings = new(new GameText());
            zhSettings.SetGameLanguage("zh_CN", string.Empty, _ => []);
            RenderVariant(assets, zhSettings, new GameText(), "settings.zh_CN.bmp", outputDirectory, palette);
        }
        finally
        {
            UiText.Current = previousText;
        }

        WriteLayoutText(outputDirectory);
        Console.WriteLine($"Wrote 2 BMP files to '{outputDirectory}'.");
        return 0;
    }

    private static void RenderVariant(IcnAssets assets, Settings settings, GameText text, string fileName, string outputDirectory, Palette palette)
    {
        UiText.Current = text;

        PixelBuffer canvas = new(640, 480);
        Sprite display = new(canvas);
        display.DisableTransformLayer();

        Sprite stone = assets.GetImage(IcnFiles.StoneBak, 0);
        for (int ty = 0; ty < 480; ty += stone.Height)
        {
            for (int tx = 0; tx < 640; tx += stone.Width)
            {
                ImageOps.Copy(stone, 0, 0, display, tx, ty, Math.Min(stone.Width, 640 - tx), Math.Min(stone.Height, 480 - ty));
            }
        }

        GameSettingsDialog.DrawConfigurationWindow(assets, display, settings);
        File.WriteAllBytes(Path.Combine(outputDirectory, fileName), BmpWriter.EncodeIndexed(canvas, palette));
    }

    private static void WriteLayoutText(string outputDirectory)
    {
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);
        Rect a = layout.ActiveArea;
        Rect w = layout.WindowArea;
        string text =
            $"active={a.X},{a.Y},{a.Width},{a.Height}\n" +
            $"window={w.X},{w.Y},{w.Width},{w.Height}\n" +
            $"language={layout.WindowLanguageRoi.X},{layout.WindowLanguageRoi.Y}\n" +
            $"graphics={layout.WindowGraphicsRoi.X},{layout.WindowGraphicsRoi.Y}\n" +
            $"audio={layout.WindowAudioRoi.X},{layout.WindowAudioRoi.Y}\n" +
            $"hotkeys={layout.WindowHotKeyRoi.X},{layout.WindowHotKeyRoi.Y}\n" +
            $"cursor={layout.WindowCursorTypeRoi.X},{layout.WindowCursorTypeRoi.Y}\n" +
            $"interface={layout.WindowInterfaceTypeRoi.X},{layout.WindowInterfaceTypeRoi.Y}\n" +
            $"textsupport={layout.WindowTextSupportModeRoi.X},{layout.WindowTextSupportModeRoi.Y}\n";
        File.WriteAllText(Path.Combine(outputDirectory, "settings.txt"), text);
    }

    private static string? FindLanguageDirectory(string outputDirectory)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            // The reference build's own translation catalog (ref/fh2/files/lang) is what the
            // reference exporter loads; use the same file so the texts match.
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "files", "lang");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return new DirectoryInfo(outputDirectory).FullName;
    }
}

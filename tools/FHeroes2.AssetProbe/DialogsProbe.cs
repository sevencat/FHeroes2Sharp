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
/// Draws the settings list dialogs (dialog_language_selection.cpp getLanguage,
/// dialog_resolution.cpp getNewResolution and dialog_hotkeys.cpp openHotkeysDialog) on a 640x480 STONEBAK canvas and saves them as
/// indexed BMPs, plus the layout text. The cases must stay identical to the <c>dialogs</c>
/// command of tools/reference/fh2_reference.cpp.
/// </summary>
internal static class DialogsProbe
{
    /// <summary>Mirror of the language list of fh2_reference.cpp exportDialogs.</summary>
    public static readonly SupportedLanguage[] LanguageCase =
    [
        SupportedLanguage.English, SupportedLanguage.French, SupportedLanguage.German,
        SupportedLanguage.Polish, SupportedLanguage.Russian, SupportedLanguage.Italian,
    ];

    /// <summary>Mirror of the resolution list of fh2_reference.cpp exportDialogs.</summary>
    public static readonly ResolutionInfo[] ResolutionCase =
    [
        new ResolutionInfo(640, 480), new ResolutionInfo(800, 600), new ResolutionInfo(1024, 768),
    ];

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

        Settings settings = new(new GameText());
        settings.SetGameLanguage(string.Empty);
        bool isEvilInterface = settings.IsEvilInterfaceEnabled();

        GameText previousText = UiText.Current;
        UiText.Current = new GameText();
        try
        {
            string layout = string.Empty;

            // Language selection dialog.
            {
                PixelBuffer canvas = NewCanvas(assets);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                LanguageSelectionDialog.Layout dialogLayout = LanguageSelectionDialog.DrawDialog(assets, display, LanguageCase,
                    SupportedLanguage.English, true, isEvilInterface);

                File.WriteAllBytes(Path.Combine(outputDirectory, "dialog-language.bmp"), BmpWriter.EncodeIndexed(canvas, palette));

                layout += "[language]\n" +
                    $"active={dialogLayout.ActiveArea.X},{dialogLayout.ActiveArea.Y},{dialogLayout.ActiveArea.Width},{dialogLayout.ActiveArea.Height}\n" +
                    $"list={dialogLayout.ListRoi.X},{dialogLayout.ListRoi.Y},{dialogLayout.ListRoi.Width},{dialogLayout.ListRoi.Height}\n" +
                    $"selected={dialogLayout.SelectedLanguageRoi.X},{dialogLayout.SelectedLanguageRoi.Y},{dialogLayout.SelectedLanguageRoi.Width},{dialogLayout.SelectedLanguageRoi.Height}\n";
            }

            // Resolution dialog.
            {
                PixelBuffer canvas = NewCanvas(assets);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                ResolutionDialog.Layout dialogLayout = ResolutionDialog.DrawDialog(assets, display, ResolutionCase, ResolutionCase[0], isEvilInterface);

                File.WriteAllBytes(Path.Combine(outputDirectory, "dialog-resolution.bmp"), BmpWriter.EncodeIndexed(canvas, palette));

                layout += "[resolution]\n" +
                    $"active={dialogLayout.ActiveArea.X},{dialogLayout.ActiveArea.Y},{dialogLayout.ActiveArea.Width},{dialogLayout.ActiveArea.Height}\n" +
                    $"list={dialogLayout.ListRoi.X},{dialogLayout.ListRoi.Y},{dialogLayout.ListRoi.Width},{dialogLayout.ListRoi.Height}\n" +
                    $"selected={dialogLayout.SelectedResolutionRoi.X},{dialogLayout.SelectedResolutionRoi.Y},{dialogLayout.SelectedResolutionRoi.Width},{dialogLayout.SelectedResolutionRoi.Height}\n";
            }

            // Hot keys dialog (dialog_hotkeys.cpp openHotkeysDialog, 363-413).
            {
                PixelBuffer canvas = NewCanvas(assets);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                List<(HotKeyEvent Event, HotKeyCategory Category)> events = HotKeys.GetAllHotKeyEvents(settings);
                HotkeysDialog.Layout dialogLayout = HotkeysDialog.DrawDialog(assets, display, settings, events, null, -1, isEvilInterface);

                File.WriteAllBytes(Path.Combine(outputDirectory, "dialog-hotkeys.bmp"), BmpWriter.EncodeIndexed(canvas, palette));

                layout += "[hotkeys]\n" +
                    $"active={dialogLayout.ActiveArea.X},{dialogLayout.ActiveArea.Y},{dialogLayout.ActiveArea.Width},{dialogLayout.ActiveArea.Height}\n" +
                    $"list={dialogLayout.ListRoi.X},{dialogLayout.ListRoi.Y},{dialogLayout.ListRoi.Width},{dialogLayout.ListRoi.Height}\n" +
                    $"category={dialogLayout.CategoryRoi.X},{dialogLayout.CategoryRoi.Y},{dialogLayout.CategoryRoi.Width},{dialogLayout.CategoryRoi.Height}\n" +
                    $"hotkey={dialogLayout.HotKeyRoi.X},{dialogLayout.HotKeyRoi.Y},{dialogLayout.HotKeyRoi.Width},{dialogLayout.HotKeyRoi.Height}\n" +
                    $"categoryWidth={dialogLayout.CategoryWidth}\n" +
                    $"keyDescriptionWidth={dialogLayout.KeyDescriptionWidth}\n" +
                    $"hotKeyWidth={dialogLayout.HotKeyWidth}\n";
            }

            File.WriteAllText(Path.Combine(outputDirectory, "dialogs.txt"), layout);
        }
        finally
        {
            UiText.Current = previousText;
        }

        Console.WriteLine($"Wrote 3 BMP files to '{outputDirectory}'.");
        return 0;
    }

    private static PixelBuffer NewCanvas(IcnAssets assets)
    {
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

        return canvas;
    }
}

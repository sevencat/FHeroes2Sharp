using FHeroes2.Assets;
using FHeroes2.Assets.H2D;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Draws the option rows of the game settings dialog (<c>ui_option_item.cpp</c>) on a STONEBAK
/// tiled canvas and saves 8 bit indexed BMPs. The cases and their layout must stay identical to
/// the <c>optionCases</c> table of tools/reference/fh2_reference.cpp so that
/// <c>tools/scripts/CompareOptionsWithReference.ps1</c> can compare the files byte for byte.
/// </summary>
internal static class OptionProbe
{
    /// <summary>Mirror of <c>optionCases</c> (fh2_reference.cpp:1106-1124).</summary>
    private static readonly (string Name, int X, int Y, int TextMaxWidth, string Kind, int Value)[] OptionCases =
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

        // The option icons use the 6-bit game palette for the subpixel resize (image.cpp:3049).
        ImageOps.SetRgbGamePalette(kbPal);
        Palette palette = Palette.FromGamePalette(kbPal);

        if (h2dPath is not null)
        {
            H2DImages.OpenFile(h2dPath);
        }

        Directory.CreateDirectory(outputDirectory);

        foreach ((string name, int x, int y, int textMaxWidth, string kind, int value) in OptionCases)
        {
            PixelBuffer canvas = new(640, 480);
            Sprite display = new(canvas);
            display.DisableTransformLayer();

            Sprite stoneSprite = assets.GetImage(IcnFiles.StoneBak, 0);
            for (int ty = 0; ty < 480; ty += stoneSprite.Height)
            {
                for (int tx = 0; tx < 640; tx += stoneSprite.Width)
                {
                    ImageOps.Copy(stoneSprite, 0, 0, display, tx, ty, Math.Min(stoneSprite.Width, 640 - tx), Math.Min(stoneSprite.Height, 480 - ty));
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
            }

            File.WriteAllBytes(Path.Combine(outputDirectory, name), BmpWriter.EncodeIndexed(canvas, palette));
        }

        Console.WriteLine($"Wrote {OptionCases.Length} BMP files to '{outputDirectory}'.");
        return 0;
    }
}

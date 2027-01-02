using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Localization;
using FHeroes2.UI.Dialogs;
using FHeroes2.UI.Menu;
using FHeroes2.Core.Geometry;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Command line inspector for the original game archives (list / info / extract / sprites / tiles /
/// cursor / compare / mo / menu). The subcommands are ported together with the asset layer (M0.4)
/// and the UI layers that depend on them; the placeholder keeps the tool buildable from the first
/// commit and each ported feature adds its own command.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        // Asset layer subcommands (M0.4): list / info / extract / sprites / tiles / cursor / compare.
        if (AssetProbeCommands.Handles(args))
        {
            return AssetProbeCommands.Run(args);
        }

        if (args.Length >= 3 && args[0] == "mo")
        {
            // Compiles a gettext PO catalog into a MO binary:
            // FHeroes2.AssetProbe mo <source.po> <output.mo>
            MoWriter.CompileFile(args[1], args[2]);
            return 0;
        }

        if (args.Length >= 3 && args[0] == "menu")
        {
            // Renders the main menu screen with the archive artwork:
            // FHeroes2.AssetProbe menu <Heroes2.agg> <OUTPUT.bmp>
            return ExportMenu(args[1], args[2]);
        }

        if (args.Length >= 2 && args[0] == "window")
        {
            // Draws the four StandardWindow comparison cases:
            // FHeroes2.AssetProbe window <OUTDIR> --agg <Heroes2.agg>
            return ExportWindow(args);
        }

        if (args.Length >= 2 && args[0] == "dialog")
        {
            // Draws the four MessageBox comparison cases:
            // FHeroes2.AssetProbe dialog <OUTDIR> --agg <Heroes2.agg>
            return ExportDialog(args);
        }

        if (args.Length >= 2 && args[0] == "options")
        {
            // Draws the settings option rows of ui_option_item.cpp:
            // FHeroes2.AssetProbe options <OUTDIR> --agg <Heroes2.agg> [--h2d <resurrection.h2d>]
            string? archivePath = ReadOption(args, "--agg");
            if (archivePath is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return OptionProbe.Run(args[1], archivePath, ReadOption(args, "--h2d"));
        }

        if (args.Length >= 2 && args[0] == "dialogs")
        {
            // Draws the settings list dialogs (dialog_language_selection.cpp getLanguage,
            // dialog_resolution.cpp getNewResolution, dialog_hotkeys.cpp openHotkeysDialog):
            // FHeroes2.AssetProbe dialogs <OUTDIR> --agg <Heroes2.agg> [--h2d <resurrection.h2d>]
            string? archivePath = ReadOption(args, "--agg");
            if (archivePath is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return DialogsProbe.Run(args[1], archivePath, ReadOption(args, "--h2d"));
        }

        if (args.Length >= 2 && args[0] == "maps")
        {
            // Lists the scenario maps (maps_fileinfo.cpp getAllMapFileInfos / readMP2Map):
            // FHeroes2.AssetProbe maps <OUTDIR> --agg <Heroes2.agg>
            string? archivePath = ReadOption(args, "--agg");
            if (archivePath is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return MapsProbe.Run(args[1], archivePath);
        }

        if (args.Length >= 2 && args[0] == "newgame")
        {
            // Draws the New Game menu and scenario info frames plus the rating/player data:
            // FHeroes2.AssetProbe newgame <OUTDIR> --agg <Heroes2.agg> [--h2d <resurrection.h2d>]
            string? newGameArchive = ReadOption(args, "--agg");
            if (newGameArchive is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return NewGameProbe.Run(args[1], newGameArchive, ReadOption(args, "--h2d"));
        }

        if (args.Length >= 3 && args[0] == "world")
        {
            // Loads a map with World.LoadMapMP2 and prints the world summary:
            // FHeroes2.AssetProbe world <map.mp2|map.mx2> <OUT.txt>
            return WorldProbe.Run(args[1], args[2]);
        }

        if (args.Length >= 3 && args[0] == "objectinfo")
        {
            // Prints the adventure map object catalog (map_object_info.cpp):
            // FHeroes2.AssetProbe objectinfo <GROUP_NAME|all> <OUT.txt>
            return ObjectInfoProbe.Run(args[1], args[2]);
        }

        if (args.Length >= 2 && args[0] == "monsterinfo")
        {
            // Prints the battle statistics of every monster (monster_info.cpp):
            // FHeroes2.AssetProbe monsterinfo <OUT.txt>
            return MonsterInfoProbe.Run(args[1]);
        }

        if (args.Length >= 3 && args[0] == "mp2")
        {
            // Reads an MP2/MX2 map file with Mp2File and writes the section dump:
            // FHeroes2.AssetProbe mp2 <map.mp2> <OUT.txt> | mp2 <MAPDIR> <OUTDIR>
            return Mp2Probe.Run(args[1], args[2]);
        }

        if (args.Length >= 2 && args[0] == "scenario")
        {
            // Draws the scenario selection dialog (dialog_selectscenario.cpp SelectScenario):
            // FHeroes2.AssetProbe scenario <OUTDIR> --agg <Heroes2.agg> [--h2d <resurrection.h2d>]
            string? archivePath = ReadOption(args, "--agg");
            if (archivePath is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return ScenarioProbe.Run(args[1], archivePath, ReadOption(args, "--h2d"));
        }

        if (args.Length >= 2 && args[0] == "settings")
        {
            // Draws the game settings configuration window (dialog_game_settings.cpp):
            // FHeroes2.AssetProbe settings <OUTDIR> --agg <Heroes2.agg> [--h2d <resurrection.h2d>]
            string? archivePath = ReadOption(args, "--agg");
            if (archivePath is null)
            {
                Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
                return 2;
            }

            return SettingsProbe.Run(args[1], archivePath, ReadOption(args, "--h2d"));
        }

        if (args.Length >= 3 && args[0] == "hotkeys")
        {
            // Dumps the hotkey table / file / settings behavior:
            // FHeroes2.AssetProbe hotkeys <OUTDIR> [--home <dir>]
            return FHeroes2.AssetProbe.HotKeysProbe.Run(args[1], ReadOption(args, "--home"));
        }

        return 0;
    }

    private static string? ReadOption(string[] args, string name)
    {
        for (int i = 0; i + 1 < args.Length; ++i)
        {
            if (args[i] == name)
            {
                return args[i + 1];
            }
        }

        return null;
    }

    /// <summary>
    /// Draws the main menu the way <c>fheroes2::drawMainMenuScreen</c> does
    /// (game_mainmenu_ui.cpp:92-106) and saves it as an 8 bit BMP so it can be compared with
    /// <c>fh2_reference menu</c>.
    /// </summary>
    private const int ParseGamePaletteSize = 768;

    // Must stay in sync with the WindowCase table of tools/reference/fh2_reference.cpp (line 642).
    private static readonly (string Name, int X, int Y, int Width, int Height, bool HasBackground)[] WindowCases =
    [
        ("01-window.bmp", 170, 140, 300, 200, true),
        ("02-window-odd.bmp", 195, 161, 251, 157, true),
        ("03-window-plain.bmp", 170, 140, 300, 200, false),
        ("04-window-wide.bmp", 64, 40, 520, 400, true),
    ];

    private static int ExportWindow(string[] args)
    {
        string outputDirectory = args[1];
        string? archivePath = null;
        for (int i = 2; i + 1 < args.Length; ++i)
        {
            if (args[i] == "--agg")
            {
                archivePath = args[i + 1];
            }
        }

        if (archivePath is null)
        {
            Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
            return 2;
        }

        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archivePath);
        if (bundle is null)
        {
            Console.Error.WriteLine($"error: unable to open '{archivePath}'.");
            return 1;
        }

        IcnAssets assets = new(bundle);
        byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
        Palette palette = kbPal.Length == ParseGamePaletteSize ? Palette.FromGamePalette(kbPal) : new Palette();
        Directory.CreateDirectory(outputDirectory);

        foreach ((string name, int x, int y, int width, int height, bool hasBackground) in WindowCases)
        {
            PixelBuffer canvas = new(640, 480);
            for (int cy = 0; cy < 480; ++cy)
            {
                for (int cx = 0; cx < 640; ++cx)
                {
                    canvas[cx, cy] = (byte)((cx * 11) + (cy * 17) + 40);
                }
            }

            Sprite output = new(canvas);
            output.DisableTransformLayer();
            _ = new StandardWindow(assets, x, y, width, height, hasBackground, output);

            File.WriteAllBytes(Path.Combine(outputDirectory, name), BmpWriter.EncodeIndexed(canvas, palette));
            Console.WriteLine($"{name}\t{x},{y}\t{width}x{height}\t{(hasBackground ? "tiled" : "plain")}");
        }

        Console.WriteLine($"Wrote {WindowCases.Length} BMP files to '{outputDirectory}'.");
        return 0;
    }

    // Must stay in sync with the DialogCase table of tools/reference/fh2_reference.cpp (exportDialog).
    private static readonly (string Name, string Header, string Body, int Buttons)[] DialogCases =
    [
        ("01-dialog-ok.bmp", "Message", "Hello", MessageBox.Ok),
        ("02-dialog-yes-no.bmp", "", "Are you sure?", MessageBox.Yes | MessageBox.No),
        ("03-dialog-long.bmp", "Notice", "This is a long message that should wrap across several lines of the dialog body text.", MessageBox.Ok),
        ("04-dialog-empty.bmp", "", "", MessageBox.Ok),
    ];

    private static int ExportDialog(string[] args)
    {
        string outputDirectory = args[1];
        string? archivePath = null;
        for (int i = 2; i + 1 < args.Length; ++i)
        {
            if (args[i] == "--agg")
            {
                archivePath = args[i + 1];
            }
        }

        if (archivePath is null)
        {
            Console.Error.WriteLine("error: --agg <Heroes2.agg> is required.");
            return 2;
        }

        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archivePath);
        if (bundle is null)
        {
            Console.Error.WriteLine($"error: unable to open '{archivePath}'.");
            return 1;
        }

        IcnAssets assets = new(bundle);
        byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
        Palette palette = kbPal.Length == ParseGamePaletteSize ? Palette.FromGamePalette(kbPal) : new Palette();
        Directory.CreateDirectory(outputDirectory);

        foreach ((string name, string header, string body, int buttons) in DialogCases)
        {
            // The reference fills the 640x480 canvas with the tiled STONEBAK background
            // before showMessage() draws the box (fh2_reference.cpp fillStoneBackground).
            PixelBuffer canvas = new(640, 480);
            Sprite output = new(canvas);
            output.DisableTransformLayer();

            Sprite stone = assets.GetImage(IcnFiles.StoneBak, 0);
            for (int y = 0; y < 480; y += stone.Height)
            {
                for (int x = 0; x < 640; x += stone.Width)
                {
                    ImageOps.Copy(stone, 0, 0, output, x, y, Math.Min(stone.Width, 640 - x), Math.Min(stone.Height, 480 - y));
                }
            }

            MessageBox.Draw(assets, output, header, body, buttons);

            File.WriteAllBytes(Path.Combine(outputDirectory, name), BmpWriter.EncodeIndexed(canvas, palette));
        }

        Console.WriteLine($"Wrote {DialogCases.Length} BMP files to '{outputDirectory}'.");
        return 0;
    }

    private static int ExportMenu(string archivePath, string outputPath)
    {
        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archivePath);
        if (bundle is null)
        {
            Console.Error.WriteLine($"error: unable to open '{archivePath}'.");
            return 1;
        }

        IcnAssets assets = new(bundle);
        byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
        Palette palette = kbPal.Length == ParseGamePaletteSize ? Palette.FromGamePalette(kbPal) : new Palette();

        ScreenBuffer frame = new(ScreenBuffer.DefaultSize, palette);

        // The shared renderer keeps the baseline BMP identical to what MainMenuScene draws.
        MainMenuRenderer.DrawMainMenuScreen(frame, assets);

        File.WriteAllBytes(outputPath, BmpWriter.EncodeIndexed(frame.Pixels, palette));
        return 0;
    }
}

using System.Text;
using FHeroes2.Assets;
using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.AssetProbe;

/// <summary>
/// M3.2 New Game flow comparison: draws the first frame of the New Game menu
/// (game_newgame.cpp NewGame, 416-498) and of the scenario info dialog (game_scenarioinfo.cpp
/// ChooseNewMap, 173-331) on a 640x480 canvas as 'newgame-menu.bmp' / 'scenario-info.bmp'
/// (identical to <c>fh2_reference newgame</c>), plus the rating / player control / step-4-player
/// text blocks identical to <c>fh2_newgame_dump</c>.
/// Usage: FHeroes2.AssetProbe newgame &lt;OUTDIR&gt; --agg &lt;Heroes2.agg&gt; [--h2d &lt;resurrection.h2d&gt;]
/// </summary>
internal static class NewGameProbe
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
            FHeroes2.Assets.H2D.H2DImages.OpenFile(h2dPath);
        }

        Directory.CreateDirectory(outputDirectory);

        string dataDir = Path.GetDirectoryName(Path.GetFullPath(archivePath)) ?? string.Empty;
        string gameRoot = Path.GetDirectoryName(dataDir) ?? string.Empty;
        string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

        Settings settings = new(new GameText());
        settings.SetGameLanguage(string.Empty);
        assets.CurrentLanguage = SupportedLanguage.English;

        GameText previousText = UiText.Current;
        UiText.Current = new GameText();
        try
        {
            // --- New Game menu frame (game_newgame.cpp:416-498) ---
            {
                PixelBuffer canvas = new(640, 480);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                _ = NewGameMenuDialog.DrawDialog(assets, display, settings, isSuccessionWarsCampaignPresent: true);

                File.WriteAllBytes(Path.Combine(outputDirectory, "newgame-menu.bmp"), BmpWriter.EncodeIndexed(canvas, palette));
            }

            // --- Scenario info frame (game_scenarioinfo.cpp:173-331) ---
            {
                List<FileInfo> maps = MapFiles.GetAllMapFileInfos(1, programPath);
                if (maps.Count == 0)
                {
                    Console.Error.WriteLine("error: no scenario maps were found.");
                    return 3;
                }

                FileInfo mapInfo = maps[0];
                Players players = new();
                players.Init(mapInfo);
                NewGameFlow.UpdatePlayers(players, 1);
                settings.SetCurrentMapInfo(mapInfo);

                PixelBuffer canvas = new(640, 480);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                ScenarioInfoDialog.DrawDialog(assets, display, settings, players, maps, mapInfo);

                File.WriteAllBytes(Path.Combine(outputDirectory, "scenario-info.bmp"), BmpWriter.EncodeIndexed(canvas, palette));
            }

            // --- data blocks identical to fh2_newgame_dump ---
            File.WriteAllBytes(Path.Combine(outputDirectory, "newgame.txt"), Encoding.Latin1.GetBytes(BuildDataText(settings, programPath, gameRoot)));
        }
        finally
        {
            UiText.Current = previousText;
        }

        Console.WriteLine($"Wrote 2 BMP files to '{outputDirectory}'.");
        return 0;
    }

    /// <summary>The sections of fh2_newgame_dump (rating / players / step4 / playercount / campaign).</summary>
    internal static string BuildDataText(Settings settings, string programPath, string gameRoot)
    {
        StringBuilder outText = new();

        // Rating table (Game::GetRating, game.cpp:358-395): 5 game difficulties x 5 map difficulties.
        int gameDifficulty = settings.GameDifficulty();
        outText.Append("[rating]\n");
        for (int game = (int)DifficultyLevel.EASY; game <= (int)DifficultyLevel.IMPOSSIBLE; ++game)
        {
            settings.SetGameDifficulty(game);
            for (int map = (int)DifficultyLevel.EASY; map <= (int)DifficultyLevel.IMPOSSIBLE; ++map)
            {
                FileInfo fi = settings.GetCurrentMapInfo();
                fi.Difficulty = map;
                settings.SetCurrentMapInfo(fi);
                outText.Append(NewGameFlow.GetRating(settings)).Append(map == (int)DifficultyLevel.IMPOSSIBLE ? '\n' : ',');
            }
        }

        settings.SetGameDifficulty(gameDifficulty);

        // Player table for 1..6 human players.
        outText.Append("[players]\n");
        for (int players = 1; players <= 6; ++players)
        {
            List<FileInfo> maps = MapFiles.GetAllMapFileInfos(players, programPath);
            if (maps.Count == 0)
            {
                outText.Append("players=").Append(players).Append(" count=0\n");
                continue;
            }

            settings.SetGameType(players == 1 ? GameModes.Standard : GameModes.HotSeat);
            FileInfo fi = maps[0];
            settings.SetCurrentMapInfo(fi);
            Players playerList = new();
            playerList.Init(fi);
            outText.Append("players=").Append(players).Append(" map=").Append(Path.GetFileName(fi.Filename)).Append(" color=").Append(fi.ColorsAvailableForHumans).Append(" controls=");
            for (int i = 0; i < playerList.Count; ++i)
            {
                outText.Append((int)playerList[i].Color).Append(':').Append(playerList[i].Control).Append(i + 1 < playerList.Count ? ',' : '\n');
            }

            if (playerList.Count == 0)
            {
                outText.Append('\n');
            }
        }

        // Game::GetStep4Player (game_scenarioinfo.cpp:526-529) with the 36 px player type width.
        outText.Append("[step4]\n");
        for (int total = 1; total <= 6; ++total)
        {
            for (int current = 0; current < total; ++current)
            {
                outText.Append(NewGameFlow.GetStep4Player(current, 36, total)).Append(current + 1 < total ? ',' : '\n');
            }
        }

        // Player count modes (game_newgame.cpp:70-76).
        outText.Append("[playercount]\n");
        for (int i = 0; i < NewGameFlow.PlayerCountOptions; ++i)
        {
            outText.Append(2 + i).Append('\n');
        }

        // Campaign map presence helper (Maps::tryGetMatchingFile, maps_fileinfo.cpp:800-822).
        outText.Append("[campaign]\n");
        foreach (string name in new[] { "camp1_01.hxc", "camp1_01.h2c", "missing.hxc" })
        {
            bool present = TryGetMatchingFile(name, gameRoot, out string match);
            outText.Append(name).Append('=').Append(present ? '1' : '0').Append(present ? Path.GetFileName(match) : string.Empty).Append('\n');
        }

        return outText.ToString();
    }

    /// <summary><c>Maps::tryGetMatchingFile</c> (maps_fileinfo.cpp:800-822): case-insensitive lookup of a file name in the maps directory.</summary>
    private static bool TryGetMatchingFile(string fileName, string gameRoot, out string match)
    {
        match = string.Empty;
        string mapsDirectory = Path.Combine(gameRoot, "Maps");
        if (!Directory.Exists(mapsDirectory))
        {
            return false;
        }

        foreach (string file in Directory.EnumerateFiles(mapsDirectory))
        {
            if (string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
            {
                match = file;
                return true;
            }
        }

        return false;
    }
}

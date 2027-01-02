using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;
using System.Text;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M3.2 acceptance: the New Game menu frame (game_newgame.cpp:416-498) and the scenario info
/// dialog frame (game_scenarioinfo.cpp:173-331) drawn by <see cref="NewGameMenuDialog"/> and
/// <see cref="ScenarioInfoDialog"/> must be byte for byte identical to
/// <c>fh2_reference newgame</c>, and the rating / player / step-4-player / campaign data must
/// match <c>fh2_newgame_dump</c>.
/// </summary>
[Collection("GlobalUiState")]
public sealed class NewGameReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    [Fact]
    public void NewGameFrames_MatchTheReferenceExporter()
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

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-newgame-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            Assert.True(RunReference(reference, ["newgame", archive, outputDirectory]), "the reference exporter 'newgame' command failed");
            string referenceMenuBmp = Path.Combine(outputDirectory, "newgame-menu.bmp");
            string referenceInfoBmp = Path.Combine(outputDirectory, "scenario-info.bmp");
            Assert.True(File.Exists(referenceMenuBmp));
            Assert.True(File.Exists(referenceInfoBmp));

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);
            byte[] kbPal = bundle!.GetDataFromAggFile("KB.PAL");
            Assert.Equal(768, kbPal.Length);
            ImageOps.SetRgbGamePalette(kbPal);
            Palette palette = Palette.FromGamePalette(kbPal);

            FHeroes2.Assets.H2D.H2DImages.OpenFile(h2d);

            string gameRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(archive))!)!;
            string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

            Settings settings = new(new GameText());
            settings.SetGameLanguage(string.Empty);
            assets.CurrentLanguage = SupportedLanguage.English;

            // --- New Game menu frame (game_newgame.cpp:416-498) ---
            {
                PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                NewGameMenuDialog.DrawDialog(assets, display, settings, isSuccessionWarsCampaignPresent: true);

                byte[] expected = ReadBmpPixels(File.ReadAllBytes(referenceMenuBmp));
                Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);
            }

            // --- Scenario info frame (game_scenarioinfo.cpp:173-331) ---
            {
                List<FileInfo> maps = MapFiles.GetAllMapFileInfos(1, programPath);
                Assert.NotEmpty(maps);

                FileInfo mapInfo = maps[0];
                Players players = new();
                players.Init(mapInfo);
                NewGameFlow.UpdatePlayers(players, 1);
                settings.SetCurrentMapInfo(mapInfo);

                PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                ScenarioInfoDialog.DrawDialog(assets, display, settings, players, maps, mapInfo);

                byte[] expected = ReadBmpPixels(File.ReadAllBytes(referenceInfoBmp));
                Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);
            }

            // --- data blocks: same content as the probe's newgame.txt ---
            StringBuilder text = new();
            AppendDataText(text, settings, gameRoot, programPath);
            string probeText = text.ToString();

            string dumpExporter = Path.Combine(gameRoot, "tools-output", "reference", "fh2_newgame_dump.exe");
            if (!File.Exists(dumpExporter))
            {
                dumpExporter = Path.Combine(Path.GetDirectoryName(reference)!, "fh2_newgame_dump.exe");
            }

            if (File.Exists(dumpExporter))
            {
                List<FileInfo> maps = MapFiles.GetAllMapFileInfos(1, programPath);
                string dumpFile = Path.Combine(outputDirectory, "newgame-dump.txt");
                Assert.True(RunReference(dumpExporter, [archive, maps[0].Filename, dumpFile]), "fh2_newgame_dump failed");
                string dumpText = File.ReadAllText(dumpFile).Replace("\r\n", "\n");
                Assert.Equal(dumpText, probeText.Replace("\r\n", "\n"));
            }
        }
        finally
        {
            UiText.Current = previousText;
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>Mirror of the newgame.txt content built by '<c>newgame</c>' (NewGameProbe.BuildDataText).</summary>
    private static void AppendDataText(StringBuilder text, Settings settings, string gameRoot, string programPath)
    {
        // Rating table (Game::GetRating, game.cpp:358-395): 5 game difficulties x 5 map difficulties.
        int savedGameDifficulty = settings.GameDifficulty();
        text.Append("[rating]\n");
        for (int gameDifficulty = (int)DifficultyLevel.EASY; gameDifficulty <= (int)DifficultyLevel.IMPOSSIBLE; ++gameDifficulty)
        {
            settings.SetGameDifficulty(gameDifficulty);
            for (int map = (int)DifficultyLevel.EASY; map <= (int)DifficultyLevel.IMPOSSIBLE; ++map)
            {
                FileInfo fi = settings.GetCurrentMapInfo();
                fi.Difficulty = map;
                settings.SetCurrentMapInfo(fi);
                text.Append(NewGameFlow.GetRating(settings)).Append(map == (int)DifficultyLevel.IMPOSSIBLE ? '\n' : ',');
            }
        }

        settings.SetGameDifficulty(savedGameDifficulty);

        // Player table for 1..6 human players.
        text.Append("[players]\n");
        for (int players = 1; players <= 6; ++players)
        {
            List<FileInfo> maps = MapFiles.GetAllMapFileInfos(players, programPath);
            if (maps.Count == 0)
            {
                text.Append("players=").Append(players).Append(" count=0\n");
                continue;
            }

            settings.SetGameType(players == 1 ? GameModes.Standard : GameModes.HotSeat);
            FileInfo fi = maps[0];
            settings.SetCurrentMapInfo(fi);
            Players playerList = new();
            playerList.Init(fi);
            text.Append("players=").Append(players).Append(" map=").Append(Path.GetFileName(fi.Filename)).Append(" color=").Append(fi.ColorsAvailableForHumans)
                .Append(" controls=");
            for (int i = 0; i < playerList.Count; ++i)
            {
                text.Append((int)playerList[i].Color).Append(':').Append(playerList[i].Control).Append(i + 1 < playerList.Count ? ',' : '\n');
            }

            if (playerList.Count == 0)
            {
                text.Append('\n');
            }
        }

        // Game::GetStep4Player (game_scenarioinfo.cpp:526-529) with the 36 px player type width.
        text.Append("[step4]\n");
        for (int total = 1; total <= 6; ++total)
        {
            for (int current = 0; current < total; ++current)
            {
                text.Append(NewGameFlow.GetStep4Player(current, 36, total)).Append(current + 1 < total ? ',' : '\n');
            }
        }

        // Player count modes (game_newgame.cpp:70-76).
        text.Append("[playercount]\n");
        for (int i = 0; i < NewGameFlow.PlayerCountOptions; ++i)
        {
            text.Append(2 + i).Append('\n');
        }

        // Campaign map presence helper (Maps::tryGetMatchingFile, maps_fileinfo.cpp:800-822).
        text.Append("[campaign]\n");
        foreach (string name in new[] { "camp1_01.hxc", "camp1_01.h2c", "missing.hxc" })
        {
            bool present = TryGetMatchingFile(name, gameRoot, out string match);
            text.Append(name).Append('=').Append(present ? '1' : '0').Append(present ? Path.GetFileName(match) : string.Empty).Append('\n');
        }
    }

    /// <summary><c>Maps::tryGetMatchingFile</c> (maps_fileinfo.cpp:800-822): case-insensitive lookup in the maps directory.</summary>
    private static bool TryGetMatchingFile(string fileName, string gameRoot, out string match)
    {
        match = string.Empty;
        string mapsDirectory = Path.Combine(gameRoot, "Maps");
        if (!Directory.Exists(mapsDirectory))
        {
            return false;
        }

        string lower = fileName.ToLowerInvariant();
        foreach (string entry in Directory.EnumerateFiles(mapsDirectory))
        {
            if (string.Equals(Path.GetFileName(entry).ToLowerInvariant(), lower, StringComparison.Ordinal))
            {
                match = entry;
                return true;
            }
        }

        return false;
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

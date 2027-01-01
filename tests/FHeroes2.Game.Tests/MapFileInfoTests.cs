using System.Diagnostics;
using System.Text;
using FHeroes2.Assets;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using MapInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M2.7a tests: the MP2 map info header reader (<c>Maps::FileInfo::readMP2Map</c>,
/// maps_fileinfo.cpp:192-360) and the scenario map list (<c>Maps::getAllMapFileInfos</c>,
/// maps_fileinfo.cpp:728-750). The list of the reference maps is compared byte for byte with
/// <c>fh2_reference maps</c> (also runnable through <c>tools/scripts/CompareMapsWithReference.ps1</c>).
/// </summary>
public sealed class MapFileInfoTests
{
    [Fact]
    public void PlayerColorsAndRaceAndDifficultyHelpersMatchTheReference()
    {
        Assert.Equal(0x3F, PlayerColors.All);
        Assert.Equal(6, PlayerColors.Count(PlayerColors.All));
        Assert.Equal(3, PlayerColors.Count(0x07));
        Assert.Equal(0, PlayerColors.Count(0x40));
        Assert.Equal(PlayerColor.BLUE, PlayerColors.GetFirst(0x3F));
        Assert.Equal(PlayerColor.PURPLE, PlayerColors.GetFirst(0x20));
        Assert.Equal(PlayerColor.NONE, PlayerColors.GetFirst(0));
        Assert.Equal(PlayerColor.RED, PlayerColors.IndexToColor(2));
        Assert.Equal(2, PlayerColors.GetIndex(PlayerColor.RED));
        Assert.Equal(PlayerColor.NONE, PlayerColors.IndexToColor(6));
        Assert.Equal(6, PlayerColors.GetIndex(PlayerColor.NONE));
        Assert.Equal([PlayerColor.BLUE, PlayerColor.GREEN, PlayerColor.RED, PlayerColor.YELLOW, PlayerColor.ORANGE, PlayerColor.PURPLE], PlayerColors.ToList(0x3F));

        Assert.Equal(Race.KNGT, Race.IndexToRace(0));
        Assert.Equal(Race.RAND, Race.IndexToRace(7));
        Assert.Equal(Race.NONE, Race.IndexToRace(8));

        Assert.Equal("Easy", Difficulty.String((int)DifficultyLevel.EASY, new FHeroes2.Assets.Localization.GameText()));
        Assert.Equal("Impossible", Difficulty.String((int)DifficultyLevel.IMPOSSIBLE, new FHeroes2.Assets.Localization.GameText()));
        Assert.Equal("Unknown", Difficulty.String(9, new FHeroes2.Assets.Localization.GameText()));
    }

    [Fact]
    public void InvalidMp2FilesAreRejected()
    {
        string directory = Path.Combine(Path.GetTempPath(), "fh2-maps-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string badMagic = Path.Combine(directory, "badmagic.mp2");
            File.WriteAllBytes(badMagic, new byte[500]);
            Assert.False(new MapInfo().ReadMp2Map(badMagic, false));

            string missing = Path.Combine(directory, "missing.mp2");
            Assert.False(new MapInfo().ReadMp2Map(missing, false));

            // A valid magic and difficulty but no human colours: valid only for the editor.
            byte[] header = new byte[428];
            header[0] = 0x5C;
            header[4] = 1; // difficulty NORMAL
            header[6] = 36;
            header[7] = 36;
            header[58] = (byte)'M';
            header[59] = (byte)'a';
            header[60] = (byte)'p';
            string noHumans = Path.Combine(directory, "nohumans.mp2");
            File.WriteAllBytes(noHumans, header);
            Assert.False(new MapInfo().ReadMp2Map(noHumans, false));
            MapInfo info = new();
            Assert.True(info.ReadMp2Map(noHumans, true));
            Assert.Equal("Map", info.Name);
            Assert.Equal(36, info.Width);
            Assert.Equal((int)DifficultyLevel.NORMAL, info.Difficulty);
            Assert.Equal(0, info.ColorsAvailableForHumans);
            Assert.Equal(GameVersion.SUCCESSION_WARS, info.Version);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void MapList_MatchesTheReferenceExporter()
    {
        string? reference = FindFile("tools-output/reference/fh2_reference.exe");
        string? archive = FindFile("ref/fh2/Data/Heroes2.agg");
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), "fh2-maps-compare-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outputDirectory);
        string previousData = Environment.GetEnvironmentVariable("FHEROES2_DATA") ?? string.Empty;
        try
        {
            Assert.True(RunReference(reference, ["maps", archive, outputDirectory]), "the reference exporter 'maps' command failed");
            byte[] referenceBytes = File.ReadAllBytes(Path.Combine(outputDirectory, "maps.txt"));
            string referenceText = Encoding.Latin1.GetString(referenceBytes);

            // The game root of the reference exporter is FHEROES2_DATA = parent of the archive folder.
            string dataDir = Path.GetDirectoryName(Path.GetFullPath(archive))!;
            string gameRoot = Path.GetDirectoryName(dataDir)!;
            string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

            StringBuilder text = new();
            for (int humanPlayerCount = 1; humanPlayerCount <= 6; ++humanPlayerCount)
            {
                List<MapInfo> maps = MapFiles.GetAllMapFileInfos(humanPlayerCount, programPath);
                text.Append("[players=").Append(humanPlayerCount).Append("]\n");
                text.Append("count=").Append(maps.Count).Append('\n');
                foreach (MapInfo fi in maps)
                {
                    text.Append(Path.GetFileName(fi.Filename)).Append('\t').Append(fi.Name).Append('\t').Append(fi.Description).Append('\t')
                        .Append(fi.Width).Append('\t').Append(fi.Height).Append('\t').Append(fi.Difficulty).Append('\t')
                        .Append(fi.KingdomColors).Append('\t').Append(fi.ColorsAvailableForHumans).Append('\t').Append(fi.ColorsAvailableForComp).Append('\t')
                        .Append(fi.ColorsOfRandomRaces).Append('\t').Append(fi.VictoryConditionType).Append('\t').Append(fi.CompAlsoWins ? 1 : 0).Append('\t')
                        .Append(fi.AllowNormalVictory ? 1 : 0).Append('\t').Append(fi.VictoryConditionParams[0]).Append('\t').Append(fi.VictoryConditionParams[1]).Append('\t')
                        .Append(fi.LossConditionType).Append('\t').Append(fi.LossConditionParams[0]).Append('\t').Append(fi.LossConditionParams[1]).Append('\t')
                        .Append(fi.StartWithHeroInFirstCastle ? 1 : 0).Append('\t').Append((int)fi.Version).Append('\t');
                    for (int i = 0; i < MapInfo.MaxNumOfPlayers; ++i)
                    {
                        text.Append(fi.Races[i]).Append(i + 1 < MapInfo.MaxNumOfPlayers ? ',' : '\t');
                    }

                    for (int i = 0; i < MapInfo.MaxNumOfPlayers; ++i)
                    {
                        text.Append(fi.Unions[i]).Append(i + 1 < MapInfo.MaxNumOfPlayers ? ',' : '\n');
                    }
                }
            }

            Assert.Equal(referenceText, text.ToString());
            Assert.Contains("count=58", referenceText);
            Assert.Contains("count=38", referenceText);
        }
        finally
        {
            Environment.SetEnvironmentVariable("FHEROES2_DATA", string.IsNullOrEmpty(previousData) ? null : previousData);
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void MapFilesListAllValidMp2MapsOfTheReferenceData()
    {
        string? archive = FindFile("ref/fh2/Data/Heroes2.agg");
        if (archive is null)
        {
            return;
        }

        string gameRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(archive))!)!;
        string programPath = Path.Combine(gameRoot, "fh2_reference.exe");
        List<MapInfo> maps = MapFiles.GetAllMapFileInfos(1, programPath);
        Assert.Equal(58, maps.Count);

        // Sorted by map name (case-insensitive, signed byte order).
        for (int i = 1; i < maps.Count; ++i)
        {
            Assert.True(MapInfo.CompareByMapName(maps[i - 1], maps[i]) <= 0);
        }

        // Every map has the minimum size and a non-empty name.
        foreach (MapInfo fi in maps)
        {
            Assert.True(fi.Width >= 36 && fi.Height >= 36);
            Assert.NotEmpty(fi.Name);
            Assert.True(fi.ColorsAvailableForHumans != 0);
            Assert.Equal(GameVersion.SUCCESSION_WARS, fi.Version);
        }
    }

    private static string? FindFile(string relativePath)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, relativePath.Replace('/', Path.DirectorySeparatorChar));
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

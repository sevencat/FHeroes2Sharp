using System.Text;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Lists the scenario maps the way the <c>maps</c> command of tools/reference/fh2_reference.cpp
/// does: calls <see cref="MapFiles.GetAllMapFileInfos"/> for 1..6 human players and writes the
/// fields of every listed map into '&lt;outDir&gt;/maps.txt'. The game root is derived from the
/// archive path ('&lt;root&gt;/Data/Heroes2.agg' -&gt; '&lt;root&gt;') and passed as the
/// "location of the application" root directory.
/// </summary>
internal static class MapsProbe
{
    public static int Run(string outputDirectory, string archivePath)
    {
        string dataDir = Path.GetDirectoryName(Path.GetFullPath(archivePath)) ?? string.Empty;
        string gameRoot = Path.GetDirectoryName(dataDir) ?? string.Empty;

        // Settings::GetRootDirs: the parent directory of the program path is the application root.
        // Passing a fake program path inside the game root keeps the roots equal to the reference
        // probe's (the reference sets FHEROES2_DATA to the game root instead).
        string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

        Directory.CreateDirectory(outputDirectory);

        StringBuilder outText = new();
        for (int humanPlayerCount = 1; humanPlayerCount <= 6; ++humanPlayerCount)
        {
            List<FileInfo> maps = MapFiles.GetAllMapFileInfos(humanPlayerCount, programPath);

            outText.Append("[players=").Append(humanPlayerCount).Append("]\n");
            outText.Append("count=").Append(maps.Count).Append('\n');

            foreach (FileInfo fi in maps)
            {
                outText.Append(Path.GetFileName(fi.Filename)).Append('\t').Append(fi.Name).Append('\t').Append(fi.Description).Append('\t')
                    .Append(fi.Width).Append('\t').Append(fi.Height).Append('\t').Append(fi.Difficulty).Append('\t')
                    .Append(fi.KingdomColors).Append('\t').Append(fi.ColorsAvailableForHumans).Append('\t').Append(fi.ColorsAvailableForComp).Append('\t')
                    .Append(fi.ColorsOfRandomRaces).Append('\t').Append(fi.VictoryConditionType).Append('\t').Append(fi.CompAlsoWins ? 1 : 0).Append('\t')
                    .Append(fi.AllowNormalVictory ? 1 : 0).Append('\t').Append(fi.VictoryConditionParams[0]).Append('\t').Append(fi.VictoryConditionParams[1]).Append('\t')
                    .Append(fi.LossConditionType).Append('\t').Append(fi.LossConditionParams[0]).Append('\t').Append(fi.LossConditionParams[1]).Append('\t')
                    .Append(fi.StartWithHeroInFirstCastle ? 1 : 0).Append('\t').Append((int)fi.Version).Append('\t');
                for (int i = 0; i < FileInfo.MaxNumOfPlayers; ++i)
                {
                    outText.Append(fi.Races[i]).Append(i + 1 < FileInfo.MaxNumOfPlayers ? ',' : '\t');
                }

                for (int i = 0; i < FileInfo.MaxNumOfPlayers; ++i)
                {
                    outText.Append(fi.Unions[i]).Append(i + 1 < FileInfo.MaxNumOfPlayers ? ',' : '\n');
                }
            }
        }

        // Names and descriptions are single byte code page strings (CP1252 / CP936 bytes): write
        // the bytes back unchanged so the file matches the raw byte output of the reference.
        File.WriteAllBytes(Path.Combine(outputDirectory, "maps.txt"), Encoding.Latin1.GetBytes(outText.ToString()));

        Console.WriteLine($"Wrote maps.txt to '{outputDirectory}'.");
        return 0;
    }
}

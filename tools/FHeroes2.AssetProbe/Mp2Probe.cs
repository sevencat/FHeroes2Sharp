using System.Text;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.AssetProbe;

/// <summary>
/// M3.1 comparison: reads an MP2/MX2 map with <see cref="Mp2File"/> and prints the same text
/// summary as <c>fh2_mp2_dump &lt;map&gt; &lt;out&gt;</c> (tools/reference/fh2_mp2_dump.cpp), which
/// uses the real maps_fileinfo.cpp / mp2_helper.cpp and the World::LoadMapMP2 layout.
/// Usage: FHeroes2.AssetProbe mp2 &lt;map&gt; &lt;OUT.txt&gt; | mp2 &lt;MAPDIR&gt; &lt;OUTDIR&gt;.
/// </summary>
internal static class Mp2Probe
{
    public static int Run(string inputPath, string outputPath)
    {
        if (Directory.Exists(inputPath))
        {
            Directory.CreateDirectory(outputPath);
            List<string> maps = Directory.EnumerateFiles(inputPath)
                .Where(path => path.EndsWith(".mp2", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".mx2", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToList();

            foreach (string map in maps)
            {
                string? text = BuildSummary(map);
                if (text is null)
                {
                    Console.Error.WriteLine($"error: unable to parse '{map}'.");
                    return 1;
                }

                File.WriteAllBytes(Path.Combine(outputPath, Path.GetFileNameWithoutExtension(map) + ".txt"), Encoding.Latin1.GetBytes(text));
            }

            Console.WriteLine($"Wrote {maps.Count} MP2 dumps to '{outputPath}'.");
            return 0;
        }

        string? summary = BuildSummary(inputPath);
        if (summary is null)
        {
            Console.Error.WriteLine($"error: unable to parse '{inputPath}'.");
            return 1;
        }

        string? directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(outputPath, Encoding.Latin1.GetBytes(summary));
        Console.WriteLine($"Wrote '{outputPath}'.");
        return 0;
    }

    /// <summary>The summary text, identical to the output of fh2_mp2_dump.cpp.</summary>
    internal static string? BuildSummary(string mapPath)
    {
        byte[] data;
        try
        {
            data = File.ReadAllBytes(mapPath);
        }
        catch (IOException)
        {
            return null;
        }

        Mp2File? map = Mp2File.Parse(data, mapPath);
        if (map is null)
        {
            return null;
        }

        FileInfo info = map.Info;
        StringBuilder outText = new();
        outText.Append("file=").Append(Path.GetFileName(mapPath)).Append('\n');
        outText.Append("name=").Append(info.Name).Append('\n')
            .Append("description=").Append(info.Description).Append('\n')
            .Append("width=").Append(info.Width).Append('\n')
            .Append("height=").Append(info.Height).Append('\n')
            .Append("difficulty=").Append(info.Difficulty).Append('\n')
            .Append("kingdom=").Append(info.KingdomColors).Append('\n')
            .Append("human=").Append(info.ColorsAvailableForHumans).Append('\n')
            .Append("comp=").Append(info.ColorsAvailableForComp).Append('\n')
            .Append("randomRaces=").Append(info.ColorsOfRandomRaces).Append('\n')
            .Append("vc=").Append(info.VictoryConditionType).Append('\n')
            .Append("compAlsoWins=").Append(info.CompAlsoWins ? 1 : 0).Append('\n')
            .Append("allowNormalVictory=").Append(info.AllowNormalVictory ? 1 : 0).Append('\n')
            .Append("vcp=").Append(info.VictoryConditionParams[0]).Append(',').Append(info.VictoryConditionParams[1]).Append('\n')
            .Append("lc=").Append(info.LossConditionType).Append('\n')
            .Append("lcp=").Append(info.LossConditionParams[0]).Append(',').Append(info.LossConditionParams[1]).Append('\n')
            .Append("startWithHero=").Append(info.StartWithHeroInFirstCastle ? 1 : 0).Append('\n')
            .Append("version=").Append((int)info.Version).Append('\n')
            .Append("races=");
        for (int i = 0; i < FileInfo.MaxNumOfPlayers; ++i)
        {
            outText.Append(info.Races[i]).Append(i + 1 < FileInfo.MaxNumOfPlayers ? ',' : '\n');
        }

        outText.Append("unions=");
        for (int i = 0; i < FileInfo.MaxNumOfPlayers; ++i)
        {
            outText.Append(info.Unions[i]).Append(i + 1 < FileInfo.MaxNumOfPlayers ? ',' : '\n');
        }

        outText.Append("lastObjectUid=").Append(map.LastObjectUid).Append('\n');
        outText.Append("mapWidth=").Append(map.Width).Append('\n').Append("mapHeight=").Append(map.Height).Append('\n');
        outText.Append("addonCount=").Append(map.AddonCount).Append('\n');
        outText.Append("afterAddon=").Append(map.AfterAddonOffset).Append('\n');

        Mp2Tile first = map.Tiles[0];
        Mp2Tile last = map.Tiles[^1];
        outText.Append("tile0=").Append(TileLine(first.Info)).Append('\n');
        outText.Append("tileLast=").Append(TileLine(last.Info)).Append('\n');

        int tilesWithAddons = 0;
        int[] histogram = new int[256];
        foreach (Mp2Tile tile in map.Tiles)
        {
            if (tile.Info.NextAddonIndex > 0)
            {
                ++tilesWithAddons;
            }

            ++histogram[tile.Info.MapObjectType];
        }

        outText.Append("tilesWithAddons=").Append(tilesWithAddons).Append('\n');

        outText.Append("objectTypes=");
        bool firstType = true;
        for (int i = 0; i < 256; ++i)
        {
            if (histogram[i] == 0)
            {
                continue;
            }

            if (!firstType)
            {
                outText.Append(';');
            }

            outText.Append(i).Append(':').Append(histogram[i]);
            firstType = false;
        }

        outText.Append('\n');

        // Addon chain of the first tile with addons (world_loadmap.cpp:285-307).
        for (int i = 0; i < map.Tiles.Count; ++i)
        {
            if (map.Tiles[i].Info.NextAddonIndex == 0)
            {
                continue;
            }

            outText.Append("firstAddonTile=").Append(i).Append('\n');
            StringBuilder chain = new();
            int addonIndex = map.Tiles[i].Info.NextAddonIndex;
            HashSet<int> visited = [];
            while (addonIndex > 0 && addonIndex < map.Addons.Count && visited.Add(addonIndex))
            {
                Mp2AddonInfo a = map.Addons[addonIndex];
                if (chain.Length > 0)
                {
                    chain.Append(';');
                }

                chain.Append(addonIndex).Append(',').Append(a.NextAddonIndex).Append(',').Append(a.ObjectNameN1).Append(',').Append(a.BottomIcnImageIndex).Append(',')
                    .Append(a.QuantityN).Append(',').Append(a.ObjectNameN2).Append(',').Append(a.TopIcnImageIndex).Append(',').Append(a.Level1ObjectUid).Append(',')
                    .Append(a.Level2ObjectUid);
                addonIndex = a.NextAddonIndex;
            }

            outText.Append("chain=").Append(chain).Append('\n');
            break;
        }

        outText.Append("castles=");
        {
            StringBuilder line = new();
            foreach (Mp2Position position in map.Castles)
            {
                if (position.IsEmpty)
                {
                    continue;
                }

                if (line.Length > 0)
                {
                    line.Append(';');
                }

                line.Append(position.X).Append(',').Append(position.Y).Append(',').Append(position.Type);
            }

            outText.Append(line).Append('\n');
        }

        outText.Append("capture=");
        {
            StringBuilder line = new();
            foreach (Mp2Position position in map.CaptureObjects)
            {
                if (position.IsEmpty)
                {
                    continue;
                }

                if (line.Length > 0)
                {
                    line.Append(';');
                }

                line.Append(position.X).Append(',').Append(position.Y).Append(',').Append(position.Type);
            }

            outText.Append(line).Append('\n');
        }

        outText.Append("obeliskCount=").Append(map.ObeliskCount).Append('\n');
        outText.Append("infoBlockCount=").Append(map.InfoBlockCount).Append('\n');

        outText.Append("infoBlocks=");
        {
            StringBuilder line = new();
            foreach (Mp2InfoBlock block in map.InfoBlocks)
            {
                if (line.Length > 0)
                {
                    line.Append(';');
                }

                line.Append(block.Index).Append(':').Append(block.Data.Length).Append(':').Append((block.Data.Length > 0 ? block.Data[0] : (byte)0).ToString("X8"));
            }

            outText.Append(line).Append('\n');
        }

        outText.Append("endOffset=").Append(map.EndOffset).Append('\n');
        return outText.ToString();
    }

    private static string TileLine(Mp2TileInfo t) =>
        string.Join(",", t.TerrainImageIndex, t.ObjectName1, t.BottomIcnImageIndex, t.Quantity1, t.Quantity2, t.ObjectName2, t.TopIcnImageIndex, t.TerrainFlags,
            t.MapObjectType, t.NextAddonIndex, t.Level1ObjectUid, t.Level2ObjectUid);
}

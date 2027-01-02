using System.Text;
using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.AssetProbe;

/// <summary>
/// M4.1c comparison: loads a map with <see cref="World.LoadMapMP2"/> and prints the world
/// summary (tile main object type histogram, object part counts, distinct UIDs, castle /
/// capture tables, map objects, timed events, rumors) identical to <c>fh2_world_dump</c>.
/// Usage: FHeroes2.AssetProbe world &lt;map.mp2|map.mx2&gt; &lt;OUT.txt&gt;
/// </summary>
internal static class WorldProbe
{
    public static int Run(string mapPath, string outPath)
    {
        StringBuilder outText = new();
        outText.Append("file=").Append(Path.GetFileName(mapPath)).Append('\n');

        Mp2File? mp2 = Mp2File.Read(mapPath);
        if (mp2 is null)
        {
            Console.Error.WriteLine($"error: unable to read '{mapPath}'.");
            return 1;
        }

        World world = World.Get();
        bool isOriginalMp2File = mp2.Info.Version == GameVersion.SUCCESSION_WARS;
        bool loaded = world.LoadMapMP2(mapPath, isOriginalMp2File);

        outText.Append("lastObjectUid=").Append(mp2.LastObjectUid).Append('\n');
        outText.Append("width=").Append(mp2.Width).Append('\n');
        outText.Append("height=").Append(mp2.Height).Append('\n');

        if (!loaded)
        {
            outText.Append("loaded=false\n");
            File.WriteAllText(outPath, outText.ToString(), Encoding.Latin1);
            return 0;
        }

        SortedDictionary<int, uint> typeHistogram = [];
        ulong groundParts = 0;
        ulong topParts = 0;
        HashSet<uint> allUids = [];
        uint maxUid = 0;

        foreach (Tile tile in world.Tiles)
        {
            int type = (int)tile.GetMainObjectType();
            typeHistogram.TryGetValue(type, out uint count);
            typeHistogram[type] = count + 1;

            ObjectPart mainPart = tile.MainObjectPart;
            if (mainPart.Uid != 0)
            {
                allUids.Add(mainPart.Uid);
                maxUid = Math.Max(maxUid, mainPart.Uid);
            }

            foreach (ObjectPart part in tile.GroundObjectParts)
            {
                ++groundParts;
                if (part.Uid != 0)
                {
                    allUids.Add(part.Uid);
                    maxUid = Math.Max(maxUid, part.Uid);
                }
            }

            foreach (ObjectPart part in tile.TopObjectParts)
            {
                ++topParts;
                if (part.Uid != 0)
                {
                    allUids.Add(part.Uid);
                    maxUid = Math.Max(maxUid, part.Uid);
                }
            }
        }

        outText.Append("mainTypes=");
        bool first = true;
        foreach (KeyValuePair<int, uint> pair in typeHistogram)
        {
            if (!first)
            {
                outText.Append(';');
            }

            outText.Append(pair.Key).Append(':').Append(pair.Value);
            first = false;
        }

        outText.Append('\n');
        outText.Append("parts=ground:").Append(groundParts).Append(",top:").Append(topParts).Append('\n');
        outText.Append("distinctUids=").Append(allUids.Count).Append('\n');
        outText.Append("maxUid=").Append(maxUid).Append('\n');

        outText.Append("castles=");
        bool firstCastle = true;
        foreach (Castle castle in world.Castles.All)
        {
            if (!firstCastle)
            {
                outText.Append(';');
            }

            outText.Append(castle.GetCenter().X).Append(',').Append(castle.GetCenter().Y).Append(',').Append(castle.GetRace());
            firstCastle = false;
        }

        outText.Append('\n');

        outText.Append("captured=");
        bool firstCapture = true;
        foreach (KeyValuePair<int, CapturedObject> pair in world.CapturedObjects)
        {
            if (!firstCapture)
            {
                outText.Append(';');
            }

            outText.Append(pair.Key).Append(':').Append((int)pair.Value.ObjectType).Append(':').Append((int)pair.Value.Color);
            firstCapture = false;
        }

        outText.Append('\n');

        // The map objects sorted by UID (signs, events, sphinxes) with their kind.
        outText.Append("mapObjects=");
        bool firstObject = true;
        foreach (MapBaseObject obj in world.MapObjects.All.OrderBy(o => o.GetUID()))
        {
            string kind = obj switch
            {
                MapSign => "sign",
                MapEvent => "event",
                MapSphinx => "sphinx",
                _ => "other",
            };

            if (!firstObject)
            {
                outText.Append(';');
            }

            outText.Append(obj.GetUID()).Append(':').Append(kind);
            firstObject = false;
        }

        outText.Append('\n');
        outText.Append("eventDates=").Append(world.EventsDate.Count).Append('\n');
        outText.Append("rumors=").Append(world.CustomRumors.Count).Append('\n');
        outText.Append("loaded=true\n");

        File.WriteAllText(outPath, outText.ToString(), Encoding.Latin1);
        return 0;
    }
}

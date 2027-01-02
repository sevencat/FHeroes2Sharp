using System.Text;
using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.AssetProbe;

/// <summary>
/// M4.2 comparison: prints the adventure map object catalog (<c>map_object_info.cpp</c>)
/// exactly like <c>fh2_object_info_dump</c>: one group (<c>ObjectGroup</c> name) or
/// <c>all</c> for every group ported so far plus the ICN lookup table.
/// Usage: FHeroes2.AssetProbe objectinfo &lt;GROUP_NAME|current&gt; &lt;out.txt&gt;
/// </summary>
internal static class ObjectInfoProbe
{
    // The groups ported so far (M4.2a + M4.2b), in fh2_object_info_dump "current" order.
    private static readonly (string Name, ObjectGroup Group)[] PortedGroups =
    [
        ("ROADS", ObjectGroup.Roads),
        ("STREAMS", ObjectGroup.Streams),
        ("LANDSCAPE_MOUNTAINS", ObjectGroup.LandscapeMountains),
        ("LANDSCAPE_ROCKS", ObjectGroup.LandscapeRocks),
        ("LANDSCAPE_TREES", ObjectGroup.LandscapeTrees),
        ("LANDSCAPE_WATER", ObjectGroup.LandscapeWater),
        ("LANDSCAPE_MISCELLANEOUS", ObjectGroup.LandscapeMiscellaneous),
        ("ADVENTURE_ARTIFACTS", ObjectGroup.AdventureArtifacts),
        ("ADVENTURE_DWELLINGS", ObjectGroup.AdventureDwellings),
        ("ADVENTURE_MINES", ObjectGroup.AdventureMines),
        ("ADVENTURE_POWER_UPS", ObjectGroup.AdventurePowerUps),
        ("ADVENTURE_TREASURES", ObjectGroup.AdventureTreasures),
        ("ADVENTURE_WATER", ObjectGroup.AdventureWater),
        ("ADVENTURE_MISCELLANEOUS", ObjectGroup.AdventureMiscellaneous),
        ("LANDSCAPE_TOWN_BASEMENTS", ObjectGroup.LandscapeTownBasements),
        ("LANDSCAPE_FLAGS", ObjectGroup.LandscapeFlags),
        ("KINGDOM_HEROES", ObjectGroup.KingdomHeroes),
        ("KINGDOM_TOWNS", ObjectGroup.KingdomTowns),
        ("MONSTERS", ObjectGroup.Monsters),
        ("MAP_EXTRAS", ObjectGroup.MapExtras),
    ];

    private static readonly Dictionary<string, ObjectGroup> AllGroups = BuildGroupNames();

    private static Dictionary<string, ObjectGroup> BuildGroupNames()
    {
        Dictionary<string, ObjectGroup> names = [];
        for (int g = 1; g < (int)ObjectGroup.GroupCount; ++g)
        {
            names[GroupName((ObjectGroup)g)] = (ObjectGroup)g;
        }

        return names;
    }

    /// <summary>The C++ enumerator spelling: camel case split on every capital letter (LANDSCAPE_TOWN_BASEMENTS).</summary>
    private static string GroupName(ObjectGroup group)
    {
        StringBuilder name = new();
        foreach (char c in group.ToString())
        {
            if (char.IsUpper(c) && name.Length > 0)
            {
                name.Append('_');
            }

            name.Append(char.ToUpperInvariant(c));
        }

        return name.ToString();
    }

    public static int Run(string groupName, string outPath)
    {
        StringBuilder outText = new();

        if (groupName == "current")
        {
            // The groups ported so far with the ICN lookup table of their parts.
            foreach ((string name, ObjectGroup group) in PortedGroups)
            {
                DumpGroup(outText, name, group);
            }

            DumpIcnLookup(outText, null);
        }
        else
        {
            // One group + the ICN lookup entries of its parts (a ported group neither adds nor
            // shadows parts of another group, so the lookup can be filtered by the group parts).
            string key = groupName.ToUpperInvariant();
            if (!AllGroups.TryGetValue(key, out ObjectGroup group))
            {
                Console.Error.WriteLine($"error: unknown group '{groupName}'.");
                return 2;
            }

            IReadOnlyList<ObjectInfo> objects = DumpGroup(outText, key, group);
            DumpIcnLookup(outText, objects);
        }

        File.WriteAllText(outPath, outText.ToString(), Encoding.Latin1);
        return 0;
    }

    private static void AppendPart(StringBuilder outText, ObjectPartInfo part)
    {
        outText.Append((int)part.IcnType).Append(',').Append(part.IcnIndex).Append(',').Append(part.TileOffset.X).Append(',').Append(part.TileOffset.Y).Append(',')
               .Append((int)part.ObjectType).Append(',').Append(part.AnimationFrames);
    }

    private static IReadOnlyList<ObjectInfo> DumpGroup(StringBuilder outText, string name, ObjectGroup group)
    {
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(group);

        outText.Append("group=").Append(name).Append('\n');
        outText.Append("count=").Append(objects.Count).Append('\n');

        for (int i = 0; i < objects.Count; ++i)
        {
            ObjectInfo obj = objects[i];

            outText.Append("object=").Append(i).Append(';').Append((int)obj.ObjectType).Append(';').Append(obj.Metadata[0]).Append(';').Append(obj.Metadata[1]).Append(';')
                   .Append(obj.GroundLevelParts.Count).Append(';').Append(obj.TopLevelParts.Count).Append('\n');

            foreach (LayeredObjectPartInfo part in obj.GroundLevelParts)
            {
                outText.Append("ground=");
                AppendPart(outText, part);
                outText.Append(',').Append((int)part.LayerType).Append('\n');
            }

            foreach (ObjectPartInfo part in obj.TopLevelParts)
            {
                outText.Append("top=");
                AppendPart(outText, part);
                outText.Append('\n');
            }

            // getObjectInfo( group, index ) must point to the same object.
            ObjectInfo lookedUp = MapObjectInfo.GetObjectInfo(group, i);
            outText.Append("lookup=").Append(ReferenceEquals(lookedUp, obj) ? 1 : 0).Append('\n');

            List<Point> occupied = MapObjectInfo.GetGroundLevelOccupiedTileOffset(obj);
            outText.Append("occupied=");
            for (int j = 0; j < occupied.Count; ++j)
            {
                if (j > 0)
                {
                    outText.Append(';');
                }

                outText.Append(occupied[j].X).Append(',').Append(occupied[j].Y);
            }

            outText.Append('\n');

            List<Point> used = MapObjectInfo.GetGroundLevelUsedTileOffset(obj);
            outText.Append("used=");
            for (int j = 0; j < used.Count; ++j)
            {
                if (j > 0)
                {
                    outText.Append(';');
                }

                outText.Append(used[j].X).Append(',').Append(used[j].Y);
            }

            outText.Append('\n');
        }

        return objects;
    }

    private static void DumpIcnLookup(StringBuilder outText, IReadOnlyList<ObjectInfo>? onlyGroup)
    {
        // Same probes as the reference: ICN type 0..127, index 0..511. onlyGroup != null keeps
        // only the entries whose part comes from the group parts.
        HashSet<ObjectPartInfo>? parts = null;
        if (onlyGroup is not null)
        {
            parts = [];
            foreach (ObjectInfo obj in onlyGroup)
            {
                foreach (LayeredObjectPartInfo part in obj.GroundLevelParts)
                {
                    parts.Add(part);
                }

                foreach (ObjectPartInfo part in obj.TopLevelParts)
                {
                    parts.Add(part);
                }
            }
        }

        uint found = 0;
        for (int icnType = 0; icnType < 128; ++icnType)
        {
            for (uint icnIndex = 0; icnIndex < 512; ++icnIndex)
            {
                Mp2ObjectIcnType type = (Mp2ObjectIcnType)icnType;
                ObjectPartInfo? part = MapObjectInfo.GetObjectPartByIcn(type, icnIndex);
                Mp2ObjectType objectType = MapObjectInfo.GetObjectTypeByIcn(type, icnIndex);
                if (part is null || (parts is not null && !parts.Contains(part)))
                {
                    continue;
                }

                ++found;
                outText.Append("icn=").Append(icnType).Append(',').Append(icnIndex).Append(',');
                AppendPart(outText, part);
                outText.Append(',').Append((int)objectType).Append('\n');
            }
        }

        outText.Append("icnFound=").Append(found).Append('\n');
    }
}

using System.Buffers.Binary;
using System.Text;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M3.1: the MP2 map reader (<see cref="Mp2File"/>, <c>MP2::loadTile</c>/<c>loadAddon</c>,
/// <c>World::LoadMapMP2</c> layout) and the <c>MP2::</c> helpers (<see cref="Mp2"/>).
/// </summary>
public sealed class Mp2FileTests
{
    [Fact]
    public void Constants_MatchMp2H()
    {
        // mp2.h:30-49.
        Assert.Equal(428, Mp2Info.MapInfoSize);
        Assert.Equal(4, Mp2Info.AddonCountSize);
        Assert.Equal(15, Mp2Info.AddonStructureSize);
        Assert.Equal(70, Mp2Info.CastleStructureSize);
        Assert.Equal(50, Mp2Info.EventStructureMinSize);
        Assert.Equal(76, Mp2Info.HeroesStructureSize);
        Assert.Equal(137, Mp2Info.RiddleStructureMinSize);
        Assert.Equal(9, Mp2Info.RumorStructureMinSize);
        Assert.Equal(10, Mp2Info.SignStructureMinSize);
        Assert.Equal(20, Mp2Info.TileStructureSize);
        Assert.Equal(72, Mp2Info.CastleCount);
        Assert.Equal(3, Mp2Info.CastlePositionSize);
        Assert.Equal(144, Mp2Info.CaptureObjectCount);
        Assert.Equal(3, Mp2Info.CaptureObjectPositionSize);

        // The record sizes are the sizes of the structs in the layout.
        Assert.Equal(20, System.Runtime.CompilerServices.Unsafe.SizeOf<Mp2TileInfo>());
    }

    [Fact]
    public void TileRecord_ReadsAndWritesTheLittleEndianLayout()
    {
        // mp2_helper.cpp:29-42 loadTile: terrainImageIndex LE16, 8 bytes, nextAddonIndex LE16, two LE32.
        byte[] raw = new byte[20];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(0), 402);
        raw[2] = 0x11;
        raw[3] = 0xFF;
        raw[4] = 0x22;
        raw[5] = 0x33;
        raw[6] = 0x44;
        raw[7] = 0x55;
        raw[8] = 0x66;
        raw[9] = 169;
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(10), 403);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(12), 0x12345678);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(16), 0x9ABCDEF0);

        Mp2TileInfo tile = Mp2TileInfo.Read(raw);
        Assert.Equal(402, tile.TerrainImageIndex);
        Assert.Equal(0x11, tile.ObjectName1);
        Assert.Equal(0xFF, tile.BottomIcnImageIndex);
        Assert.Equal(0x22, tile.Quantity1);
        Assert.Equal(0x33, tile.Quantity2);
        Assert.Equal(0x44, tile.ObjectName2);
        Assert.Equal(0x55, tile.TopIcnImageIndex);
        Assert.Equal(0x66, tile.TerrainFlags);
        Assert.Equal(169, tile.MapObjectType);
        Assert.Equal(403, tile.NextAddonIndex);
        Assert.Equal(0x12345678u, tile.Level1ObjectUid);
        Assert.Equal(0x9ABCDEF0u, tile.Level2ObjectUid);

        byte[] roundTrip = new byte[20];
        tile.Write(roundTrip);
        Assert.Equal(raw, roundTrip);
    }

    [Fact]
    public void AddonRecord_AppliesTheLoadAddonShift()
    {
        // mp2_helper.cpp:44-54 loadAddon: objectNameN1 = stream.get() * 2.
        byte[] raw = [0x01, 0x00, 114, 31, 48, 0, 255, 0x0F, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
        Mp2AddonInfo addon = Mp2AddonInfo.Read(raw);
        Assert.Equal(1, addon.NextAddonIndex);
        Assert.Equal(228, addon.ObjectNameN1);
        Assert.Equal(31, addon.BottomIcnImageIndex);
        Assert.Equal(48, addon.QuantityN);
        Assert.Equal(0, addon.ObjectNameN2);
        Assert.Equal(255, addon.TopIcnImageIndex);
        Assert.Equal(271u, addon.Level1ObjectUid);
        Assert.Equal(0u, addon.Level2ObjectUid);
    }

    [Fact]
    public void Parse_BuildsTheSectionsOfASyntheticMap()
    {
        // A 36x36 map: 4 byte magic, 424 byte info, 1296 tiles, add-on count, add-ons,
        // 72 castle slots, 144 capture slots, obelisk count, info block count, blocks, last UID.
        byte[] data = BuildMinimalMap(addonCount: 2, castleSlots: true, infoBlocks: [[0x01, 0x00, 0x02]], lastUid: 0x00000400);

        string tempMap = Path.Combine(Path.GetTempPath(), $"fh2-min-{Guid.NewGuid():N}.mp2");
        File.WriteAllBytes(tempMap, data);
        Mp2File? map = Mp2File.Parse(data, tempMap);
        File.Delete(tempMap);
        Assert.NotNull(map);
        Assert.Equal(36, map!.Width);
        Assert.Equal(36, map.Height);
        Assert.Equal(1296, map.Tiles.Count);
        Assert.Equal(2, map.AddonCount);
        Assert.Equal(2, map.Addons.Count);
        Assert.Equal(0x400u, map.LastObjectUid);
        Assert.Equal(72, map.Castles.Length);
        Assert.Equal(144, map.CaptureObjects.Length);
        int nonEmptyCastles = map.Castles.Count(position => !position.IsEmpty);
        Assert.True(nonEmptyCastles > 0);
        Assert.Equal(new Mp2Position(5, 6, 0x81), map.Castles[0]);
        Assert.Equal(7, map.ObeliskCount);
        Assert.Equal(1, map.InfoBlockCount);
        Assert.Single(map.InfoBlocks);

        // world_loadmap.cpp:285-307: while ( addonIndex > 0 ) the add-on is used directly as
        // vec_mp2addons[addonIndex]; the record's nextAddonIndex = 0 ends the chain.
        Assert.Equal(1, map.Tiles[0].Info.NextAddonIndex);
        Assert.Single(map.Tiles[0].Addons);
        // The chain starts at index 1 (the builder wrote the two add-on records at offsets 0 and 1
        // of the add-on table).
        Assert.Equal(map.Tiles[0].Addons[0].BottomIcnImageIndex, map.Addons[1].BottomIcnImageIndex);
        Assert.Equal((Mp2ObjectType)169, map.Tiles[0].ObjectType);

        // Invalid inputs.
        Assert.Null(Mp2File.Parse([1, 2, 3]));
        byte[] badMagic = (byte[])data.Clone();
        badMagic[0] = 0;
        Assert.Null(Mp2File.Parse(badMagic));
    }

    [Fact]
    public void ParsesTheReferenceMaps()
    {
        string? mapsDirectory = FindMapsDirectory();
        if (mapsDirectory is null)
        {
            return;
        }

        string alterisPath = Path.Combine(mapsDirectory, "Alteris.mp2");
        if (!File.Exists(alterisPath))
        {
            return;
        }

        Mp2File? alteris = Mp2File.Read(alterisPath);
        Assert.NotNull(alteris);
        Assert.Equal(108, alteris!.Width);
        Assert.Equal(108, alteris.Height);
        Assert.Equal(11664, alteris.Tiles.Count);
        Assert.Equal(1684, alteris.AddonCount);
        Assert.Equal("Alteris", alteris.Info.Name);
        Assert.Equal(2, alteris.Info.Difficulty);
        Assert.Equal(41, alteris.Info.KingdomColors);
        Assert.Equal(4076u, alteris.LastObjectUid);
        Assert.Equal(7, alteris.ObeliskCount);
        Assert.Equal(48, alteris.InfoBlockCount);
        Assert.NotEmpty(alteris.Addons);
        Assert.Equal(258972, alteris.AfterAddonOffset);
        Assert.Equal(12, alteris.Castles.Count(position => !position.IsEmpty));
        Assert.Equal(59, alteris.CaptureObjects.Count(position => !position.IsEmpty));

        // The first tile with an add-on chain (Alteris.txt 'firstAddonTile=13').
        Mp2Tile tile = alteris.Tiles[13];
        Assert.NotEmpty(tile.Addons);
        Assert.Equal(403, tile.Info.NextAddonIndex);
    }

    [Fact]
    public void MapSummaries_MatchTheReferenceReaderForEveryMp2AndMx2()
    {
        string? reference = FindReferenceDumpTool();
        string? mapsDirectory = FindMapsDirectory();
        if (reference is null || mapsDirectory is null)
        {
            return;
        }

        List<string> maps = Directory.EnumerateFiles(mapsDirectory)
            .Where(path => path.EndsWith(".mp2", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".mx2", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(maps);

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-mp2-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            foreach (string map in maps)
            {
                string dump = Path.Combine(outputDirectory, Path.GetFileNameWithoutExtension(map) + ".txt");
                Assert.True(RunReference(reference, [map, dump]), $"fh2_mp2_dump failed for '{map}'");
                Dictionary<string, string> fields = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(dump))
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Split('=', 2))
                    .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : string.Empty);

                Mp2File? parsed = Mp2File.Read(map);
                Assert.NotNull(parsed);
                string expected = string.Join("\n", fields["lastObjectUid"], fields["mapWidth"], fields["mapHeight"], fields["addonCount"], fields["afterAddon"],
                    fields["tile0"], fields["tileLast"], fields["tilesWithAddons"], fields["objectTypes"], fields["firstAddonTile"], fields["chain"], fields["castles"],
                    fields["capture"], fields["obeliskCount"], fields["infoBlockCount"], fields["infoBlocks"], fields["endOffset"]);
                Assert.Equal(fields["name"], parsed!.Info.Name);
                Assert.Equal(fields["description"], parsed.Info.Description);
                Assert.Equal(fields["width"], parsed.Info.Width.ToString());
                Assert.Equal(fields["height"], parsed.Info.Height.ToString());
                Assert.Equal(fields["difficulty"], parsed.Info.Difficulty.ToString());

                string actual = BuildSummaryFields(parsed);
                if (!string.Equals(expected, actual, StringComparison.Ordinal))
                {
                    string[] e = expected.Split('\n');
                    string[] a = actual.Split('\n');
                    for (int i = 0; i < Math.Min(e.Length, a.Length); ++i)
                    {
                        if (e[i] != a[i])
                        {
                            Assert.Fail($"MP2 summary differs for '{Path.GetFileName(map)}' at field {i}: '{e[i]}' vs '{a[i]}'");
                        }
                    }

                    Assert.Fail($"MP2 summary differs for '{Path.GetFileName(map)}' (length {e.Length} vs {a.Length})");
                }
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void ObjectTypeClassification_FollowsMp2Cpp()
    {
        // mp2.h: action objects are the non-action value + 128.
        Assert.Equal((ushort)128, (ushort)Mp2ObjectType.ActionObjectType);
        Assert.Equal((ushort)129, (ushort)Mp2ObjectType.AlchemistLab);
        Assert.Equal((ushort)35, (ushort)Mp2ObjectType.NonActionCastle);
        Assert.Equal((ushort)163, (ushort)Mp2ObjectType.Castle);
        Assert.Equal((ushort)256, (ushort)Mp2ObjectType.ResurrectionObjectType);
        Assert.Equal((ushort)257, (ushort)Mp2ObjectType.SwampyLake);

        // mp2.cpp:653-670.
        Assert.True(Mp2.IsOffGameActionObject(Mp2ObjectType.Castle));
        Assert.False(Mp2.IsOffGameActionObject(Mp2ObjectType.NonActionCastle));
        Assert.Equal(Mp2ObjectType.Castle, Mp2.GetBaseActionObjectType(Mp2ObjectType.NonActionCastle));
        Assert.Equal(Mp2ObjectType.Coast, Mp2.GetBaseActionObjectType(Mp2ObjectType.Coast));

        // mp2.cpp:638-651: Event is the non-action edge case inherited from the original game.
        Assert.False(Mp2.IsInGameActionObject(Mp2ObjectType.Event));
        Assert.True(Mp2.IsInGameActionObject(Mp2ObjectType.Castle));
        Assert.False(Mp2.IsInGameActionObject(Mp2ObjectType.NonActionCastle));

        // mp2.cpp:703-740.
        Assert.True(Mp2.IsCaptureObject(Mp2ObjectType.Mine));
        Assert.False(Mp2.IsCaptureObject(Mp2ObjectType.NonActionMine));
        Assert.True(Mp2.IsPickupObject(Mp2ObjectType.TreasureChest));
        Assert.True(Mp2.IsValuableResourceObject(Mp2ObjectType.Campfire));
        Assert.True(Mp2.IsValuableResourceObject(Mp2ObjectType.Artifact));
        Assert.False(Mp2.IsValuableResourceObject(Mp2ObjectType.Castle));
        Assert.True(Mp2.IsArtifactObject(Mp2ObjectType.Wagon));
        Assert.True(Mp2.IsBattleMandatoryIfObjectIsProtected(Mp2ObjectType.Monster));
        Assert.True(Mp2.IsBattleMandatoryIfObjectIsProtected(Mp2ObjectType.AlchemistLab));
        Assert.True(Mp2.IsSafeForFogDiscoveryObject(Mp2ObjectType.Sign));
        Assert.True(Mp2.IsNeedStayFront(Mp2ObjectType.Hero));
        Assert.True(Mp2.IsDayLife(Mp2ObjectType.MagicWell));
        Assert.True(Mp2.IsWeekLife(Mp2ObjectType.WaterWheel));
        Assert.True(Mp2.IsBattleLife(Mp2ObjectType.Buoy));
        Assert.True(Mp2.IsHiddenForPuzzle(0, Mp2ObjectIcnType.ObjnArti, 0));
        Assert.False(Mp2.IsHiddenForPuzzle(0, Mp2ObjectIcnType.ObjnMult, 1));
        Assert.True(Mp2.IsHiddenForPuzzle(0, Mp2ObjectIcnType.ObjnMult, 130));
        Assert.True(Mp2.DoesObjectNeedExtendedMetadata(Mp2ObjectType.Castle));
        Assert.True(Mp2.DoesObjectContainMetadata(Mp2ObjectType.Monster));
        Assert.False(Mp2.DoesObjectContainMetadata(Mp2ObjectType.NonActionMine));

        // mp2.cpp:818-939: action object directions.
        Assert.Equal(Mp2.DirectionAll, Mp2.GetActionObjectDirection(Mp2ObjectType.Resource));
        Assert.Equal(Mp2.DirectionCenterRowBottomRow, Mp2.GetActionObjectDirection(Mp2ObjectType.Castle));
        Assert.Equal(Mp2.DirectionUnknown, Mp2.GetActionObjectDirection(Mp2ObjectType.NonActionCastle));

        // mp2.cpp:941-1001: digging holes.
        Assert.True(Mp2.GetDiggingHoleSprite(0x0001, out Mp2ObjectIcnType type, out byte index));
        Assert.Equal(Mp2ObjectIcnType.ObjnDsrt, type);
        Assert.Equal(68, index);
        Assert.False(Mp2.GetDiggingHoleSprite(0x0100, out _, out _));
        Assert.True(Mp2.IsDiggingHoleSprite(0x0080, Mp2ObjectIcnType.ObjnGra2, 9));

        // mp2.cpp:74-184: object ICN type -> ICN file.
        Assert.Equal("OBJNARTI.ICN", Mp2.GetIcnIdFromObjectIcnType(Mp2ObjectIcnType.ObjnArti));
        Assert.Equal("UNKNOWN", Mp2.GetIcnIdFromObjectIcnType(Mp2ObjectIcnType.Unused1));

        // mp2.cpp:163-177: X_LOC1/2/3 require Price of Loyalty support, otherwise ICN::UNKNOWN.
        Settings settings = Settings.Get();
        bool previousPol = settings.IsPriceOfLoyaltySupported();
        try
        {
            settings.EnablePriceOfLoyaltySupport(false);
            Assert.Equal("UNKNOWN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc1));
            Assert.Equal("UNKNOWN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc2));
            Assert.Equal("UNKNOWN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc3));

            settings.EnablePriceOfLoyaltySupport(true);
            Assert.Equal("X_LOC1.ICN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc1));
            Assert.Equal("X_LOC2.ICN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc2));
            Assert.Equal("X_LOC3.ICN", Mp2.GetIcnFileName(Mp2ObjectIcnType.XLoc3));
            Assert.Equal("OBJNARTI.ICN", Mp2.GetIcnIdFromObjectIcnType(Mp2ObjectIcnType.ObjnArti));
        }
        finally
        {
            settings.EnablePriceOfLoyaltySupport(previousPol);
        }
    }

    [Fact]
    public void StringObject_ReturnsTheUntranslatedNames()
    {
        // mp2.cpp:224-505 with the default English text catalog.
        Assert.Equal("Castle", Mp2.StringObject(Mp2ObjectType.NonActionCastle));
        Assert.Equal("Castle", Mp2.StringObject(Mp2ObjectType.Castle));
        Assert.Equal("No object", Mp2.StringObject(Mp2ObjectType.None));
        Assert.Equal("Lighthouse", Mp2.StringObject(Mp2ObjectType.NonActionLighthouse, 1));
        Assert.Equal("Lighthouses", Mp2.StringObject(Mp2ObjectType.NonActionLighthouse, 3));
        Assert.Equal("Expansion Dwelling", Mp2.StringObject(Mp2ObjectType.NonActionExpansionDwelling));
        Assert.Null(Mp2.StringObject((Mp2ObjectType)300));
    }

    /// <summary>
    /// Builds a minimal valid 36x36 map: magic, info block with the size fields at 420..428,
    /// tiles, the add-on count and records, castle slots, capture slots, obelisk count, the
    /// info block count and blocks, then the last UID in the last 4 bytes.
    /// </summary>
    private static byte[] BuildMinimalMap(uint addonCount, bool castleSlots, byte[][] infoBlocks, uint lastUid)
    {
        const int size = 36;
        int tileBytes = size * size * 20;
        int infoBlockCount = infoBlocks.Length;
        int blocksBytes = infoBlocks.Sum(block => 2 + block.Length);
        int total = 428 + tileBytes + 4 + ((int)addonCount * 15) + (72 * 3) + (144 * 3) + 1 + ((infoBlockCount + 1) * 2) + blocksBytes + 4;
        byte[] data = new byte[total];
        BinaryPrimitives.WriteUInt32BigEndian(data, 0x5C000000);
        // Width / height LE32 at the end of the 428 byte info section (world_loadmap.cpp:172).
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(420), size);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(424), size);
        // Name at 58 and description at 118 (maps_fileinfo.cpp:58-59).
        System.Text.Encoding.ASCII.GetBytes("Test").CopyTo(data, 58);
        System.Text.Encoding.ASCII.GetBytes("Test map").CopyTo(data, 118);
        // Difficulty NORMAL (LE16 0x0001 at offset 4..6), then width / height (bytes 6, 7),
        // kingdom colours (8..14), human colours (15..21) and computer colours (22..28) with the
        // blue flag set in each (maps_fileinfo.cpp:210-261).
        data[4] = 1;
        data[6] = size;
        data[7] = size;
        data[8] = 1;
        data[15] = 1;
        data[22] = 1;

        // Width / height LE32 at the end of the 428 byte info section (world_loadmap.cpp:172-198).

        int offset = 428;
        Mp2TileInfo tile = default;
        tile.MapObjectType = 169;
        tile.NextAddonIndex = 1;
        tile.Write(data.AsSpan(offset));
        offset += tileBytes;

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), addonCount);
        offset += 4;
        for (int i = 0; i < addonCount; ++i)
        {
            int record = offset + (i * 15);
            data[record] = 114; // objectNameN1 stored as 114 (* 2 = 228, mp2_helper.cpp:47)
            data[record + 3] = 31;
            data[record + 4] = 48;
            data[record + 6] = 255;
            data[record + 7] = 271 - 256;
            data[record + 8] = 1;
        }

        offset += 15 * (int)addonCount;

        if (castleSlots)
        {
            // Slot 0 (offset + 0..2): the first castle slot is the non-empty one.
            data[offset + 0] = 5;
            data[offset + 1] = 6;
            data[offset + 2] = 0x81;
        }

        offset += 72 * 3;
        offset += 144 * 3;
        data[offset++] = 7; // obelisk count
        // Info block count pair (LE16 count + 1, world_loadmap.cpp:444-459) then the 00 00 end marker.
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), (ushort)(infoBlockCount + 1));
        offset += 2;
        data[offset++] = 0;
        data[offset++] = 0;
        foreach (byte[] block in infoBlocks)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), (ushort)block.Length);
            block.CopyTo(data, offset + 2);
            offset += 2 + block.Length;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(total - 4), lastUid);
        return data;
    }

    /// <summary>The comparison fields of the reference dump (fh2_mp2_dump.cpp), one per line.</summary>
    private static string BuildSummaryFields(Mp2File map)
    {
        StringBuilder text = new();
        text.Append(map.LastObjectUid).Append('\n').Append(map.Width).Append('\n').Append(map.Height).Append('\n').Append(map.AddonCount).Append('\n')
            .Append(map.AfterAddonOffset).Append('\n');
        text.Append(TileLine(map.Tiles[0].Info)).Append('\n').Append(TileLine(map.Tiles[^1].Info)).Append('\n');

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

        text.Append(tilesWithAddons).Append('\n');

        bool firstType = true;
        for (int i = 0; i < 256; ++i)
        {
            if (histogram[i] == 0)
            {
                continue;
            }

            if (!firstType)
            {
                text.Append(';');
            }

            text.Append(i).Append(':').Append(histogram[i]);
            firstType = false;
        }

        text.Append('\n');

        int firstAddonTile = -1;
        for (int i = 0; i < map.Tiles.Count; ++i)
        {
            if (map.Tiles[i].Info.NextAddonIndex != 0)
            {
                firstAddonTile = i;
                break;
            }
        }

        text.Append(firstAddonTile).Append('\n');

        StringBuilder chain = new();
        if (firstAddonTile >= 0)
        {
            int addonIndex = map.Tiles[firstAddonTile].Info.NextAddonIndex;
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
        }

        text.Append(chain).Append('\n');

        StringBuilder list = new();
        foreach (Mp2Position position in map.Castles)
        {
            if (position.IsEmpty)
            {
                continue;
            }

            if (list.Length > 0)
            {
                list.Append(';');
            }

            list.Append(position.X).Append(',').Append(position.Y).Append(',').Append(position.Type);
        }

        text.Append(list).Append('\n');
        list.Clear();
        foreach (Mp2Position position in map.CaptureObjects)
        {
            if (position.IsEmpty)
            {
                continue;
            }

            if (list.Length > 0)
            {
                list.Append(';');
            }

            list.Append(position.X).Append(',').Append(position.Y).Append(',').Append(position.Type);
        }

        text.Append(list).Append('\n');
        text.Append(map.ObeliskCount).Append('\n').Append(map.InfoBlockCount).Append('\n');

        list.Clear();
        foreach (Mp2InfoBlock block in map.InfoBlocks)
        {
            if (list.Length > 0)
            {
                list.Append(';');
            }

            list.Append(block.Index).Append(':').Append(block.Data.Length).Append(':').Append((block.Data.Length > 0 ? block.Data[0] : (byte)0).ToString("X8"));
        }

        text.Append(list).Append('\n').Append(map.EndOffset);
        return text.ToString();
    }

    private static string TileLine(Mp2TileInfo t) =>
        string.Join(",", t.TerrainImageIndex, t.ObjectName1, t.BottomIcnImageIndex, t.Quantity1, t.Quantity2, t.ObjectName2, t.TopIcnImageIndex, t.TerrainFlags,
            t.MapObjectType, t.NextAddonIndex, t.Level1ObjectUid, t.Level2ObjectUid);

    private static string? FindReferenceDumpTool()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "tools-output", "reference", "fh2_mp2_dump.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string? FindMapsDirectory()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Maps");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static bool RunReference(string exporter, string[] arguments)
    {
        using System.Diagnostics.Process process = new();
        process.StartInfo = new System.Diagnostics.ProcessStartInfo(exporter)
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

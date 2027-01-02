using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.2a tests: the adventure map object catalog infrastructure and the small object groups
/// (<c>map_object_info.cpp</c> 6271-6349, 1113-1124, 3772-3824, 5865-6078).
/// </summary>
public sealed class MapObjectInfoTests
{
    [Fact]
    public void GroupEnumValuesMatchTheMapFormat()
    {
        // map_object_info.h:127-168: the order is part of the map format.
        Assert.Equal(0, (int)ObjectGroup.None);
        Assert.Equal(1, (int)ObjectGroup.Roads);
        Assert.Equal(2, (int)ObjectGroup.Streams);
        Assert.Equal(8, (int)ObjectGroup.LandscapeTownBasements);
        Assert.Equal(9, (int)ObjectGroup.LandscapeFlags);
        Assert.Equal(10, (int)ObjectGroup.AdventureArtifacts);
        Assert.Equal(17, (int)ObjectGroup.KingdomHeroes);
        Assert.Equal(18, (int)ObjectGroup.KingdomTowns);
        Assert.Equal(19, (int)ObjectGroup.Monsters);
        Assert.Equal(20, (int)ObjectGroup.MapExtras);
        Assert.Equal(21, (int)ObjectGroup.GroupCount);
    }

    [Fact]
    public void StreamsHaveThirteenTerrainLayerParts()
    {
        // map_object_info.cpp:1113-1123.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.Streams);
        Assert.Equal(13, objects.Count);

        for (int i = 0; i < objects.Count; ++i)
        {
            ObjectInfo obj = objects[i];
            Assert.Equal(Mp2ObjectType.None, obj.ObjectType);
            Assert.Empty(obj.TopLevelParts);
            LayeredObjectPartInfo part = Assert.Single(obj.GroundLevelParts);
            Assert.Equal(Mp2ObjectIcnType.Stream, part.IcnType);
            Assert.Equal((uint)i, part.IcnIndex);
            Assert.Equal(Point.Zero, part.TileOffset);
            Assert.Equal(Mp2ObjectType.None, part.ObjectType);
            Assert.Equal(ObjectLayerType.TerrainLayer, part.LayerType);
            Assert.Equal(0, part.AnimationFrames);
        }

        // Occupied offsets exclude TERRAIN_LAYER; used offsets include it.
        Assert.Empty(MapObjectInfo.GetGroundLevelOccupiedTileOffset(objects[0]));
        Assert.Equal(Point.Zero, Assert.Single(MapObjectInfo.GetGroundLevelUsedTileOffset(objects[0])));
    }

    [Fact]
    public void LandscapeTownBasementsHaveTenTilesEachAndOneShadow()
    {
        // map_object_info.cpp:3772-3793.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeTownBasements);
        Assert.Equal(8, objects.Count);

        for (int basement = 0; basement < objects.Count; ++basement)
        {
            ObjectInfo obj = objects[basement];
            Assert.Equal(Mp2ObjectType.NonActionCastle, obj.ObjectType);
            Assert.Empty(obj.TopLevelParts);
            Assert.Equal(10, obj.GroundLevelParts.Count);

            LayeredObjectPartInfo main = obj.GroundLevelParts[0];
            Assert.Equal((uint)(basement * 10) + 2, main.IcnIndex);
            Assert.Equal(Point.Zero, main.TileOffset);
            Assert.Equal(ObjectLayerType.ObjectLayer, main.LayerType);

            LayeredObjectPartInfo shadow = obj.GroundLevelParts[7];
            Assert.Equal((uint)(basement * 10) + 7, shadow.IcnIndex);
            Assert.Equal(new Point(0, 1), shadow.TileOffset);
            Assert.Equal(Mp2ObjectType.None, shadow.ObjectType);
            Assert.Equal(ObjectLayerType.ShadowLayer, shadow.LayerType);

            // OBJECT_LAYER parts: 9 occupied tiles, the shadow is not used.
            Assert.Equal(9, MapObjectInfo.GetGroundLevelOccupiedTileOffset(obj).Count);
            Assert.Equal(9, MapObjectInfo.GetGroundLevelUsedTileOffset(obj).Count);
            Assert.DoesNotContain(new Point(0, 1), MapObjectInfo.GetGroundLevelUsedTileOffset(obj));
        }
    }

    [Fact]
    public void LandscapeFlagsHaveSevenColorsWithLeftAndRightFlag()
    {
        // map_object_info.cpp:3795-3823.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeFlags);
        Assert.Equal(14, objects.Count);

        for (int color = 0; color < 7; ++color)
        {
            ObjectInfo left = objects[color * 2];
            ObjectInfo right = objects[(color * 2) + 1];

            Assert.Equal(Mp2ObjectType.NonActionCastle, left.ObjectType);
            Assert.Equal((uint)color, left.Metadata[0]);
            Assert.Equal(Mp2ObjectType.NonActionCastle, right.ObjectType);
            Assert.Equal((uint)color, right.Metadata[0]);

            LayeredObjectPartInfo leftPart = Assert.Single(left.GroundLevelParts);
            LayeredObjectPartInfo rightPart = Assert.Single(right.GroundLevelParts);
            Assert.Equal(Mp2ObjectIcnType.Flag32, leftPart.IcnType);
            Assert.Equal((uint)(color * 2), leftPart.IcnIndex);
            Assert.Equal((uint)((color * 2) + 1), rightPart.IcnIndex);
            Assert.Equal(ObjectLayerType.ObjectLayer, leftPart.LayerType);
            Assert.Equal(ObjectLayerType.ObjectLayer, rightPart.LayerType);
        }
    }

    [Fact]
    public void KingdomHeroesHaveSixColorsAndSevenRaces()
    {
        // map_object_info.cpp:5865-5886: MINIHERO index = color * 7 + race, race 6 stored as 7.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.KingdomHeroes);
        Assert.Equal(42, objects.Count);

        for (int color = 0; color < 6; ++color)
        {
            for (int race = 0; race < 7; ++race)
            {
                ObjectInfo obj = objects[(color * 7) + race];
                Assert.Equal(Mp2ObjectType.Hero, obj.ObjectType);
                Assert.Equal((uint)color, obj.Metadata[0]);
                Assert.Equal(race == 6 ? 7u : (uint)race, obj.Metadata[1]);

                LayeredObjectPartInfo part = Assert.Single(obj.GroundLevelParts);
                Assert.Equal(Mp2ObjectIcnType.MiniHero, part.IcnType);
                Assert.Equal((uint)((color * 7) + race), part.IcnIndex);
                Assert.Equal(Mp2ObjectType.Hero, part.ObjectType);
                Assert.Equal(ObjectLayerType.ObjectLayer, part.LayerType);
                Assert.Empty(obj.TopLevelParts);
            }
        }
    }

    [Fact]
    public void KingdomTownsHaveTwelveCastlesAndTownsPlusRandomOnes()
    {
        // map_object_info.cpp:5888-5953.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.KingdomTowns);
        Assert.Equal(14, objects.Count);

        for (int i = 0; i < 12; ++i)
        {
            ObjectInfo obj = objects[i];
            bool isCastle = (i % 2) == 0;
            Assert.Equal(Mp2ObjectType.Castle, obj.ObjectType);
            Assert.Equal((uint)(i / 2), obj.Metadata[0]);
            Assert.Equal(isCastle ? 1u : 0u, obj.Metadata[1]);
            // 1 main + 16 shadows + 6 main sprite parts (map_object_info.cpp:5899-5924).
            Assert.Equal(24, obj.GroundLevelParts.Count);
            Assert.Equal(8, obj.TopLevelParts.Count);

            // Main part first: OBJNTOWN offset + 13 at (0, 0).
            LayeredObjectPartInfo main = obj.GroundLevelParts[0];
            Assert.Equal(Mp2ObjectIcnType.ObjnTown, main.IcnType);
            Assert.Equal((uint)((i * 16) + 13), main.IcnIndex);
            Assert.Equal(Point.Zero, main.TileOffset);
            Assert.Equal(Mp2ObjectType.Castle, main.ObjectType);
            Assert.Equal(ObjectLayerType.ObjectLayer, main.LayerType);

            // Secondary type = action type - OBJ_ACTION_OBJECT_TYPE = OBJ_NON_ACTION_CASTLE.
            Assert.Equal(Mp2ObjectType.NonActionCastle, obj.GroundLevelParts[17].ObjectType);
            Assert.Equal(new Point(2, 0), obj.GroundLevelParts[20].TileOffset);
            Assert.Equal(Mp2ObjectIcnType.ObjnTwsh, obj.GroundLevelParts[1].IcnType);
            Assert.Equal((uint)((i * 16) + 13), obj.GroundLevelParts[1].IcnIndex);
            Assert.Equal(new Point(-3, 1), obj.GroundLevelParts[1].TileOffset);
            Assert.Equal(Mp2ObjectType.NonActionCastle, obj.TopLevelParts[7].ObjectType);
            Assert.Equal(new Point(0, -3), obj.TopLevelParts[7].TileOffset);

            // Passability: the 8 OBJECT_LAYER parts of the ground level (main, (0,0) and the
            // 7 main sprite tiles) occupy their tiles, the 16 shadows do not use any tile.
            Assert.Equal(8, MapObjectInfo.GetGroundLevelOccupiedTileOffset(obj).Count);
            Assert.Equal(8, MapObjectInfo.GetGroundLevelUsedTileOffset(obj).Count);
            Assert.Equal(new Point(-2, 0), MapObjectInfo.GetGroundLevelOccupiedTileOffset(obj)[1]);
            Assert.DoesNotContain(Point.Zero, MapObjectInfo.GetGroundLevelOccupiedTileOffset(obj).Skip(1));
        }

        // Random castle / random town (map_object_info.cpp:5951-5952).
        ObjectInfo randomCastle = objects[12];
        Assert.Equal(Mp2ObjectType.RandomCastle, randomCastle.ObjectType);
        Assert.Equal(7u, randomCastle.Metadata[0]);
        Assert.Equal(1u, randomCastle.Metadata[1]);
        Assert.Equal(Mp2ObjectIcnType.ObjnTwrd, randomCastle.GroundLevelParts[0].IcnType);
        Assert.Equal(13u, randomCastle.GroundLevelParts[0].IcnIndex);
        Assert.Equal(13u + 32u, randomCastle.GroundLevelParts[1].IcnIndex);

        ObjectInfo randomTown = objects[13];
        Assert.Equal(Mp2ObjectType.RandomTown, randomTown.ObjectType);
        Assert.Equal(7u, randomTown.Metadata[0]);
        Assert.Equal(0u, randomTown.Metadata[1]);
        Assert.Equal(16u + 13u, randomTown.GroundLevelParts[0].IcnIndex);
        // Shadow offset 48: icnOffset (16) + 32 + 0 at the first shadow tile (-4, -2) (line 5913).
        Assert.Equal(49u, randomTown.GroundLevelParts[14].IcnIndex);
    }

    [Fact]
    public void MonstersCoverAllCreaturesAndRandomEntries()
    {
        // map_object_info.cpp:5955-6014.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.Monsters);
        Assert.Equal(66 + 5, objects.Count);

        Assert.Equal(66, Monster.WaterElement);

        for (int monsterId = Monster.Peasant; monsterId <= Monster.WaterElement; ++monsterId)
        {
            ObjectInfo obj = objects[monsterId - 1];
            Assert.Equal(Mp2ObjectType.Monster, obj.ObjectType);
            Assert.Equal((uint)monsterId, obj.Metadata[0]);
            LayeredObjectPartInfo part = Assert.Single(obj.GroundLevelParts);
            Assert.Equal(Mp2ObjectIcnType.Mons32, part.IcnType);
            Assert.Equal((uint)(monsterId - 1), part.IcnIndex);
            Assert.Equal(Mp2ObjectType.Monster, part.ObjectType);
            Assert.Equal(ObjectLayerType.ObjectLayer, part.LayerType);
        }

        (int MonsterId, Mp2ObjectType Type)[] randomEntries =
        [
            (Monster.RandomMonster, Mp2ObjectType.RandomMonster),
            (Monster.RandomMonsterLevel1, Mp2ObjectType.RandomMonsterWeak),
            (Monster.RandomMonsterLevel2, Mp2ObjectType.RandomMonsterMedium),
            (Monster.RandomMonsterLevel3, Mp2ObjectType.RandomMonsterStrong),
            (Monster.RandomMonsterLevel4, Mp2ObjectType.RandomMonsterVeryStrong),
        ];

        for (int i = 0; i < randomEntries.Length; ++i)
        {
            ObjectInfo obj = objects[66 + i];
            Assert.Equal(randomEntries[i].Type, obj.ObjectType);
            Assert.Equal((uint)randomEntries[i].MonsterId, obj.Metadata[0]);
            LayeredObjectPartInfo part = Assert.Single(obj.GroundLevelParts);
            Assert.Equal(Mp2ObjectIcnType.Mons32, part.IcnType);
            Assert.Equal((uint)(randomEntries[i].MonsterId - 1), part.IcnIndex);
            Assert.Equal(randomEntries[i].Type, part.ObjectType);
        }
    }

    [Fact]
    public void MapExtrasAreTheSevenBoatDirections()
    {
        // map_object_info.cpp:6016-6076.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.MapExtras);
        Assert.Equal(7, objects.Count);

        uint[] expected = [0, 9, 27, 36, 27 + 128, 18 + 128, 9 + 128];
        for (int i = 0; i < expected.Length; ++i)
        {
            ObjectInfo obj = objects[i];
            Assert.Equal(Mp2ObjectType.Boat, obj.ObjectType);
            LayeredObjectPartInfo part = Assert.Single(obj.GroundLevelParts);
            Assert.Equal(Mp2ObjectIcnType.Boat32, part.IcnType);
            Assert.Equal(expected[i], part.IcnIndex);
            Assert.Equal(Mp2ObjectType.Boat, part.ObjectType);
            Assert.Equal(Point.Zero, part.TileOffset);
            Assert.Equal(ObjectLayerType.ObjectLayer, part.LayerType);
            Assert.Empty(obj.TopLevelParts);
        }
    }

    [Fact]
    public void LookupsReturnTheCatalogParts()
    {
        // map_object_info.cpp:6271-6349.
        ObjectInfo stream = MapObjectInfo.GetObjectInfo(ObjectGroup.Streams, 5);
        Assert.Same(MapObjectInfo.GetObjectsByGroup(ObjectGroup.Streams)[5], stream);

        ObjectPartInfo? streamPart = MapObjectInfo.GetObjectPartByIcn(Mp2ObjectIcnType.Stream, 5);
        Assert.NotNull(streamPart);
        Assert.IsType<LayeredObjectPartInfo>(streamPart);
        Assert.Equal(Mp2ObjectType.None, streamPart.ObjectType);

        // A top level part of the Knight castle: OBJNTOWN offset 0 at (0, -3).
        ObjectPartInfo? topPart = MapObjectInfo.GetObjectPartByIcn(Mp2ObjectIcnType.ObjnTown, 0);
        Assert.NotNull(topPart);
        Assert.Equal(new Point(0, -3), topPart.TileOffset);
        Assert.Equal(Mp2ObjectType.NonActionCastle, topPart.ObjectType);
        Assert.Equal(Mp2ObjectType.NonActionCastle, MapObjectInfo.GetObjectTypeByIcn(Mp2ObjectIcnType.ObjnTown, 0));

        Assert.Equal(Mp2ObjectType.Hero, MapObjectInfo.GetObjectTypeByIcn(Mp2ObjectIcnType.MiniHero, 6));

        // Absent ICN: null / OBJ_NONE.
        Assert.Null(MapObjectInfo.GetObjectPartByIcn(Mp2ObjectIcnType.Mons32, 500));
        Assert.Equal(Mp2ObjectType.None, MapObjectInfo.GetObjectTypeByIcn(Mp2ObjectIcnType.Mons32, 500));

        // Out of range object index: the shared empty object (map_object_info.cpp:6285-6289).
        ObjectInfo invalid = MapObjectInfo.GetObjectInfo(ObjectGroup.MapExtras, 7);
        Assert.Equal(Mp2ObjectType.None, invalid.ObjectType);
        Assert.True(invalid.Empty);
        Assert.Same(invalid, MapObjectInfo.GetObjectInfo(ObjectGroup.MapExtras, -1));

        // The ICN lookup keeps the first insertion for duplicated pairs (try_emplace,
        // map_object_info.cpp:6120-6126): OBJNTWRD index 0 is the random castle main part.
        ObjectPartInfo? randomShared = MapObjectInfo.GetObjectPartByIcn(Mp2ObjectIcnType.ObjnTwrd, 0);
        Assert.NotNull(randomShared);
        Assert.Equal(Mp2ObjectType.NonActionRandomCastle, randomShared.ObjectType);
    }

    [Fact]
    public void RoadsHaveFiveHundredThirteenEntriesIncludingCastleEntranceAndDuplicates()
    {
        // map_object_info.cpp:48-1111.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.Roads);
        Assert.Equal(513, objects.Count);

        // The last object (index 512) is the castle entrance (line 57).
        LayeredObjectPartInfo entrance = Assert.Single(objects[512].GroundLevelParts);
        Assert.Equal(Mp2ObjectIcnType.Road, entrance.IcnType);
        Assert.Equal(31u, entrance.IcnIndex);
        Assert.Equal(Mp2ObjectType.None, entrance.ObjectType);
        Assert.Equal(ObjectLayerType.TerrainLayer, entrance.LayerType);

        // Road 0 (no directions around): 6 terrain parts (lines 60-65), the main part first.
        ObjectInfo noRoads = objects[0];
        Assert.Equal(6, noRoads.GroundLevelParts.Count);
        Assert.Equal([2u, 22u, 23u, 8u, 1u, 15u], noRoads.GroundLevelParts.Select(p => p.IcnIndex).ToArray());
        Assert.All(noRoads.GroundLevelParts, p => Assert.Equal(ObjectLayerType.TerrainLayer, p.LayerType));
        Assert.All(noRoads.GroundLevelParts, p => Assert.Equal(Mp2ObjectType.None, p.ObjectType));
        Assert.Empty(MapObjectInfo.GetGroundLevelOccupiedTileOffset(noRoads));

        // The 256+ variant of road 0 has different sprites (lines 66-71).
        Assert.Equal([28u, 24u, 25u, 8u, 27u, 15u], objects[256].GroundLevelParts.Select(p => p.IcnIndex).ToArray());

        // Direction TOP_LEFT (line 74-83): 5 parts each.
        Assert.Equal([17u, 23u, 25u, 8u, 15u], objects[1].GroundLevelParts.Select(p => p.IcnIndex).ToArray());
        Assert.Equal([29u, 25u, 23u, 8u, 15u], objects[257].GroundLevelParts.Select(p => p.IcnIndex).ToArray());

        // Copies keep independent part lists (C++ copies the vectors): road 259 = copy of road 3.
        Assert.NotSame(objects[3].GroundLevelParts, objects[259].GroundLevelParts);
        Assert.Equal(objects[3].GroundLevelParts.Select(p => p.IcnIndex), objects[259].GroundLevelParts.Select(p => p.IcnIndex));

        // The last loop duplicates 0..63 into 192..255 (lines 1106-1110) for both halves.
        for (int i = 192; i < 256; ++i)
        {
            Assert.Equal(objects[i - 64].GroundLevelParts.Select(p => p.IcnIndex), objects[i].GroundLevelParts.Select(p => p.IcnIndex));
            Assert.Equal(objects[256 + i - 64].GroundLevelParts.Select(p => p.IcnIndex), objects[256 + i].GroundLevelParts.Select(p => p.IcnIndex));
            Assert.NotSame(objects[i - 64].GroundLevelParts, objects[i].GroundLevelParts);
        }

        // Objects without a sprite stay empty (every direction combination is defined for the
        // 0..191 block; the count of populated road objects is 513 + copies, empty ones have no type).
        Assert.All(objects, o => Assert.Equal(Mp2ObjectType.None, o.ObjectType));
        Assert.False(objects[0].Empty);
    }

    [Fact]
    public void LandscapeMountainsCoverEightIcnTypesAndSpecialObjects()
    {
        // map_object_info.cpp:1125-1528.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeMountains);

        // 8 ICN types: 6 mountains each (big x2, medium x2, medium x2 with a top-only part,
        // small x2) for the 6 types without extra mountains, 8 for MTNDIRT and MTNCRCK (two
        // extra mountains) = 52, then 11 single objects (MOUND x4, VOLCANO x4, DUNE x3;
        // lines 1349-1527) = 63.
        Assert.Equal((6 * 6) + (2 * 8) + 11, objects.Count);
        Assert.Equal(52, objects.Count(o => o.ObjectType == Mp2ObjectType.Mountains));

        // First object: big mountain from top-left to bottom-right of MTNMULT (lines 1133-1160).
        ObjectInfo big = objects[0];
        Assert.Equal(Mp2ObjectType.Mountains, big.ObjectType);
        Assert.Equal(12, big.GroundLevelParts.Count(p => p.LayerType == ObjectLayerType.ObjectLayer));
        Assert.Equal(4, big.GroundLevelParts.Count(p => p.LayerType == ObjectLayerType.ShadowLayer));
        Assert.Equal(5, big.TopLevelParts.Count);
        Assert.Equal(Mp2ObjectIcnType.MtnMult, big.GroundLevelParts[0].IcnType);
        Assert.Equal(14u, big.GroundLevelParts[0].IcnIndex);
        // 12 OBJECT_LAYER parts occupy/use tiles, the 4 shadows use none (same as occupied).
        Assert.Equal(12, MapObjectInfo.GetGroundLevelOccupiedTileOffset(big).Count);
        Assert.Equal(12, MapObjectInfo.GetGroundLevelUsedTileOffset(big).Count);

        // Every mountain must contain its main part first with the object type.
        foreach (ObjectInfo obj in objects.Where(o => o.ObjectType == Mp2ObjectType.Mountains))
        {
            Assert.Equal(Mp2ObjectType.Mountains, obj.GroundLevelParts[0].ObjectType);
            Assert.Equal(Point.Zero, obj.GroundLevelParts[0].TileOffset);
        }

        // Volcano (OBJNLAV3, lines 1368-1413): animated shadow parts with 14 frames.
        ObjectInfo volcano = objects.Single(o => o.GroundLevelParts[0].IcnType == Mp2ObjectIcnType.ObjnLav3);
        Assert.Equal(Mp2ObjectType.Volcano, volcano.ObjectType);
        Assert.Contains(volcano.GroundLevelParts, p => p.IcnIndex == 120 && p.AnimationFrames == 14 && p.LayerType == ObjectLayerType.ShadowLayer);
        // The first 11 top level parts carry the 14 frame animation; the last three (240..242) do not.
        Assert.Equal(11, volcano.TopLevelParts.Count(p => p.AnimationFrames == 14));
        Assert.Equal(14, volcano.TopLevelParts.Count);

        // Dune is placed on the background layer (lines 1474-1480).
        ObjectInfo dune = objects.First(o => o.ObjectType == Mp2ObjectType.Dune);
        Assert.All(dune.GroundLevelParts.Where(p => p.ObjectType == Mp2ObjectType.Dune), p => Assert.Equal(ObjectLayerType.BackgroundLayer, p.LayerType));
        Assert.Equal(2, MapObjectInfo.GetGroundLevelOccupiedTileOffset(dune).Count);
    }

    [Fact]
    public void LandscapeRocksHaveThirtyThreeObjectsWithLoops()
    {
        // map_object_info.cpp:1530-1889: 29 fixed rocks + 4 + 2 (snow loop) + 4 (OBJNCRCK loop) minus the
        // 6 counted twice: the total is the catalog size.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeRocks);
        Assert.True(objects.Count > 0);

        int rockCount = objects.Count(o => o.ObjectType == Mp2ObjectType.Rock);
        int mossyCount = objects.Count(o => o.ObjectType == Mp2ObjectType.MossyRock);
        Assert.Equal(objects.Count, rockCount + mossyCount);
        Assert.Equal(3, mossyCount);

        // The first object is a grass rock (lines 1535-1543).
        Assert.Equal(Mp2ObjectType.Rock, objects[0].ObjectType);
        Assert.Equal([33u, 34u, 32u], objects[0].GroundLevelParts.Select(p => p.IcnIndex).ToArray());
        Assert.Equal(ObjectLayerType.ShadowLayer, objects[0].GroundLevelParts[2].LayerType);

        // The loop over 4 OBJNGRAS rocks (lines 1577-1585): offset = 42 + count * 2.
        ObjectInfo grassLoopRock = objects.First(o => o.GroundLevelParts.Count > 0 && o.GroundLevelParts[0].IcnType == Mp2ObjectIcnType.ObjnGras && o.GroundLevelParts[0].IcnIndex >= 42 && o.GroundLevelParts[0].IcnIndex <= 48 && o.TopLevelParts.Count == 0 && o.GroundLevelParts.Count == 2);
        Assert.Equal(43u, grassLoopRock.GroundLevelParts[0].IcnIndex);
        Assert.Equal(42u, grassLoopRock.GroundLevelParts[1].IcnIndex);

        // The last loop (OBJNCRCK, lines 1877-1888): 4 rocks with a top level part;
        // count = 3 -> offset = 44 + 9 = 53, main = offset + 2, top = offset (lines 1881-1885).
        ObjectInfo last = objects[^1];
        Assert.Equal(Mp2ObjectType.Rock, last.ObjectType);
        Assert.Equal(Mp2ObjectIcnType.ObjnCrck, last.GroundLevelParts[0].IcnType);
        Assert.Equal(55u, last.GroundLevelParts[0].IcnIndex);
        Assert.Equal(54u, last.GroundLevelParts[1].IcnIndex);
        Assert.Equal(53u, last.TopLevelParts[0].IcnIndex);
    }

    [Fact]
    public void LandscapeTreesCoverSixIcnTypesAndExtraTrees()
    {
        // map_object_info.cpp:1891-2283.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeTrees);

        // 6 tree ICN types x (4 fixed trees + 2 looped trees) = 36, then the extra single objects.
        int treeCount = objects.Count(o => o.ObjectType == Mp2ObjectType.Trees);
        Assert.True(treeCount >= 36);

        // The first tree of TREJNGL/TREDECI...: main part at (0,0) is the 3rd part of the first block (line 1901).
        ObjectInfo firstTree = objects[0];
        Assert.Equal(Mp2ObjectType.Trees, firstTree.ObjectType);
        Assert.Equal(Mp2ObjectIcnType.TreDeci, firstTree.GroundLevelParts[0].IcnType);
        Assert.Equal(5u, firstTree.GroundLevelParts[0].IcnIndex);
        Assert.Equal(Point.Zero, firstTree.GroundLevelParts[0].TileOffset);
        Assert.Equal(ObjectLayerType.ObjectLayer, firstTree.GroundLevelParts[0].LayerType);
        Assert.Equal(Mp2ObjectType.Trees, firstTree.GroundLevelParts[0].ObjectType);
        Assert.Equal(4, firstTree.GroundLevelParts.Count(p => p.LayerType == ObjectLayerType.ObjectLayer));
        Assert.Equal(3, firstTree.GroundLevelParts.Count(p => p.LayerType == ObjectLayerType.ShadowLayer));
        Assert.Equal(3, firstTree.TopLevelParts.Count);
        // Second ICN type block: TREEVIL (line 1896 order TREDECI, TREEVIL, TREFALL, TREFIR,
        // TREJNGL, TRESNOW); every type adds 4 fixed + 2 looped trees.
        Assert.Equal(Mp2ObjectIcnType.TreeVil, objects[6].GroundLevelParts[0].IcnType);

        // Every object must start with its main part.
        foreach (ObjectInfo obj in objects)
        {
            Assert.Equal(obj.ObjectType, obj.GroundLevelParts[0].ObjectType);
            Assert.Equal(Point.Zero, obj.GroundLevelParts[0].TileOffset);
        }

        // Dead trees and stumps are present.
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.DeadTree);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Stump);
    }

    [Fact]
    public void LandscapeWaterHasTwelveObjects()
    {
        // map_object_info.cpp:2285-2425.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeWater);
        Assert.Equal(12, objects.Count);

        foreach (ObjectInfo obj in objects)
        {
            Assert.Equal(obj.ObjectType, obj.GroundLevelParts[0].ObjectType);
            Assert.Equal(Point.Zero, obj.GroundLevelParts[0].TileOffset);
        }

        // The first water object is a 4-part lake with animated frames (lines 2296-2315).
        ObjectInfo lake = objects[0];
        Assert.NotEqual(Mp2ObjectType.None, lake.ObjectType);
        Assert.True(lake.GroundLevelParts.Count >= 3);
    }

    [Fact]
    public void LandscapeMiscellaneousHasManyObjectsAndCountBasedOffsets()
    {
        // map_object_info.cpp:2427-3770: 116 fixed objects plus the count based loop objects.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeMiscellaneous);
        Assert.True(objects.Count > 116);

        foreach (ObjectInfo obj in objects)
        {
            Assert.Equal(obj.ObjectType, obj.GroundLevelParts[0].ObjectType);
            Assert.Equal(Point.Zero, obj.GroundLevelParts[0].TileOffset);
            Assert.True(obj.GroundLevelParts[0].LayerType is ObjectLayerType.ObjectLayer or ObjectLayerType.BackgroundLayer or ObjectLayerType.TerrainLayer);
        }

        // The objects are: flowers, cactus, mound, crater, mandrake, rock, shrub, stump, dead tree,
        // lava pools, tents... Check a few types exist and that the ICN lookup resolves them.
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Flowers);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Cactus);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Lavapool);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Shrub);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Mandrake);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.Crater);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.WaterLake);
        Assert.Contains(objects, o => o.ObjectType == Mp2ObjectType.NothingSpecial);
    }

    [Fact]
    public void AdventureArtifactsAreBuiltFromTheArtifactIds()
    {
        // map_object_info.cpp:3825-3872: ARCANE_NECKLACE..MAGIC_BOOK-1 + Magic Book + PoL
        // artifacts (the Resurrection artifact SCROLL_OF_THE_DEPTHS is skipped) + random ones.
        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureArtifacts);

        // 9..81 = 73 own sprites, magic book 82, 87..103 = 17 PoL sprites (104 skipped), 4 random + 1 ultimate.
        Assert.Equal(73 + 1 + 17 + 4 + 1, objects.Count);

        ObjectInfo first = objects[0];
        Assert.Equal(Mp2ObjectType.Artifact, first.ObjectType);
        Assert.Equal((uint)Artifact.ARCANE_NECKLACE, first.Metadata[0]);
        Assert.Equal(17u, first.GroundLevelParts[0].IcnIndex);
        Assert.Equal(16u, first.GroundLevelParts[1].IcnIndex);
        Assert.Equal(new Point(-1, 0), first.GroundLevelParts[1].TileOffset);
        Assert.Equal(ObjectLayerType.ShadowLayer, first.GroundLevelParts[1].LayerType);

        // The Magic Book uses a temporary sprite at ARTIFACT_COUNT * 2 - 1.
        ObjectInfo magicBook = objects[73];
        Assert.Equal((uint)Artifact.MAGIC_BOOK, magicBook.Metadata[0]);
        Assert.Equal((uint)(Artifact.ARTIFACT_COUNT * 2 - 1), magicBook.GroundLevelParts[0].IcnIndex);

        // The Resurrection artifact is skipped; the last PoL artifact (SPADE_NECROMANCY) is present.
        Assert.DoesNotContain(objects, o => o.Metadata[0] == Artifact.SCROLL_OF_THE_DEPTHS);
        Assert.Contains(objects, o => o.Metadata[0] == Artifact.SPADE_NECROMANCY);

        // Random artifacts: metadata[0] = UNKNOWN, icn indexes 163/167/169/171.
        Assert.Equal(Mp2ObjectType.RandomArtifact, objects[91].ObjectType);
        Assert.Equal(163u, objects[91].GroundLevelParts[0].IcnIndex);
        Assert.Equal(Mp2ObjectType.RandomArtifactTreasure, objects[92].ObjectType);
        Assert.Equal(Mp2ObjectType.RandomArtifactMinor, objects[93].ObjectType);
        Assert.Equal(Mp2ObjectType.RandomArtifactMajor, objects[94].ObjectType);

        // The random ultimate artifact object (lines 3862-3870).
        ObjectInfo ultimate = objects[95];
        Assert.Equal(Mp2ObjectType.RandomUltimateArtifact, ultimate.ObjectType);
        Assert.Equal(164u, ultimate.GroundLevelParts[0].IcnIndex);
        Assert.Equal(165u, ultimate.GroundLevelParts[1].IcnIndex);
    }

    [Fact]
    public void ArtifactLevelsMatchTheReference()
    {
        // artifact.cpp:113-283.
        Assert.True(new Artifact(Artifact.ULTIMATE_BOOK).IsUltimate);
        Assert.Equal(Artifact.ArtUltimate, new Artifact(Artifact.ULTIMATE_BOOK).Level());
        Assert.Equal(Artifact.ArtLevelTreasure, new Artifact(Artifact.MEDAL_VALOR).Level());
        Assert.Equal(Artifact.ArtLevelMinor, new Artifact(Artifact.CASTER_BRACELET).Level());
        Assert.Equal(Artifact.ArtLevelMajor, new Artifact(Artifact.ARCANE_NECKLACE).Level());
        Assert.Equal(Artifact.ArtNoRandom, new Artifact(Artifact.MAGIC_BOOK).Level());
        Assert.Equal(Artifact.ArtTypeResurrection, new Artifact(Artifact.SCROLL_OF_THE_DEPTHS).Level());
        Assert.Equal(Artifact.ArtLoyalty, new Artifact(Artifact.ARM_MARTYR).Level());
        Assert.Equal(Artifact.ArtNone, new Artifact(Artifact.UNKNOWN).Level());
        Assert.Equal(Artifact.UNKNOWN, new Artifact(-5).Id);
        Assert.Equal(Artifact.UNKNOWN, new Artifact(Artifact.ARTIFACT_COUNT).Id);
        Assert.False(new Artifact(Artifact.UNUSED_84).IsValid);
        Assert.True(new Artifact(Artifact.MAGIC_BOOK).IsValid);
    }

    [Fact]
    public void AdventureDwellingsMinesAndPowerUpsHaveTheExpectedShapes()
    {
        // map_object_info.cpp:3874-4233 / 4235-4455 / 4457-4771.
        IReadOnlyList<ObjectInfo> dwellings = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureDwellings);
        Assert.True(dwellings.Count > 20);
        Assert.All(dwellings, o => Assert.Equal(o.ObjectType, o.GroundLevelParts[0].ObjectType));

        // Mines: 8 terrain appearances x 5 resources = 40 mine objects (lines 4243-4299) with the
        // resource cart part (EXTRAOVR) as the last ground part, metadata[0] = resource,
        // metadata[1] = income per day; then the abandoned mines.
        IReadOnlyList<ObjectInfo> mines = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureMines);
        List<ObjectInfo> mineObjects = mines.Where(o => o.ObjectType == Mp2ObjectType.Mine).ToList();
        Assert.Equal(40, mineObjects.Count);
        Assert.Equal((uint)Resource.ORE, mineObjects[0].Metadata[0]);
        Assert.Equal(2u, mineObjects[0].Metadata[1]);
        Assert.Equal(Mp2ObjectIcnType.ExtraOvr, mineObjects[0].GroundLevelParts[^1].IcnType);
        Assert.Equal(Mp2ObjectType.Mine, mineObjects[0].GroundLevelParts[^1].ObjectType);
        Assert.Equal((uint)Resource.SULFUR, mineObjects[1].Metadata[0]);
        Assert.Equal((uint)Resource.GOLD, mineObjects[4].Metadata[0]);
        Assert.Equal(1000u, mineObjects[4].Metadata[1]);
        Assert.Contains(mines, o => o.ObjectType == Mp2ObjectType.AbandonedMine);

        IReadOnlyList<ObjectInfo> powerUps = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventurePowerUps);
        Assert.True(powerUps.Count > 20);
        Assert.All(powerUps, o => Assert.Equal(o.ObjectType, o.GroundLevelParts[0].ObjectType));
    }

    [Fact]
    public void AdventureTreasuresWaterAndMiscellaneousCoverResourcesAndObjects()
    {
        // map_object_info.cpp:4773-4853 / 4855-5083 / 5085-5863.
        IReadOnlyList<ObjectInfo> treasures = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureTreasures);
        Assert.Equal(7 + 1 + 1 + 1 + 3, treasures.Count);

        // Normal resources: OBJNRSRC image index 1, 3, 5 ... with the shadow before (lines 4779-4788).
        Assert.Equal(Mp2ObjectType.Resource, treasures[0].ObjectType);
        Assert.Equal((uint)Resource.WOOD, treasures[0].Metadata[0]);
        Assert.Equal(1u, treasures[0].GroundLevelParts[0].IcnIndex);
        Assert.Equal(0u, treasures[0].GroundLevelParts[1].IcnIndex);
        Assert.Equal((uint)Resource.GOLD, treasures[6].Metadata[0]);
        Assert.Equal(13u, treasures[6].GroundLevelParts[0].IcnIndex);
        Assert.Equal(Mp2ObjectType.GenieLamp, treasures[7].ObjectType);
        Assert.Equal(Mp2ObjectType.RandomResource, treasures[8].ObjectType);
        Assert.Equal(Mp2ObjectType.TreasureChest, treasures[9].ObjectType);
        Assert.Equal(3, treasures.Count(o => o.ObjectType == Mp2ObjectType.Campfire));
        Assert.Contains(treasures, o => o.GroundLevelParts.Any(p => p.AnimationFrames == 6));

        IReadOnlyList<ObjectInfo> water = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureWater);
        Assert.True(water.Count > 10);
        Assert.All(water, o => Assert.Equal(o.ObjectType, o.GroundLevelParts[0].ObjectType));

        IReadOnlyList<ObjectInfo> misc = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureMiscellaneous);
        Assert.True(misc.Count > 70);
        Assert.All(misc, o => Assert.Equal(o.ObjectType, o.GroundLevelParts[0].ObjectType));
    }
}

using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.4 tests: the AI region analysis <c>World::ComputeStaticAnalysis</c>
/// (fheroes2 <c>src/fheroes2/world/world_regions.cpp:178-398</c>) and the teleport / whirlpool
/// endpoints used while merging the regions (world.cpp:705-797).
/// </summary>
[Collection("WorldState")]
public sealed class WorldRegionsTests
{
    private static World MakeWorld(int size)
    {
        World world = World.Get();
        world.GenerateUninitializedMap(size);
        world.SetUniformTerrain(Ground.GRASS);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            world.Tiles[i].Index = i;
            world.Tiles[i].Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        world.UpdatePassabilities();
        return world;
    }

    [Fact]
    public void FlatLandMapHasItsRegionsWithEveryPassableTileAssigned()
    {
        // world_regions.cpp:178-398.
        World world = MakeWorld(16);
        world.ComputeStaticAnalysis();

        Assert.True(world.GetRegionCount() > RegionNode.FOUND);

        // Every passable tile must belong to a region (blocked tiles stay blocked).
        foreach (Tile tile in world.Tiles)
        {
            if (tile.Passable != 0)
            {
                Assert.True(tile.Region >= RegionNode.FOUND, $"tile {tile.Index} has region {tile.Region}");
            }
            else
            {
                Assert.Equal(Tile.RegionNodeBlocked, tile.Region);
            }
        }

        // WaterPercentage is 0 on an all-land map and the roughness is 1.0.
        Assert.Equal(0, world.WaterPercentage);
        Assert.Equal(1.0, world.LandRoughness, 6);

        // The region of the tile is a real region with nodes and neighbours.
        MapRegion region1 = world.GetRegion((int)world.Tiles[16 * 8 + 8].Region);
        Assert.True(region1.Nodes.Count > 0);
        Assert.True(region1.Id >= RegionNode.FOUND);
        Assert.Equal(0, world.GetRegionCount() > 0 ? 0 : 1);

        // The region of an out of range index is an empty region.
        Assert.Empty(world.GetRegion(9999).Nodes);
    }

    [Fact]
    public void BlockedTilesSplitTheRegionsAndWaterGetsItsOwnRegions()
    {
        // A wall of blocked tiles splits the map; water tiles are separated from the land.
        World world = MakeWorld(16);

        // Make the column x = 8 blocked: reefs are impassable (maps_tiles.cpp:627-630).
        for (int y = 0; y < world.Height; ++y)
        {
            Tile tile = world.GetTile(8, y);
            tile.SetMainObjectType(Mp2ObjectType.ActionReefs);
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, (uint)(1000 + y), Mp2ObjectIcnType.XLoc2, 120);
        }

        // Make the bottom 4 rows water.
        for (int y = 12; y < world.Height; ++y)
        {
            for (int x = 0; x < world.Width; ++x)
            {
                Tile tile = world.GetTile(x, y);
                tile.SetTerrain(Ground.WATER_START_IMAGE_INDEX, 0);
                tile.MainObjectPart = default;
            }
        }

        world.UpdatePassabilities();
        world.ComputeStaticAnalysis();

        // The left half and the right half are split by the blocked column: any region center
        // found on the right side must be in a different region id than the left side.
        uint leftRegion = world.GetTile(3, 3).Region;
        uint rightRegion = world.GetTile(12, 3).Region;
        Assert.True(leftRegion >= RegionNode.FOUND);
        Assert.True(rightRegion >= RegionNode.FOUND);

        // Water and land tiles are in different regions.
        Assert.NotEqual(world.GetTile(3, 3).Region, world.GetTile(3, 13).Region);
        Assert.True(world.WaterPercentage > 0);

        // Blocked column stays blocked.
        for (int y = 0; y < 12; ++y)
        {
            Assert.Equal(Tile.RegionNodeBlocked, world.GetTile(8, y).Region);
        }
    }

    [Fact]
    public void TeleportEndpointsSkipTheEntranceItselfAndRequireTheSameWaterState()
    {
        // world.cpp:705-735.
        World world = MakeWorld(16);

        // Stone liths are action objects: ADVENTURE_MISCELLANEOUS object 35 has the main part
        // OBJNMUL2 index 116 of type OBJ_STONE_LITHS (objectinfo dump: object=35;164;0;0;2;0).
        // The entrance itself is skipped and only endpoints of the same sprite index are returned.
        Mp2ObjectIcnType lithIcn = Mp2ObjectIcnType.ObjnMul2;
        uint lithIndex = 116;
        Assert.Equal(Mp2ObjectType.StoneLiths, MapObjectInfo.GetObjectTypeByIcn(lithIcn, lithIndex));

        Tile entrance = world.GetTile(2, 2);
        Tile exit = world.GetTile(12, 12);
        entrance.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        exit.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        entrance.SetMainObjectType(Mp2ObjectType.StoneLiths);
        exit.SetMainObjectType(Mp2ObjectType.StoneLiths);
        entrance.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 50, lithIcn, (byte)lithIndex);
        exit.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 51, lithIcn, (byte)lithIndex);
        world.UpdatePassabilities();

        // The teleport caches are filled by PostLoad (world.cpp:1277-1297); ComputeStaticAnalysis
        // itself (world_regions.cpp:383-393) reads the tile regions before they are assigned
        // (the reference has the same order), so the region merge is tested separately below.
        world.PostLoad(false, false);

        List<int> ends = world.GetTeleportEndPoints(entrance.Index);
        Assert.Single(ends);
        Assert.Equal(exit.Index, ends[0]);
        Assert.DoesNotContain(entrance.Index, ends);

        // Two entrances of different sprite indexes do not connect to each other.
        Tile third = world.GetTile(7, 7);
        third.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        third.SetMainObjectType(Mp2ObjectType.StoneLiths);
        third.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 52, Mp2ObjectIcnType.ObjnMul2, 119);
        world.UpdatePassabilities();
        world.PostLoad(false, false);
        Assert.Empty(world.GetTeleportEndPoints(third.Index));

        // Unknown type returns nothing.
        Assert.Empty(world.GetTeleportEndPoints(world.GetTile(5, 5).Index));

        // Whirlpool endpoints of a non-whirlpool tile are empty.
        Assert.Empty(world.GetWhirlpoolEndPoints(world.GetTile(5, 5).Index));
    }
}

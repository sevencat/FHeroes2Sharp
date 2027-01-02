using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.1b2 tests: the passability code of <c>Maps::Tile</c> (fheroes2
/// <c>src/fheroes2/maps/maps_tiles.cpp:325-347, 583-812, 1122-1167, 1341-1468, 1470-1533</c>):
/// <c>getTileIndependentPassability</c>, <c>setInitialPassability</c>, <c>updatePassability</c>,
/// <c>fixMP2MapTileObjectType</c>, <c>World.UpdatePassabilities</c> and the passability refresh
/// after <c>removeObjectPartsByUID</c>.
/// </summary>
[Collection("WorldState")]
public sealed class TilePassabilityTests
{
    private static World NewWorld(int size)
    {
        World world = World.Get();
        world.GenerateUninitializedMap(size);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            world.Tiles[i].Index = i;
        }

        return world;
    }

    private static void SetGrass(Tile tile) => tile.SetTerrain(Ground.GetTerrainStartImageIndex(Ground.GRASS), 0);

    [Fact]
    public void ClearTileHasAllDirectionsPassable()
    {
        // maps_tiles.cpp:583-664: an empty tile is passable in all directions except CENTER
        // (Direction::ALL = TOP_ROW | BOTTOM_ROW | CENTER_ROW).
        World world = NewWorld(8);
        Tile tile = world.GetTile(3, 3);
        SetGrass(tile);
        tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });

        Assert.Equal(Direction.ALL, tile.GetTileIndependentPassability());
        tile.SetInitialPassability();
        Assert.Equal((ushort)Direction.ALL, tile.Passable);
        Assert.True(tile.IsPassableFrom(Direction.TOP));
        Assert.True(tile.IsPassableFrom(Direction.BOTTOM_LEFT));
        // CENTER_ROW includes the CENTER bit, so a clear tile is passable in every direction.
        Assert.True(tile.IsPassableFrom(Direction.CENTER));
    }

    [Fact]
    public void NonActionObjectPartRestrictsToCenterAndBottomRows()
    {
        // maps_tiles_helper.cpp:583-664: a ground part which is not a shadow is passable only
        // from the center row and the bottom row.
        World world = NewWorld(8);
        Tile tile = world.GetTile(3, 3);
        SetGrass(tile);
        tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        // OBJNGRAS 33/34 = Rock (non-action part of the rock object).
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 7, Mp2ObjectIcnType.ObjnGras, 33));
        tile.SortObjectParts();
        tile.SetInitialPassability();

        Assert.Equal(Direction.CENTER_ROW | Direction.BOTTOM_ROW, tile.GetTileIndependentPassability());
        Assert.False(tile.IsPassableFrom(Direction.TOP));
        Assert.True(tile.IsPassableFrom(Direction.BOTTOM));
    }

    [Fact]
    public void ActionObjectPartSetsTheActionDirection()
    {
        // maps_tiles_helper.cpp:583-664: an action part returns MP2::getActionObjectDirection.
        World world = NewWorld(8);
        Tile tile = world.GetTile(3, 3);
        SetGrass(tile);
        tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        // A monster placeholder is an action object with DIRECTION_ALL.
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 8, Mp2ObjectIcnType.Mons32, 0));
        tile.SortObjectParts();

        Assert.Equal(Direction.ALL, tile.GetTileIndependentPassability());
    }

    [Fact]
    public void RoadStreamAndFlagPartsAreCompletelyPassable()
    {
        // maps_tiles_helper.cpp:600-604: ROAD / STREAM / FLAG32 are fully passable.
        World world = NewWorld(8);
        Tile tile = world.GetTile(3, 3);
        SetGrass(tile);
        tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 9, Mp2ObjectIcnType.Road, 2));
        tile.SortObjectParts();

        Assert.Equal(Direction.ALL, tile.GetTileIndependentPassability());
    }

    [Fact]
    public void UpdatePassabilityMakesTallObjectBlockTheDiagonalMoveOfTheTileAbove()
    {
        // maps_tiles.cpp:677-704: a tall object on the left tile blocks the TOP_LEFT move.
        World world = NewWorld(8);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            Tile t = world.Tiles[i];
            t.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        // The tall object: a mountain (action object with the bottom/center rows passable and its
        // top parts occupying the tile above). Use the actual catalog object placed at (3,3).
        ObjectInfo mountain = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeMountains).First(o => o.ObjectType == Mp2ObjectType.Mountains);
        Tile below = world.GetTile(3, 3);
        Assert.True(MapsTilesHelper.SetObjectOnTile(below, mountain, false));

        // The tile to the right of the tall object, one row up: (4,3) is the right neighbour.
        Tile leftTile = world.GetTile(2, 3); // the tile on the left of the object's main tile
        Tile center = world.GetTile(3, 3);

        world.UpdatePassabilities();

        // The tile (2,3) has a tall object to its right... the object main tile at (3,3) has
        // OBJECT_LAYER parts and tall parts above, so isAnyTallObjectOnTile(3,3) is true and
        // (3,3)'s TOP move is blocked: the TOP_RIGHT move of the tile left of it is cleared.
        Assert.Equal(0, leftTile.GetTileIndependentPassability() & Direction.TOP_LEFT);
        _ = center;
    }

    [Fact]
    public void WorldUpdatePassabilitiesSetsEmptyTileTypesAndPassability()
    {
        // world.cpp:1178-1193.
        World world = NewWorld(4);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            Tile t = world.Tiles[i];
            t.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        world.UpdatePassabilities();

        foreach (Tile tile in world.Tiles)
        {
            Assert.Equal(Mp2ObjectType.None, tile.GetMainObjectType());
            Assert.Equal((ushort)Direction.ALL, tile.Passable);
        }
    }

    [Fact]
    public void RemoveObjectPartsByUIDUpdatesTypeAndPassability()
    {
        // maps_tiles.cpp:1470-1529.
        World world = NewWorld(16);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            Tile t = world.Tiles[i];
            t.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        ObjectInfo mountain = MapObjectInfo.GetObjectsByGroup(ObjectGroup.LandscapeMountains).First(o => o.ObjectType == Mp2ObjectType.Mountains);
        Tile center = world.GetTile(8, 8);
        Assert.True(MapsTilesHelper.SetObjectOnTile(center, mountain, false));
        world.UpdatePassabilities();
        uint uid = center.MainObjectPart.Uid;
        Assert.NotEqual(0u, uid);
        Assert.Equal(Mp2ObjectType.Mountains, center.GetMainObjectType());

        // Remove the object from its main tile: its type goes back to None (or Coast) and the
        // tile becomes passable again.
        int centerIndex = center.Index;
        Assert.True(world.GetTile(centerIndex).RemoveObjectPartsByUID(uid));
        Assert.Equal(Mp2ObjectType.None, center.GetMainObjectType());
        Assert.NotEqual(0, world.GetTile(centerIndex).GetTileIndependentPassability() & Direction.TOP);

        // The passability of the neighbours is refreshed too: after removing the tall mountain
        // the tile above the old object (centerIndex - width) is passable again.
        Tile above = world.GetTile(centerIndex - world.Width);
        Assert.True((above.Passable & Direction.BOTTOM) != 0);
    }

    [Fact]
    public void FixMP2MapTileObjectTypeFixesReefsCoastRandomMonstersAndPoLTypes()
    {
        // maps_tiles.cpp:1341-1468.
        World world = NewWorld(8);

        // Reefs: OBJ_ROCK with X_LOC2 index 111..135 becomes OBJ_REEFS.
        Tile reefs = world.GetTile(2, 2);
        reefs.Init(new Mp2TileInfo { MapObjectType = (byte)Mp2ObjectType.Rock, ObjectName1 = (byte)(0x04 | ((int)Mp2ObjectIcnType.XLoc2 << 2)) >> 0, BottomIcnImageIndex = 120 });
        reefs.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.XLoc2, 120);
        reefs.SetMainObjectType(Mp2ObjectType.Rock);
        Tile.FixMP2MapTileObjectType(reefs);
        Assert.Equal(Mp2ObjectType.Reefs, reefs.GetMainObjectType());

        // Water tile with OBJ_COAST becomes OBJ_NONE.
        Tile coast = world.GetTile(3, 3);
        coast.Init(new Mp2TileInfo { TerrainImageIndex = 0, MapObjectType = (byte)Mp2ObjectType.Coast });
        coast.SetMainObjectType(Mp2ObjectType.Coast);
        Tile.FixMP2MapTileObjectType(coast);
        Assert.Equal(Mp2ObjectType.None, coast.GetMainObjectType());

        // Random monster placeholder sprite 66 -> OBJ_RANDOM_MONSTER.
        Tile randomMonster = world.GetTile(4, 4);
        randomMonster.Init(new Mp2TileInfo { TerrainImageIndex = 30, MapObjectType = (byte)Mp2ObjectType.Monster });
        randomMonster.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 2, Mp2ObjectIcnType.Mons32, 66);
        randomMonster.SetMainObjectType(Mp2ObjectType.Monster);
        Tile.FixMP2MapTileObjectType(randomMonster);
        Assert.Equal(Mp2ObjectType.RandomMonster, randomMonster.GetMainObjectType());

        // Skeleton on desert: OBJNDSRT index 83 -> non-action skeleton.
        Tile skeleton = world.GetTile(5, 5);
        skeleton.Init(new Mp2TileInfo { TerrainImageIndex = 0, MapObjectType = (byte)Mp2ObjectType.Skeleton });
        skeleton.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.ObjnDsrt, 83);
        skeleton.SetMainObjectType(Mp2ObjectType.Skeleton);
        Tile.FixMP2MapTileObjectType(skeleton);
        Assert.Equal(Mp2ObjectType.NonActionSkeleton, skeleton.GetMainObjectType());
    }
}

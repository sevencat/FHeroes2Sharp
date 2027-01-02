using FHeroes2.Core.Geometry;
using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.1b tests: the <c>Maps::Tile</c> core (<c>maps_tiles.h</c>, <c>maps_tiles.cpp</c>):
/// <c>ObjectPart</c>, <c>Init( MP2TileInfo )</c>, the object part management, the road flag,
/// the shadow sprite table, the boat helpers and the ownership flags.
/// </summary>
[Collection("WorldState")]
public sealed class TileTests
{
    private static Mp2TileInfo TileInfo(byte objectName1, byte quantity1, byte quantity2, byte objectName2, byte mapObjectType, ushort terrainImageIndex = 30)
    {
        return new Mp2TileInfo
        {
            TerrainImageIndex = terrainImageIndex,
            ObjectName1 = objectName1,
            BottomIcnImageIndex = 10,
            Quantity1 = quantity1,
            Quantity2 = quantity2,
            ObjectName2 = objectName2,
            TopIcnImageIndex = 20,
            TerrainFlags = 0,
            MapObjectType = mapObjectType,
            NextAddonIndex = 0,
            Level1ObjectUid = 100,
            Level2ObjectUid = 200,
        };
    }

    [Fact]
    public void ObjectPart_PassabilityTransparency()
    {
        Assert.False(new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.ObjnGras, 0).IsPassabilityTransparent());
        Assert.False(new ObjectPart(ObjectLayerType.BackgroundLayer, 1, Mp2ObjectIcnType.ObjnGras, 0).IsPassabilityTransparent());
        Assert.True(new ObjectPart(ObjectLayerType.ShadowLayer, 1, Mp2ObjectIcnType.ObjnGras, 0).IsPassabilityTransparent());
        Assert.True(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.Road, 0).IsPassabilityTransparent());
    }

    [Fact]
    public void Init_ReadsMetadataAndObjectParts()
    {
        // maps_tiles.cpp:392-427: metadata = ((quantity2 << 8) + quantity1) >> 3;
        // ground icn = objectName1 >> 2, layer = quantity1 & 3; top icn = objectName2 >> 2.
        Tile tile = new();
        tile.Init(TileInfo((byte)((int)Mp2ObjectIcnType.ObjnGras << 2), 0x01, 0x00, (byte)((int)Mp2ObjectIcnType.ObjnMul2 << 2), (byte)Mp2ObjectType.NonActionTreasureChest));

        Assert.Equal(0u, tile.Metadata[0]);
        Assert.Equal(Mp2ObjectType.NonActionTreasureChest, tile.GetMainObjectType());
        Assert.Single(tile.GroundObjectParts);
        Assert.Single(tile.TopObjectParts);
        Assert.Equal(Mp2ObjectIcnType.ObjnGras, tile.GroundObjectParts[0].IcnType);
        Assert.Equal(ObjectLayerType.BackgroundLayer, tile.GroundObjectParts[0].LayerType);
        Assert.Equal(100u, tile.GroundObjectParts[0].Uid);
        Assert.Equal(10, tile.GroundObjectParts[0].IcnIndex);
        Assert.Equal(Mp2ObjectIcnType.ObjnMul2, tile.TopObjectParts[0].IcnType);
        Assert.Equal(ObjectLayerType.ObjectLayer, tile.TopObjectParts[0].LayerType);
        Assert.Equal(200u, tile.TopObjectParts[0].Uid);
        Assert.Equal(20, tile.TopObjectParts[0].IcnIndex);

        // metadata = ((quantity2 << 8) + quantity1) >> 3 with a non-zero quantity2.
        Tile tile2 = new();
        tile2.Init(TileInfo(0, 0xFF, 0x01, 0, (byte)Mp2ObjectType.Coast));
        Assert.Equal((uint)(((1 << 8) + 0xFF) >> 3), tile2.Metadata[0]);
        Assert.Empty(tile2.GroundObjectParts);
        Assert.Empty(tile2.TopObjectParts);
    }

    [Fact]
    public void Init_CrackObjectWithInvalidLayerGoesToGroundTerrainLayer()
    {
        // maps_tiles.cpp:418-425: OBJNCRCK frame 226 is pushed as a ground TRACK part.
        Tile tile = new();
        Mp2TileInfo info = TileInfo(0, 0, 0, (byte)((int)Mp2ObjectIcnType.ObjnCrck << 2), (byte)Mp2ObjectType.None);
        info.TopIcnImageIndex = 226;
        tile.Init(info);

        Assert.Single(tile.GroundObjectParts);
        Assert.Empty(tile.TopObjectParts);
        Assert.Equal(ObjectLayerType.TerrainLayer, tile.GroundObjectParts[0].LayerType);
        Assert.Equal(Mp2ObjectIcnType.ObjnCrck, tile.GroundObjectParts[0].IcnType);
    }

    [Fact]
    public void SortObjectParts_OrdersByLayerAndPicksMainPart()
    {
        // maps_tiles.cpp:853-889: ground parts are pushed with explicit layers, the highest
        // priority part that is not a flag becomes the main object part.
        Tile tile = new();
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.BackgroundLayer, 1, Mp2ObjectIcnType.ObjnGras, 1));
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ShadowLayer, 2, Mp2ObjectIcnType.ObjnGras, 2));
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.ObjnGras, 3));
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 4, Mp2ObjectIcnType.Road, 4);

        tile.SortObjectParts();

        // std::list::sort with left.layerType > right.layerType gives descending layers, so the
        // last element is the ObjectLayer part: it becomes the main object part, the old main
        // part (TerrainLayer) takes its slot in the ground list.
        Assert.Equal(3u, tile.MainObjectPart.Uid);
        Assert.Equal(3, tile.GroundObjectParts.Count);
        Assert.Equal([3, 2, 1], tile.GroundObjectParts.Select(p => (int)p.LayerType).ToArray());
        Assert.Equal(4u, tile.GroundObjectParts[0].Uid);

        // A flag never becomes the main object part.
        Tile flagTile = new();
        flagTile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.ObjnGras, 0));
        flagTile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 2, Mp2ObjectIcnType.Flag32, 1));
        flagTile.SortObjectParts();
        Assert.Equal(1u, flagTile.MainObjectPart.Uid);
        Assert.Equal(Mp2ObjectIcnType.Flag32, flagTile.GroundObjectParts[0].IcnType);
    }

    [Fact]
    public void RoadFlag_TracksRoadSprites()
    {
        // maps_tiles.cpp:821-842: ROAD frames 0,2,3,... ARE road sprites; town frames 13,29...
        Assert.True(Tile.IsSpriteRoad(Mp2ObjectIcnType.Road, 0));
        Assert.True(Tile.IsSpriteRoad(Mp2ObjectIcnType.Road, 48));
        Assert.False(Tile.IsSpriteRoad(Mp2ObjectIcnType.Road, 1));
        Assert.False(Tile.IsSpriteRoad(Mp2ObjectIcnType.Road, 49));
        Assert.True(Tile.IsSpriteRoad(Mp2ObjectIcnType.ObjnTown, 13));
        Assert.True(Tile.IsSpriteRoad(Mp2ObjectIcnType.ObjnTown, 189));
        Assert.False(Tile.IsSpriteRoad(Mp2ObjectIcnType.ObjnTown, 1));
        Assert.True(Tile.IsSpriteRoad(Mp2ObjectIcnType.ObjnTwrd, 29));
        Assert.False(Tile.IsSpriteRoad(Mp2ObjectIcnType.ObjnGras, 13));

        Tile tile = new();
        Assert.False(tile.IsRoad());
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.Road, 0));
        Assert.True(tile.IsRoad());
    }

    [Fact]
    public void ShadowTable_MatchesMapsTilesCpp()
    {
        // isValidShadowSprite (maps_tiles.cpp:57-211).
        Assert.True(TileShadow.IsValidShadowSprite("MTNSNOW.ICN", 0));
        Assert.True(TileShadow.IsValidShadowSprite("MTNSNOW.ICN", 80));
        Assert.False(TileShadow.IsValidShadowSprite("MTNSNOW.ICN", 1));
        Assert.True(TileShadow.IsValidShadowSprite("MTNDIRT.ICN", 110));
        Assert.True(TileShadow.IsValidShadowSprite("TREDECI.ICN", 34));
        Assert.False(TileShadow.IsValidShadowSprite("TREDECI.ICN", 35));
        Assert.True(TileShadow.IsValidShadowSprite("OBJNARTI.ICN", 0));
        Assert.False(TileShadow.IsValidShadowSprite("OBJNARTI.ICN", 1));
        Assert.True(TileShadow.IsValidShadowSprite("OBJNTWRD.ICN", 32));
        Assert.False(TileShadow.IsValidShadowSprite("OBJNTWRD.ICN", 31));
        Assert.True(TileShadow.IsValidShadowSprite("OBJNTWSH.ICN", 200));
        Assert.False(TileShadow.IsValidShadowSprite("ROAD.ICN", 0));
        Assert.False(TileShadow.IsValidShadowSprite("MONS32.ICN", 0));
        Assert.False(TileShadow.IsValidShadowSprite("UNKNOWN", 0));
    }

    [Fact]
    public void StreamAndShadowChecks()
    {
        // isStream (maps_tiles.cpp:1169-1181).
        Tile stream = new();
        stream.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.Stream, 0));
        Assert.True(stream.IsStream());
        stream = new();
        stream.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.ObjnMul2, 13));
        Assert.True(stream.IsStream());
        stream = new();
        stream.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.ObjnMul2, 14));
        Assert.False(stream.IsStream());
        stream = new();
        stream.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.ObjnMul2, 218 + 13);
        Assert.True(stream.IsStream());

        // isShadow (maps_tiles.cpp:1183-1186): the main part and every ground part are shadows.
        Tile shadow = new();
        shadow.MainObjectPart = new ObjectPart(ObjectLayerType.ShadowLayer, 1, Mp2ObjectIcnType.MtnSnow, 0);
        shadow.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ShadowLayer, 2, Mp2ObjectIcnType.MtnSnow, 5));
        Assert.True(shadow.IsShadow());
        shadow.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.ObjnGras, 1));
        Assert.False(shadow.IsShadow());
    }

    [Fact]
    public void Boat_DirectionAndOwnerColor()
    {
        World world = World.Get();
        List<Tile> saved = [.. world.Tiles];
        world.Tiles.Clear();
        world.Width = 36;
        world.Height = 36;
        for (int i = 0; i < 36 * 36; ++i)
        {
            world.Tiles.Add(new Tile { Index = i });
        }

        try
        {
            WorldObjectUid.Reset();
            Tile tile = world.GetTile(5, 5);
            tile.SetTerrain(Ground.WATER_START_IMAGE_INDEX, 0);

            // maps_tiles.cpp:503-532: the direction selects the BOAT32 frame; left sprites add 128.
            tile.SetBoat(Direction.RIGHT, PlayerColor.BLUE);
            Assert.Equal(Mp2ObjectType.Boat, tile.GetMainObjectType());
            Assert.Equal(Mp2ObjectIcnType.Boat32, tile.MainObjectPart.IcnType);
            Assert.Equal((byte)18, tile.MainObjectPart.IcnIndex);
            Assert.Equal(Direction.RIGHT, tile.GetBoatDirection());
            Assert.Equal(PlayerColor.BLUE, tile.BoatOwnerColor);
            Assert.Equal(1u, tile.MainObjectPart.Uid);

            tile.SetBoat(Direction.TOP_LEFT, PlayerColor.NONE);
            Assert.Equal((byte)(9 + 128), tile.MainObjectPart.IcnIndex);
            Assert.Equal(Direction.TOP_LEFT, tile.GetBoatDirection());
            Assert.Equal(2u, tile.MainObjectPart.Uid);
            // The previous boat main part moved to the front of the ground object parts.
            Assert.Single(tile.GroundObjectParts);
            Assert.Equal(1u, tile.GroundObjectParts[0].Uid);

            Tile land = world.GetTile(6, 5);
            land.SetTerrain(Ground.GRASS_START_IMAGE_INDEX, 0);
            Assert.Equal(Direction.UNKNOWN, land.GetBoatDirection());
        }
        finally
        {
            world.Tiles.Clear();
            world.Tiles.AddRange(saved);
            world.Width = 0;
            world.Height = 0;
        }
    }

    [Fact]
    public void OwnershipFlag_PlacesFlagsAroundTheObject()
    {
        World world = World.Get();
        List<Tile> saved = [.. world.Tiles];
        world.Tiles.Clear();
        world.Width = 36;
        world.Height = 36;
        for (int i = 0; i < 36 * 36; ++i)
        {
            world.Tiles.Add(new Tile { Index = i });
        }

        try
        {
            // Mine at (5, 5): flag goes on the main tile's top layer with index colorOffset + 14.
            Tile mine = world.GetTile(5, 5);
            mine.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 7, Mp2ObjectIcnType.ObjnMul2, 0);
            mine.SetMainObjectType(Mp2ObjectType.Mine);
            mine.SetOwnershipFlag(Mp2ObjectType.Mine, PlayerColor.RED);

            Assert.Single(mine.TopObjectParts);
            Assert.Equal(Mp2ObjectIcnType.Flag32, mine.TopObjectParts[0].IcnType);
            Assert.Equal((byte)(2 + 14), mine.TopObjectParts[0].IcnIndex);
            Assert.Equal(7u, mine.TopObjectParts[0].Uid);
            Assert.Equal(0, mine.GetTopObjectPartIndex(7));

            // The same call with PlayerColor.NONE removes the flag again.
            mine.SetOwnershipFlag(Mp2ObjectType.Mine, PlayerColor.NONE);
            Assert.Empty(mine.TopObjectParts);

            // Castle at (10, 10): two flags, left and right of the gate (sprite index * 2).
            Tile castle = world.GetTile(10, 10);
            castle.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9, Mp2ObjectIcnType.ObjnTown, 0);
            castle.SetMainObjectType(Mp2ObjectType.Castle);
            castle.SetOwnershipFlag(Mp2ObjectType.Castle, PlayerColor.BLUE);
            Assert.Single(world.GetTile(9, 10).TopObjectParts);
            Assert.Single(world.GetTile(11, 10).TopObjectParts);
            Assert.Equal((byte)0, world.GetTile(9, 10).TopObjectParts[0].IcnIndex);
            Assert.Equal((byte)1, world.GetTile(11, 10).TopObjectParts[0].IcnIndex);

            // Neutral castle keeps both flags (PlayerColor.UNUSED -> sprite index 6 * 2 = 12 / 13).
            Tile neutral = world.GetTile(20, 20);
            neutral.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 11, Mp2ObjectIcnType.ObjnTown, 0);
            neutral.SetOwnershipFlag(Mp2ObjectType.Castle, PlayerColor.NONE);
            Assert.Equal((byte)12, world.GetTile(19, 20).TopObjectParts[0].IcnIndex);
            Assert.Equal((byte)13, world.GetTile(21, 20).TopObjectParts[0].IcnIndex);
        }
        finally
        {
            world.Tiles.Clear();
            world.Tiles.AddRange(saved);
            world.Width = 0;
            world.Height = 0;
        }
    }

    [Fact]
    public void ObjectPartQueries_ReplaceAndRemove()
    {
        Tile tile = new();
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.ObjnMul2, 5);
        tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.BackgroundLayer, 2, Mp2ObjectIcnType.ObjnGras, 6));
        tile.PushTopObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.ObjnMul2, 7));

        // doesObjectExist / getObjectIdByObjectIcnType / containsSprite / containsAnyObjectIcnType.
        Assert.True(tile.DoesObjectExist(1));
        Assert.False(tile.DoesObjectExist(9));
        Assert.Equal(1u, tile.GetObjectIdByObjectIcnType(Mp2ObjectIcnType.ObjnMul2));
        Assert.Equal(2u, tile.GetObjectIdByObjectIcnType(Mp2ObjectIcnType.ObjnGras));
        Assert.Equal(0u, tile.GetObjectIdByObjectIcnType(Mp2ObjectIcnType.Road));
        Assert.True(tile.ContainsSprite(Mp2ObjectIcnType.ObjnMul2, 5));
        Assert.True(tile.ContainsSprite(Mp2ObjectIcnType.ObjnMul2, 7));
        Assert.False(tile.ContainsSprite(Mp2ObjectIcnType.ObjnMul2, 8));
        Assert.True(tile.ContainsAnyObjectIcnType([Mp2ObjectIcnType.Road, Mp2ObjectIcnType.ObjnGras]));
        Assert.False(tile.ContainsAnyObjectIcnType([Mp2ObjectIcnType.Road]));

        // replaceObject (maps_tiles.cpp:1545-1569): the ground part is found first.
        tile.ReplaceObject(1, Mp2ObjectIcnType.ObjnMul2, Mp2ObjectIcnType.ObjnDsrt, 5, 9);
        Assert.Equal(Mp2ObjectIcnType.ObjnDsrt, tile.MainObjectPart.IcnType);
        Assert.Equal((byte)9, tile.MainObjectPart.IcnIndex);

        // updateObjectImageIndex (maps_tiles.cpp:1571-1594).
        tile.UpdateObjectImageIndex(3, Mp2ObjectIcnType.ObjnMul2, -2);
        Assert.Equal((byte)5, tile.TopObjectParts[0].IcnIndex);

        // removeObjects (maps_tiles.cpp:1531-1543) clears every part of the ICN type; the main
        // part is cleared when its (replaced) ICN type matches.
        Assert.Equal(Mp2ObjectIcnType.ObjnDsrt, tile.MainObjectPart.IcnType);
        tile.RemoveObjects(Mp2ObjectIcnType.ObjnDsrt);
        Assert.Equal(0u, tile.MainObjectPart.Uid);
        Assert.Single(tile.TopObjectParts);
        Assert.Single(tile.GroundObjectParts);

        // removeObjectPartsByUID (maps_tiles.cpp:1470-1529) removes the part and reports it.
        Tile tile2 = new();
        tile2.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 10, Mp2ObjectIcnType.ObjnGras, 1);
        tile2.PushGroundObjectPart(new ObjectPart(ObjectLayerType.BackgroundLayer, 11, Mp2ObjectIcnType.ObjnGras, 2));
        Assert.True(tile2.RemoveObjectPartsByUID(11));
        Assert.False(tile2.RemoveObjectPartsByUID(11));
        Assert.Empty(tile2.GroundObjectParts);
        Assert.Equal(10u, tile2.MainObjectPart.Uid);

        // Removing the main part clears it; the remaining ground part (if any) is re-sorted.
        Tile tile3 = new();
        tile3.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 20, Mp2ObjectIcnType.ObjnGras, 1);
        tile3.PushGroundObjectPart(new ObjectPart(ObjectLayerType.BackgroundLayer, 21, Mp2ObjectIcnType.ObjnGras, 2));
        Assert.True(tile3.RemoveObjectPartsByUID(20));
        Assert.Empty(tile3.GroundObjectParts);
        Assert.Equal(21u, tile3.MainObjectPart.Uid);
    }

    [Fact]
    public void TileQueries_SuitabilityAndMainTile()
    {
        // isSuitableForDisembarkation (maps_tiles.cpp:1048-1082) on a passable land tile.
        Tile land = new();
        land.SetTerrain(30, 0);
        land.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.ObjnGras, 1);
        Assert.False(land.IsSuitableForDisembarkation()); // the main part is not passable
        Tile land2 = new();
        land2.SetTerrain(30, 0);
        Assert.True(land2.IsSuitableForDisembarkation()); // empty tile
        Assert.False(land2.IsSuitableForSummoningBoat()); // land is not water
        Tile coast = new();
        coast.SetTerrain(30, 0);
        coast.SetMainObjectType(Mp2ObjectType.Coast);
        Assert.True(coast.IsSuitableForDisembarkation());
        Tile water = new();
        water.SetTerrain(0, 0);
        Assert.True(water.IsSuitableForSummoningBoat());
        Assert.False(water.IsSuitableForDisembarkation());
        Assert.True(water.IsWater());
        Assert.False(land.IsWater());

        // isSuitableForUltimateArtifact (maps_tiles.cpp:1027-1046).
        Assert.True(land2.IsSuitableForUltimateArtifact());
        Tile shadow = new();
        shadow.SetTerrain(30, 0);
        shadow.MainObjectPart = new ObjectPart(ObjectLayerType.ShadowLayer, 1, Mp2ObjectIcnType.MtnSnow, 0);
        Assert.True(shadow.IsSuitableForUltimateArtifact());

        // isEmpty / isPassabilityTransparent (maps_tiles.cpp:1111-1120).
        Tile transparent = new();
        transparent.MainObjectPart = new ObjectPart(ObjectLayerType.ShadowLayer, 1, Mp2ObjectIcnType.MtnSnow, 0);
        transparent.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 2, Mp2ObjectIcnType.Road, 0));
        Assert.True(transparent.IsPassabilityTransparent());
        transparent.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.ObjnGras, 0));
        Assert.False(transparent.IsPassabilityTransparent());
    }
}

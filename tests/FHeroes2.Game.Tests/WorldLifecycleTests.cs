using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.1d tests: the <c>World</c> lifecycle (<c>Reset</c> / <c>Defaults</c> /
/// <c>generateUninitializedMap</c> / <c>setUniformTerrain</c> / <c>generateBattleOnlyMap</c>,
/// world.cpp:285-404) and <c>PostLoad</c> (world.cpp:1270-1337).
/// </summary>
[Collection("WorldState")]
public sealed class WorldLifecycleTests
{
    private static void PreserveSettings(out FileInfo mapInfo)
    {
        mapInfo = Settings.Get().GetCurrentMapInfo();
    }

    [Fact]
    public void GenerateUninitializedMap_CreatesEmptyTilesAndResetsState()
    {
        Settings settings = Settings.Get();
        PreserveSettings(out FileInfo savedMapInfo);
        try
        {
            World world = World.Get();

            // Dirty the world first.
            world.Tiles.Add(new Tile { Index = 0 });
            world.Tiles[0].SetMainObjectType(Mp2ObjectType.Mine);
            world.AddEventDate(new EventDate());
            world.CustomRumors.Add("rumor");
            world.CapturedObjects.Set(1, Mp2ObjectType.Mine, PlayerColor.NONE);
            world.Day = 5;

            world.GenerateUninitializedMap(36);

            // world.cpp:359-404: Reset, dimensions, map info, Defaults and a fresh tile vector.
            Assert.Equal(36, world.Width);
            Assert.Equal(36, world.Height);
            Assert.Equal(36 * 36, world.Tiles.Count);
            Assert.All(world.Tiles, tile =>
            {
                Assert.Equal(Mp2ObjectType.None, tile.GetMainObjectType());
                Assert.Equal(0, tile.TerrainImageIndex);
            });

            Assert.Equal(0u, world.Day);
            Assert.Empty(world.EventsDate);
            Assert.Empty(world.CustomRumors);
            Assert.Empty(world.CapturedObjects);
            Assert.Equal(0, world.GetCastleCount());
            Assert.Equal(0, world.HeroIdAsWinCondition);
            Assert.Equal(0, world.HeroIdAsLossCondition);

            // Settings::getCurrentMapInfo() gets the generated map info (width/height).
            Assert.Equal(36, settings.GetCurrentMapInfo().Width);
            Assert.Equal(36, settings.GetCurrentMapInfo().Height);
            Assert.Equal(GameVersion.SUCCESSION_WARS, settings.GetCurrentMapInfo().Version);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GenerateBattleOnlyMap_CreatesA2x2MapWithUniformTerrain()
    {
        Settings settings = Settings.Get();
        PreserveSettings(out FileInfo savedMapInfo);
        try
        {
            World world = World.Get();
            world.GenerateBattleOnlyMap(Ground.SNOW);

            Assert.Equal(2, world.Width);
            Assert.Equal(2, world.Height);
            Assert.Equal(4, world.Tiles.Count);
            for (int i = 0; i < 4; ++i)
            {
                Assert.Equal(i, world.Tiles[i].Index);
                Assert.Equal(Ground.SNOW_START_IMAGE_INDEX, world.Tiles[i].TerrainImageIndex);
                Assert.False(world.Tiles[i].IsWater());
            }

            // world.cpp:350-357 setUniformTerrain: the terrain start image index of the ground.
            world.SetUniformTerrain(Ground.WATER);
            Assert.All(world.Tiles, tile => Assert.True(tile.IsWater()));
            world.SetUniformTerrain(Ground.GRASS);
            Assert.All(world.Tiles, tile => Assert.Equal(Ground.GRASS_START_IMAGE_INDEX, tile.TerrainImageIndex));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void PostLoad_FixesTheObjectUidCounter()
    {
        Settings settings = Settings.Get();
        PreserveSettings(out FileInfo savedMapInfo);
        try
        {
            World world = World.Get();
            world.GenerateUninitializedMap(4);
            // A grass map so ComputeStaticAnalysis (world_regions.cpp:178) finds land tiles
            // (the uninitialized terrain index 0 is water).
            world.SetUniformTerrain(Ground.GRASS);
            world.GetTile(3).MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 500, Mp2ObjectIcnType.ObjnGras, 0);
            world.GetTile(3).PushGroundObjectPart(new ObjectPart(ObjectLayerType.BackgroundLayer, 600, Mp2ObjectIcnType.ObjnGras, 1));
            world.GetTile(3).PushTopObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 50, Mp2ObjectIcnType.ObjnGras, 2));

            // world.cpp:1331-1336: a smaller counter is raised to the maximum UID of the tiles.
            WorldObjectUid.SetLast(10);
            world.PostLoad(false, false);
            Assert.Equal(600u, WorldObjectUid.GetLast());

            // A larger counter is kept.
            WorldObjectUid.SetLast(700);
            world.PostLoad(false, false);
            Assert.Equal(700u, WorldObjectUid.GetLast());

            // world.cpp:1327-1330: updateUidCounterToMaximum always sets the counter.
            WorldObjectUid.SetLast(10);
            world.PostLoad(false, true);
            Assert.Equal(600u, WorldObjectUid.GetLast());
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
            WorldObjectUid.Reset();
        }
    }

    [Fact]
    public void PostLoad_CachesTheEyeOfMagiPositions()
    {
        Settings settings = Settings.Get();
        PreserveSettings(out FileInfo savedMapInfo);
        try
        {
            World world = World.Get();
            world.GenerateUninitializedMap(4);
            world.SetUniformTerrain(Ground.GRASS);
            world.GetTile(2).SetMainObjectType(Mp2ObjectType.EyeOfMagi);
            world.GetTile(9).SetMainObjectType(Mp2ObjectType.EyeOfMagi);

            // world.cpp:1300-1303: _allEyeOfMagi = Maps::GetObjectPositions( OBJ_EYE_OF_MAGI ).
            world.PostLoad(false, false);
            Assert.Equal([2, 9], world.GetAllEyeOfMagiPositions());
            Assert.Empty(world.AllTeleports);
            Assert.Empty(world.AllWhirlpools);
            Assert.Equal(0, world.WaterPercentage);
            Assert.Equal(1.0, world.LandRoughness);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetObjectPositions_ScansTheMainObjectTypes()
    {
        Settings settings = Settings.Get();
        PreserveSettings(out FileInfo savedMapInfo);
        try
        {
            World world = World.Get();
            world.GenerateUninitializedMap(4);
            world.GetTile(1).SetMainObjectType(Mp2ObjectType.StoneLiths);
            world.GetTile(5).SetMainObjectType(Mp2ObjectType.StoneLiths);
            world.GetTile(6).SetMainObjectType(Mp2ObjectType.Mine);

            // maps.cpp:601-616.
            Assert.Equal([1, 5], MapIndex.GetObjectPositions(Mp2ObjectType.StoneLiths));
            Assert.True(MapIndex.DoesObjectExistOnMap(Mp2ObjectType.Mine));
            Assert.False(MapIndex.DoesObjectExistOnMap(Mp2ObjectType.Whirlpool));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }
}

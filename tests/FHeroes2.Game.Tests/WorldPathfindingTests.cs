using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.4b tests: the pathfinder core (fheroes2 <c>src/fheroes2/world/world_pathfinding.cpp</c>):
/// movement penalties (grass, road, diagonal 50%), obstacle detouring and the route steps.
/// The pathfinder must be re-evaluated for a hero start tile; without an obstacle the path is
/// the straight / diagonal line of the A* costs.
/// </summary>
[Collection("WorldState")]
public sealed class WorldPathfindingTests
{
    private static World MakeGrassWorld(int size)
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

        // The pathfinder respects the fog of war (Tile::isPassableFrom with ignoreFog = false):
        // reveal the whole map for the test player.
        foreach (Tile tile in world.Tiles)
        {
            tile.ClearFog((int)PlayerColors.All);
        }

        world.ResetPathfinder();
        return world;
    }

    private static void BlockTile(Tile tile, uint uid)
    {
        // Reefs are impassable (maps_tiles.cpp:627-630).
        tile.SetMainObjectType(Mp2ObjectType.ActionReefs);
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, uid, Mp2ObjectIcnType.XLoc2, 120);
    }

    [Fact]
    public void StraightGrassMoveCostsTheGrassPenalty()
    {
        // world_pathfinding.cpp:332-367: grass penalty is 100, no road.
        World world = MakeGrassWorld(16);
        world.UpdatePassabilities();

        PlayerWorldPathfinder pathfinder = world.Pathfinder;
        pathfinder.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(5, 2).Index;
        pathfinder.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 2000, WorldPathfinder.SkillLevelExpert, 2000);

        Assert.Equal(300u, pathfinder.GetDistance(target));
        List<RouteStep> path = pathfinder.BuildPath(target);
        Assert.Equal(3, path.Count);
        Assert.Equal(target, path[^1].GetIndex());
        Assert.All(path, step => Assert.Equal(100u, step.GetPenalty()));
        Assert.All(path, step => Assert.Equal(Direction.RIGHT, step.GetDirection()));
    }

    [Fact]
    public void DiagonalMoveCostsOneAndAHalfTimesThePenalty()
    {
        // world_pathfinding.cpp:339-342: diagonal movement costs 50% more (100 * 3 / 2 = 150).
        World world = MakeGrassWorld(16);
        world.UpdatePassabilities();

        PlayerWorldPathfinder pathfinder = world.Pathfinder;
        pathfinder.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(3, 3).Index;
        pathfinder.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 2000, WorldPathfinder.SkillLevelExpert, 2000);

        Assert.Equal(150u, pathfinder.GetDistance(target));
        List<RouteStep> path = pathfinder.BuildPath(target);
        RouteStep step = Assert.Single(path);
        Assert.Equal(target, step.GetIndex());
        Assert.Equal(start, step.GetFrom());
        Assert.Equal(Direction.BOTTOM_RIGHT, step.GetDirection());
        Assert.Equal(150u, step.GetPenalty());
    }

    [Fact]
    public void RoadMovementIsCheaperThanGrass()
    {
        // world_pathfinding.cpp:337: roadPenalty = 75 when both tiles are road.
        World world = MakeGrassWorld(16);
        for (int x = 2; x <= 5; ++x)
        {
            Tile tile = world.GetTile(x, 2);
            tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, 1, Mp2ObjectIcnType.Road, 2));
            tile.SortObjectParts();
            tile.UpdateRoadFlag();
        }

        world.UpdatePassabilities();

        PlayerWorldPathfinder pathfinder = world.Pathfinder;
        pathfinder.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(5, 2).Index;
        pathfinder.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 2000, WorldPathfinder.SkillLevelExpert, 2000);

        Assert.Equal(225u, pathfinder.GetDistance(target)); // 3 * 75
    }

    [Fact]
    public void UnreachableTargetReturnsAnEmptyPathAndObstaclesAreDetoured()
    {
        // An unreachable target (surrounded by impassable tiles) gives an empty path.
        World world = MakeGrassWorld(16);
        int enclosed = world.GetTile(12, 12).Index;
        for (int y = 11; y <= 13; ++y)
        {
            for (int x = 11; x <= 13; ++x)
            {
                if (x == 12 && y == 12)
                {
                    continue;
                }

                BlockTile(world.GetTile(x, y), (uint)(8000 + (y * 16) + x));
            }
        }

        world.UpdatePassabilities();
        PlayerWorldPathfinder pathfinder = world.Pathfinder;
        pathfinder.Reset();
        pathfinder.ReEvaluateIfNeeded(world.GetTile(2, 2).Index, PlayerColor.BLUE, 2000, WorldPathfinder.SkillLevelExpert, 2000);
        Assert.Empty(pathfinder.BuildPath(enclosed));

        // Put an impassable wall of 3 tiles between the start and the target. A path still exists
        // (the map is open) but it must go around the wall: every step is reachable and the cost
        // is greater than the straight distance.
        BlockTile(world.GetTile(3, 2), 9001);
        BlockTile(world.GetTile(4, 2), 9002);
        BlockTile(world.GetTile(5, 2), 9003);
        world.UpdatePassabilities();
        pathfinder.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;
        pathfinder.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 2000, WorldPathfinder.SkillLevelExpert, 2000);
        List<RouteStep> path = pathfinder.BuildPath(target);
        Assert.NotEmpty(path);
        Assert.Equal(target, path[^1].GetIndex());
        Assert.DoesNotContain(path, step => step.GetIndex() == world.GetTile(4, 2).Index);
        foreach (RouteStep step in path)
        {
            Assert.NotEqual(0, world.GetTile(step.GetIndex()).Passable);
        }
    }

    [Fact]
    public void AiPathfinderReachesTilesOnOpenGrass()
    {
        // world_pathfinding.cpp:648-662, 686-808, 1394-1402: the AI pathfinder evaluates the map
        // for a non-hero start (no heroes / armies needed) and the distances use the same cost model.
        World world = MakeGrassWorld(16);
        world.UpdatePassabilities();

        AIWorldPathfinder ai = new();
        ai.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;
        ai.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);

        Assert.Equal(400u, ai.GetDistance(target));

        List<RouteStep> path = ai.BuildPath(target);
        Assert.Equal(4, path.Count);
        Assert.Equal(target, path[^1].GetIndex());
        Assert.Equal(1.0, ai.GetMinimalArmyStrengthAdvantage());
        Assert.Equal(0.5, ai.GetSpellPointsReserveRatio());
    }

    [Fact]
    public void AiPathfinderAccountsForTheWaitOnObjectsWhenChoosingRoutes()
    {
        // world_pathfinding.cpp:814-884: moving from a "need stay front" object (e.g. a pickup
        // object) adds the cost of the previous step again: the path through objects costs more
        // than the path around them.
        World world = MakeGrassWorld(16);
        world.UpdatePassabilities();

        // Put a pickup object (resource) on the way: OBJNRSRC 1 = wood resource.
        Tile resourceTile = world.GetTile(4, 2);
        resourceTile.SetMainObjectType(Mp2ObjectType.Resource);
        resourceTile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 7001, Mp2ObjectIcnType.ObjnRsrc, 1);
        world.UpdatePassabilities();

        AIWorldPathfinder ai = new();
        ai.Reset();
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;
        ai.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);

        uint viaObject = ai.GetDistance(target);
        Assert.True(viaObject > 0);
        Assert.True(viaObject > 400, $"expected the detour cost above the straight line, got {viaObject}");
    }
}

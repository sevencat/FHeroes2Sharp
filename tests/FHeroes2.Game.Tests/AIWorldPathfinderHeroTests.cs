using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.4d tests: the hero-only part of <c>AIWorldPathfinder</c>
/// (fheroes2 <c>src/fheroes2/world/world_pathfinding.cpp</c>):
/// <c>reEvaluateIfNeeded( const Heroes &amp; )</c> (566-646), <c>getFogDiscoveryTile</c>
/// (886-966), <c>getNearestTileToMove</c> (968-1003), <c>isHeroPossiblyBlockingWay</c>
/// (1005-1160), <c>getObjectsOnTheWay</c> (1162-1214), the guard strength check of
/// <c>isTileAccessibleForAIWithArmy</c> (293-303) and the hero / barrier / army checks of
/// <c>isTileAvailableForWalkThroughForAIWithArmy</c> (74-218), plus
/// <c>AI::isValuableAdventureMapObject</c> (ai_common.cpp:438-514).
/// </summary>
[Collection("WorldState")]
public sealed class AIWorldPathfinderHeroTests
{
    private static World MakeGrassWorld(int size, bool clearFog = true)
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

        if (clearFog)
        {
            foreach (Tile tile in world.Tiles)
            {
                tile.ClearFog(PlayerColors.All);
            }
        }

        world.ResetPathfinder();
        return world;
    }

    private static void MakeReef(Tile tile, uint uid)
    {
        // XLoc2 120 is an impassable reef (Tile.GetTileIndependentPassability: Reefs -> 0).
        tile.SetMainObjectType(Mp2ObjectType.ActionReefs);
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, uid, Mp2ObjectIcnType.XLoc2, 120);
    }

    private static Heroes MakeHero(int id, PlayerColor color, int tileIndex)
    {
        Heroes hero = new(id, Race.KNGT);
        hero.SetColor(color);
        hero.SetIndex(tileIndex);
        hero.SetKnowledge(10);
        hero.SetSpellPoints(100);
        hero.SetMaxMovePoints(1500, 1500);
        hero.SetMovePoints(1500);
        hero.SetSecondarySkill(SecondarySkill.PATHFINDING, WorldPathfinder.SkillLevelExpert, 100);
        hero.GetArmy().GetTroop(0).Set(Monster.Peasant, 1);
        World.Get().VecHeroes.Register(hero);
        return hero;
    }

    [Fact]
    public void HeroReEvaluateUsesTheHeroStateAndCachesTheResult()
    {
        // world_pathfinding.cpp:566-646: the hero's pathfinding skill / move points become the
        // AI pathfinder settings and the cached map is only recomputed when they change.
        World world = MakeGrassWorld(16);
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;
        Heroes hero = MakeHero(1, PlayerColor.BLUE, start);

        AIWorldPathfinder ai = new();
        ai.Reset();
        ai.ReEvaluateIfNeeded(hero);
        Assert.Equal(400u, ai.GetDistance(target));

        // Block the straight path; an unchanged hero state must return the cached distance.
        MakeReef(world.GetTile(4, 2), 7001);
        world.UpdatePassabilities();

        ai.ReEvaluateIfNeeded(hero);
        Assert.Equal(400u, ai.GetDistance(target));

        // Any change of the hero derived settings triggers processWorldMap().
        hero.SetMovePoints(1499);
        ai.ReEvaluateIfNeeded(hero);
        Assert.True(ai.GetDistance(target) > 400u);
    }

    [Fact]
    public void HeroReEvaluateDerivesTownGateAndTownPortalCastles()
    {
        // world_pathfinding.cpp:589-628: Town Gate -> nearest free castle, Town Portal -> all
        // free castles (Castle::GetHero() == nullptr). The Town Portal path starts at the castle
        // tile with the spell move point cost.
        World world = MakeGrassWorld(16);
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            players[0].Control = PlayerControl.Human;
            world.Kingdoms.Init();
            Kingdom blue = world.GetKingdom(PlayerColor.BLUE);
            System.Diagnostics.Debug.Assert(blue.GetColor() == PlayerColor.BLUE);

            Castle castle = new(10, 10, Maps.Race.KNGT);
            castle.SetColor(PlayerColor.BLUE);
            blue.AddCastle(castle);

            int start = world.GetTile(2, 2).Index;
            Heroes hero = MakeHero(1, PlayerColor.BLUE, start);
            hero.SetSpellBook(true);
            hero.AddSpell(Spell.TOWNGATE);
            hero.AddSpell(Spell.TOWNPORTAL);

            AIWorldPathfinder ai = new();
            ai.Reset();
            ai.ReEvaluateIfNeeded(hero);

            // The castle tile (the castle center) is reachable via Town Gate / Town Portal
            // with the spell move point costs (spell.cpp:55-150: Town Gate 10, Town Portal 20).
            int castleIndex = castle.GetIndex();
            Assert.Equal(Spell.MovePoints(Spell.TOWNGATE), ai.GetDistance(castleIndex));
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            players.Clear();
        }
    }

    [Fact]
    public void AiPathfinderGuardStrengthBlocksProtectedTiles()
    {
        // world_pathfinding.cpp:293-303: a tile guarded by monsters stronger than the army is
        // inaccessible (isTileAccessibleForAI -> isTileAccessibleForAIWithArmy). The guarded
        // object must not be reachable with a weak army but reachable with a strong one.
        World world = MakeGrassWorld(16);
        int start = world.GetTile(2, 2).Index;
        Tile guarded = world.GetTile(4, 2);

        Tile monsterTile = world.GetTile(4, 1);
        monsterTile.SetMainObjectType(Mp2ObjectType.Monster);
        monsterTile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9002, Mp2ObjectIcnType.Mons32, Monster.Archer - 1);
        monsterTile.Metadata[0] = 10;

        world.UpdatePassabilities();
        Assert.True(MapProtection.IsTileUnderProtection(guarded.Index));

        AIWorldPathfinder weak = new();
        weak.Reset();
        weak.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1.0, WorldPathfinder.SkillLevelExpert);
        Assert.Equal(0u, weak.GetDistance(guarded.Index));

        AIWorldPathfinder strong = new();
        strong.Reset();
        strong.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 100000.0, WorldPathfinder.SkillLevelExpert);
        Assert.True(strong.GetDistance(guarded.Index) > 0u);
    }

    [Fact]
    public void AiPathfinderBarrierRequiresVisitedTravellerTent()
    {
        // world_pathfinding.cpp:188-190: OBJ_BARRIER is passable only when the traveller tent of
        // its colour has been visited by the kingdom.
        World world = MakeGrassWorld(16);
        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;

        // A wall of reefs across column 4 with a single barrier gap at (4, 2).
        for (int y = 0; y < 16; ++y)
        {
            if (y == 2)
            {
                continue;
            }

            MakeReef(world.GetTile(4, y), (uint)(5000 + y));
        }

        Tile barrier = world.GetTile(4, 2);
        barrier.SetMainObjectType(Mp2ObjectType.Barrier);
        barrier.Metadata[0] = 2;
        world.UpdatePassabilities();

        Kingdom kingdom = world.GetKingdom(PlayerColor.BLUE);
        Assert.Equal(2, MapsTilesHelper.GetBarrierColorFromTile(barrier));

        AIWorldPathfinder blocked = new();
        blocked.Reset();
        blocked.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        Assert.Equal(0u, blocked.GetDistance(target));

        kingdom.MarkTravellerTentVisited(2);

        AIWorldPathfinder open = new();
        open.Reset();
        open.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        // 4 steps of 100 plus the extra wait-on-object penalty when leaving the barrier tile
        // (world_pathfinding.cpp:814-852).
        Assert.Equal(500u, open.GetDistance(target));
    }

    [Fact]
    public void AiPathfinderHeroBlockingRules()
    {
        // world_pathfinding.cpp:96-126: enemy heroes can be defeated and passed through when the
        // army is strong enough; friendly heroes, heroes in castles and the WINS_HERO hero
        // cannot be passed through.
        World world = MakeGrassWorld(16);
        int start = world.GetTile(2, 2).Index;
        int heroTileIndex = world.GetTile(4, 2).Index;
        int target = world.GetTile(6, 2).Index;

        for (int y = 0; y < 16; ++y)
        {
            if (y == 2)
            {
                continue;
            }

            MakeReef(world.GetTile(4, y), (uint)(6000 + y));
        }

        Heroes enemy = MakeHero(5, PlayerColor.RED, heroTileIndex);
        enemy.GetArmy().GetTroop(0).Set(Monster.Peasant, 1); // strength 0.8 * (1 + 0.05) = 0.84
        world.GetTile(heroTileIndex).SetHero(enemy);
        world.UpdatePassabilities();
        Assert.Same(enemy, world.GetTile(heroTileIndex).GetHero());

        // Strong army: the enemy hero can be passed through (4 steps of 100 plus the wait-on-object
        // penalty when leaving the hero tile, world_pathfinding.cpp:814-852).
        AIWorldPathfinder strong = new();
        strong.Reset();
        strong.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        Assert.Equal(500u, strong.GetDistance(target));

        // Weak army: the enemy hero blocks the corridor.
        AIWorldPathfinder weak = new();
        weak.Reset();
        weak.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 0.1, WorldPathfinder.SkillLevelExpert);
        Assert.Equal(0u, weak.GetDistance(target));

        // Friendly hero cannot be passed through even with a strong army.
        enemy.SetColor(PlayerColor.BLUE);
        AIWorldPathfinder friendly = new();
        friendly.Reset();
        friendly.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        Assert.Equal(0u, friendly.GetDistance(target));

        // WINS_HERO hero has to be kept alive and cannot be passed through.
        Settings settings = Settings.Get();
        try
        {
            enemy.SetColor(PlayerColor.RED);
            FileInfo fi = new()
            {
                VictoryConditionType = (int)FileInfo.VictoryCondition.VICTORY_KILL_HERO,
                AllowNormalVictory = false,
            };
            settings.SetCurrentMapInfo(fi);
            world.HeroIdAsWinCondition = enemy.GetID();
            Assert.Same(enemy, world.GetHeroesCondWins());

            AIWorldPathfinder winsHero = new();
            winsHero.Reset();
            winsHero.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
            Assert.Equal(0u, winsHero.GetDistance(target));
        }
        finally
        {
            settings.SetCurrentMapInfo(new FileInfo());
        }
    }

    [Fact]
    public void GetFogDiscoveryTileFindsTileAdjacentToFog()
    {
        // world_pathfinding.cpp:886-966: the first pass picks the cheapest accessible tile with
        // a neighbouring fog tile. Only the visible corridor row 2 x=2..9 is not fogged for BLUE.
        World world = MakeGrassWorld(16, clearFog: false);
        world.GetTile(2, 2).ClearFog((int)PlayerColor.BLUE);
        for (int x = 2; x <= 9; ++x)
        {
            world.GetTile(x, 2).ClearFog((int)PlayerColor.BLUE);
        }

        int start = world.GetTile(2, 2).Index;
        Heroes hero = MakeHero(1, PlayerColor.BLUE, start);

        AIWorldPathfinder ai = new();
        ai.Reset();
        var result = ai.GetFogDiscoveryTile(hero);
        Assert.True(result.AdjacentToFog);
        Assert.Equal(world.GetTile(3, 2).Index, result.Index);
    }

    [Fact]
    public void GetFogDiscoveryTileFallsBackToTileNextToInaccessibleArea()
    {
        // world_pathfinding.cpp:956-963: when no accessible tile touches the fog directly, the
        // second pass picks an accessible tile next to an inaccessible tile. The 3x3 visible area
        // (31..33, 31..33) is enclosed by a non-fogged impassable reef ring (30..34, 30..34);
        // the fog starts beyond the ring.
        World world = MakeGrassWorld(64, clearFog: false);
        for (int y = 30; y <= 34; ++y)
        {
            for (int x = 30; x <= 34; ++x)
            {
                Tile tile = world.GetTile(x, y);
                tile.ClearFog((int)PlayerColor.BLUE);
                if (x == 30 || x == 34 || y == 30 || y == 34)
                {
                    MakeReef(tile, (uint)(10000 + (y * 64) + x));
                }
            }
        }

        world.UpdatePassabilities();

        int start = world.GetTile(32, 32).Index;
        Heroes hero = MakeHero(1, PlayerColor.BLUE, start);

        AIWorldPathfinder ai = new();
        ai.Reset();
        var result = ai.GetFogDiscoveryTile(hero);
        Assert.False(result.AdjacentToFog);
        Assert.Equal(world.GetTile(32, 31).Index, result.Index);
    }

    [Fact]
    public void GetNearestTileToMoveReturnsSingleReachableNeighbour()
    {
        // world_pathfinding.cpp:968-1003: the randomly shuffled neighbouring directions are
        // filtered by validity, action objects and the cached reachability (cost > 0 and
        // _from == start). Only (3, 2) is open around the hero.
        World world = MakeGrassWorld(16);
        for (int dy = -1; dy <= 1; ++dy)
        {
            for (int dx = -1; dx <= 1; ++dx)
            {
                if ((dx == 0 && dy == 0) || (dx == 1 && dy == 0))
                {
                    continue;
                }

                MakeReef(world.GetTile(2 + dx, 2 + dy), (uint)(11000 + (dy * 16) + dx));
            }
        }

        world.UpdatePassabilities();

        int start = world.GetTile(2, 2).Index;
        Heroes hero = MakeHero(1, PlayerColor.BLUE, start);

        AIWorldPathfinder ai = new();
        ai.Reset();
        Assert.Equal(world.GetTile(3, 2).Index, ai.GetNearestTileToMove(hero));
    }

    [Fact]
    public void IsHeroPossiblyBlockingWay_CorridorAndStoneLiths()
    {
        // world_pathfinding.cpp:1040-1049: top and bottom reachable, left and right unreachable.
        World world = MakeGrassWorld(16);
        MakeReef(world.GetTile(1, 2), 12001);
        MakeReef(world.GetTile(3, 2), 12002);
        world.UpdatePassabilities();

        Heroes hero = MakeHero(1, PlayerColor.BLUE, world.GetTile(2, 2).Index);
        AIWorldPathfinder ai = new();
        Assert.True(ai.IsHeroPossiblyBlockingWay(hero));

        // Open ground: all eight neighbours are reachable, the hero blocks nothing.
        world = MakeGrassWorld(16);
        hero = MakeHero(1, PlayerColor.BLUE, world.GetTile(2, 2).Index);
        ai = new AIWorldPathfinder();
        Assert.False(ai.IsHeroPossiblyBlockingWay(hero));

        // world_pathfinding.cpp:1158-1159: a hero standing on Stone Liths blocks them.
        Tile liths = world.GetTile(2, 2);
        liths.SetMainObjectType(Mp2ObjectType.StoneLiths);
        Assert.True(ai.IsHeroPossiblyBlockingWay(hero));
    }

    [Fact]
    public void GetObjectsOnTheWay_ReturnsValuableObjectsAlongThePath()
    {
        // world_pathfinding.cpp:1162-1214: the path from the target back to the start is walked
        // and every valuable object (AI::isValuableAdventureMapObject) except the target itself
        // is reported once.
        World world = MakeGrassWorld(16);
        for (int y = 0; y < 16; ++y)
        {
            if (y == 2)
            {
                continue;
            }

            MakeReef(world.GetTile(4, y), (uint)(13000 + y));
        }

        Tile resource = world.GetTile(4, 2);
        resource.SetMainObjectType(Mp2ObjectType.Resource);
        resource.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 13050, Mp2ObjectIcnType.ObjnRsrc, 1);
        world.UpdatePassabilities();

        int start = world.GetTile(2, 2).Index;
        int target = world.GetTile(6, 2).Index;

        AIWorldPathfinder ai = new();
        ai.Reset();
        ai.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        Assert.True(ai.GetDistance(target) > 400u);

        List<IndexObject> objects = ai.GetObjectsOnTheWay(target);
        IndexObject obj = Assert.Single(objects);
        Assert.True(obj.IsIndex(resource.Index));
        Assert.True(obj.IsObject(Mp2ObjectType.Resource));

        // An unreachable target yields an empty list.
        MakeReef(world.GetTile(12, 12), 13100);
        MakeReef(world.GetTile(11, 12), 13101);
        MakeReef(world.GetTile(13, 12), 13102);
        MakeReef(world.GetTile(12, 11), 13103);
        MakeReef(world.GetTile(12, 13), 13104);
        world.UpdatePassabilities();

        AIWorldPathfinder ai2 = new();
        ai2.Reset();
        ai2.ReEvaluateIfNeeded(start, PlayerColor.BLUE, 1000.0, WorldPathfinder.SkillLevelExpert);
        Assert.Empty(ai2.GetObjectsOnTheWay(world.GetTile(12, 12).Index));
    }

    [Fact]
    public void IsValuableAdventureMapObject_Categories()
    {
        // ai_common.cpp:438-514.
        World world = MakeGrassWorld(16);
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            players[0].Control = PlayerControl.Human;

            Kingdom kingdom = new();
            kingdom.Init(PlayerColor.BLUE);

            Tile resource = world.GetTile(8, 8);
            resource.SetMainObjectType(Mp2ObjectType.Resource);
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Resource, resource.Index));

            Tile chest = world.GetTile(8, 9);
            chest.SetMainObjectType(Mp2ObjectType.TreasureChest);
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.TreasureChest, chest.Index));

            // Non-action objects have no value.
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.NonActionResource, resource.Index));

            // The "not considered valuable" list (ai_common.cpp:500-509).
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Boat, 8));
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Sign, 9));
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.EyeOfMagi, 10));
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Oracle, 11));
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.StoneLiths, 12));
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Whirlpool, 13));

            // Magellan's Maps should be visited only once (ai_common.cpp:471-473).
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.MagellansMaps, 20));
            kingdom.SetVisited(20, Mp2ObjectType.MagellansMaps);
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.MagellansMaps, 20));

            // Obelisk is visited per tile (ai_common.cpp:490-492).
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Obelisk, 30));
            kingdom.SetVisited(30, Mp2ObjectType.Obelisk);
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Obelisk, 30));

            // Traveller's Tent depends on the visited tent colour (ai_common.cpp:493-496).
            Tile tent = world.GetTile(8, 10);
            tent.SetMainObjectType(Mp2ObjectType.TravellerTent);
            tent.Metadata[0] = 3;
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.TravellerTent, tent.Index));
            kingdom.MarkTravellerTentVisited(3);
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.TravellerTent, tent.Index));

            // A mine of our own colour is not valuable (ai_common.cpp:474-481).
            Tile mine = world.GetTile(8, 11);
            mine.SetMainObjectType(Mp2ObjectType.Mine);
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Mine, mine.Index));
            world.CaptureObject(mine.Index, PlayerColor.BLUE);
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Mine, mine.Index));

            // Skeleton without an artifact has no value (ai_common.cpp:482-485);
            // an artifact id in metadata[0] makes it valuable.
            Tile skeleton = world.GetTile(8, 12);
            skeleton.SetMainObjectType(Mp2ObjectType.Skeleton);
            skeleton.Metadata[0] = Artifact.UNKNOWN;
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Skeleton, skeleton.Index));
            skeleton.Metadata[0] = Artifact.MAGIC_BOOK;
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.Skeleton, skeleton.Index));

            // Hut of Magi is valuable only while an Eye of Magi exists (ai_common.cpp:497-499).
            Assert.False(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.HutOfMagi, 40));
            world.GetTile(10, 10).SetMainObjectType(Mp2ObjectType.EyeOfMagi);
            Assert.True(AI.IsValuableAdventureMapObject(kingdom, Mp2ObjectType.HutOfMagi, 40));
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            players.Clear();
        }
    }
}

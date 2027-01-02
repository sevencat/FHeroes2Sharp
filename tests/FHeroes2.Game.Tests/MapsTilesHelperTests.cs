using FHeroes2.Core.Random;
using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.2e tests: the deterministic helpers of <c>maps_tiles_helper.cpp</c>
/// (fheroes2 <c>src/fheroes2/maps/maps_tiles_helper.cpp</c>): mine spell, daily income, spell on
/// tile, join conditions, barrier colours, object part lookup, funds, monster count, object UID,
/// Abyss helpers, artifact levels and the random generators.
/// </summary>
[Collection("WorldState")]
public sealed class MapsTilesHelperTests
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

    private static Tile MakeTile(Mp2ObjectType type, uint meta0 = 0, uint meta1 = 0, uint meta2 = 0)
    {
        // MP2 stores object types as uint8_t (non-action values only): action values are assigned
        // on load (updateObjectType / getObjectTypeByIcn). Set the type directly after Init.
        Tile tile = new();
        tile.Init(TileInfo(0, 0, 0, 0, 0));
        tile.SetMainObjectType(type);
        tile.Metadata[0] = meta0;
        tile.Metadata[1] = meta1;
        tile.Metadata[2] = meta2;
        return tile;
    }

    [Fact]
    public void MineSpellAndDailyIncomeHelpersWorkOnTheTileMetadata()
    {
        // maps_tiles_helper.cpp:339-386.
        Tile mine = MakeTile(Mp2ObjectType.Mine, Resource.GOLD, 1000);
        Assert.Equal(0, MapsTilesHelper.GetMineSpellIdFromTile(mine));
        MapsTilesHelper.SetMineSpellOnTile(mine, 7);
        Assert.Equal(7, MapsTilesHelper.GetMineSpellIdFromTile(mine));
        Assert.Equal(7u, mine.Metadata[2]);
        MapsTilesHelper.RemoveMineSpellFromTile(mine);
        Assert.Equal(0, MapsTilesHelper.GetMineSpellIdFromTile(mine));

        Funds income = MapsTilesHelper.GetDailyIncomeObjectResources(mine);
        Assert.Equal(1000, income.Gold);
        Assert.Equal(0, income.Wood);

        Tile sawmill = MakeTile(Mp2ObjectType.Sawmill, Resource.WOOD, 2);
        Funds wood = MapsTilesHelper.GetDailyIncomeObjectResources(sawmill);
        Assert.Equal(2, wood.Wood);
        Assert.Equal(0, wood.Gold);
    }

    [Fact]
    public void SpellHelpersReadAndWriteTheTileMetadata()
    {
        // maps_tiles_helper.cpp:388-424.
        Tile shrine = MakeTile(Mp2ObjectType.ShrineFirstCircle);
        Assert.Equal(0, MapsTilesHelper.GetSpellFromTile(shrine));
        MapsTilesHelper.SetSpellOnTile(shrine, Spell.HASTE);
        Assert.Equal(Spell.HASTE, MapsTilesHelper.GetSpellFromTile(shrine));
        Assert.Equal(10u, shrine.Metadata[0]);
        Assert.Equal(1, Spell.Level(Spell.HASTE));
        Assert.Equal(0, Spell.Level(Spell.NONE));
        Assert.Equal(5, Spell.Level(Spell.ARMAGEDDON));
        Assert.Equal(Spell.SPELL_COUNT, 73);

        Tile artifact = MakeTile(Mp2ObjectType.Artifact, Artifact.SPELL_SCROLL);
        MapsTilesHelper.SetSpellOnTile(artifact, Spell.FIREBALL);
        Assert.Equal((uint)Spell.FIREBALL, artifact.Metadata[1]);
    }

    [Fact]
    public void MonsterJoinConditionHelpersUseTheThirdMetadataWord()
    {
        // maps_tiles_helper.cpp:426-457.
        Tile monster = MakeTile(Mp2ObjectType.Monster, 10);
        // Default metadata[2] is 0 = JOIN_CONDITION_SKIP, so skip is true.
        Assert.True(MapsTilesHelper.IsMonsterOnTileJoinConditionSkip(monster));
        Assert.False(MapsTilesHelper.IsMonsterOnTileJoinConditionFree(monster));

        MapsTilesHelper.SetMonsterOnTileJoinCondition(monster, MapsTilesHelper.JOIN_CONDITION_SKIP);
        Assert.True(MapsTilesHelper.IsMonsterOnTileJoinConditionSkip(monster));
        Assert.Equal(0u, monster.Metadata[2]);

        MapsTilesHelper.SetMonsterOnTileJoinCondition(monster, MapsTilesHelper.JOIN_CONDITION_FREE);
        Assert.True(MapsTilesHelper.IsMonsterOnTileJoinConditionFree(monster));
        Assert.Equal(2u, monster.Metadata[2]);

        Assert.Equal(1, MapsTilesHelper.JOIN_CONDITION_MONEY);
        Assert.Equal(-1, MapsTilesHelper.JOIN_CONDITION_UNSET);
    }

    [Fact]
    public void BarrierAndTentColoursComeFromTheSpriteIndex()
    {
        // maps_tiles_helper.cpp:459-485.
        Assert.Equal(1, MapsTilesHelper.GetColorFromBarrierSprite(Mp2ObjectIcnType.XLoc3, 60));
        Assert.Equal(1, MapsTilesHelper.GetColorFromBarrierSprite(Mp2ObjectIcnType.XLoc3, 65));
        Assert.Equal(2, MapsTilesHelper.GetColorFromBarrierSprite(Mp2ObjectIcnType.XLoc3, 66));
        Assert.Equal(8, MapsTilesHelper.GetColorFromBarrierSprite(Mp2ObjectIcnType.XLoc3, 102));
        // Out of range indexes hit the DEBUG assert (maps_tiles_helper.cpp:469) and return 0 in release.

        Assert.Equal(1, MapsTilesHelper.GetColorFromTravellerTentSprite(Mp2ObjectIcnType.XLoc3, 110));
        Assert.Equal(2, MapsTilesHelper.GetColorFromTravellerTentSprite(Mp2ObjectIcnType.XLoc3, 114));
        Assert.Equal(8, MapsTilesHelper.GetColorFromTravellerTentSprite(Mp2ObjectIcnType.XLoc3, 138));

        Tile barrier = MakeTile(Mp2ObjectType.Barrier, 3);
        Assert.Equal(3, MapsTilesHelper.GetBarrierColorFromTile(barrier));
        MapsTilesHelper.SetBarrierColorOnTile(barrier, 5);
        Assert.Equal(5, MapsTilesHelper.GetBarrierColorFromTile(barrier));
    }

    [Fact]
    public void ObjectPartByActionTypeFindsTheMainAndGroundParts()
    {
        // maps_tiles_helper.cpp:487-506.
        // Place a mine (action type + non-action parts) from the catalog on a central map tile.
        ObjectInfo mine = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureMines).First(o => o.ObjectType == Mp2ObjectType.Mine);
        World.Get().GenerateUninitializedMap(32);
        for (int i = 0; i < World.Get().Tiles.Count; ++i)
        {
            World.Get().Tiles[i].Index = i;
        }

        Tile tile = World.Get().GetTile(16, 16);
        Assert.True(MapsTilesHelper.SetObjectOnTile(tile, mine, false));

        ObjectPart? mainPart = MapsTilesHelper.GetObjectPartByActionType(tile, Mp2ObjectType.Mine);
        Assert.NotNull(mainPart);
        Assert.Equal(Mp2ObjectType.Mine, MapObjectInfo.GetObjectTypeByIcn(mainPart!.Value.IcnType, mainPart.Value.IcnIndex));

        // A non-action type is not found by this helper.
        Assert.Null(MapsTilesHelper.GetObjectPartByActionType(tile, Mp2ObjectType.NonActionMine));
        Assert.Null(MapsTilesHelper.GetObjectPartByActionType(tile, Mp2ObjectType.NonActionShrineFirstCircle));
    }

    [Fact]
    public void FundsFromTileAndResourceHelpersUseMetadata()
    {
        // maps_tiles_helper.cpp:719-761.
        Tile campfire = MakeTile(Mp2ObjectType.Campfire, Resource.WOOD, 5);
        Funds funds = MapsTilesHelper.GetFundsFromTile(campfire);
        Assert.Equal(5, funds.Wood);
        Assert.Equal(500, funds.Gold);

        Tile flotsam = MakeTile(Mp2ObjectType.Flotsam, 10, 500);
        funds = MapsTilesHelper.GetFundsFromTile(flotsam);
        Assert.Equal(10, funds.Wood);
        Assert.Equal(500, funds.Gold);

        Tile chest = MakeTile(Mp2ObjectType.TreasureChest, 0, 1500);
        Assert.Equal(1500, MapsTilesHelper.GetFundsFromTile(chest).Gold);

        Tile wagon = MakeTile(Mp2ObjectType.Wagon, 0, Resource.ORE, 7);
        funds = MapsTilesHelper.GetFundsFromTile(wagon);
        Assert.Equal(7, funds.Ore);

        Tile resource = MakeTile(Mp2ObjectType.Resource, Resource.CRYSTAL, 6);
        funds = MapsTilesHelper.GetFundsFromTile(resource);
        Assert.Equal(6, funds.Crystal);

        // Line 734-745: BARREL + CAMPFIRE add N*100 gold.
        Tile barrel = MakeTile(Mp2ObjectType.Barrel, Resource.SULFUR, 3);
        Assert.Equal(300, MapsTilesHelper.GetFundsFromTile(barrel).Gold);
    }

    [Fact]
    public void ValuableItemsAndMonsterCountsAreDeterministic()
    {
        // maps_tiles_helper.cpp:808-927.
        Assert.True(MapsTilesHelper.DoesTileContainValuableItems(MakeTile(Mp2ObjectType.Artifact, Artifact.ARCANE_NECKLACE)));
        Assert.True(MapsTilesHelper.DoesTileContainValuableItems(MakeTile(Mp2ObjectType.TreasureChest, 0, 1000)));
        Assert.False(MapsTilesHelper.DoesTileContainValuableItems(MakeTile(Mp2ObjectType.Monster, 10)));
        Assert.False(MapsTilesHelper.DoesTileContainValuableItems(MakeTile(Mp2ObjectType.Windmill, 0, 0)));
        Assert.True(MapsTilesHelper.DoesTileContainValuableItems(MakeTile(Mp2ObjectType.Windmill, 0, 2)));

        Tile monster = MakeTile(Mp2ObjectType.Monster, 25);
        Assert.Equal(25u, MapsTilesHelper.GetMonsterCountFromTile(monster));
        MapsTilesHelper.SetMonsterCountOnTile(monster, 40);
        Assert.Equal(40u, MapsTilesHelper.GetMonsterCountFromTile(monster));

        // ResetObjectMetadata clears all three words.
        MapsTilesHelper.ResetObjectMetadata(monster);
        Assert.Equal(0u, monster.Metadata[0]);
        Assert.Equal(0u, monster.Metadata[1]);
        Assert.Equal(0u, monster.Metadata[2]);
    }

    [Fact]
    public void GetMonsterFromTileCoversTheFixedDwellingsAndMonsterObjects()
    {
        // maps_tiles_helper.cpp:508-568.
        Assert.Equal(Monster.Orc, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.WatchTower)));
        Assert.Equal(Monster.Skeleton, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.Excavation)));
        Assert.Equal(Monster.Centaur, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.Cave)));
        Assert.Equal(Monster.Sprite, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.TreeHouse)));
        Assert.Equal(Monster.Archer, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.ArcherHouse)));
        Assert.Equal(Monster.Goblin, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.GoblinHut)));
        Assert.Equal(Monster.Dwarf, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.DwarfCottage)));
        Assert.Equal(Monster.Halfling, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.HalflingHole)));
        Assert.Equal(Monster.Peasant, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.PeasantHut)));
        Assert.Equal(Monster.RedDragon, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.DragonCity)));
        Assert.Equal(Monster.Ghost, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.AbandonedMine)));
        Assert.Equal(Monster.Unknown, MapsTilesHelper.GetMonsterFromTile(MakeTile(Mp2ObjectType.Sign)));

        // OBJ_MONSTER: monster id = main object part icnIndex + 1.
        Tile monster = new();
        monster.Init(TileInfo(0, 0, 0, 0, (byte)Mp2ObjectType.Monster));
        monster.MainObjectPart.IcnType = Mp2ObjectIcnType.Mons32;
        monster.MainObjectPart.IcnIndex = Monster.Peasant + 3 - 1;
        Assert.Equal(Monster.Pikeman, MapsTilesHelper.GetMonsterFromTile(monster));
    }

    [Fact]
    public void ArtifactAndObjectConditionsAreReadFromMetadata()
    {
        // maps_tiles_helper.cpp:570-717.
        Tile skeleton = MakeTile(Mp2ObjectType.Skeleton, Artifact.ARCANE_NECKLACE);
        Assert.Equal(Artifact.ARCANE_NECKLACE, MapsTilesHelper.GetArtifactFromTile(skeleton).Id);

        Tile spellScroll = MakeTile(Mp2ObjectType.Artifact, Artifact.SPELL_SCROLL, 5, (uint)ArtifactCaptureCondition.CONTAINS_SPELL);
        Assert.Equal(Artifact.SPELL_SCROLL, MapsTilesHelper.GetArtifactFromTile(spellScroll).Id);

        Tile artifact = MakeTile(Mp2ObjectType.Artifact, Artifact.DRAGON_SWORD, 0, (uint)ArtifactCaptureCondition.PAY_2000_GOLD);
        Assert.Equal(ArtifactCaptureCondition.PAY_2000_GOLD, MapsTilesHelper.GetArtifactCaptureCondition(artifact));
        Funds gold = MapsTilesHelper.GetArtifactResourceRequirement(artifact);
        Assert.Equal(2000, gold.Gold);

        Tile artifact3 = MakeTile(Mp2ObjectType.Artifact, Artifact.DRAGON_SWORD, 1, (uint)ArtifactCaptureCondition.PAY_2500_GOLD_AND_3_RESOURCES);
        Funds req = MapsTilesHelper.GetArtifactResourceRequirement(artifact3);
        Assert.Equal(2500, req.Gold);
        // metadata[1] = icon ICN index + 1: 1 -> icon index 0 -> WOOD.
        Assert.Equal(3, req.Wood);

        Tile daemon = MakeTile(Mp2ObjectType.DaemonCave, 0, 2500, (uint)DaemonCaveCaptureBonus.PAY_2500_GOLD);
        Assert.Equal(DaemonCaveCaptureBonus.PAY_2500_GOLD, MapsTilesHelper.GetDaemonCaveBonusType(daemon));
        Assert.Equal(2500, MapsTilesHelper.GetDaemonPaymentCondition(daemon).Gold);

        Tile shipwreck = MakeTile(Mp2ObjectType.Shipwreck, 0, 2000, (uint)ShipwreckCaptureCondition.FIGHT_25_GHOSTS_AND_GET_5000_GOLD);
        Assert.Equal(ShipwreckCaptureCondition.FIGHT_25_GHOSTS_AND_GET_5000_GOLD, MapsTilesHelper.GetShipwreckCaptureCondition(shipwreck));

        Tile tree = MakeTile(Mp2ObjectType.TreeOfKnowledge, Resource.GEMS, 10);
        Funds reqTree = MapsTilesHelper.GetTreeOfKnowledgeRequirement(tree);
        Assert.Equal(10, reqTree.Gems);
    }

    [Fact]
    public void ClearGroundAndObjectUidHelpersMatchTheReferenceRules()
    {
        // maps_tiles_helper.cpp:2041-2062, 2312-2333.
        World world = World.Get();
        world.GenerateUninitializedMap(16);

        Tile tile = world.GetTile(5);
        tile.Init(TileInfo(0, 0, 0, 0, 0));
        Assert.True(MapsTilesHelper.IsClearGround(tile));

        Tile boat = world.GetTile(6);
        boat.Init(TileInfo(0, 0, 0, 0, (byte)Mp2ObjectType.Boat));
        Assert.False(MapsTilesHelper.IsClearGround(boat));

        Tile coast = world.GetTile(7);
        coast.Init(TileInfo(0, 0, 0, 0, (byte)Mp2ObjectType.Coast));
        Assert.True(MapsTilesHelper.IsClearGround(coast));

        // getObjectUid: the catalog type of the main object part.
        ObjectInfo sign = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureMiscellaneous).First(o => o.ObjectType == Mp2ObjectType.Sign);
        Tile signTile = world.GetTile(8);
        signTile.Init(TileInfo(0, 0, 0, 0, 0));
        uint uid = MapsTilesHelper.GetObjectUid(signTile, Mp2ObjectType.Sign);
        _ = sign;
        Assert.Equal(0u, uid);
    }

    [Fact]
    public void EnergyHelpersAndRandGeneratorsAreConsistent()
    {
        // rand.h / rand.cpp: Rand.Get is inclusive, RandQueue respects weights.
        for (int i = 0; i < 50; ++i)
        {
            uint v = Rand.Get(1u, 6u);
            Assert.InRange(v, 1u, 6u);
        }

        RandQueue queue = new(2);
        queue.Push(10, 0); // ignored
        queue.Push(42, 5);
        Assert.Equal(42, queue.Get());

        RandQueue queue2 = new(2);
        queue2.Push(1, 1);
        queue2.Push(2, 1);
        int result = queue2.Get();
        Assert.True(result is 1 or 2);


        // Heap helpers used by the spellbook filter.
        Assert.Equal(12, Spell.GetAllSpellIdsSuitableForSpellBook(1).Count);
        List<int> level5 = Spell.GetAllSpellIdsSuitableForSpellBook(5);
        Assert.Equal(10, level5.Count);
        Assert.Contains(Spell.GetRandomSpell(5), level5);
    }

    [Fact]
    public void MonsterInstanceLevelsAndRandomSizeCoverTheDataTable()
    {
        Assert.True(new MonsterInstance(Monster.Peasant).IsValid);
        Assert.False(new MonsterInstance(Monster.RandomMonster).IsValid);
        Assert.False(new MonsterInstance(Monster.Unknown).IsValid);
        Assert.Equal(1, new MonsterInstance(Monster.Peasant).GetMonsterLevel());
        Assert.Equal(6, new MonsterInstance(Monster.Paladin).GetMonsterLevel());
        Assert.Equal(4, new MonsterInstance(Monster.WaterElement).GetMonsterLevel());
        Assert.Equal(0, new MonsterInstance(Monster.RandomMonster).GetMonsterLevel());
        Assert.True(new MonsterInstance(Monster.WaterElement).IsElemental);
        Assert.False(new MonsterInstance(Monster.Phoenix).IsElemental);
        Assert.Equal(0u, new MonsterInstance(Monster.Peasant).GetSpriteIndex());
        Assert.Equal(65u, new MonsterInstance(Monster.WaterElement).GetSpriteIndex());

        for (int i = 0; i < 20; ++i)
        {
            Assert.InRange(new MonsterInstance(Monster.Peasant).GetRndSize(), 40u, 80u);
            Assert.Equal(0u, new MonsterInstance(Monster.Unknown).GetRndSize());
        }
    }
}

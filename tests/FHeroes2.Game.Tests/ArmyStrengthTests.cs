using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.4e tests: the monster battle data (<c>monster_info.cpp</c> <c>getMonsterData</c> /
/// <c>getMonsterBaseStrength</c>, <c>Monster::GetMonsterStrength</c>), <c>Troop</c> /
/// <c>Army::GetStrength</c> for a commander-less army, <c>Army::setFromTile</c> /
/// <c>ArrangeForBattle</c>, <c>Maps::isTileProtectionStrongerThan</c>, the <c>Kingdom</c>
/// funds / visited / traveller-tent state and the <c>Spell</c> table.</summary>
[Collection("WorldState")]
public sealed class ArmyStrengthTests
{
    // Reference values computed from monster_info.cpp:45-132 (matching fh2_monster_info_dump).
    [Theory]
    [InlineData(Monster.Archer, 6.0)]
    [InlineData(Monster.Peasant, 0.80000000000000004)]
    [InlineData(Monster.BoneDragon, 94.193948850231365)]
    [InlineData(Monster.Ranger, 9.8994949366116654)]
    public void MonsterStrength_MatchesTheReferenceBaseStrength(int monsterId, double expected)
    {
        MonsterInstance monster = new(monsterId);
        // Monster::GetMonsterStrength (monster.cpp:146-163): the base strength with the
        // attack / defense factor of the table values.
        Assert.Equal(expected, monster.GetBaseStrength(), 12);
        double factor = 1.0 + (monster.GetAttack() * 0.1) + (monster.GetDefense() * 0.05);
        Assert.Equal(expected * factor, monster.GetMonsterStrength(), 10);
    }

    [Fact]
    public void MonsterBattleStats_AreTheReferenceValues()
    {
        MonsterBattleStats archer = MonsterInfo.GetMonsterData(Monster.Archer).BattleStats;
        Assert.Equal(5u, archer.Attack);
        Assert.Equal(3u, archer.Defense);
        Assert.Equal(2u, archer.DamageMin);
        Assert.Equal(3u, archer.DamageMax);
        Assert.Equal(10u, archer.Hp);
        Assert.Equal(SpeedType.VERYSLOW, archer.Speed);
        Assert.Equal(12u, archer.Shots);

        // monster.cpp:116-124 / monster.h:252-255.
        MonsterInstance titan = new(Monster.Titan);
        Assert.Equal(15u, titan.GetAttack());
        Assert.Equal(15u, titan.GetDefense());
        Assert.Equal(24u, titan.GetShots());
        Assert.True(titan.IsArchers());
        Assert.False(new MonsterInstance(Monster.Pikeman).IsArchers());
    }

    [Fact]
    public void MonsterAbilities_DriveTheStrengthFormula()
    {
        // VAMPIRE has NO_ENEMY_RETALIATION + FLYING (effective HP * 1.4, special + 0.3).
        MonsterInstance vampire = new(Monster.Vampire);
        Assert.True(vampire.IsAbilityPresent(MonsterAbilityType.UNDEAD));
        Assert.True(vampire.IsAbilityPresent(MonsterAbilityType.FLYING));
        Assert.False(vampire.IsAffectedByMorale());

        // Elementals are not affected by morale either; peasants are.
        Assert.False(new MonsterInstance(Monster.EarthElement).IsAffectedByMorale());
        Assert.True(new MonsterInstance(Monster.Peasant).IsAffectedByMorale());

        // RANGER has DOUBLE_SHOOTING: base strength sqrt( 10 * (2 + 3)/2 * 2 ) * (1 + 0.4) = 9.8994949366116654
        // (the attack / defense factor is applied by GetMonsterStrength, monster.cpp:146-163).
        Assert.Equal(9.8994949366116654, new MonsterInstance(Monster.Ranger).GetBaseStrength(), 12);
    }

    [Fact]
    public void TroopStrength_IsMonsterStrengthTimesCount()
    {
        Troop troop = new(Monster.Archer, 4);
        Assert.True(troop.IsValid());
        // Troop::GetStrength = Monster::GetMonsterStrength() * _count (army_troop.cpp:76-79):
        // archer base 6.0 * ( 1.0 + 5 * 0.1 + 3 * 0.05 ) = 9.9 -> 39.6 for 4 archers.
        Assert.Equal(39.6, troop.GetStrength(), 10);
        Assert.Equal(39.6, troop.GetStrengthWithBonus(0, 0), 10);

        // Bonus attack / defense change the attack/defense factor (monster.cpp:146-163,
        // army_troop.cpp:81-86): GetMonsterStrength() * _count where the monster strength
        // uses the table attack / defense of the archer (5, 3) plus the bonus (2, 1):
        // ( 1.0 + 7 * 0.1 + 4 * 0.05 ) * 6.0 * 4 = 45.6.
        Assert.Equal(45.6, troop.GetStrengthWithBonus(2, 1), 10);

        Troop empty = new();
        Assert.False(empty.IsValid());
        Assert.Equal(0.0, empty.GetStrength());
    }

    [Fact]
    public void ArmyStrength_SumsTheNonEmptyStacks()
    {
        // 4 archers (4 * 9.9 = 39.6) + 10 peasants (10 * 0.92 = 9.2) = 48.8; the empty stack adds nothing.
        List<Troop> troops = [new Troop(Monster.Archer, 4), new Troop(), new Troop(Monster.Peasant, 10)];
        Assert.Equal(48.8, ArmyStrength.GetStrength(troops), 10);
    }

    [Fact]
    public void ArrangeForBattle_DividesTheStacksAroundTheCentre()
    {
        // army.cpp:1920-1949: 10 archers into 5 stacks: quotient 2, remainder 0.
        ArmyFromTile army = new();
        army.ArrangeForBattle(Monster.Archer, 10, 5);
        for (int i = 0; i < ArmyFromTile.MaximumTroopCount; ++i)
        {
            Assert.Equal(Monster.Archer, army[i].GetId());
            Assert.Equal(2u, army[i].GetCount());
        }

        // 11 ghosts into 3 stacks: quotient 3, remainder 2 -> 4, 4, 3 at slots 1..3.
        ArmyFromTile army3 = new();
        army3.ArrangeForBattle(Monster.Ghost, 11, 3);
        Assert.False(army3[0].IsValid());
        Assert.Equal(4u, army3[1].GetCount());
        Assert.Equal(4u, army3[2].GetCount());
        Assert.Equal(3u, army3[3].GetCount());
        Assert.False(army3[4].IsValid());
    }

    [Fact]
    public void ArrangeForBattle_WithTileArchersUseAllFiveStacks()
    {
        // army.cpp:1951-1965: archers are always split into maximumTroopCount stacks.
        World world = World.Get();
        world.GenerateUninitializedMap(8);
        world.SetUniformTerrain(Ground.GRASS);

        ArmyFromTile army = new();
        army.ArrangeForBattle(Monster.Archer, 10, 0, false);
        for (int i = 0; i < ArmyFromTile.MaximumTroopCount; ++i)
        {
            Assert.Equal(2u, army[i].GetCount());
        }
    }

    [Fact]
    public void SetFromTile_BuildsTheGuardianArmies()
    {
        World world = World.Get();
        world.GenerateUninitializedMap(16);
        world.SetUniformTerrain(Ground.GRASS);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            world.Tiles[i].Index = i;
            world.Tiles[i].Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        Tile tile = world.GetTile(4, 4);

        // OBJ_GRAVEYARD: 5 x 20 MUTANT_ZOMBIE (army.cpp:1063-1069).
        Tile graveyard = new();
        graveyard.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        graveyard.SetMainObjectType(Mp2ObjectType.Graveyard);
        ArmyFromTile gy = new();
        gy.SetFromTile(graveyard);
        for (int i = 0; i < ArmyFromTile.MaximumTroopCount; ++i)
        {
            Assert.Equal(Monster.MutantZombie, gy[i].GetId());
            Assert.Equal(20u, gy[i].GetCount());
        }

        // OBJ_DAEMON_CAVE: 4 x 2 EARTH_ELEMENT (army.cpp:1168-1173).
        Tile cave = new();
        cave.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        cave.SetMainObjectType(Mp2ObjectType.DaemonCave);
        ArmyFromTile dc = new();
        dc.SetFromTile(cave);
        for (int i = 0; i < 4; ++i)
        {
            Assert.Equal(Monster.EarthElement, dc[i].GetId());
            Assert.Equal(2u, dc[i].GetCount());
        }

        Assert.False(dc[4].IsValid());

        // A wandering monster: default branch uses getTroopFromTile (army.cpp:1191-1197).
        tile.SetMainObjectType(Mp2ObjectType.Monster);
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 1, Mp2ObjectIcnType.Mons32, Monster.Archer - 1);
        tile.Metadata[0] = 7;
        ArmyFromTile monster = new();
        monster.SetFromTile(tile);
        double strength = monster.GetStrength();
        Assert.True(strength > 0);

        // A captured mine with guardians: the captured troop colour is used (army.cpp:1046-1052).
        Tile mine = new();
        mine.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        mine.Index = 20;
        mine.SetMainObjectType(Mp2ObjectType.Mine);
        world.CaptureObject(mine.Index, PlayerColor.RED);
        ArmyFromTile mineArmy = new();
        mineArmy.SetFromTile(mine);
        Assert.Equal(PlayerColor.RED, mineArmy.GetColor());
    }

    [Fact]
    public void IsTileProtectionStrongerThan_ComparesTheGuardianArmyStrength()
    {
        World world = World.Get();
        world.GenerateUninitializedMap(16);
        world.SetUniformTerrain(Ground.GRASS);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            world.Tiles[i].Index = i;
            world.Tiles[i].Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
        }

        Tile cell = world.GetTile(8, 8);
        Tile monsterTile = world.GetTile(8, 7);
        monsterTile.SetMainObjectType(Mp2ObjectType.Monster);
        monsterTile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 2, Mp2ObjectIcnType.Mons32, Monster.Archer - 1);
        monsterTile.Metadata[0] = 10;

        Assert.True(MapProtection.IsTileUnderProtection(cell.Index));

        // 10 archers: 10 * 6.0 = 60 before the ArrangeForBattle upgrade roll; 3..5 stacks of
        // 2..4 archers each (army.cpp:1951-1965). The protection is stronger than 1.0 and not
        // stronger than 100000.
        Assert.True(MapProtection.IsTileProtectionStrongerThan(cell.Index, 1.0));
        Assert.False(MapProtection.IsTileProtectionStrongerThan(cell.Index, 100000.0));

        // An unprotected tile is never stronger than any strength.
        Tile free = world.GetTile(2, 2);
        Assert.False(MapProtection.IsTileUnderProtection(free.Index));
        Assert.False(MapProtection.IsTileProtectionStrongerThan(free.Index, 0.0));
    }

    [Fact]
    public void Kingdom_InitFundsVisitedAndTents()
    {
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            // Pure human player for BLUE; the other colours stay AI.
            players[0].Control = PlayerControl.Human;
            players[1].Control = PlayerControl.AI;

            Kingdoms kingdoms = new();
            kingdoms.Init();

            // kingdom.cpp:885-903: NORMAL human = { 7500, 20, 5, 20, 5, 5, 5 }; AI NORMAL is the same.
            Kingdom blue = kingdoms.GetKingdom(PlayerColor.BLUE);
            Funds funds = blue.GetFunds();
            Assert.Equal(7500, funds.Gold);
            Assert.Equal(20, funds.Wood);
            Assert.Equal(5, funds.Ore);
            Assert.Equal(20, funds.Mercury);
            Assert.Equal(5, funds.Sulfur);
            Assert.Equal(5, funds.Crystal);
            Assert.Equal(5, funds.Gems);
            Assert.Equal(PlayerColor.BLUE, blue.GetColor());
            Assert.True(blue.IsControlHuman());
            Assert.False(blue.IsControlAI());
            Assert.Equal(8u, blue.GetLostTownDays());

            // HARD human = { 5000, 10, 2, 10, 2, 2, 2 } (kingdom.cpp:890-891).
            settings.SetGameDifficulty((int)DifficultyLevel.HARD);
            players[1].Control = PlayerControl.Human;
            Kingdom green = kingdoms.GetKingdom(PlayerColor.GREEN);
            green.Init(PlayerColor.GREEN);
            Assert.Equal(5000, green.GetFunds().Gold);
            Assert.Equal(10, green.GetFunds().Wood);
            Assert.Equal(2, green.GetFunds().Ore);

            // AI HARD = { 10000, 30, 10, 30, 10, 10, 10 } (kingdom.cpp:872-875).
            players[2].Control = PlayerControl.AI;
            Kingdom red = kingdoms.GetKingdom(PlayerColor.RED);
            red.Init(PlayerColor.RED);
            Assert.Equal(10000, red.GetFunds().Gold);

            // Traveller tents (kingdom.h:224-232).
            Assert.False(blue.IsTravellerTentVisited(2));
            blue.MarkTravellerTentVisited(2);
            Assert.True(blue.IsTravellerTentVisited(2));
            Assert.False(blue.IsTravellerTentVisited(0));

            // Visited objects (kingdom.cpp:392-418).
            Assert.False(blue.IsVisited(10, Mp2ObjectType.DaemonCave));
            blue.SetVisited(10, Mp2ObjectType.DaemonCave);
            Assert.True(blue.IsVisited(10, Mp2ObjectType.DaemonCave));
            Assert.False(blue.IsVisited(10, Mp2ObjectType.Pyramid));
            Assert.True(blue.IsVisited(Mp2ObjectType.DaemonCave));
            Assert.Equal(1u, blue.CountVisitedObjects(Mp2ObjectType.DaemonCave));
            // SetVisited ignores OBJ_NONE.
            blue.SetVisited(11, Mp2ObjectType.None);
            Assert.Equal(0u, blue.CountVisitedObjects(Mp2ObjectType.None));

            // Funds payment (kingdom.cpp:384-390, 443-453).
            Assert.True(blue.AllowPayment(new Funds { Gold = 7500, Wood = 20 }));
            Assert.False(blue.AllowPayment(new Funds { Gold = 7501 }));
            blue.OddFundsResource(new Funds { Gold = 8000, Wood = 5 });
            Assert.Equal(0, blue.GetFunds().Gold);
            Assert.Equal(15, blue.GetFunds().Wood);

            // Castles (kingdom.cpp:311-342).
            Castle castle = new(4, 4, Race.KNGT);
            blue.AddCastle(castle);
            Assert.Single(blue.GetCastles());
            blue.AddCastle(castle);
            Assert.Single(blue.GetCastles());
            blue.RemoveCastle(castle);
            Assert.Empty(blue.GetCastles());
            Assert.True(blue.IsLoss());
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            players.Clear();
        }
    }

    [Fact]
    public void HandicapReducesTheStartingResources()
    {
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init((int)PlayerColor.BLUE);
            players[0].Control = PlayerControl.Human;
            players[0].HandicapStatus = HandicapStatus.MILD;

            Kingdom kingdom = new();
            kingdom.Init(PlayerColor.BLUE);

            // kingdom.cpp:80-95: ( gold * 85 + 99 ) / 100 = 6375; wood 20 -> (1700+99)/100 = 17;
            // ore 5 -> min( 5, ( 5 * 85 + 99 ) / 100 = 5 ) = 5.
            Assert.Equal(6375, kingdom.GetFunds().Gold);
            Assert.Equal(17, kingdom.GetFunds().Wood);
            Assert.Equal(5, kingdom.GetFunds().Ore);
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            players.Clear();
        }
    }

    [Fact]
    public void SpellTable_MatchesTheReferenceValues()
    {
        // spell.cpp:55-150.
        Assert.Equal(9u, Spell.SpellPointsOf(Spell.FIREBALL));
        Assert.Equal(10u, Spell.ExtraValue(Spell.FIREBALL));
        Assert.Equal(25u, Spell.ExtraValue(Spell.LIGHTNINGBOLT));
        Assert.Equal(7u, Spell.SpellPointsOf(Spell.LIGHTNINGBOLT));
        Assert.Equal(10u, Spell.SpellPointsOf(Spell.DIMENSIONDOOR));
        Assert.Equal(225u, Spell.MovePoints(Spell.DIMENSIONDOOR));
        Assert.Equal(69u, Spell.MinMovePoints(Spell.DIMENSIONDOOR));
        Assert.Equal(47u, Spell.IndexSprite(Spell.DIMENSIONDOOR));
        Assert.Equal(20u, Spell.SpellPointsOf(Spell.TOWNPORTAL));
        Assert.Equal(30u, Spell.SpellPointsOf(Spell.SUMMONEELEMENT));

        // spell.cpp:418-458 / 577-610 / 748-791.
        Assert.Equal(25u, Spell.Damage(Spell.LIGHTNINGBOLT));
        Assert.Equal(0u, Spell.Damage(Spell.CURE));
        Assert.True(Spell.IsDamage(Spell.ARROW));
        Assert.True(Spell.IsMindInfluence(Spell.HYPNOTIZE));
        Assert.False(Spell.IsMindInfluence(Spell.HASTE));
        Assert.True(Spell.IsUndeadOnly(Spell.HOLYWORD));
        Assert.True(Spell.IsAliveOnly(Spell.RESURRECT));
        Assert.False(Spell.IsAliveOnly(Spell.ANIMATEDEAD));
        Assert.True(Spell.IsMassActions(Spell.MASSCURE));
        Assert.True(Spell.IsApplyToEnemies(Spell.MASSCURSE));
        Assert.True(Spell.IsSummon(Spell.SUMMONFELEMENT));
        Assert.True(Spell.IsGuardianType(Spell.HAUNT));
        Assert.False(Spell.IsCombat(Spell.DIMENSIONDOOR));
        Assert.True(Spell.IsCombat(Spell.FIREBALL));

        // spell.cpp:799-825: the total spells per level (12, 11, 16, 16, 10).
        Assert.Equal(12u, Spell.GetTotalSpellsPerLevel(1));
        Assert.Equal(11u, Spell.GetTotalSpellsPerLevel(2));
        Assert.Equal(16u, Spell.GetTotalSpellsPerLevel(3));
        Assert.Equal(16u, Spell.GetTotalSpellsPerLevel(4));
        Assert.Equal(10u, Spell.GetTotalSpellsPerLevel(5));

        // spell.cpp:236-282: strategic value (20 power * 20 spell points = 2500 for lightning).
        Assert.Equal(amountModifier(10) * 25 * 20, Spell.GetStrategicValue(Spell.LIGHTNINGBOLT, 1000, 20 * 7, 20), 10);
        Assert.Equal(500.0, Spell.GetStrategicValue(Spell.VIEWALL, 1000, 20, 5), 10);
        Assert.Equal(500 * amountModifier(10), Spell.GetStrategicValue(Spell.DIMENSIONDOOR, 1000, 100, 5), 10);
        Assert.Equal(0.0, Spell.GetStrategicValue(Spell.FIREBALL, 1000, 8, 20), 10);

        static double amountModifier(uint casts) => casts == 1 ? 1 : casts - (0.05 * casts * casts);
    }

    [Fact]
    public void FileInfo_ConditionMasksAndWorldHeroCondition()
    {
        Maps.FileInfo fi = new();
        fi.VictoryConditionType = (int)Maps.FileInfo.VictoryCondition.VICTORY_KILL_HERO;
        fi.AllowNormalVictory = false;
        Assert.Equal(GameOverConst.WINS_HERO, fi.ConditionWins());
        fi.AllowNormalVictory = true;
        Assert.Equal(GameOverConst.WINS_HERO | GameOverConst.WINS_ALL, fi.ConditionWins());
        fi.LossConditionType = (int)Maps.FileInfo.LossCondition.LOSS_HERO;
        Assert.Equal(GameOverConst.LOSS_HERO, fi.ConditionLoss());

        Settings settings = Settings.Get();
        try
        {
            settings.SetCurrentMapInfo(fi);
            World world = World.Get();
            world.HeroIdAsWinCondition = 5;
            Assert.Equal(5, world.GetHeroesCondWinsId());
            fi.VictoryConditionType = (int)Maps.FileInfo.VictoryCondition.VICTORY_DEFEAT_EVERYONE;
            Assert.Equal(-1, world.GetHeroesCondWinsId());
        }
        finally
        {
            settings.SetCurrentMapInfo(new Maps.FileInfo());
        }

        // Game (game.cpp:441-454).
        Assert.Equal(7u, Game.GetLostTownDays());
    }
}

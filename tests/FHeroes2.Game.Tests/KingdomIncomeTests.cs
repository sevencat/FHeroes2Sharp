using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1f2 tests for <c>Kingdom::GetIncome</c>, building/statistic counts, <c>World::CountCapturedMines</c>
/// and <c>Difficulty</c> AI income bonuses (kingdom.cpp:344-382, 420-436, 559-686, 802-814, 848-863,
/// world.cpp:200-219, difficulty.cpp:59-185).
/// </summary>
[Collection("WorldState")]
public sealed class KingdomIncomeTests
{
    [Fact]
    public void GetIncome_CombinesCastlesArtifactsAndHeroSkills()
    {
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        int savedGameType = settings.GameType();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            players[0].Control = PlayerControl.Human;
            players[0].HandicapStatus = HandicapStatus.NONE;

            World.Get().GenerateUninitializedMap(8);

            Kingdoms kingdoms = new();
            kingdoms.Init();
            Kingdom blue = kingdoms.GetKingdom(PlayerColor.BLUE);

            // k1: Knight castle with statue -> 1000 + 250 = 1250 gold.
            Castle k1 = new(10, 10, Race.KNGT);
            k1.SetConstructedBuildings(BuildingType.BUILD_CASTLE | BuildingType.BUILD_STATUE | BuildingType.BUILD_SPEC);
            // k2: Warlock town with dungeon -> 250 + 500 = 750 gold.
            Castle k2 = new(20, 20, Race.WRLK);
            k2.SetConstructedBuildings(BuildingType.BUILD_TENT | BuildingType.BUILD_SPEC);
            blue.AddCastle(k1);
            blue.AddCastle(k2);

            Heroes hero = new(Heroes.LORDKILBURN, Race.KNGT);
            blue.AddHero(hero);
            Assert.True(hero.GetBagArtifacts().PushArtifact(new Artifact(Artifact.GOLDEN_GOOSE)));
            Assert.True(hero.GetBagArtifacts().PushArtifact(new Artifact(Artifact.ENDLESS_POUCH_SULFUR)));
            Assert.True(hero.GetBagArtifacts().PushArtifact(new Artifact(Artifact.TAX_LIEN)));
            hero.SetSecondarySkill(SecondarySkill.ESTATES, Skill.Level.ADVANCED, 250);
            Assert.Equal(250u, hero.GetSecondarySkillValue(SecondarySkill.ESTATES));

            // Castles: 2000 gold. Artifacts: 10000 - 250 gold, 1 sulfur.
            Assert.Equal(new Funds { Gold = 2000 }, blue.GetIncome(Kingdom.INCOME_CASTLES));
            Assert.Equal(new Funds { Gold = 9750, Sulfur = 1 }, blue.GetIncome(Kingdom.INCOME_ARTIFACTS));
            Assert.Equal(new Funds { Gold = 250 }, blue.GetIncome(Kingdom.INCOME_HERO_SKILLS));
            Assert.Equal(new Funds(), blue.GetIncome(Kingdom.INCOME_CAPTURED));
            Assert.Equal(new Funds { Gold = 12000, Sulfur = 1 }, blue.GetIncome(Kingdom.INCOME_ALL));
            Assert.Equal(new Funds { Gold = 12000, Sulfur = 1 }, blue.GetIncome());

            Assert.Equal(1u, blue.GetCountCastle());
            Assert.Equal(1u, blue.GetCountTown());
            Assert.Equal(0u, blue.GetCountMarketplace());
            Assert.Equal(0u, blue.GetCountThievesGuild());
            Assert.Equal(0u, blue.GetCountNecromancyShrineBuild());
            Assert.Equal(3u, blue.GetCountArtifacts());
            Assert.Equal(1u, blue.GetCountBuilding(BuildingType.BUILD_STATUE));
            Assert.Equal(2u, blue.GetCountBuilding(BuildingType.BUILD_SPEC));
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            settings.SetGameType(savedGameType);
            settings.SetCurrentMapInfo(savedMapInfo);
            players.Clear();
        }
    }

    [Fact]
    public void BuildingCountsArmiesStrongestMonsterAndCrystalBall()
    {
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        int savedGameType = settings.GameType();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            players[0].Control = PlayerControl.Human;
            World.Get().GenerateUninitializedMap(8);
            World.Get().InitKingdoms();

            Kingdoms kingdoms = new();
            kingdoms.Init();
            Kingdom blue = kingdoms.GetKingdom(PlayerColor.BLUE);

            Castle k1 = new(10, 10, Race.KNGT);
            k1.SetConstructedBuildings(BuildingType.BUILD_CASTLE | BuildingType.BUILD_MARKETPLACE | BuildingType.BUILD_TAVERN);
            Castle k2 = new(20, 20, Race.WRLK);
            k2.SetConstructedBuildings(BuildingType.BUILD_TENT | BuildingType.BUILD_TAVERN | BuildingType.DWELLING_MONSTER1);
            Castle k3 = new(30, 30, Race.NECR);
            k3.SetConstructedBuildings(BuildingType.BUILD_CASTLE | BuildingType.BUILD_SHRINE | BuildingType.BUILD_THIEVESGUILD);
            blue.AddCastle(k1);
            blue.AddCastle(k2);
            blue.AddCastle(k3);

            Assert.Equal(2u, blue.GetCountCastle());
            Assert.Equal(1u, blue.GetCountTown());
            Assert.Equal(1u, blue.GetCountMarketplace());
            Assert.Equal(1u, blue.GetCountThievesGuild());
            Assert.Equal(1u, blue.GetCountNecromancyShrineBuild());
            Assert.Equal(2u, blue.GetCountBuilding(BuildingType.BUILD_TAVERN));

            Assert.True(k1.GetArmy().JoinTroop(Monster.Archer, 5, false));
            Assert.True(k2.GetArmy().JoinTroop(Monster.Peasant, 10, false));
            Assert.True(k3.GetArmy().JoinTroop(Monster.BlackDragon, 2, false));

            Heroes hero = new(Heroes.LORDKILBURN, Race.KNGT);
            hero.SetIndex(0);
            Assert.True(hero.GetArmy().JoinTroop(Monster.Peasant, 1, false));
            blue.AddHero(hero);
            Assert.Equal(0u, blue.GetCountArtifacts());

            double expectedStrength = k1.GetArmy().GetStrength() + k2.GetArmy().GetStrength() + k3.GetArmy().GetStrength() + hero.GetArmy().GetStrength();
            Assert.Equal(expectedStrength, blue.GetArmiesStrength(), 10);
            Assert.Equal(Monster.BlackDragon, blue.GetStrongestMonster().Id);
            Assert.Equal(Monster.BlackDragon, k3.GetArmy().GetStrongestMonster().Id);
            Assert.Equal(Monster.Unknown, new Army().GetStrongestMonster().Id);

            // Crystal ball visibility (kingdom.cpp:848-863, heroes.cpp:1800-1803).
            Assert.False(blue.IsTileVisibleFromCrystalBall(7));
            Assert.True(hero.GetBagArtifacts().PushArtifact(new Artifact(Artifact.CRYSTAL_BALL)));
            Assert.True(blue.IsTileVisibleFromCrystalBall(7));
            Assert.True(blue.IsTileVisibleFromCrystalBall(0));
            int farIndex = MapIndex.GetIndexFromAbsPoint(new Point(7, 7));
            Assert.True(MapIndex.GetStraightLineDistance(0, farIndex) > Heroes.GetVisionsDistance());
            Assert.False(blue.IsTileVisibleFromCrystalBall(farIndex));
            blue.RemoveHero(hero);
            blue.RemoveCastle(k3);
            blue.RemoveCastle(k2);
            blue.RemoveCastle(k1);
            Assert.True(blue.IsLoss());
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            settings.SetGameType(savedGameType);
            settings.SetCurrentMapInfo(savedMapInfo);
            players.Clear();
        }
    }

    [Fact]
    public void CanRecruitHeroesOpponentsAndDifficultyBonuses()
    {
        Settings settings = Settings.Get();
        Players players = Players.Current;
        int savedDifficulty = settings.GameDifficulty();
        int savedGameType = settings.GameType();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            settings.SetGameType(GameModes.Standard);
            settings.SetGameDifficulty((int)DifficultyLevel.NORMAL);
            players.Init(PlayerColors.All);
            players[0].Control = PlayerControl.Human;
            players[1].Control = PlayerControl.AI;
            players[2].Control = PlayerControl.AI;
            World.Get().GenerateUninitializedMap(8);

            Kingdoms kingdoms = new();
            kingdoms.Init();
            Kingdom blue = kingdoms.GetKingdom(PlayerColor.BLUE);
            Kingdom red = kingdoms.GetKingdom(PlayerColor.RED);
            Assert.True(red.IsControlAI());

            // A single town can recruit heroes unless BUILD_CASTLE is disabled.
            Castle town = new(1, 1, Race.KNGT);
            blue.AddCastle(town);
            Assert.True(blue.CanRecruitHeroes());
            town.SetDisabledBuildings(BuildingType.BUILD_CASTLE);
            Assert.False(blue.CanRecruitHeroes());
            town.SetConstructedBuildings(BuildingType.BUILD_CASTLE);
            Assert.True(blue.CanRecruitHeroes());
            Assert.Equal(8u, Kingdom.GetMaxHeroes());

            // Opponents in play (Players::getInPlayOpponents + world kingdoms).
            World.Get().GetKingdom(PlayerColor.GREEN).Clear();
            Players.SetPlayerInGame(PlayerColor.GREEN, true);
            Assert.False(blue.OpponentsCanRecruitMoreHeroes());
            Assert.False(blue.OpponentsHaveHeroes());
            Castle greenCastle = new(2, 2, Race.BARB);
            World.Get().GetKingdom(PlayerColor.GREEN).AddCastle(greenCastle);
            Assert.True(blue.OpponentsCanRecruitMoreHeroes());
            Heroes greenHero = new(Heroes.LORDKILBURN, Race.KNGT);
            World.Get().GetKingdom(PlayerColor.GREEN).AddHero(greenHero);
            Assert.True(blue.OpponentsHaveHeroes());

            // Difficulty AI income bonuses (difficulty.cpp:59-185).
            Assert.Equal(-0.25, Difficulty.GetGoldIncomeBonusForAI((int)DifficultyLevel.EASY));
            Assert.Equal(0.0, Difficulty.GetGoldIncomeBonusForAI((int)DifficultyLevel.HARD));
            Assert.Equal(new Funds(), Difficulty.GetResourceIncomeBonusForAI((int)DifficultyLevel.EASY, red));
            Assert.Equal(new Funds { Gold = 500 }, Difficulty.GetResourceIncomeBonusForAI((int)DifficultyLevel.HARD, red));

            // Expert/Impossible: 1000 base gold + Warlock black-dragon castle bonus 750.
            Castle warlock = new(5, 5, Race.WRLK);
            warlock.SetConstructedBuildings(BuildingType.DWELLING_MONSTER6 | BuildingType.BUILD_WELL | BuildingType.DWELLING_UPGRADE7);
            red.AddCastle(warlock);
            Assert.Equal(new Funds { Gold = 1875 }, Difficulty.GetResourceIncomeBonusForAI((int)DifficultyLevel.EXPERT, red));
            Assert.Equal(new Funds { Gold = 3250 }, Difficulty.GetResourceIncomeBonusForAI((int)DifficultyLevel.IMPOSSIBLE, red));
        }
        finally
        {
            settings.SetGameDifficulty(savedDifficulty);
            settings.SetGameType(savedGameType);
            settings.SetCurrentMapInfo(savedMapInfo);
            players.Clear();
        }
    }
}

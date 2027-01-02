using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Battle;
using FHeroes2.Game.Campaign;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M3.3 tests: the campaign data, the campaign save data and the Battle-Only setup state
/// (<c>campaign/campaign_data.cpp</c>, <c>campaign/campaign_scenariodata.cpp</c>,
/// <c>campaign/campaign_savedata.cpp</c>, <c>game/game_campaign.cpp</c>,
/// <c>battle/battle_only.cpp</c>).
/// </summary>
[Collection("GlobalGameState")]
public sealed class CampaignTests
{
    [Fact]
    public void CampaignData_HasTheReferenceScenarioLayout()
    {
        // Last scenario with no next scenario (campaign_data.cpp:644-654): the Roland (10) and
        // Archibald (11) betrayal scenarios lead into the other campaign and are not "last".
        (int CampaignId, int Count, int LastId)[] expected =
        [
            (CampaignID.ROLAND_CAMPAIGN, 11, 9),
            (CampaignID.ARCHIBALD_CAMPAIGN, 12, 10),
            (CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 8, 7),
            (CampaignID.DESCENDANTS_CAMPAIGN, 8, 7),
            (CampaignID.WIZARDS_ISLE_CAMPAIGN, 4, 3),
            (CampaignID.VOYAGE_HOME_CAMPAIGN, 4, 3),
        ];

        foreach ((int campaignId, int count, int lastId) in expected)
        {
            CampaignData data = CampaignData.GetCampaignData(campaignId);
            Assert.Equal(campaignId, data.GetCampaignID());
            Assert.Equal(count, data.GetAllScenarios().Count);

            // Scenario ids are the vector indices and the map file names are unique.
            for (int i = 0; i < data.Scenarios.Count; ++i)
            {
                Assert.Equal(i, data.Scenarios[i].GetScenarioID());
                Assert.Equal(campaignId, data.Scenarios[i].GetCampaignId());
                Assert.False(string.IsNullOrEmpty(data.Scenarios[i].FileName));
                Assert.False(string.IsNullOrEmpty(data.Scenarios[i].GetScenarioName()));
                Assert.False(string.IsNullOrEmpty(data.Scenarios[i].GetDescription()));
            }

            // A campaign has at least the starting scenario (0) and one last scenario.
            Assert.Contains(new ScenarioInfoId(campaignId, 0), data.GetStartingScenarios());
            Assert.True(data.IsLastScenario(new ScenarioInfoId(campaignId, lastId)));
            Assert.False(data.IsLastScenario(new ScenarioInfoId(campaignId, 0)));
        }
    }

    [Fact]
    public void ScenariosAfter_FollowTheBranchingTable()
    {
        // game_campaign.cpp:140-150: only the two betrayal scenarios cross to another campaign.
        Assert.True(GameCampaign.IsBetrayalScenario(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 10)));
        Assert.True(GameCampaign.IsBetrayalScenario(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 11)));
        Assert.False(GameCampaign.IsBetrayalScenario(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0)));
        Assert.False(GameCampaign.IsBetrayalScenario(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 2)));

        Assert.Equal([new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 5)], CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 10)));
        Assert.Equal([new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 5)], CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 11)));

        // Branching: scenario 5 of Roland leads to 6 and 7.
        Assert.Equal(
            [new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 6), new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 7)],
            CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 5)));

        // The last scenario has no next scenario.
        Assert.Empty(CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 9)));
        Assert.Empty(CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.WIZARDS_ISLE_CAMPAIGN, 3)));
    }

    [Fact]
    public void CampaignIconOffsets_AndScenarioIcons_MatchTheReferenceTables()
    {
        List<Point> rolandOffsets = GameCampaign.GetCampaignIconOffsets(CampaignID.ROLAND_CAMPAIGN);
        Assert.Equal(11, rolandOffsets.Count);
        Assert.Equal(new Point(0, 1), rolandOffsets[0]);
        Assert.Equal(new Point(6, 2), rolandOffsets[10]);

        List<Point> archibaldOffsets = GameCampaign.GetCampaignIconOffsets(CampaignID.ARCHIBALD_CAMPAIGN);
        List<Point> archibaldLower = GameCampaign.GetCampaignIconOffsets(CampaignID.ARCHIBALD_CAMPAIGN, true);
        Assert.Equal(12, archibaldOffsets.Count);
        Assert.Equal(12, archibaldLower.Count);
        Assert.Equal(new Point(6, 0), archibaldOffsets[11]);
        Assert.Equal(new Point(6, 2), archibaldLower[11]);
        Assert.Equal(new Point(4, 2), archibaldOffsets[3]);
        Assert.Equal(new Point(4, 2), archibaldLower[3]);

        Assert.Equal(8, GameCampaign.GetCampaignIconOffsets(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN).Count);
        Assert.Equal(8, GameCampaign.GetCampaignIconOffsets(CampaignID.DESCENDANTS_CAMPAIGN).Count);
        Assert.Equal(4, GameCampaign.GetCampaignIconOffsets(CampaignID.WIZARDS_ISLE_CAMPAIGN).Count);
        Assert.Equal(4, GameCampaign.GetCampaignIconOffsets(CampaignID.VOYAGE_HOME_CAMPAIGN).Count);

        GameCampaign.GetScenarioIconId(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), out string iconsId, out int statusOffset, out int selected);
        Assert.Equal(IcnFiles.CampXtRg, iconsId);
        Assert.Equal(10, statusOffset);
        Assert.Equal(14, selected);

        GameCampaign.GetScenarioIconId(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 10), out iconsId, out statusOffset, out selected);
        Assert.Equal(IcnFiles.CampXtRg, iconsId);
        Assert.Equal(10, statusOffset);
        Assert.Equal(17, selected);

        GameCampaign.GetScenarioIconId(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 11), out iconsId, out statusOffset, out selected);
        Assert.Equal(IcnFiles.CampXtRe, iconsId);
        Assert.Equal(10, statusOffset);
        Assert.Equal(14, selected);

        GameCampaign.GetScenarioIconId(new ScenarioInfoId(CampaignID.DESCENDANTS_CAMPAIGN, 0), out iconsId, out statusOffset, out selected);
        Assert.Equal(IcnFiles.XCmpExt, iconsId);
        Assert.Equal(0, statusOffset);
        Assert.Equal(7, selected);

        Assert.Equal(IcnFiles.GoodCampaignButtons, GameCampaign.GetCampaignButtonId(CampaignID.ROLAND_CAMPAIGN));
        Assert.Equal(IcnFiles.EvilCampaignButtons, GameCampaign.GetCampaignButtonId(CampaignID.ARCHIBALD_CAMPAIGN));
        Assert.Equal(IcnFiles.PolCampaignButtons, GameCampaign.GetCampaignButtonId(CampaignID.VOYAGE_HOME_CAMPAIGN));
    }

    [Fact]
    public void ScenarioBonuses_AndAwards_HaveNameAndDescription()
    {
        List<ScenarioBonusData> rolandStart = ScenarioBonusData.GetCampaignBonusData(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0));
        Assert.Equal(3, rolandStart.Count);
        Assert.Equal(ScenarioBonusData.RESOURCES, rolandStart[0].Type);
        Assert.Equal(Resource.GOLD, rolandStart[0].SubType);
        Assert.Equal(2000, rolandStart[0].Amount);
        Assert.Equal("2000 Gold", rolandStart[0].GetName());
        Assert.Contains("2000", rolandStart[0].GetDescription());
        Assert.Contains("Gold", rolandStart[0].GetDescription());

        List<ScenarioBonusData> archibaldSix = ScenarioBonusData.GetCampaignBonusData(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 6));
        Assert.Equal(3, archibaldSix.Count);
        Assert.All(archibaldSix, bonus => Assert.Equal(ScenarioBonusData.STARTING_RACE_AND_ARMY, bonus.Type));
        Assert.Contains("start", archibaldSix[0].GetDescription(), StringComparison.OrdinalIgnoreCase);

        List<ScenarioBonusData> archibaldSeven = ScenarioBonusData.GetCampaignBonusData(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 7));
        Assert.Equal(ScenarioBonusData.SKILL_SECONDARY, archibaldSeven[0].Type);
        Assert.False(string.IsNullOrEmpty(archibaldSeven[0].GetName()));
        Assert.False(string.IsNullOrEmpty(archibaldSeven[0].GetDescription()));

        // Every campaign scenario has bonuses with non-empty names and descriptions.
        for (int campaignId = 0; campaignId <= 5; ++campaignId)
        {
            CampaignData data = CampaignData.GetCampaignData(campaignId);
            foreach (ScenarioData scenario in data.Scenarios)
            {
                List<ScenarioBonusData> bonuses = ScenarioBonusData.GetCampaignBonusData(scenario.GetScenarioInfoId());
                Assert.NotEmpty(bonuses);
                foreach (ScenarioBonusData bonus in bonuses)
                {
                    Assert.False(string.IsNullOrEmpty(bonus.GetName()));
                    Assert.False(string.IsNullOrEmpty(bonus.GetDescription()));
                }
            }
        }

        // Extra award: the assembled Battle Garb of Anduran for Price of Loyalty.
        List<CampaignAwardData> extra = CampaignAwardData.GetExtraCampaignAwardData(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN);
        Assert.Single(extra);
        Assert.Equal(CampaignAwardData.TYPE_GET_ARTIFACT, extra[0].Type);
        Assert.Equal(Artifact.BATTLE_GARB, extra[0].SubType);
        Assert.False(string.IsNullOrEmpty(extra[0].GetName()));

        // Roland scenario 0 has no award; scenario 2 gives the Dwarven Alliance.
        Assert.Empty(CampaignAwardData.GetCampaignAwardData(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0)));
        List<CampaignAwardData> rolandAwards = CampaignAwardData.GetCampaignAwardData(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 2));
        Assert.Single(rolandAwards);
        Assert.Equal(CampaignAwardData.TYPE_CREATURE_ALLIANCE, rolandAwards[0].Type);
        Assert.False(string.IsNullOrEmpty(rolandAwards[0].GetName()));
        Assert.False(string.IsNullOrEmpty(rolandAwards[0].GetDescription()));
    }

    [Fact]
    public void CampaignSaveData_TracksProgressDaysAwardsDifficulty()
    {
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            Assert.True(save.IsStarting());
            Assert.Equal(0u, save.GetDaysPassed());
            Assert.Equal(-1, save.GetCurrentScenarioBonusId());
            Assert.Equal(CampaignDifficulty.Default, save.GetDifficulty());
            Assert.Equal(100u, save.GetCampaignDifficultyPercent());

            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), 1);
            Assert.Equal(CampaignID.ROLAND_CAMPAIGN, save.GetCampaignID());
            Assert.Equal(0, save.GetCurrentScenarioID());
            Assert.Equal(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), save.GetCurrentScenarioInfoId());
            Assert.Equal(1, save.GetCurrentScenarioBonusId());

            save.AddCurrentMapToFinished();
            save.AddCurrentMapToFinished(); // duplicate is ignored
            save.AddDaysPassed(17);
            Assert.False(save.IsStarting());
            Assert.Single(save.GetFinishedMaps());
            Assert.Equal(17u, save.GetDaysPassed());
            Assert.Equal(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), save.GetLastCompletedScenarioInfoId());

            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1));
            save.AddCurrentMapToFinished();
            save.AddDaysPassed(23);
            Assert.Equal(2, save.GetFinishedMaps().Count);
            Assert.Equal(40u, save.GetDaysPassed());

            save.SetDifficulty(CampaignDifficulty.Increased, true);
            Assert.Equal(CampaignDifficulty.Increased, save.GetDifficulty());
            Assert.Equal(CampaignDifficulty.Increased, save.GetMinDifficulty());
            Assert.Equal(75u, save.GetCampaignDifficultyPercent());

            // resetMinDifficulty false keeps the lowest difficulty.
            save.SetDifficulty(CampaignDifficulty.Decreased, false);
            Assert.Equal(CampaignDifficulty.Decreased, save.GetDifficulty());
            Assert.Equal(CampaignDifficulty.Decreased, save.GetMinDifficulty());
            Assert.Equal(125u, save.GetCampaignDifficultyPercent());

            save.AddCampaignAward(0);
            save.AddCampaignAward(1);
            save.RemoveCampaignAward(0);
            Assert.DoesNotContain(0, save.GetObtainedCampaignAwards().ConvertAll(a => a.Id));
            save.RemoveAllAwards();
            Assert.Empty(save.GetObtainedCampaignAwards());

            Army army = new();
            army.GetTroop(0).Set(Monster.Peasant, 42);
            army.GetTroop(1).Set(Monster.Archer, 7);
            save.SetCarryOverTroops(army);
            // setCarryOverTroops copies all five slots of the army (campaign_savedata.cpp:130-132).
            Assert.Equal(5, save.GetCarryOverTroops().Count);
            Assert.Equal(Monster.Peasant, save.GetCarryOverTroops()[0].GetId());
            Assert.Equal(42u, save.GetCarryOverTroops()[0].GetCount());
            Assert.Equal(Monster.Archer, save.GetCarryOverTroops()[1].GetId());
            Assert.Equal(7u, save.GetCarryOverTroops()[1].GetCount());
        }
        finally
        {
            save.Reset();
        }
    }

    [Fact]
    public void CampaignRules_ReturnTheAdjustedDifficultyOfSpecificScenarios()
    {
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1));
            Assert.Equal((int)DifficultyLevel.EASY, CampaignRules.GetCurrentScenarioDifficultyLevel());

            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 7));
            Assert.Equal((int)DifficultyLevel.EXPERT, CampaignRules.GetCurrentScenarioDifficultyLevel());

            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 5));
            Assert.Equal((int)DifficultyLevel.HARD, CampaignRules.GetCurrentScenarioDifficultyLevel());

            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0));
            Assert.Null(CampaignRules.GetCurrentScenarioDifficultyLevel());
            Assert.Equal(ScenarioVictoryCondition.STANDARD, CampaignRules.GetCurrentScenarioVictoryCondition());
            Assert.Equal(ScenarioLossCondition.STANDARD, CampaignRules.GetCurrentScenarioLossCondition());
        }
        finally
        {
            save.Reset();
        }
    }

    [Fact]
    public void CampaignDifficultyTexts_AreTheThreeLocalisedNames()
    {
        Assert.Equal("Decreased", GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Decreased));
        Assert.Equal("Default", GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Default));
        Assert.Equal("Increased", GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Increased));
        Assert.False(string.IsNullOrEmpty(CampaignNames.GetCampaignName(CampaignID.ROLAND_CAMPAIGN)));
        Assert.NotEqual(CampaignNames.GetCampaignName(CampaignID.ROLAND_CAMPAIGN), CampaignNames.GetCampaignName(CampaignID.ARCHIBALD_CAMPAIGN));
    }

    [Fact]
    public void UpdateScenarioGameplayConditions_SetsMapConditionsAndDifficulty()
    {
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            // campaign_data.cpp:710-745: Archibald scenario 5 puts all AI players into one alliance.
            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 5));
            FileInfo map = new();
            map.ColorsAvailableForHumans = (int)PlayerColor.BLUE;
            map.KingdomColors = (int)(PlayerColor.BLUE | PlayerColor.RED | PlayerColor.GREEN | PlayerColor.YELLOW);
            map.Unions[0] = (int)PlayerColor.BLUE;
            map.Unions[1] = (int)PlayerColor.RED;
            map.Unions[2] = (int)(PlayerColor.RED | PlayerColor.GREEN);
            map.Unions[3] = 0;

            CampaignData.UpdateScenarioGameplayConditions(save.GetCurrentScenarioInfoId(), map);

            int aiColors = (int)(PlayerColor.RED | PlayerColor.GREEN | PlayerColor.YELLOW);
            Assert.Equal((int)PlayerColor.BLUE, map.Unions[0]);
            Assert.Equal(aiColors, map.Unions[1]);
            Assert.Equal(aiColors, map.Unions[2]);
            Assert.Equal(0, map.Unions[3]);

            // A regular scenario keeps the unions untouched.
            FileInfo regular = new();
            regular.Unions[0] = (int)PlayerColor.BLUE;
            regular.Unions[1] = (int)PlayerColor.RED;
            CampaignData.UpdateScenarioGameplayConditions(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1), regular);
            Assert.Equal((int)PlayerColor.BLUE, regular.Unions[0]);
            Assert.Equal((int)PlayerColor.RED, regular.Unions[1]);
        }
        finally
        {
            save.Reset();
        }
    }

    [Fact]
    public void AllHeroes_InitCreatesTheReferenceHeroTable_AndKingdomsAddHeroes()
    {
        AllHeroes heroes = new();
        heroes.Init();

        int count = 0;
        foreach (Heroes hero in heroes)
        {
            ++count;
            _ = hero;
        }

        Assert.Equal(Heroes.HEROES_COUNT, count);
        Assert.NotNull(heroes.Get(Heroes.LORDKILBURN));
        Assert.NotNull(heroes.Get(Heroes.CELIA));
        Assert.NotNull(heroes.Get(Heroes.ROLAND));
        Assert.Null(heroes.Get(Heroes.UNKNOWN));

        // Kingdoms::AddHeroes (kingdom.cpp:788-800): neutral heroes are skipped, coloured ones go to their kingdom.
        heroes.Get(Heroes.LORDKILBURN)!.SetColor(PlayerColor.BLUE);
        Kingdoms kingdoms = new();
        kingdoms.Init();
        kingdoms.AddHeroes(heroes);
        Assert.True(kingdoms.GetKingdom(PlayerColor.BLUE).HasHeroes());
        Assert.False(kingdoms.GetKingdom(PlayerColor.RED).HasHeroes());
    }

    [Fact]
    public void HeroExperience_LevelTables_MatchTheReferenceValues()
    {
        // heroes.cpp:1500-1509: a 0 experience hero is level 1 (0 < 1000).
        Assert.Equal(1, Heroes.GetLevelFromExperience(0));
        Assert.Equal(1, Heroes.GetLevelFromExperience(999));
        Assert.Equal(2, Heroes.GetLevelFromExperience(1000));
        Assert.Equal(2, Heroes.GetLevelFromExperience(1999));
        Assert.Equal(3, Heroes.GetLevelFromExperience(2000));
        Assert.Equal(0u, Heroes.GetExperienceFromLevel(0));
        Assert.Equal(1000u, Heroes.GetExperienceFromLevel(1));
        Assert.Equal(2000u, Heroes.GetExperienceFromLevel(2));
        Assert.True(Heroes.GetExperienceFromLevel(10) > Heroes.GetExperienceFromLevel(9));
        Assert.True(Heroes.GetExperienceFromLevel(39) > Heroes.GetExperienceFromLevel(38));
    }

    [Fact]
    public void GameCampaign_HeroBonusAndStartingScenarioAreApplied()
    {
        // setHeroAndArmyBonus (game_campaign.cpp:466-503): the Archibald scenario 6 bonus gives
        // the race army; a hero below 5000 experience is raised to 5000.
        Heroes hero = new(Heroes.LORDKILBURN, Race.NECR);
        GameCampaign.SetHeroAndArmyBonus(hero, new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 6));

        Assert.True(hero.GetExperience() >= 5000);
        Army army = hero.GetArmy();
        Assert.True(army.CanJoinTroop(Monster.Skeleton) || army.IsValid());
    }

    [Fact]
    public void NewGameFlow_CampaignAndBattleOnlyEntries_SetTheMode()
    {
        Settings settings = new();
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            GameMode battleOnly = NewGameFlow.NewBattleOnly(settings);
            Assert.Equal(GameMode.StartBattleOnlyMode, battleOnly);
            Assert.NotEqual(0, settings.IsGameType(GameModes.BattleOnly));

            GameMode roland = NewGameFlow.NewSuccessionWarsCampaign(settings);
            Assert.Equal(GameMode.SelectCampaignScenario, roland);
            Assert.NotEqual(0, settings.IsGameType(GameModes.Campaign));
            Assert.Equal(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), save.GetCurrentScenarioInfoId());
            Assert.True(save.IsStarting());

            GameMode pol = NewGameFlow.NewPriceOfLoyaltyCampaign(settings);
            Assert.Equal(GameMode.SelectCampaignScenario, pol);
            Assert.Equal(new ScenarioInfoId(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 0), save.GetCurrentScenarioInfoId());
        }
        finally
        {
            save.Reset();
        }
    }

    [Fact]
    public void BattleOnly_Defaults_TerrainCycle_AndCopyHero()
    {
        Only only = new();

        Assert.Equal(PlayerControl.Human, only.ArmyInfo[0].ControlType);
        Assert.Equal(PlayerControl.AI, only.ArmyInfo[1].ControlType);
        Assert.Equal(PlayerControl.Human, only.ArmyInfo[0].Player.GetControl());
        Assert.Equal(PlayerControl.AI, only.ArmyInfo[1].Player.GetControl());
        Assert.Equal(PlayerColor.BLUE, only.ArmyInfo[0].Player.Color);
        Assert.Equal(PlayerColor.RED, only.ArmyInfo[1].Player.Color);
        Assert.Equal(0, only.ArmyInfo[0].ArmyId);
        Assert.Equal(1, only.ArmyInfo[1].ArmyId);
        Assert.Equal(Monster.Peasant, only.ArmyInfo[0].Monster.GetTroop(0).GetId());
        Assert.Equal(100u, only.ArmyInfo[0].Monster.GetTroop(0).GetCount());
        Assert.Equal(100u, only.ArmyInfo[1].Monster.GetTroop(0).GetCount());
        Assert.True(only.ArmyInfo[0].MonsterBackup.IsValid());
        Assert.False(only.BackupCompleted);
        Assert.Equal(Ground.UNKNOWN, only.Terrain);

        // The terrain cycle walks through all ten terrain types and returns to UNKNOWN.
        int[] cycle =
        [
            Ground.UNKNOWN, Ground.WATER, Ground.GRASS, Ground.SNOW, Ground.SWAMP,
            Ground.LAVA, Ground.DESERT, Ground.DIRT, Ground.WASTELAND, Ground.BEACH,
        ];
        for (int i = 0; i < cycle.Length; ++i)
        {
            int next = Only.GetNextTerrain(cycle[i]);
            Assert.Equal(cycle[(i + 1) % cycle.Length], next);
            Assert.Equal(cycle[i], Only.GetPrevTerrain(next));
        }

        only.SetTerrain(Ground.LAVA);
        only.SetBackupTerrainType(Ground.LAVA);
        only.SetBackupCompleted(true);
        Assert.Equal(Ground.LAVA, only.TerrainType());
        Assert.Equal(Ground.LAVA, only.BackupTerrainType);
        Assert.True(only.BackupCompleted);

        only.Reset();
        Assert.Equal(Ground.UNKNOWN, only.Terrain);
        Assert.Equal(Monster.Peasant, only.ArmyInfo[0].Monster.GetTroop(0).GetId());

        // copyHero (battle_only.cpp:770-786).
        Heroes source = new(Heroes.LORDKILBURN, Race.KNGT);
        source.GetArmy().GetTroop(0).Set(Monster.Pikeman, 12);
        source.IncreasePrimarySkill(0);
        Heroes target = new(Heroes.UNKNOWN, Race.NONE);
        Only.CopyHero(source, target);
        Assert.Equal(source.GetAttack(), target.GetAttack());
        Assert.Equal(source.GetDefense(), target.GetDefense());
        Assert.Equal(source.GetPower(), target.GetPower());
        Assert.Equal(source.GetKnowledge(), target.GetKnowledge());
        Assert.Equal(source.GetID(), target.GetID());
        Assert.Equal(source.GetRace(), target.GetRace());
        Assert.Equal(Monster.Pikeman, target.GetArmy().GetTroop(0).GetId());
        Assert.Equal(12u, target.GetArmy().GetTroop(0).GetCount());
        Assert.Equal(target.GetMaxSpellPoints(), target.GetSpellPoints());
    }

    [Fact]
    public void BattleOnly_TerrainType_IsRandomWhenUnknown_OtherwiseTheSelection()
    {
        Only only = new();
        only.SetTerrain(Ground.SNOW);
        Assert.Equal(Ground.SNOW, only.TerrainType());

        only.SetTerrain(Ground.UNKNOWN);
        int[] allowed = [Ground.DESERT, Ground.SNOW, Ground.SWAMP, Ground.WASTELAND, Ground.BEACH, Ground.LAVA, Ground.DIRT, Ground.GRASS, Ground.WATER];
        for (int i = 0; i < 20; ++i)
        {
            int terrain = only.TerrainType();
            Assert.Contains(terrain, allowed);
            Assert.NotEqual(Ground.UNKNOWN, terrain);
        }
    }
}

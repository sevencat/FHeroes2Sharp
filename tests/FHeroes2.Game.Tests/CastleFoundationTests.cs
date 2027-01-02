using FHeroes2.Assets.Localization;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M6.1b tests for the Castle base building state, modifiers and building name tables
/// (castle.h:125-380, castle.cpp:564-585, 949-975, 1931-2063, castle_building_info.cpp:439-906).
/// </summary>
public sealed class CastleFoundationTests
{
    private static readonly GameText Text = new();

    [Fact]
    public void NewCastle_HasNoBuildingsAndIsATown()
    {
        Castle castle = new(10, 12, Race.KNGT);
        Assert.Equal(Race.KNGT, castle.GetRace());
        Assert.False(castle.IsCastle);
        Assert.True(castle.IsTown);
        Assert.False(castle.IsBuild(BuildingType.BUILD_CASTLE));
        Assert.False(castle.IsNecromancyShrineBuild());
        Assert.False(castle.HaveLibraryCapability());
        Assert.False(castle.IsLibraryBuilt());
        Assert.False(castle.IsFortificationBuilt());
        Assert.Equal(0u, castle.CountBuildings());
        Assert.Equal(0, castle.GetLevelMageGuild());
        Assert.NotNull(castle.GetArmy());
        Assert.Equal(0, castle.GetAttackModificator());
        Assert.Equal(0, castle.GetDefenseModificator());
        Assert.Equal(0, castle.GetKnowledgeModificator());
        Assert.Equal(0, castle.GetPowerModificator());
        Assert.Equal(Luck.NORMAL, castle.GetLuckModificator());
        Assert.Equal(Morale.NORMAL, castle.GetMoraleModificator());
        Assert.Equal(PlayerColor.NONE, castle.GetColor());
        Assert.Equal(PlayerControl.AI, castle.GetControl());

        castle.ChangeColor(PlayerColor.BLUE);
        Assert.Equal(PlayerColor.BLUE, castle.GetColor());
        castle.SetColor(PlayerColor.NONE);
    }

    [Fact]
    public void BuildingBits_CountLevelsDwellingsAndPredicates()
    {
        Castle castle = new(10, 12, Race.KNGT);
        uint buildings = BuildingType.BUILD_CASTLE | BuildingType.BUILD_TAVERN | BuildingType.BUILD_MAGEGUILD1
            | BuildingType.DWELLING_MONSTER1 | BuildingType.DWELLING_MONSTER2 | BuildingType.DWELLING_UPGRADE2;
        castle.SetConstructedBuildings(buildings);

        Assert.True(castle.IsCastle);
        Assert.False(castle.IsTown);
        Assert.True(castle.IsBuild(BuildingType.BUILD_CASTLE));
        Assert.True(castle.IsBuild(BuildingType.BUILD_TAVERN));
        Assert.False(castle.IsBuild(BuildingType.BUILD_MARKETPLACE));
        // CountBuildings mask counts castle, tavern, mage guild 1, M1 and M2 (not upgrade bits).
        Assert.Equal(5u, castle.CountBuildings());
        Assert.Equal(1, castle.GetLevelMageGuild());

        castle.SetConstructedBuildings(BuildingType.BUILD_MAGEGUILD5);
        Assert.Equal(5, castle.GetLevelMageGuild());
        castle.SetConstructedBuildings(BuildingType.BUILD_MAGEGUILD4);
        Assert.Equal(4, castle.GetLevelMageGuild());
        castle.SetConstructedBuildings(BuildingType.BUILD_MAGEGUILD3);
        Assert.Equal(3, castle.GetLevelMageGuild());
        castle.SetConstructedBuildings(BuildingType.BUILD_MAGEGUILD2);
        Assert.Equal(2, castle.GetLevelMageGuild());

        Assert.True(castle.IsBuildingDisabled(BuildingType.BUILD_NOTHING) == false);
        castle.SetDisabledBuildings(BuildingType.BUILD_SHIPYARD);
        Assert.True(castle.IsBuildingDisabled(BuildingType.BUILD_SHIPYARD));
        Assert.False(castle.IsBuildingDisabled(BuildingType.BUILD_WELL));

        // Race capabilities.
        Castle wizrd = new(0, 0, Race.WZRD);
        Assert.True(wizrd.HaveLibraryCapability());
        Assert.False(wizrd.IsLibraryBuilt());
        wizrd.SetConstructedBuildings(BuildingType.BUILD_SPEC);
        Assert.True(wizrd.IsLibraryBuilt());
        Assert.False(wizrd.IsFortificationBuilt());

        Castle kngt = new(0, 0, Race.KNGT);
        kngt.SetConstructedBuildings(BuildingType.BUILD_SPEC);
        Assert.True(kngt.IsFortificationBuilt());
        Assert.False(kngt.IsLibraryBuilt());

        Castle necr = new(0, 0, Race.NECR);
        Assert.False(necr.IsNecromancyShrineBuild());
        necr.SetConstructedBuildings(BuildingType.BUILD_SHRINE);
        Assert.True(necr.IsNecromancyShrineBuild());
        Castle knightShrine = new(0, 0, Race.KNGT);
        knightShrine.SetConstructedBuildings(BuildingType.BUILD_SHRINE);
        Assert.False(knightShrine.IsNecromancyShrineBuild());

        // Predicates (castle.h:350-363).
        kngt.SetConstructedBuildings(BuildingType.BUILD_SPEC | BuildingType.BUILD_CASTLE);
        Assert.True(Castle.PredicateIsCastle(kngt));
        Assert.False(Castle.PredicateIsTown(kngt));
        Assert.False(Castle.PredicateIsCastle(new Castle(0, 0, Race.KNGT)));
        Assert.True(Castle.PredicateIsTown(new Castle(0, 0, Race.KNGT)));
        Assert.False(Castle.PredicateIsCastle(null));
        Assert.False(Castle.PredicateIsTown(null));
        Assert.True(Castle.PredicateIsBuildBuilding(kngt, BuildingType.BUILD_SPEC));
        Assert.False(Castle.PredicateIsBuildBuilding(kngt, BuildingType.BUILD_TAVERN));
        Assert.False(Castle.PredicateIsBuildBuilding(null, BuildingType.BUILD_SPEC));
    }

    [Fact]
    public void GetActualDwelling_ResolvesUpgrades()
    {
        Castle castle = new(0, 0, Race.KNGT);
        Assert.Equal(BuildingType.BUILD_NOTHING, castle.GetActualDwelling(BuildingType.BUILD_CASTLE));
        Assert.Equal(BuildingType.DWELLING_MONSTER1, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER1));
        Assert.Equal(BuildingType.DWELLING_MONSTER2, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER2));
        Assert.Equal(BuildingType.DWELLING_MONSTER4, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER4));
        Assert.Equal(BuildingType.DWELLING_MONSTER6, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER6));
        Assert.Equal(BuildingType.DWELLING_UPGRADE6, castle.GetActualDwelling(BuildingType.DWELLING_UPGRADE6));

        castle.SetConstructedBuildings(BuildingType.DWELLING_UPGRADE2 | BuildingType.DWELLING_UPGRADE4 | BuildingType.DWELLING_UPGRADE6);
        Assert.Equal(BuildingType.DWELLING_UPGRADE2, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER2));
        Assert.Equal(BuildingType.DWELLING_UPGRADE4, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER4));
        Assert.Equal(BuildingType.DWELLING_UPGRADE6, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER6));
        Assert.Equal(BuildingType.DWELLING_MONSTER3, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER3));
        Assert.Equal(BuildingType.DWELLING_UPGRADE5, castle.GetActualDwelling(BuildingType.DWELLING_UPGRADE5));

        // Black dragon upgrade has priority over upgrade6.
        castle.SetConstructedBuildings(BuildingType.DWELLING_UPGRADE6 | BuildingType.DWELLING_UPGRADE7);
        Assert.Equal(BuildingType.DWELLING_UPGRADE7, castle.GetActualDwelling(BuildingType.DWELLING_MONSTER6));
        Assert.Equal(BuildingType.DWELLING_UPGRADE7, castle.GetActualDwelling(BuildingType.DWELLING_UPGRADE6));
    }

    [Fact]
    public void CastleModifiers_MatchCastleCpp()
    {
        // Inns increase morale by 1 for every race.
        Castle knight = new(0, 0, Race.KNGT);
        knight.SetConstructedBuildings(BuildingType.BUILD_TAVERN);
        string? desc = string.Empty;
        Assert.Equal(1, knight.GetMoraleModificator(ref desc));
        Assert.Equal("Tavern +1\n", desc);
        Assert.Equal(0, knight.GetPowerModificator());
        Assert.Equal(0, knight.GetLuckModificator());

        // Barbarian coliseum adds 2 morale.
        Castle barb = new(0, 0, Race.BARB);
        barb.SetConstructedBuildings(BuildingType.BUILD_TAVERN | BuildingType.BUILD_SPEC);
        desc = string.Empty;
        Assert.Equal(3, barb.GetMoraleModificator(ref desc));
        Assert.Equal("Tavern +1\nColiseum +2\n", desc);

        // Sorceress rainbow adds 2 luck.
        Castle sorc = new(0, 0, Race.SORC);
        sorc.SetConstructedBuildings(BuildingType.BUILD_SPEC);
        desc = string.Empty;
        Assert.Equal(2, sorc.GetLuckModificator(ref desc));
        Assert.Equal("Rainbow +2\n", desc);
        Assert.Equal(0, sorc.GetMoraleModificator());

        // Necromancer storm adds 2 spell power (no trailing newline in the reference).
        Castle necr = new(0, 0, Race.NECR);
        necr.SetConstructedBuildings(BuildingType.BUILD_SPEC);
        desc = string.Empty;
        Assert.Equal(2, necr.GetPowerModificator(ref desc));
        Assert.Equal("Storm +2", desc);
        Assert.Equal(0, necr.GetLuckModificator());
        Assert.Equal(0, necr.GetAttackModificator());

        // No description requested (nullptr in the reference).
        Assert.Equal(2, necr.GetPowerModificator());
        Assert.Equal(3, barb.GetMoraleModificator());
        Assert.Equal(2, sorc.GetLuckModificator());
    }

    [Fact]
    public void BuildingNames_MatchCastleBuildingInfoTables()
    {
        // Common names (castle_building_info.cpp:836-906).
        Assert.Equal("Thieves' Guild", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_THIEVESGUILD, Text));
        Assert.Equal("Tavern", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.BUILD_TAVERN, Text));
        Assert.Equal("Shipyard", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.BUILD_SHIPYARD, Text));
        Assert.Equal("Well", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.BUILD_WELL, Text));
        Assert.Equal("Statue", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.BUILD_STATUE, Text));
        Assert.Equal("Left Turret", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.BUILD_LEFTTURRET, Text));
        Assert.Equal("Right Turret", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.BUILD_RIGHTTURRET, Text));
        Assert.Equal("Marketplace", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_MARKETPLACE, Text));
        Assert.Equal("Moat", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_MOAT, Text));
        Assert.Equal("Castle", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_CASTLE, Text));
        Assert.Equal("Tent", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_TENT, Text));
        Assert.Equal("Captain's Quarters", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_CAPTAIN, Text));
        Assert.Equal("Mage Guild, Level 1", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_MAGEGUILD1, Text));
        Assert.Equal("Mage Guild, Level 5", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_MAGEGUILD5, Text));
        Assert.Equal(string.Empty, CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_NOTHING, Text));

        // Knight.
        Assert.Equal("Fortifications", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Farm", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Thatched Hut", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Archery Range", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Upg. Archery Range", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_UPGRADE2, Text));
        Assert.Equal("Blacksmith", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Upg. Blacksmith", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_UPGRADE3, Text));
        Assert.Equal("Armory", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Upg. Armory", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("Jousting Arena", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Upg. Jousting Arena", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_UPGRADE5, Text));
        Assert.Equal("Cathedral", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_MONSTER6, Text));
        Assert.Equal("Upg. Cathedral", CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.DWELLING_UPGRADE6, Text));

        // Barbarian.
        Assert.Equal("Coliseum", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Garbage Heap", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Hut", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Stick Hut", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Upg. Stick Hut", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_UPGRADE2, Text));
        Assert.Equal("Den", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Adobe", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Upg. Adobe", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("Bridge", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Upg. Bridge", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_UPGRADE5, Text));
        Assert.Equal("Pyramid", CastleBuildingInfo.GetBuildingName(Race.BARB, BuildingType.DWELLING_MONSTER6, Text));

        // Sorceress.
        Assert.Equal("Rainbow", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Crystal Garden", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Treehouse", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Cottage", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Upg. Cottage", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_UPGRADE2, Text));
        Assert.Equal("Archery Range", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Upg. Archery Range", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_UPGRADE3, Text));
        Assert.Equal("Stonehenge", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Upg. Stonehenge", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("Fenced Meadow", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Red Tower", CastleBuildingInfo.GetBuildingName(Race.SORC, BuildingType.DWELLING_MONSTER6, Text));

        // Warlock.
        Assert.Equal("Dungeon", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Waterfall", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Cave", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Crypt", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Nest", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Maze", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Upg. Maze", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("Swamp", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Green Tower", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_MONSTER6, Text));
        Assert.Equal("Red Tower", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_UPGRADE6, Text));
        Assert.Equal("Black Tower", CastleBuildingInfo.GetBuildingName(Race.WRLK, BuildingType.DWELLING_UPGRADE7, Text));

        // Wizard.
        Assert.Equal("Library", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Orchard", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Habitat", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Pen", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Foundry", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Upg. Foundry", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_UPGRADE3, Text));
        Assert.Equal("Cliff Nest", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Ivory Tower", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Upg. Ivory Tower", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_UPGRADE5, Text));
        Assert.Equal("Cloud Castle", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_MONSTER6, Text));
        Assert.Equal("Upg. Cloud Castle", CastleBuildingInfo.GetBuildingName(Race.WZRD, BuildingType.DWELLING_UPGRADE6, Text));

        // Necromancer.
        Assert.Equal("Storm", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Skull Pile", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Excavation", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Graveyard", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER2, Text));
        Assert.Equal("Upg. Graveyard", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_UPGRADE2, Text));
        Assert.Equal("Pyramid", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER3, Text));
        Assert.Equal("Upg. Pyramid", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_UPGRADE3, Text));
        Assert.Equal("Mansion", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER4, Text));
        Assert.Equal("Upg. Mansion", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("Mausoleum", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER5, Text));
        Assert.Equal("Upg. Mausoleum", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_UPGRADE5, Text));
        Assert.Equal("Laboratory", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.DWELLING_MONSTER6, Text));
        Assert.Equal("Shrine", CastleBuildingInfo.GetBuildingName(Race.NECR, BuildingType.BUILD_SHRINE, Text));

        // Random race.
        Assert.Equal("Special", CastleBuildingInfo.GetBuildingName(Race.RAND, BuildingType.BUILD_SPEC, Text));
        Assert.Equal("Horde Building", CastleBuildingInfo.GetBuildingName(Race.RAND, BuildingType.BUILD_WEL2, Text));
        Assert.Equal("Dwelling 1", CastleBuildingInfo.GetBuildingName(Race.RAND, BuildingType.DWELLING_MONSTER1, Text));
        Assert.Equal("Upg. Dwelling 4", CastleBuildingInfo.GetBuildingName(Race.RAND, BuildingType.DWELLING_UPGRADE4, Text));
        Assert.Equal("2x Upg. Dwelling 6", CastleBuildingInfo.GetBuildingName(Race.RAND, BuildingType.DWELLING_UPGRADE7, Text));

        // Unknown race / empty slot.
        Assert.Equal(string.Empty, CastleBuildingInfo.GetBuildingName(Race.NONE, BuildingType.BUILD_SPEC, Text));
        Assert.Equal(string.Empty, CastleBuildingInfo.GetBuildingName(Race.KNGT, BuildingType.BUILD_SHRINE, Text));

        // Castle.GetStringBuilding uses the castle's race.
        Castle castle = new(0, 0, Race.WZRD);
        Assert.Equal("Library", castle.GetStringBuilding(BuildingType.BUILD_SPEC));
        Assert.Equal("Fortifications", Castle.GetStringBuilding(BuildingType.BUILD_SPEC, Race.KNGT));
    }
}

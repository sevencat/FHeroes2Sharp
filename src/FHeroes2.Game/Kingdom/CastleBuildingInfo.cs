using FHeroes2.Assets.Localization;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>fheroes2::getBuildingName</c> and the per-race building name tables
/// (fheroes2 <c>src/fheroes2/castle/castle_building_info.cpp:439-906</c>).
/// </summary>
public static class CastleBuildingInfo
{
    /// <summary><c>fheroes2::getBuildingName( const int race, const BuildingType buildingId )</c> (castle_building_info.cpp:836-906).</summary>
    public static string GetBuildingName(int race, uint buildingId, GameText? text = null)
    {
        text ??= Settings.Get().Text;

        if (buildingId == BuildingType.BUILD_NOTHING)
        {
            // Special case which we should ignore.
            return string.Empty;
        }

        // Check common buildings as they have the same name.
        switch (buildingId)
        {
            case BuildingType.BUILD_THIEVESGUILD:
                return text.GetText("Thieves' Guild");
            case BuildingType.BUILD_TAVERN:
                return text.GetText("Tavern");
            case BuildingType.BUILD_SHIPYARD:
                return text.GetText("Shipyard");
            case BuildingType.BUILD_WELL:
                return text.GetText("Well");
            case BuildingType.BUILD_STATUE:
                return text.GetText("Statue");
            case BuildingType.BUILD_LEFTTURRET:
                return text.GetText("Left Turret");
            case BuildingType.BUILD_RIGHTTURRET:
                return text.GetText("Right Turret");
            case BuildingType.BUILD_MARKETPLACE:
                return text.GetText("Marketplace");
            case BuildingType.BUILD_MOAT:
                return text.GetText("Moat");
            case BuildingType.BUILD_CASTLE:
                return text.GetText("Castle");
            case BuildingType.BUILD_TENT:
                return text.GetText("Tent");
            case BuildingType.BUILD_CAPTAIN:
                return text.GetText("Captain's Quarters");
            case BuildingType.BUILD_MAGEGUILD1:
                return text.GetText("Mage Guild, Level 1");
            case BuildingType.BUILD_MAGEGUILD2:
                return text.GetText("Mage Guild, Level 2");
            case BuildingType.BUILD_MAGEGUILD3:
                return text.GetText("Mage Guild, Level 3");
            case BuildingType.BUILD_MAGEGUILD4:
                return text.GetText("Mage Guild, Level 4");
            case BuildingType.BUILD_MAGEGUILD5:
                return text.GetText("Mage Guild, Level 5");
            default:
                break;
        }

        return race switch
        {
            Race.KNGT => GetKnightBuildingName(buildingId, text),
            Race.BARB => GetBarbarianBuildingName(buildingId, text),
            Race.SORC => GetSorceressBuildingName(buildingId, text),
            Race.WRLK => GetWarlockBuildingName(buildingId, text),
            Race.WZRD => GetWizardBuildingName(buildingId, text),
            Race.NECR => GetNecromancerBuildingName(buildingId, text),
            Race.RAND => GetRandomBuildingName(buildingId, text),
            _ => string.Empty,
        };
    }

    // castle_building_info.cpp:439-475 getKnightBuildingName().
    private static string GetKnightBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Fortifications"),
        BuildingType.BUILD_WEL2 => text.GetText("Farm"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Thatched Hut"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Archery Range"),
        BuildingType.DWELLING_UPGRADE2 => text.GetText("Upg. Archery Range"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Blacksmith"),
        BuildingType.DWELLING_UPGRADE3 => text.GetText("Upg. Blacksmith"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Armory"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Armory"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Jousting Arena"),
        BuildingType.DWELLING_UPGRADE5 => text.GetText("Upg. Jousting Arena"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Cathedral"),
        BuildingType.DWELLING_UPGRADE6 => text.GetText("Upg. Cathedral"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:477-509 getBarbarianBuildingName().
    private static string GetBarbarianBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Coliseum"),
        BuildingType.BUILD_WEL2 => text.GetText("Garbage Heap"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Hut"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Stick Hut"),
        BuildingType.DWELLING_UPGRADE2 => text.GetText("Upg. Stick Hut"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Den"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Adobe"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Adobe"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Bridge"),
        BuildingType.DWELLING_UPGRADE5 => text.GetText("Upg. Bridge"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Pyramid"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:511-542 getSorceressBuildingName().
    private static string GetSorceressBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Rainbow"),
        BuildingType.BUILD_WEL2 => text.GetText("Crystal Garden"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Treehouse"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Cottage"),
        BuildingType.DWELLING_UPGRADE2 => text.GetText("Upg. Cottage"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Archery Range"),
        BuildingType.DWELLING_UPGRADE3 => text.GetText("Upg. Archery Range"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Stonehenge"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Stonehenge"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Fenced Meadow"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("sorceress|Red Tower"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:544-578 getWarlockBuildingName().
    private static string GetWarlockBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Dungeon"),
        BuildingType.BUILD_WEL2 => text.GetText("Waterfall"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Cave"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Crypt"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Nest"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Maze"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Maze"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Swamp"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Green Tower"),
        BuildingType.DWELLING_UPGRADE6 => text.GetText("warlock|Red Tower"),
        BuildingType.DWELLING_UPGRADE7 => text.GetText("Black Tower"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:580-613 getWizardBuildingName().
    private static string GetWizardBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Library"),
        BuildingType.BUILD_WEL2 => text.GetText("Orchard"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Habitat"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Pen"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Foundry"),
        BuildingType.DWELLING_UPGRADE3 => text.GetText("Upg. Foundry"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Cliff Nest"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Ivory Tower"),
        BuildingType.DWELLING_UPGRADE5 => text.GetText("Upg. Ivory Tower"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Cloud Castle"),
        BuildingType.DWELLING_UPGRADE6 => text.GetText("Upg. Cloud Castle"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:615-657 getNecromancerBuildingName().
    private static string GetNecromancerBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Storm"),
        BuildingType.BUILD_WEL2 => text.GetText("Skull Pile"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Excavation"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Graveyard"),
        BuildingType.DWELLING_UPGRADE2 => text.GetText("Upg. Graveyard"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Pyramid"),
        BuildingType.DWELLING_UPGRADE3 => text.GetText("Upg. Pyramid"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Mansion"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Mansion"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Mausoleum"),
        BuildingType.DWELLING_UPGRADE5 => text.GetText("Upg. Mausoleum"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Laboratory"),
        BuildingType.BUILD_SHRINE => text.GetText("Shrine"),
        _ => string.Empty,
    };

    // castle_building_info.cpp:659-697 getRandomBuildingName().
    private static string GetRandomBuildingName(uint buildingId, GameText text) => buildingId switch
    {
        BuildingType.BUILD_SPEC => text.GetText("Special"),
        BuildingType.BUILD_WEL2 => text.GetText("Horde Building"),
        BuildingType.DWELLING_MONSTER1 => text.GetText("Dwelling 1"),
        BuildingType.DWELLING_MONSTER2 => text.GetText("Dwelling 2"),
        BuildingType.DWELLING_UPGRADE2 => text.GetText("Upg. Dwelling 2"),
        BuildingType.DWELLING_MONSTER3 => text.GetText("Dwelling 3"),
        BuildingType.DWELLING_UPGRADE3 => text.GetText("Upg. Dwelling 3"),
        BuildingType.DWELLING_MONSTER4 => text.GetText("Dwelling 4"),
        BuildingType.DWELLING_UPGRADE4 => text.GetText("Upg. Dwelling 4"),
        BuildingType.DWELLING_MONSTER5 => text.GetText("Dwelling 5"),
        BuildingType.DWELLING_UPGRADE5 => text.GetText("Upg. Dwelling 5"),
        BuildingType.DWELLING_MONSTER6 => text.GetText("Dwelling 6"),
        BuildingType.DWELLING_UPGRADE6 => text.GetText("Upg. Dwelling 6"),
        BuildingType.DWELLING_UPGRADE7 => text.GetText("2x Upg. Dwelling 6"),
        _ => string.Empty,
    };
}

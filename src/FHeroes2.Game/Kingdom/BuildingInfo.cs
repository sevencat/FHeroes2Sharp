using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>BuildingInfo</c> (fheroes2 <c>src/fheroes2/castle/buildinginfo.h:43-83</c>,
/// <c>buildinginfo.cpp:78-212</c>): the building cost table and the static
/// <c>BuildingInfo::GetCost</c> query. The remaining instance/dialog/UI parts belong to M6.1/M6.2.
/// </summary>
public partial class BuildingInfo
{
    private readonly struct BuildingStats
    {
        public BuildingStats(uint type, int allowedRaces, Cost cost)
        {
            Type = type;
            AllowedRaces = allowedRaces;
            Cost = cost;
        }

        public uint Type { get; }

        public int AllowedRaces { get; }

        public Cost Cost { get; }
    }

    // buildinginfo.cpp:84-199: the 86 building stats. Cost order: gold, wood, mercury, ore, sulfur, crystal, gems.
    private static readonly BuildingStats[] BuildingStatsTable =
    [
        new(BuildingType.BUILD_THIEVESGUILD, Race.ALL, new Cost { Gold = 750, Wood = 5 }),
        new(BuildingType.BUILD_TAVERN, Race.ALL, new Cost { Gold = 500, Wood = 5 }),
        new(BuildingType.BUILD_SHIPYARD, Race.ALL, new Cost { Gold = 2000, Wood = 20 }),
        new(BuildingType.BUILD_WELL, Race.ALL, new Cost { Gold = 500 }),
        new(BuildingType.BUILD_STATUE, Race.ALL, new Cost { Gold = 1250, Ore = 5 }),
        new(BuildingType.BUILD_LEFTTURRET, Race.ALL, new Cost { Gold = 1500, Ore = 5 }),
        new(BuildingType.BUILD_RIGHTTURRET, Race.ALL, new Cost { Gold = 1500, Ore = 5 }),
        new(BuildingType.BUILD_MARKETPLACE, Race.ALL, new Cost { Gold = 500, Wood = 5 }),
        new(BuildingType.BUILD_MOAT, Race.ALL, new Cost { Gold = 750 }),
        new(BuildingType.BUILD_CASTLE, Race.ALL, new Cost { Gold = 5000, Wood = 20, Ore = 20 }),
        new(BuildingType.BUILD_CAPTAIN, Race.ALL, new Cost { Gold = 500 }),
        new(BuildingType.BUILD_MAGEGUILD1, Race.ALL, new Cost { Gold = 2000, Wood = 5, Ore = 5 }),
        new(BuildingType.BUILD_MAGEGUILD2, Race.ALL, new Cost { Gold = 1000, Wood = 5, Mercury = 4, Ore = 5, Sulfur = 4, Crystal = 4, Gems = 4 }),
        new(BuildingType.BUILD_MAGEGUILD3, Race.ALL, new Cost { Gold = 1000, Wood = 5, Mercury = 6, Ore = 5, Sulfur = 6, Crystal = 6, Gems = 6 }),
        new(BuildingType.BUILD_MAGEGUILD4, Race.ALL, new Cost { Gold = 1000, Wood = 5, Mercury = 8, Ore = 5, Sulfur = 8, Crystal = 8, Gems = 8 }),
        new(BuildingType.BUILD_MAGEGUILD5, Race.ALL, new Cost { Gold = 1000, Wood = 5, Mercury = 10, Ore = 5, Sulfur = 10, Crystal = 10, Gems = 10 }),

        new(BuildingType.BUILD_WEL2, Race.KNGT, new Cost { Gold = 1000 }),
        new(BuildingType.BUILD_WEL2, Race.BARB, new Cost { Gold = 1000 }),
        new(BuildingType.BUILD_WEL2, Race.SORC, new Cost { Gold = 1000 }),
        new(BuildingType.BUILD_WEL2, Race.WRLK, new Cost { Gold = 1000 }),
        new(BuildingType.BUILD_WEL2, Race.WZRD, new Cost { Gold = 1000 }),
        new(BuildingType.BUILD_WEL2, Race.NECR, new Cost { Gold = 1000 }),

        new(BuildingType.BUILD_SPEC, Race.KNGT, new Cost { Gold = 1500, Wood = 5, Ore = 15 }),
        new(BuildingType.BUILD_SPEC, Race.BARB, new Cost { Gold = 2000, Wood = 10, Ore = 10 }),
        new(BuildingType.BUILD_SPEC, Race.SORC, new Cost { Gold = 1500, Crystal = 10 }),
        new(BuildingType.BUILD_SPEC, Race.WRLK, new Cost { Gold = 3000, Wood = 5, Ore = 10 }),
        new(BuildingType.BUILD_SPEC, Race.WZRD, new Cost { Gold = 1500, Wood = 5, Mercury = 5, Ore = 5, Sulfur = 5, Crystal = 5, Gems = 5 }),
        new(BuildingType.BUILD_SPEC, Race.NECR, new Cost { Gold = 1000, Mercury = 10, Sulfur = 10 }),

        new(BuildingType.BUILD_SHRINE, Race.NECR, new Cost { Gold = 4000, Wood = 10, Crystal = 10 }),

        new(BuildingType.DWELLING_MONSTER1, Race.KNGT, new Cost { Gold = 200 }),
        new(BuildingType.DWELLING_MONSTER2, Race.KNGT, new Cost { Gold = 1000 }),
        new(BuildingType.DWELLING_UPGRADE2, Race.KNGT, new Cost { Gold = 1500, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER3, Race.KNGT, new Cost { Gold = 1000, Ore = 5 }),
        new(BuildingType.DWELLING_UPGRADE3, Race.KNGT, new Cost { Gold = 1500, Ore = 5 }),
        new(BuildingType.DWELLING_MONSTER4, Race.KNGT, new Cost { Gold = 2000, Wood = 10, Ore = 10 }),
        new(BuildingType.DWELLING_UPGRADE4, Race.KNGT, new Cost { Gold = 2000, Wood = 5, Ore = 5 }),
        new(BuildingType.DWELLING_MONSTER5, Race.KNGT, new Cost { Gold = 3000, Wood = 20 }),
        new(BuildingType.DWELLING_UPGRADE5, Race.KNGT, new Cost { Gold = 3000, Wood = 10 }),
        new(BuildingType.DWELLING_MONSTER6, Race.KNGT, new Cost { Gold = 5000, Wood = 20, Crystal = 20 }),
        new(BuildingType.DWELLING_UPGRADE6, Race.KNGT, new Cost { Gold = 5000, Wood = 10, Crystal = 10 }),

        new(BuildingType.DWELLING_MONSTER1, Race.BARB, new Cost { Gold = 300 }),
        new(BuildingType.DWELLING_MONSTER2, Race.BARB, new Cost { Gold = 800, Wood = 5 }),
        new(BuildingType.DWELLING_UPGRADE2, Race.BARB, new Cost { Gold = 1200, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER3, Race.BARB, new Cost { Gold = 1000 }),
        new(BuildingType.DWELLING_MONSTER4, Race.BARB, new Cost { Gold = 2000, Wood = 10, Ore = 10 }),
        new(BuildingType.DWELLING_UPGRADE4, Race.BARB, new Cost { Gold = 3000, Wood = 5, Ore = 5 }),
        new(BuildingType.DWELLING_MONSTER5, Race.BARB, new Cost { Gold = 4000, Ore = 20 }),
        new(BuildingType.DWELLING_UPGRADE5, Race.BARB, new Cost { Gold = 2000, Ore = 10 }),
        new(BuildingType.DWELLING_MONSTER6, Race.BARB, new Cost { Gold = 6000, Ore = 20, Crystal = 20 }),

        new(BuildingType.DWELLING_MONSTER1, Race.SORC, new Cost { Gold = 500, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER2, Race.SORC, new Cost { Gold = 1000, Wood = 5 }),
        new(BuildingType.DWELLING_UPGRADE2, Race.SORC, new Cost { Gold = 1500, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER3, Race.SORC, new Cost { Gold = 1500 }),
        new(BuildingType.DWELLING_UPGRADE3, Race.SORC, new Cost { Gold = 1500, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER4, Race.SORC, new Cost { Gold = 2500, Ore = 10 }),
        new(BuildingType.DWELLING_UPGRADE4, Race.SORC, new Cost { Gold = 1500, Mercury = 5 }),
        new(BuildingType.DWELLING_MONSTER5, Race.SORC, new Cost { Gold = 3000, Wood = 10, Gems = 10 }),
        new(BuildingType.DWELLING_MONSTER6, Race.SORC, new Cost { Gold = 10000, Mercury = 20, Ore = 30 }),

        new(BuildingType.DWELLING_MONSTER1, Race.WRLK, new Cost { Gold = 500 }),
        new(BuildingType.DWELLING_MONSTER2, Race.WRLK, new Cost { Gold = 1000, Ore = 10 }),
        new(BuildingType.DWELLING_MONSTER3, Race.WRLK, new Cost { Gold = 2000 }),
        new(BuildingType.DWELLING_MONSTER4, Race.WRLK, new Cost { Gold = 3000, Gems = 10 }),
        new(BuildingType.DWELLING_UPGRADE4, Race.WRLK, new Cost { Gold = 2000, Gems = 5 }),
        new(BuildingType.DWELLING_MONSTER5, Race.WRLK, new Cost { Gold = 4000, Sulfur = 10 }),
        new(BuildingType.DWELLING_MONSTER6, Race.WRLK, new Cost { Gold = 15000, Ore = 30, Sulfur = 20 }),
        new(BuildingType.DWELLING_UPGRADE6, Race.WRLK, new Cost { Gold = 5000, Ore = 5, Sulfur = 10 }),
        new(BuildingType.DWELLING_UPGRADE7, Race.WRLK, new Cost { Gold = 5000, Ore = 5, Sulfur = 10 }),

        new(BuildingType.DWELLING_MONSTER1, Race.WZRD, new Cost { Gold = 400 }),
        new(BuildingType.DWELLING_MONSTER2, Race.WZRD, new Cost { Gold = 800 }),
        new(BuildingType.DWELLING_MONSTER3, Race.WZRD, new Cost { Gold = 1500, Wood = 5, Ore = 5 }),
        new(BuildingType.DWELLING_UPGRADE3, Race.WZRD, new Cost { Gold = 1500, Mercury = 5 }),
        new(BuildingType.DWELLING_MONSTER4, Race.WZRD, new Cost { Gold = 3000, Wood = 5 }),
        new(BuildingType.DWELLING_MONSTER5, Race.WZRD, new Cost { Gold = 3500, Wood = 5, Mercury = 5, Ore = 5, Sulfur = 5, Crystal = 5, Gems = 5 }),
        new(BuildingType.DWELLING_UPGRADE5, Race.WZRD, new Cost { Gold = 4000, Wood = 5, Ore = 5 }),
        new(BuildingType.DWELLING_MONSTER6, Race.WZRD, new Cost { Gold = 12500, Wood = 5, Ore = 5, Gems = 20 }),
        new(BuildingType.DWELLING_UPGRADE6, Race.WZRD, new Cost { Gold = 12500, Wood = 5, Ore = 5, Gems = 20 }),

        new(BuildingType.DWELLING_MONSTER1, Race.NECR, new Cost { Gold = 400 }),
        new(BuildingType.DWELLING_MONSTER2, Race.NECR, new Cost { Gold = 1000 }),
        new(BuildingType.DWELLING_UPGRADE2, Race.NECR, new Cost { Gold = 1000 }),
        new(BuildingType.DWELLING_MONSTER3, Race.NECR, new Cost { Gold = 1500, Ore = 10 }),
        new(BuildingType.DWELLING_UPGRADE3, Race.NECR, new Cost { Gold = 1500, Ore = 5 }),
        new(BuildingType.DWELLING_MONSTER4, Race.NECR, new Cost { Gold = 3000, Wood = 10 }),
        new(BuildingType.DWELLING_UPGRADE4, Race.NECR, new Cost { Gold = 4000, Wood = 5, Crystal = 10, Gems = 10 }),
        new(BuildingType.DWELLING_MONSTER5, Race.NECR, new Cost { Gold = 4000, Wood = 10, Sulfur = 10 }),
        new(BuildingType.DWELLING_UPGRADE5, Race.NECR, new Cost { Gold = 3000, Ore = 5, Crystal = 5 }),
        new(BuildingType.DWELLING_MONSTER6, Race.NECR, new Cost { Gold = 10000, Wood = 10, Mercury = 5, Ore = 10, Sulfur = 5, Crystal = 5, Gems = 5 }),
    ];

    /// <summary><c>BuildingInfo::GetCost( const uint32_t buildingType, const int race )</c> (buildinginfo.cpp:203-212).</summary>
    public static Funds GetCost(uint buildingType, int race)
    {
        foreach (BuildingStats info in BuildingStatsTable)
        {
            if (buildingType == info.Type && (info.AllowedRaces & race) != 0)
            {
                return new Funds(info.Cost);
            }
        }

        return new Funds();
    }
}

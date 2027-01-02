using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>ProfitConditions</c> (fheroes2 <c>src/fheroes2/kingdom/profit.h:32-46</c>, <c>profit.cpp:30-122</c>):
/// the daily income of buildings / mines / artifacts. The building and artifact parts are
/// ported with M5; <see cref="FromMine"/> is used by <c>restoreAbandonedMine</c> and
/// <c>setInitialObjectInfo</c> (maps_tiles_helper.cpp:1858-1982, 1508-1556).
/// </summary>
public static class ProfitConditions
{
    /// <summary><c>ProfitConditions::FromBuilding( uint32_t building, int race )</c> (profit.cpp:42-60).</summary>
    public static Funds FromBuilding(uint building, int race)
    {
        switch (building)
        {
            case BuildingType.BUILD_CASTLE:
                return new Funds { Gold = 1000 };
            case BuildingType.BUILD_TENT:
            case BuildingType.BUILD_STATUE:
                return new Funds { Gold = 250 };
            case BuildingType.BUILD_SPEC:
                if (race == Race.WRLK)
                {
                    return new Funds { Gold = 500 };
                }

                break;
            default:
                break;
        }

        return new Funds();
    }

    /// <summary><c>ProfitConditions::FromArtifact( int artifact )</c> (profit.cpp:62-96): daily income and gold penalty of an artifact.</summary>
    public static Funds FromArtifact(int artifact)
    {
        ArtifactData data = ArtifactInfo.GetArtifactData(artifact);
        Funds cost = new();

        foreach (ArtifactBonus bonus in data.Bonuses)
        {
            switch (bonus.Type)
            {
                case ArtifactBonusType.GOLD_INCOME:
                    cost.Gold += bonus.Value;
                    break;
                case ArtifactBonusType.WOOD_INCOME:
                    cost.Wood += bonus.Value;
                    break;
                case ArtifactBonusType.ORE_INCOME:
                    cost.Ore += bonus.Value;
                    break;
                case ArtifactBonusType.MERCURY_INCOME:
                    cost.Mercury += bonus.Value;
                    break;
                case ArtifactBonusType.GEMS_INCOME:
                    cost.Gems += bonus.Value;
                    break;
                case ArtifactBonusType.SULFUR_INCOME:
                    cost.Sulfur += bonus.Value;
                    break;
                case ArtifactBonusType.CRYSTAL_INCOME:
                    cost.Crystal += bonus.Value;
                    break;
                default:
                    break;
            }
        }

        foreach (ArtifactCurse curse in data.Curses)
        {
            switch (curse.Type)
            {
                case ArtifactCurseType.GOLD_PENALTY:
                    cost.Gold -= curse.Value;
                    break;
                default:
                    break;
            }
        }

        return cost;
    }

    /// <summary><c>ProfitConditions::FromMine</c> (profit.cpp:98-122).</summary>
    public static Funds FromMine(int type)
    {
        switch (type)
        {
            // profit.cpp:101-114: Cost{ gold, wood, mercury, ore, sulfur, crystal, gems }.
            case Resource.ORE:
                return new Funds { Ore = 2 };
            case Resource.WOOD:
                return new Funds { Wood = 2 };
            case Resource.MERCURY:
                return new Funds { Mercury = 1 };
            case Resource.SULFUR:
                return new Funds { Sulfur = 1 };
            case Resource.CRYSTAL:
                return new Funds { Crystal = 1 };
            case Resource.GEMS:
                return new Funds { Gems = 1 };
            case Resource.GOLD:
                return new Funds { Gold = 1000 };
            default:
                System.Diagnostics.Debug.Assert(false);
                return new Funds();
        }
    }
}

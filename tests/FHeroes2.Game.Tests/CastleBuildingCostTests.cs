using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M6.1a tests for <c>BuildingType</c> / <c>BuildingInfo::GetCost</c> (castle.h:65-113,
/// buildinginfo.cpp:84-212), <c>ProfitConditions::FromBuilding</c> (profit.cpp:42-60) and
/// <c>PaymentConditions::BuyBuilding</c> (payment.cpp:29-32).
/// </summary>
public sealed class CastleBuildingCostTests
{
    [Fact]
    public void BuildingTypeConstants_MatchCastleH()
    {
        Assert.Equal(0x00000000u, BuildingType.BUILD_NOTHING);
        Assert.Equal(0x00000001u, BuildingType.BUILD_THIEVESGUILD);
        Assert.Equal(0x00000002u, BuildingType.BUILD_TAVERN);
        Assert.Equal(0x00000004u, BuildingType.BUILD_SHIPYARD);
        Assert.Equal(0x00000008u, BuildingType.BUILD_WELL);
        Assert.Equal(0x00000010u, BuildingType.BUILD_STATUE);
        Assert.Equal(0x00000020u, BuildingType.BUILD_LEFTTURRET);
        Assert.Equal(0x00000040u, BuildingType.BUILD_RIGHTTURRET);
        Assert.Equal(0x00000080u, BuildingType.BUILD_MARKETPLACE);
        Assert.Equal(0x00000100u, BuildingType.BUILD_WEL2);
        Assert.Equal(0x00000200u, BuildingType.BUILD_MOAT);
        Assert.Equal(0x00000400u, BuildingType.BUILD_SPEC);
        Assert.Equal(0x00000800u, BuildingType.BUILD_CASTLE);
        Assert.Equal(0x00001000u, BuildingType.BUILD_CAPTAIN);
        Assert.Equal(0x00002000u, BuildingType.BUILD_SHRINE);
        Assert.Equal(0x00004000u, BuildingType.BUILD_MAGEGUILD1);
        Assert.Equal(0x00008000u, BuildingType.BUILD_MAGEGUILD2);
        Assert.Equal(0x00010000u, BuildingType.BUILD_MAGEGUILD3);
        Assert.Equal(0x00020000u, BuildingType.BUILD_MAGEGUILD4);
        Assert.Equal(0x00040000u, BuildingType.BUILD_MAGEGUILD5);
        Assert.Equal(0x0007C000u, BuildingType.BUILD_MAGEGUILD);
        Assert.Equal(0x00080000u, BuildingType.BUILD_TENT);
        Assert.Equal(0x00100000u, BuildingType.DWELLING_MONSTER1);
        Assert.Equal(0x02000000u, BuildingType.DWELLING_MONSTER6);
        Assert.Equal(0x03F00000u, BuildingType.DWELLING_MONSTERS);
        Assert.Equal(0x04000000u, BuildingType.DWELLING_UPGRADE2);
        Assert.Equal(0x80000000u, BuildingType.DWELLING_UPGRADE7);
        Assert.Equal(0xFC000000u, BuildingType.DWELLING_UPGRADES);

        Assert.Equal(0, (int)BuildingStatus.UNKNOWN_COND);
        Assert.Equal(1, (int)BuildingStatus.ALLOW_BUILD);
        Assert.Equal(9, (int)BuildingStatus.LACK_RESOURCES);
    }

    [Fact]
    public void GenericBuildingCosts_MatchBuildingInfoTable()
    {
        Assert.Equal(new Funds { Gold = 750, Wood = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_THIEVESGUILD, Race.KNGT));
        Assert.Equal(new Funds { Gold = 500, Wood = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_TAVERN, Race.NECR));
        Assert.Equal(new Funds { Gold = 2000, Wood = 20 }, BuildingInfo.GetCost(BuildingType.BUILD_SHIPYARD, Race.WZRD));
        Assert.Equal(new Funds { Gold = 500 }, BuildingInfo.GetCost(BuildingType.BUILD_WELL, Race.BARB));
        Assert.Equal(new Funds { Gold = 1250, Ore = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_STATUE, Race.SORC));
        Assert.Equal(new Funds { Gold = 1500, Ore = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_LEFTTURRET, Race.WRLK));
        Assert.Equal(new Funds { Gold = 1500, Ore = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_RIGHTTURRET, Race.WRLK));
        Assert.Equal(new Funds { Gold = 500, Wood = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_MARKETPLACE, Race.KNGT));
        Assert.Equal(new Funds { Gold = 750 }, BuildingInfo.GetCost(BuildingType.BUILD_MOAT, Race.KNGT));
        Assert.Equal(new Funds { Gold = 5000, Wood = 20, Ore = 20 }, BuildingInfo.GetCost(BuildingType.BUILD_CASTLE, Race.KNGT));
        Assert.Equal(new Funds { Gold = 500 }, BuildingInfo.GetCost(BuildingType.BUILD_CAPTAIN, Race.KNGT));

        Assert.Equal(new Funds { Gold = 2000, Wood = 5, Ore = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD1, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000, Wood = 5, Mercury = 4, Ore = 5, Sulfur = 4, Crystal = 4, Gems = 4 }, BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD2, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000, Wood = 5, Mercury = 6, Ore = 5, Sulfur = 6, Crystal = 6, Gems = 6 }, BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD3, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000, Wood = 5, Mercury = 8, Ore = 5, Sulfur = 8, Crystal = 8, Gems = 8 }, BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD4, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000, Wood = 5, Mercury = 10, Ore = 5, Sulfur = 10, Crystal = 10, Gems = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD5, Race.KNGT));

        // Race-specific generic buildings.
        foreach (int race in new[] { Race.KNGT, Race.BARB, Race.SORC, Race.WRLK, Race.WZRD, Race.NECR })
        {
            Assert.Equal(new Funds { Gold = 1000 }, BuildingInfo.GetCost(BuildingType.BUILD_WEL2, race));
        }

        Assert.Equal(new Funds { Gold = 1500, Wood = 5, Ore = 15 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.KNGT));
        Assert.Equal(new Funds { Gold = 2000, Wood = 10, Ore = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.BARB));
        Assert.Equal(new Funds { Gold = 1500, Crystal = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.SORC));
        Assert.Equal(new Funds { Gold = 3000, Wood = 5, Ore = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.WRLK));
        Assert.Equal(new Funds { Gold = 1500, Wood = 5, Mercury = 5, Ore = 5, Sulfur = 5, Crystal = 5, Gems = 5 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.WZRD));
        Assert.Equal(new Funds { Gold = 1000, Mercury = 10, Sulfur = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.NECR));

        Assert.Equal(new Funds { Gold = 4000, Wood = 10, Crystal = 10 }, BuildingInfo.GetCost(BuildingType.BUILD_SHRINE, Race.NECR));
        // The Necromancy Shrine is Necromancer-only.
        Assert.Equal(new Funds(), BuildingInfo.GetCost(BuildingType.BUILD_SHRINE, Race.KNGT));
        // Unknown building or race combination.
        Assert.Equal(new Funds(), BuildingInfo.GetCost(BuildingType.BUILD_NOTHING, Race.KNGT));
        Assert.Equal(new Funds(), BuildingInfo.GetCost(BuildingType.BUILD_CASTLE, Race.NONE));
    }

    [Fact]
    public void DwellingCosts_MatchBuildingInfoTable()
    {
        // Knight dwellings.
        Assert.Equal(new Funds { Gold = 200 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER2, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1500, Wood = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE2, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1000, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER3, Race.KNGT));
        Assert.Equal(new Funds { Gold = 1500, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE3, Race.KNGT));
        Assert.Equal(new Funds { Gold = 2000, Wood = 10, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER4, Race.KNGT));
        Assert.Equal(new Funds { Gold = 2000, Wood = 5, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE4, Race.KNGT));
        Assert.Equal(new Funds { Gold = 3000, Wood = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.KNGT));
        Assert.Equal(new Funds { Gold = 3000, Wood = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE5, Race.KNGT));
        Assert.Equal(new Funds { Gold = 5000, Wood = 20, Crystal = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.KNGT));
        Assert.Equal(new Funds { Gold = 5000, Wood = 10, Crystal = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE6, Race.KNGT));

        // Barbarian dwellings (no upgrade3/6 entries).
        Assert.Equal(new Funds { Gold = 300 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.BARB));
        Assert.Equal(new Funds { Gold = 800, Wood = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER2, Race.BARB));
        Assert.Equal(new Funds { Gold = 1200, Wood = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE2, Race.BARB));
        Assert.Equal(new Funds { Gold = 1000 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER3, Race.BARB));
        Assert.Equal(new Funds { Gold = 2000, Wood = 10, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER4, Race.BARB));
        Assert.Equal(new Funds { Gold = 3000, Wood = 5, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE4, Race.BARB));
        Assert.Equal(new Funds { Gold = 4000, Ore = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.BARB));
        Assert.Equal(new Funds { Gold = 2000, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE5, Race.BARB));
        Assert.Equal(new Funds { Gold = 6000, Ore = 20, Crystal = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.BARB));

        // Sorceress dwellings.
        Assert.Equal(new Funds { Gold = 500, Wood = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.SORC));
        Assert.Equal(new Funds { Gold = 2500, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER4, Race.SORC));
        Assert.Equal(new Funds { Gold = 1500, Mercury = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE4, Race.SORC));
        Assert.Equal(new Funds { Gold = 3000, Wood = 10, Gems = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.SORC));
        Assert.Equal(new Funds { Gold = 10000, Mercury = 20, Ore = 30 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.SORC));

        // Warlock dwellings (includes upgrade7 Black Dragons).
        Assert.Equal(new Funds { Gold = 500 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.WRLK));
        Assert.Equal(new Funds { Gold = 1000, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER2, Race.WRLK));
        Assert.Equal(new Funds { Gold = 3000, Gems = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER4, Race.WRLK));
        Assert.Equal(new Funds { Gold = 2000, Gems = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE4, Race.WRLK));
        Assert.Equal(new Funds { Gold = 4000, Sulfur = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.WRLK));
        Assert.Equal(new Funds { Gold = 15000, Ore = 30, Sulfur = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.WRLK));
        Assert.Equal(new Funds { Gold = 5000, Ore = 5, Sulfur = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE6, Race.WRLK));
        Assert.Equal(new Funds { Gold = 5000, Ore = 5, Sulfur = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE7, Race.WRLK));

        // Wizard dwellings.
        Assert.Equal(new Funds { Gold = 400 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.WZRD));
        Assert.Equal(new Funds { Gold = 1500, Wood = 5, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER3, Race.WZRD));
        Assert.Equal(new Funds { Gold = 1500, Mercury = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE3, Race.WZRD));
        Assert.Equal(new Funds { Gold = 3500, Wood = 5, Mercury = 5, Ore = 5, Sulfur = 5, Crystal = 5, Gems = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.WZRD));
        Assert.Equal(new Funds { Gold = 4000, Wood = 5, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE5, Race.WZRD));
        Assert.Equal(new Funds { Gold = 12500, Wood = 5, Ore = 5, Gems = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.WZRD));
        Assert.Equal(new Funds { Gold = 12500, Wood = 5, Ore = 5, Gems = 20 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE6, Race.WZRD));

        // Necromancer dwellings.
        Assert.Equal(new Funds { Gold = 400 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER1, Race.NECR));
        Assert.Equal(new Funds { Gold = 1000 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE2, Race.NECR));
        Assert.Equal(new Funds { Gold = 1500, Ore = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER3, Race.NECR));
        Assert.Equal(new Funds { Gold = 1500, Ore = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE3, Race.NECR));
        Assert.Equal(new Funds { Gold = 3000, Wood = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER4, Race.NECR));
        Assert.Equal(new Funds { Gold = 4000, Wood = 5, Crystal = 10, Gems = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE4, Race.NECR));
        Assert.Equal(new Funds { Gold = 4000, Wood = 10, Sulfur = 10 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER5, Race.NECR));
        Assert.Equal(new Funds { Gold = 3000, Ore = 5, Crystal = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE5, Race.NECR));
        Assert.Equal(new Funds { Gold = 10000, Wood = 10, Mercury = 5, Ore = 10, Sulfur = 5, Crystal = 5, Gems = 5 }, BuildingInfo.GetCost(BuildingType.DWELLING_MONSTER6, Race.NECR));

        // Building without a matching race entry.
        Assert.Equal(new Funds(), BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE3, Race.BARB));
        Assert.Equal(new Funds(), BuildingInfo.GetCost(BuildingType.DWELLING_UPGRADE7, Race.NECR));
    }

    [Fact]
    public void ProfitAndPaymentBuildingFunctions_UseTheCostTable()
    {
        Assert.Equal(new Funds { Gold = 1000 }, ProfitConditions.FromBuilding(BuildingType.BUILD_CASTLE, Race.KNGT));
        Assert.Equal(new Funds { Gold = 250 }, ProfitConditions.FromBuilding(BuildingType.BUILD_TENT, Race.KNGT));
        Assert.Equal(new Funds { Gold = 250 }, ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, Race.NECR));
        Assert.Equal(new Funds { Gold = 500 }, ProfitConditions.FromBuilding(BuildingType.BUILD_SPEC, Race.WRLK));
        Assert.Equal(new Funds(), ProfitConditions.FromBuilding(BuildingType.BUILD_SPEC, Race.KNGT));
        Assert.Equal(new Funds(), ProfitConditions.FromBuilding(BuildingType.BUILD_MAGEGUILD1, Race.KNGT));

        Assert.Equal(BuildingInfo.GetCost(BuildingType.BUILD_SPEC, Race.WRLK), PaymentConditions.BuyBuilding(Race.WRLK, BuildingType.BUILD_SPEC));
        Assert.Equal(BuildingInfo.GetCost(BuildingType.BUILD_MAGEGUILD5, Race.SORC), PaymentConditions.BuyBuilding(Race.SORC, BuildingType.BUILD_MAGEGUILD5));
        Assert.Equal(new Funds { Gold = 5000, Wood = 20, Ore = 20 }, PaymentConditions.BuyBuilding(Race.KNGT, BuildingType.BUILD_CASTLE));
        Assert.Equal(new Funds(), PaymentConditions.BuyBuilding(Race.KNGT, BuildingType.BUILD_SHRINE));
    }
}

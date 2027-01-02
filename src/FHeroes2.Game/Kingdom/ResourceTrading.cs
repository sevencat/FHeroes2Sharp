namespace FHeroes2.Game;

/// <summary>
/// <c>fheroes2::getTradeCost</c> (fheroes2 <c>src/fheroes2/kingdom/resource_trading.cpp:24-142</c>):
/// the marketplace exchange rate tables.
/// </summary>
public static class ResourceTrading
{
    private const int MaxMarketplaces = 9;

    // resource_trading.cpp:51-57.
    private static readonly uint[] ResourceToResource = [10, 7, 5, 4, 4, 3, 3, 3, 2];
    private static readonly uint[] CommonToRare = [20, 14, 10, 8, 7, 6, 5, 5, 4];
    private static readonly uint[] RareToCommon = [5, 4, 3, 2, 2, 2, 2, 2, 1];
    private static readonly uint[] CommonToGold = [25, 37, 50, 62, 74, 87, 100, 112, 124];
    private static readonly uint[] RareToGold = [50, 74, 100, 124, 149, 175, 200, 224, 249];
    private static readonly uint[] GoldToCommon = [2500, 1667, 1250, 1000, 834, 715, 625, 556, 500];
    private static readonly uint[] GoldToRare = [5000, 3334, 2500, 2000, 1667, 1429, 1250, 1112, 1000];

    /// <summary><c>fheroes2::getTradeCost( marketplaceCount, resourceFrom, resourceTo )</c> (resource_trading.cpp:61-141).</summary>
    public static uint GetTradeCost(uint marketplaceCount, int resourceFrom, int resourceTo)
    {
        if (marketplaceCount == 0)
        {
            return 0;
        }

        if (resourceFrom == resourceTo || resourceFrom == Resource.UNKNOWN || resourceTo == Resource.UNKNOWN)
        {
            // The resource is not selected (Resource::UNKNOWN) or resources are the same.
            return 0;
        }

        if (marketplaceCount > MaxMarketplaces)
        {
            marketplaceCount = MaxMarketplaces;
        }

        --marketplaceCount;

        switch (resourceFrom)
        {
            case Resource.GOLD:
                return resourceTo switch
                {
                    Resource.WOOD or Resource.ORE => GoldToCommon[marketplaceCount],
                    Resource.MERCURY or Resource.SULFUR or Resource.CRYSTAL or Resource.GEMS => GoldToRare[marketplaceCount],
                    _ => 0,
                };

            case Resource.WOOD:
            case Resource.ORE:
                return resourceTo switch
                {
                    Resource.WOOD or Resource.ORE => ResourceToResource[marketplaceCount],
                    Resource.GOLD => CommonToGold[marketplaceCount],
                    Resource.MERCURY or Resource.SULFUR or Resource.CRYSTAL or Resource.GEMS => CommonToRare[marketplaceCount],
                    _ => 0,
                };

            case Resource.MERCURY:
            case Resource.SULFUR:
            case Resource.CRYSTAL:
            case Resource.GEMS:
                return resourceTo switch
                {
                    Resource.WOOD or Resource.ORE => RareToCommon[marketplaceCount],
                    Resource.GOLD => RareToGold[marketplaceCount],
                    Resource.MERCURY or Resource.SULFUR or Resource.CRYSTAL or Resource.GEMS => ResourceToResource[marketplaceCount],
                    _ => 0,
                };

            default:
                return 0;
        }
    }
}

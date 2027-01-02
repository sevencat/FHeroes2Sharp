namespace FHeroes2.Game;

/// <summary>
/// <c>ProfitConditions</c> (fheroes2 <c>src/fheroes2/kingdom/profit.h:32-46</c>, <c>profit.cpp:30-122</c>):
/// the daily income of buildings / mines / artifacts. The building and artifact parts are
/// ported with M5; <see cref="FromMine"/> is used by <c>restoreAbandonedMine</c> and
/// <c>setInitialObjectInfo</c> (maps_tiles_helper.cpp:1858-1982, 1508-1556).
/// </summary>
public static class ProfitConditions
{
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

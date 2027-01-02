namespace FHeroes2.Game;

/// <summary>
/// <c>PaymentConditions</c> (fheroes2 <c>src/fheroes2/kingdom/payment.h:28-39</c>,
/// <c>payment.cpp:27-55</c>): the fixed gold / resource costs of common actions.
/// </summary>
public static class PaymentConditions
{
    /// <summary><c>PaymentConditions::BuyBuilding( int race, uint32_t build )</c> (payment.cpp:29-32).</summary>
    public static Funds BuyBuilding(int race, uint build) => BuildingInfo.GetCost(build, race);

    /// <summary><c>PaymentConditions::BuyBoat()</c> (payment.cpp:34-37): Cost{ 1000, 10, ... } (1000 gold, 10 wood).</summary>
    public static Funds BuyBoat() => new() { Gold = 1000, Wood = 10 };

    /// <summary><c>PaymentConditions::BuySpellBook()</c> (payment.cpp:39-42): Cost{ 500, ... }.</summary>
    public static Funds BuySpellBook() => new() { Gold = 500 };

    /// <summary><c>PaymentConditions::RecruitHero()</c> (payment.cpp:44-47): Cost{ 2500, ... }.</summary>
    public static Funds RecruitHero() => new() { Gold = 2500 };

    /// <summary><c>PaymentConditions::ForAlchemist()</c> (payment.cpp:49-52): Cost{ 750, ... }.</summary>
    public static Funds ForAlchemist() => new() { Gold = 750 };

    /// <summary><c>PaymentConditions::getMagellansMapsPurchasePrice()</c> (payment.cpp:54-57): Cost{ 1000, ... }.</summary>
    public static Funds GetMagellansMapsPurchasePrice() => new() { Gold = 1000 };
}

using FHeroes2.Assets.Localization;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1f1 tests for the Kingdom helper modules: experience.cpp, luck.cpp, morale.cpp,
/// speed.cpp, race.cpp (remaining functions), resource_trading.cpp, week.cpp, profit.cpp
/// (FromArtifact) and payment.cpp.
/// </summary>
public sealed class KingdomHelpersTests
{
    private static readonly GameText Text = new();

    [Fact]
    public void ExperienceAndRaceHelpers_MatchTheReference()
    {
        Assert.Equal("Experience", Experience.GetName(Text));
        Assert.Contains("Experience allows your heroes to gain levels", Experience.GetDescription(Text));

        Assert.True(Race.IsEvilRace(Race.BARB));
        Assert.True(Race.IsEvilRace(Race.WRLK));
        Assert.True(Race.IsEvilRace(Race.NECR));
        Assert.False(Race.IsEvilRace(Race.KNGT));
        Assert.False(Race.IsEvilRace(Race.SORC));
        Assert.False(Race.IsEvilRace(Race.WZRD));
        Assert.False(Race.IsEvilRace(Race.MULT));
        Assert.False(Race.IsEvilRace(Race.RAND));
        Assert.False(Race.IsEvilRace(Race.NONE));

        Assert.Equal(Race.BARB, Race.GetNextRace(Race.KNGT));
        Assert.Equal(Race.SORC, Race.GetNextRace(Race.BARB));
        Assert.Equal(Race.WRLK, Race.GetNextRace(Race.SORC));
        Assert.Equal(Race.WZRD, Race.GetNextRace(Race.WRLK));
        Assert.Equal(Race.NECR, Race.GetNextRace(Race.WZRD));
        Assert.Equal(Race.RAND, Race.GetNextRace(Race.NECR));
        Assert.Equal(Race.KNGT, Race.GetNextRace(Race.RAND));
        Assert.Equal(Race.NONE, Race.GetNextRace(Race.NONE));

        Assert.Equal(Race.RAND, Race.GetPreviousRace(Race.KNGT));
        Assert.Equal(Race.KNGT, Race.GetPreviousRace(Race.BARB));
        Assert.Equal(Race.BARB, Race.GetPreviousRace(Race.SORC));
        Assert.Equal(Race.SORC, Race.GetPreviousRace(Race.WRLK));
        Assert.Equal(Race.WRLK, Race.GetPreviousRace(Race.WZRD));
        Assert.Equal(Race.WZRD, Race.GetPreviousRace(Race.NECR));
        Assert.Equal(Race.NECR, Race.GetPreviousRace(Race.RAND));
        Assert.Equal(Race.NONE, Race.GetPreviousRace(Race.NONE));
    }

    [Fact]
    public void LuckStringsDescriptionsAndNormalize()
    {
        Assert.Equal("Cursed", Luck.String(Luck.CURSED, Text));
        Assert.Equal("Awful", Luck.String(Luck.AWFUL, Text));
        Assert.Equal("Bad", Luck.String(Luck.BAD, Text));
        Assert.Equal("Normal", Luck.String(Luck.NORMAL, Text));
        Assert.Equal("Good", Luck.String(Luck.GOOD, Text));
        Assert.Equal("Great", Luck.String(Luck.GREAT, Text));
        Assert.Equal("Irish", Luck.String(Luck.IRISH, Text));
        Assert.Equal("Unknown", Luck.String(Luck.UNKNOWN, Text));

        Assert.Contains("half damage", Luck.Description(Luck.CURSED, Text));
        Assert.Contains("Bad luck", Luck.Description(Luck.BAD, Text));
        Assert.Contains("never get lucky", Luck.Description(Luck.NORMAL, Text));
        Assert.Contains("double strength", Luck.Description(Luck.IRISH, Text));
        Assert.Equal("Unknown", Luck.Description(Luck.UNKNOWN, Text));

        Assert.Equal(Luck.CURSED, Luck.Normalize(-10));
        Assert.Equal(Luck.IRISH, Luck.Normalize(10));
        Assert.Equal(Luck.NORMAL, Luck.Normalize(0));
    }

    [Fact]
    public void MoraleStringsDescriptionsAndNormalize()
    {
        Assert.Equal("Treason", Morale.String(Morale.TREASON, Text));
        Assert.Equal("Awful", Morale.String(Morale.AWFUL, Text));
        Assert.Equal("Poor", Morale.String(Morale.POOR, Text));
        Assert.Equal("Normal", Morale.String(Morale.NORMAL, Text));
        Assert.Equal("Good", Morale.String(Morale.GOOD, Text));
        Assert.Equal("Great", Morale.String(Morale.GREAT, Text));
        Assert.Equal("Blood!", Morale.String(Morale.BLOOD, Text));
        Assert.Equal("Unknown", Morale.String(Morale.UNKNOWN, Text));

        Assert.Contains("freeze in combat", Morale.Description(Morale.TREASON, Text));
        Assert.Contains("never be blessed", Morale.Description(Morale.NORMAL, Text));
        Assert.Contains("extra attacks", Morale.Description(Morale.GOOD, Text));
        // Morale::BLOOD replaces the placeholder with "Blood" (morale.cpp:76-81).
        string blood = Morale.Description(Morale.BLOOD, Text);
        Assert.StartsWith("Blood morale", blood);
        Assert.Contains("extra attacks", blood);
        Assert.Equal("Unknown", Morale.Description(Morale.UNKNOWN, Text));

        Assert.Equal(Morale.TREASON, Morale.Normalize(-10));
        Assert.Equal(Morale.BLOOD, Morale.Normalize(10));
        Assert.Equal(Morale.NORMAL, Morale.Normalize(0));
    }

    [Fact]
    public void SpeedStringsAndSpellSpeedTables()
    {
        Assert.Equal("Standing", SpeedType.String(SpeedType.STANDING, Text));
        Assert.Equal("Very Slow", SpeedType.String(SpeedType.VERYSLOW, Text));
        Assert.Equal("Ultra Fast", SpeedType.String(SpeedType.ULTRAFAST, Text));
        Assert.Equal("Unknown", SpeedType.String(100, Text));

        // SLOW has no ExtraValue -> getSlowerSpeed table (speed.cpp:31-59).
        Assert.Equal(SpeedType.STANDING, SpeedType.GetSlowSpeedFromSpell(SpeedType.STANDING));
        Assert.Equal(SpeedType.CRAWLING, SpeedType.GetSlowSpeedFromSpell(SpeedType.CRAWLING));
        Assert.Equal(SpeedType.CRAWLING, SpeedType.GetSlowSpeedFromSpell(SpeedType.VERYSLOW));
        Assert.Equal(SpeedType.VERYSLOW, SpeedType.GetSlowSpeedFromSpell(SpeedType.SLOW));
        Assert.Equal(SpeedType.VERYSLOW, SpeedType.GetSlowSpeedFromSpell(SpeedType.AVERAGE));
        Assert.Equal(SpeedType.SLOW, SpeedType.GetSlowSpeedFromSpell(SpeedType.FAST));
        Assert.Equal(SpeedType.SLOW, SpeedType.GetSlowSpeedFromSpell(SpeedType.VERYFAST));
        Assert.Equal(SpeedType.AVERAGE, SpeedType.GetSlowSpeedFromSpell(SpeedType.ULTRAFAST));
        Assert.Equal(SpeedType.AVERAGE, SpeedType.GetSlowSpeedFromSpell(SpeedType.BLAZING));
        Assert.Equal(SpeedType.FAST, SpeedType.GetSlowSpeedFromSpell(SpeedType.INSTANT));

        // HASTE has ExtraValue 2 -> currentSpeed + 2 (speed.cpp:123-127).
        Assert.Equal(2u, Spell.ExtraValue(Spell.HASTE));
        Assert.Equal(SpeedType.STANDING + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.STANDING));
        Assert.Equal(SpeedType.CRAWLING + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.CRAWLING));
        Assert.Equal(SpeedType.VERYSLOW + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.VERYSLOW));
        Assert.Equal(SpeedType.SLOW + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.SLOW));
        Assert.Equal(SpeedType.AVERAGE + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.AVERAGE));
        Assert.Equal(SpeedType.FAST + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.FAST));
        Assert.Equal(SpeedType.VERYFAST + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.VERYFAST));
        Assert.Equal(SpeedType.ULTRAFAST + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.ULTRAFAST));
        Assert.Equal(SpeedType.BLAZING + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.BLAZING));
        Assert.Equal(SpeedType.INSTANT + 2, SpeedType.GetHasteSpeedFromSpell(SpeedType.INSTANT));
    }

    [Fact]
    public void TradeCostTables_MatchTheReference()
    {
        // Guards.
        Assert.Equal(0u, ResourceTrading.GetTradeCost(0, Resource.GOLD, Resource.WOOD));
        Assert.Equal(0u, ResourceTrading.GetTradeCost(1, Resource.GOLD, Resource.GOLD));
        Assert.Equal(0u, ResourceTrading.GetTradeCost(1, Resource.UNKNOWN, Resource.GOLD));
        Assert.Equal(0u, ResourceTrading.GetTradeCost(1, Resource.GOLD, Resource.UNKNOWN));
        Assert.Equal(0u, ResourceTrading.GetTradeCost(1, Race.ALL, Resource.GOLD));

        // gold -> common / rare (7 for 7 values).
        Assert.Equal(2500u, ResourceTrading.GetTradeCost(1, Resource.GOLD, Resource.WOOD));
        Assert.Equal(1667u, ResourceTrading.GetTradeCost(2, Resource.GOLD, Resource.ORE));
        Assert.Equal(500u, ResourceTrading.GetTradeCost(9, Resource.GOLD, Resource.WOOD));
        // More than 9 marketplaces is clamped to 9.
        Assert.Equal(500u, ResourceTrading.GetTradeCost(10, Resource.GOLD, Resource.ORE));
        Assert.Equal(5000u, ResourceTrading.GetTradeCost(1, Resource.GOLD, Resource.MERCURY));
        Assert.Equal(1000u, ResourceTrading.GetTradeCost(9, Resource.GOLD, Resource.GEMS));

        // common -> common / gold / rare.
        Assert.Equal(10u, ResourceTrading.GetTradeCost(1, Resource.WOOD, Resource.ORE));
        Assert.Equal(5u, ResourceTrading.GetTradeCost(3, Resource.ORE, Resource.WOOD));
        Assert.Equal(2u, ResourceTrading.GetTradeCost(9, Resource.WOOD, Resource.ORE));
        Assert.Equal(25u, ResourceTrading.GetTradeCost(1, Resource.WOOD, Resource.GOLD));
        Assert.Equal(62u, ResourceTrading.GetTradeCost(4, Resource.ORE, Resource.GOLD));
        Assert.Equal(124u, ResourceTrading.GetTradeCost(9, Resource.WOOD, Resource.GOLD));
        Assert.Equal(20u, ResourceTrading.GetTradeCost(1, Resource.WOOD, Resource.MERCURY));
        Assert.Equal(7u, ResourceTrading.GetTradeCost(5, Resource.ORE, Resource.SULFUR));
        Assert.Equal(4u, ResourceTrading.GetTradeCost(9, Resource.WOOD, Resource.CRYSTAL));

        // rare -> common / gold / rare.
        Assert.Equal(5u, ResourceTrading.GetTradeCost(1, Resource.MERCURY, Resource.WOOD));
        Assert.Equal(2u, ResourceTrading.GetTradeCost(5, Resource.SULFUR, Resource.ORE));
        Assert.Equal(1u, ResourceTrading.GetTradeCost(9, Resource.GEMS, Resource.WOOD));
        Assert.Equal(50u, ResourceTrading.GetTradeCost(1, Resource.MERCURY, Resource.GOLD));
        Assert.Equal(149u, ResourceTrading.GetTradeCost(5, Resource.CRYSTAL, Resource.GOLD));
        Assert.Equal(249u, ResourceTrading.GetTradeCost(9, Resource.SULFUR, Resource.GOLD));
        Assert.Equal(7u, ResourceTrading.GetTradeCost(2, Resource.MERCURY, Resource.SULFUR));
        Assert.Equal(2u, ResourceTrading.GetTradeCost(9, Resource.CRYSTAL, Resource.GEMS));
    }

    [Fact]
    public void WeekRandomWeek_MatchesReferenceSeeds()
    {
        // Snapshots computed from the reference PCG32 + hash-combine algorithm
        // (week.cpp:26-114, rand.h:260-265).
        Week week0 = Week.RandomWeek(false, 0);
        Assert.Equal(WeekName.RABBIT, week0.GetType());
        Assert.Equal(WeekName.RABBIT, week0.WeekType);
        Assert.Equal(Monster.Unknown, week0.GetMonster());

        Week week4 = Week.RandomWeek(false, 4);
        Assert.Equal(WeekName.DOG, week4.GetType());
        Assert.Equal(Monster.Unknown, week4.GetMonster());

        Week week7 = Week.RandomWeek(false, 7);
        Assert.Equal(WeekName.MONSTERS, week7.GetType());
        Assert.Equal(Monster.Ranger, week7.GetMonster());

        Week week9 = Week.RandomWeek(false, 9);
        Assert.Equal(WeekName.MONSTERS, week9.GetType());
        Assert.Equal(Monster.Boar, week9.GetMonster());

        Week week20 = Week.RandomWeek(false, 20);
        Assert.Equal(WeekName.MONSTERS, week20.GetType());
        Assert.Equal(Monster.BoneDragon, week20.GetMonster());

        // Monthly weeks use the month tables (week.cpp:54-114).
        Week month0 = Week.RandomWeek(true, 0);
        Assert.Equal(WeekName.MONSTERS, month0.GetType());
        Assert.Equal(Monster.Unicorn, month0.GetMonster());

        Week month4 = Week.RandomWeek(true, 4);
        Assert.Equal(WeekName.LOCUST, month4.GetType());
        Assert.Equal(Monster.Unknown, month4.GetMonster());

        Week month5 = Week.RandomWeek(true, 5);
        Assert.Equal(WeekName.PLAGUE, month5.GetType());
        Assert.Equal(Monster.Unknown, month5.GetMonster());

        Week month9 = Week.RandomWeek(true, 9);
        Assert.Equal(WeekName.MONSTERS, month9.GetType());
        Assert.Equal(Monster.Roc, month9.GetMonster());

        Week month42 = Week.RandomWeek(true, 42);
        Assert.Equal(WeekName.BUTTERFLY, month42.GetType());
        Assert.Equal(Monster.Unknown, month42.GetMonster());
    }

    [Fact]
    public void WeekNames_MatchTheReferenceText()
    {
        Assert.Equal("Unnamed", new Week().GetName(Text));
        Assert.Equal("Squirrel", new Week(WeekName.SQUIRREL).GetName(Text));
        Assert.Equal("Condor", new Week(WeekName.CONDOR).GetName(Text));
        Assert.Equal("Grasshopper", new Week(WeekName.GRASSHOPPER).GetName(Text));
        Assert.Equal("Unicorn", new Week(WeekName.MONSTERS, Monster.Unicorn).GetName(Text));
        Assert.Equal("PLAGUE", new Week(WeekName.PLAGUE).GetName(Text));
        Assert.Equal(new MonsterInstance(Monster.Unknown).GetName(Text), new Week(WeekName.MONSTERS, Monster.Unknown).GetName(Text));
    }

    [Fact]
    public void ProfitConditionsFromArtifact_AndPaymentConditions()
    {
        Assert.Equal(new Funds { Gold = 10000 }, ProfitConditions.FromArtifact(Artifact.GOLDEN_GOOSE));
        Assert.Equal(new Funds { Gold = 1000 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_SACK_GOLD));
        Assert.Equal(new Funds { Gold = -250 }, ProfitConditions.FromArtifact(Artifact.TAX_LIEN));
        Assert.Equal(new Funds { Sulfur = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_POUCH_SULFUR));
        Assert.Equal(new Funds { Mercury = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_VIAL_MERCURY));
        Assert.Equal(new Funds { Gems = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_POUCH_GEMS));
        Assert.Equal(new Funds { Wood = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_CORD_WOOD));
        Assert.Equal(new Funds { Ore = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_CART_ORE));
        Assert.Equal(new Funds { Crystal = 1 }, ProfitConditions.FromArtifact(Artifact.ENDLESS_POUCH_CRYSTAL));
        Assert.Equal(new Funds(), ProfitConditions.FromArtifact(Artifact.ULTIMATE_SWORD));
        Assert.Equal(new Funds(), ProfitConditions.FromArtifact(Artifact.UNKNOWN));

        Assert.Equal(new Funds { Gold = 1000, Wood = 10 }, PaymentConditions.BuyBoat());
        Assert.Equal(new Funds { Gold = 500 }, PaymentConditions.BuySpellBook());
        Assert.Equal(new Funds { Gold = 2500 }, PaymentConditions.RecruitHero());
        Assert.Equal(new Funds { Gold = 750 }, PaymentConditions.ForAlchemist());
        Assert.Equal(new Funds { Gold = 1000 }, PaymentConditions.GetMagellansMapsPurchasePrice());
    }
}

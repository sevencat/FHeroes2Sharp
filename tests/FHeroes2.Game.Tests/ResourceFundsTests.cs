namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1g1 tests for the <c>Funds</c> / <c>Cost</c> / <c>Resource</c> data helpers of
/// <c>resource.cpp:58-583</c>.
/// </summary>
public sealed class ResourceFundsTests
{
    [Fact]
    public void ConstructorsAndCostConversion_MatchResourceFieldOrder()
    {
        Funds ordered = new(1, 2, 3, 4, 5, 6, 7);
        Assert.Equal(1, ordered.Ore);
        Assert.Equal(2, ordered.Wood);
        Assert.Equal(3, ordered.Mercury);
        Assert.Equal(4, ordered.Sulfur);
        Assert.Equal(5, ordered.Crystal);
        Assert.Equal(6, ordered.Gems);
        Assert.Equal(7, ordered.Gold);

        Cost cost = new() { Gold = 600, Wood = 5, Mercury = 4, Ore = 3, Sulfur = 2, Crystal = 1, Gems = 8 };
        Funds fromCost = new(cost);
        Assert.Equal(3, fromCost.Ore);
        Assert.Equal(5, fromCost.Wood);
        Assert.Equal(4, fromCost.Mercury);
        Assert.Equal(2, fromCost.Sulfur);
        Assert.Equal(1, fromCost.Crystal);
        Assert.Equal(8, fromCost.Gems);
        Assert.Equal(600, fromCost.Gold);

        // Implicit conversion / assignment from Cost (resource.cpp:164-175).
        Funds assigned = cost;
        Assert.True(assigned == fromCost);

        Funds typed = new(Resource.GOLD, 250);
        Assert.Equal(250, typed.Gold);
        Assert.Equal(0, new Funds(Resource.UNKNOWN, 100).GetValidItems());
    }

    [Fact]
    public void ArithmeticOperators_AreComponentWise()
    {
        Funds a = new(1, 2, 3, 4, 5, 6, 7);
        Funds b = new(10, 20, 30, 40, 50, 60, 70);

        Funds sum = a + b;
        Assert.Equal(new Funds(11, 22, 33, 44, 55, 66, 77), sum);

        Funds diff = b - a;
        Assert.Equal(new Funds(9, 18, 27, 36, 45, 54, 63), diff);

        Funds scaled = a * 3u;
        Assert.Equal(new Funds(3, 6, 9, 12, 15, 18, 21), scaled);

        Funds divided = new Funds(10, 21, 30, 41, 50, 61, 70) / 10;
        Assert.Equal(new Funds(1, 2, 3, 4, 5, 6, 7), divided);

        // Division truncates towards zero for negatives, matching C++ integer division.
        Funds negative = new Funds(-11, 9, -1, 1, 0, 5, 3) / 2;
        Assert.Equal(new Funds(-5, 4, 0, 0, 0, 2, 1), negative);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = a / 0);
    }

    [Fact]
    public void ComparisonsAndMax_FollowTheReferenceSemantics()
    {
        Funds a = new(1, 2, 3, 4, 5, 6, 7);
        Funds same = new(1, 2, 3, 4, 5, 6, 7);
        Funds bigger = new(2, 2, 3, 4, 5, 6, 7);
        Funds mixed = new(2, 1, 3, 4, 5, 6, 7);

        Assert.True(a == same);
        Assert.False(a != same);
        Assert.True(a != bigger);
        Assert.True(a >= same);
        Assert.False(a >= bigger);
        // operator< is !operator>= (resource.h:106-109).
        Assert.False(a < same);
        Assert.True(a < bigger);
        Assert.True(bigger > a);
        Assert.True(a <= bigger);

        Assert.False(mixed >= a);
        Assert.False(a >= mixed);
        Assert.True(a < mixed);
        Assert.True(mixed < a);

        Assert.Equal(a.GetHashCode(), same.GetHashCode());
        Assert.True(a.Equals((object)same));

        Funds max = a.Max(mixed);
        Assert.Equal(new Funds(2, 2, 3, 4, 5, 6, 7), max);
    }

    [Fact]
    public void GetLowestQuotient_UsesGoldBaseAndSkipsZeroDivisors()
    {
        Funds funds = new(10, 20, 30, 40, 50, 60, 100);

        // Gold is the initial result, non-zero divisors can only lower it.
        Funds goldOnly = new(0, 0, 0, 0, 0, 0, 2);
        Assert.Equal(50, funds.GetLowestQuotient(goldOnly));

        // Zero gold divisor: result starts from the full gold amount, then other divisors apply.
        Funds noGold = new(0, 0, 0, 1, 0, 0, 0); // sulfur divisor = 1
        Assert.Equal(40, funds.GetLowestQuotient(noGold));

        // The lowest quotient comes from the divisor with the largest relative demand.
        Funds divisor = new(3, 10, 0, 0, 0, 0, 7);
        // gold: 100/7 = 14, wood: 20/10 = 2, ore: 10/3 = 3 -> 2.
        Assert.Equal(2, funds.GetLowestQuotient(divisor));

        // Every divisor component is 0 -> full gold amount.
        Assert.Equal(100, funds.GetLowestQuotient(new Funds()));
    }

    [Fact]
    public void CalculateEventResourceUpdate_ClampsNegativeResults()
    {
        Funds current = new(5, 10, 0, 3, 0, 0, 500);
        Funds evt = new(-2, 4, -1, 0, 2, 0, -1000);

        // current + evt trimmed = {3, 14, 0, 3, 2, 0, 0}; minus current.
        Funds update = Resource.CalculateEventResourceUpdate(current, evt);
        Assert.Equal(new Funds(-2, 4, 0, 0, 2, 0, -500), update);
    }

    [Fact]
    public void ValidItemsAndFirstResource_FollowWoodOreMercurySulfurCrystalGemsGoldOrder()
    {
        Funds funds = new(0, 0, 0, 0, 0, 0, 0);
        Assert.Equal(0, funds.GetValidItems());
        Assert.Equal(0u, funds.GetValidItemsCount());
        Assert.Equal((Resource.UNKNOWN, 0), funds.GetFirstValidResource());

        Funds onlyGems = new Funds(Resource.GEMS, 9);
        Assert.Equal(Resource.GEMS, onlyGems.GetValidItems());
        Assert.Equal(1u, onlyGems.GetValidItemsCount());
        Assert.Equal((Resource.GEMS, 9), onlyGems.GetFirstValidResource());

        Funds all = new(1, 2, 3, 4, 5, 6, 7);
        Assert.Equal(Resource.ALL, all.GetValidItems());
        Assert.Equal(7u, all.GetValidItemsCount());
        // getFirstValidResource checks wood first (resource.cpp:538-571).
        Assert.Equal((Resource.WOOD, all.Wood), all.GetFirstValidResource());
        Assert.Equal((Resource.ORE, all.Ore), new Funds(1, 0, 0, 0, 0, 0, 0).GetFirstValidResource());
        Assert.Equal((Resource.MERCURY, all.Mercury), new Funds(0, 0, 3, 0, 0, 0, 0).GetFirstValidResource());
        Assert.Equal((Resource.SULFUR, all.Sulfur), new Funds(0, 0, 0, 4, 0, 0, 0).GetFirstValidResource());
        Assert.Equal((Resource.CRYSTAL, all.Crystal), new Funds(0, 0, 0, 0, 5, 0, 0).GetFirstValidResource());
        Assert.Equal((Resource.GOLD, all.Gold), new Funds(0, 0, 0, 0, 0, 0, 7).GetFirstValidResource());

        // GetValidItems/GetValidItemsCount treat any non-zero value (including negatives) as valid,
        // while getFirstValidResource only accepts positive amounts (resource.cpp:476-571).
        Funds negative = new Funds(-1, -2, -3, -4, -5, -6, -7);
        Assert.Equal(Resource.ALL, negative.GetValidItems());
        Assert.Equal(7u, negative.GetValidItemsCount());
        Assert.Equal((Resource.UNKNOWN, 0), negative.GetFirstValidResource());
    }

    [Fact]
    public void ToStringAndForEach_MatchReferenceOutput()
    {
        Funds funds = new(1, 2, 3, 4, 5, 6, 7);
        const string expected = "ore: 1, wood: 2, mercury: 3, sulfur: 4, crystal: 5, gems: 6, gold: 7";
        Assert.Equal(expected, funds.String());
        Assert.Equal(expected, funds.ToString());

        List<int> visited = [];
        Resource.ForEach(Resource.WOOD | Resource.CRYSTAL | Resource.GOLD, visited.Add);
        Assert.Equal(new[] { Resource.WOOD, Resource.CRYSTAL, Resource.GOLD }, visited);

        visited.Clear();
        Resource.ForEach(0, visited.Add);
        Assert.Empty(visited);

        visited.Clear();
        Resource.ForEach(Resource.ALL, visited.Add);
        Assert.Equal(
            new[] { Resource.WOOD, Resource.MERCURY, Resource.ORE, Resource.SULFUR, Resource.CRYSTAL, Resource.GEMS, Resource.GOLD },
            visited);

        Assert.False(string.IsNullOrEmpty(Resource.GetDescription()));
    }
}

using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>Resource::</c> (fheroes2 <c>src/fheroes2/resource/resource.h:46-58</c>): the resource type
/// bit flags.
/// </summary>
public static class Resource
{
    public const int UNKNOWN = 0x00;
    public const int WOOD = 0x01;
    public const int MERCURY = 0x02;
    public const int ORE = 0x04;
    public const int SULFUR = 0x08;
    public const int CRYSTAL = 0x10;
    public const int GEMS = 0x20;
    public const int GOLD = 0x40;
    public const int ALL = WOOD | MERCURY | ORE | SULFUR | CRYSTAL | GEMS | GOLD;

    /// <summary><c>Resource::String( const int resourceType )</c> (resource.cpp:335-359).</summary>
    public static string String(int resourceType, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return resourceType switch
        {
            WOOD => text.GetText("Wood"),
            MERCURY => text.GetText("Mercury"),
            ORE => text.GetText("Ore"),
            SULFUR => text.GetText("Sulfur"),
            CRYSTAL => text.GetText("Crystal"),
            GEMS => text.GetText("Gems"),
            GOLD => text.GetText("Gold"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Resource::Rand( const bool includeGold )</c> (resource.cpp:90-114).</summary>
    public static int Rand(bool includeGold)
    {
        switch (Core.Random.Rand.Get(1u, includeGold ? 7u : 6u))
        {
            case 1:
                return WOOD;
            case 2:
                return MERCURY;
            case 3:
                return ORE;
            case 4:
                return SULFUR;
            case 5:
                return CRYSTAL;
            case 6:
                return GEMS;
            case 7:
                return GOLD;
            default:
                return UNKNOWN;
        }
    }

    /// <summary><c>Resource::getDescription()</c> (resource.cpp:359-364).</summary>
    public static string GetDescription(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText("There are seven resources in Heroes 2, used to build and improves castles, purchase troops and recruit heroes. Gold is the most common, required for virtually everything. Wood and ore are used for most buildings. Gems, Mercury, Sulfur and Crystal are rare magical resources used for the most powerful creatures and buildings.");
    }

    /// <summary>
    /// <c>Resource::CalculateEventResourceUpdate( const Funds & currentFunds, const Funds & eventFunds )</c>
    /// (resource.cpp:469-474).
    /// </summary>
    public static Funds CalculateEventResourceUpdate(Funds currentFunds, Funds eventFunds)
    {
        Funds funds = currentFunds + eventFunds;
        funds.Trim();
        return funds - currentFunds;
    }

    /// <summary>
    /// <c>Resource::forEach( const T resources, const F & fn )</c> (resource.h:172-212): iterates
    /// over the single-bit resource flags in ascending bit order.
    /// </summary>
    public static void ForEach(int resources, Action<int> fn)
    {
        foreach (int item in AllBits)
        {
            int resItem = resources & item;
            if (resItem == 0)
            {
                continue;
            }

            fn(resItem);
        }
    }

    private static readonly int[] AllBits = [WOOD, MERCURY, ORE, SULFUR, CRYSTAL, GEMS, GOLD];

    /// <summary><c>Resource::GetIndexSprite</c> (resource.cpp:366-389).</summary>
    public static byte GetIndexSprite(int resource) => resource switch
    {
        WOOD => 1,
        MERCURY => 3,
        ORE => 5,
        SULFUR => 7,
        CRYSTAL => 9,
        GEMS => 11,
        GOLD => 13,
        _ => 0,
    };

    /// <summary><c>Resource::FromIndexSprite</c> (resource.cpp:391-413).</summary>
    public static int FromIndexSprite(uint index) => index switch
    {
        1 => WOOD,
        3 => MERCURY,
        5 => ORE,
        7 => SULFUR,
        9 => CRYSTAL,
        11 => GEMS,
        13 => GOLD,
        _ => UNKNOWN,
    };

    /// <summary><c>Resource::getIconIcnIndex</c> (resource.cpp:415-441).</summary>
    public static uint GetIconIcnIndex(int resourceType) => resourceType switch
    {
        WOOD => 0,
        MERCURY => 1,
        ORE => 2,
        SULFUR => 3,
        CRYSTAL => 4,
        GEMS => 5,
        GOLD => 6,
        _ => 0,
    };

    /// <summary><c>Resource::getResourceTypeFromIconIndex</c> (resource.cpp:443-467).</summary>
    public static int GetResourceTypeFromIconIndex(uint index) => index switch
    {
        0 => WOOD,
        1 => MERCURY,
        2 => ORE,
        3 => SULFUR,
        4 => CRYSTAL,
        5 => GEMS,
        6 => GOLD,
        _ => UNKNOWN,
    };
}

/// <summary><c>struct Cost</c> (fheroes2 <c>src/fheroes2/resource/resource.h:37-46</c>).</summary>
public struct Cost
{
    public ushort Gold;
    public byte Wood;
    public byte Mercury;
    public byte Ore;
    public byte Sulfur;
    public byte Crystal;
    public byte Gems;
}

/// <summary>
/// <c>Funds</c> (fheroes2 <c>src/fheroes2/resource/resource.h:64-136</c>,
/// <c>resource.cpp</c>): the seven resource amounts of an event / reward.
/// </summary>
public struct Funds
{
    public int Wood;
    public int Mercury;
    public int Ore;
    public int Sulfur;
    public int Crystal;
    public int Gems;
    public int Gold;

    /// <summary>
    /// <c>Funds( const int32_t _ore, const int32_t _wood, const int32_t _mercury,
    /// const int32_t _sulfur, const int32_t _crystal, const int32_t _gems, const int32_t _gold )</c>
    /// (resource.h:68-78).
    /// </summary>
    public Funds(int ore, int wood, int mercury, int sulfur, int crystal, int gems, int gold)
    {
        Wood = wood;
        Mercury = mercury;
        Ore = ore;
        Sulfur = sulfur;
        Crystal = crystal;
        Gems = gems;
        Gold = gold;
    }

    /// <summary><c>explicit Funds( const Cost & cost )</c> (resource.h:82-92).</summary>
    public Funds(Cost cost)
    {
        Wood = cost.Wood;
        Mercury = cost.Mercury;
        Ore = cost.Ore;
        Sulfur = cost.Sulfur;
        Crystal = cost.Crystal;
        Gems = cost.Gems;
        Gold = cost.Gold;
    }

    /// <summary>C++ <c>Funds::operator=( const Cost & cost )</c> (resource.cpp:164-175).</summary>
    public static implicit operator Funds(Cost cost) => new(cost);

    /// <summary><c>Funds::Funds( const int type, const uint32_t count )</c> (resource.cpp:58-88).</summary>
    public Funds(int type, uint count)
    {
        Wood = Mercury = Ore = Sulfur = Crystal = Gems = Gold = 0;
        if (count == 0)
        {
            return;
        }

        switch (type)
        {
            case Resource.ORE:
                Ore = (int)count;
                break;
            case Resource.WOOD:
                Wood = (int)count;
                break;
            case Resource.MERCURY:
                Mercury = (int)count;
                break;
            case Resource.SULFUR:
                Sulfur = (int)count;
                break;
            case Resource.GEMS:
                Gems = (int)count;
                break;
            case Resource.CRYSTAL:
                Crystal = (int)count;
                break;
            case Resource.GOLD:
                Gold = (int)count;
                break;
        }
    }

    /// <summary><c>Funds::operator+( const Funds & )</c> (resource.cpp:177-194).</summary>
    public static Funds operator +(Funds a, Funds b) => new()
    {
        Wood = a.Wood + b.Wood,
        Mercury = a.Mercury + b.Mercury,
        Ore = a.Ore + b.Ore,
        Sulfur = a.Sulfur + b.Sulfur,
        Crystal = a.Crystal + b.Crystal,
        Gems = a.Gems + b.Gems,
        Gold = a.Gold + b.Gold,
    };

    // C++ Funds::operator+=( const Funds & ) (resource.cpp:192-203) is a compound assignment and
    // cannot be overloaded in C#; use `a = a + b`.

    /// <summary><c>Funds::operator-( const Funds & )</c> (resource.cpp:205-218).</summary>
    public static Funds operator -(Funds a, Funds b) => new()
    {
        Wood = a.Wood - b.Wood,
        Mercury = a.Mercury - b.Mercury,
        Ore = a.Ore - b.Ore,
        Sulfur = a.Sulfur - b.Sulfur,
        Crystal = a.Crystal - b.Crystal,
        Gems = a.Gems - b.Gems,
        Gold = a.Gold - b.Gold,
    };

    // C++ Funds::operator-=( const Funds & ) (resource.cpp:220-231): compound assignment, use `a = a - b`.

    /// <summary><c>Funds::operator*( uint32_t mul )</c> (resource.cpp:270-283).</summary>
    public static Funds operator *(Funds a, uint mul) => new()
    {
        Wood = a.Wood * (int)mul,
        Mercury = a.Mercury * (int)mul,
        Ore = a.Ore * (int)mul,
        Sulfur = a.Sulfur * (int)mul,
        Crystal = a.Crystal * (int)mul,
        Gems = a.Gems * (int)mul,
        Gold = a.Gold * (int)mul,
    };

    // C++ Funds::operator*=( uint32_t mul ) (resource.cpp:302-313): compound assignment, use `a = a * mul`.

    /// <summary><c>Funds::operator/( const int32_t div )</c> (resource.cpp:285-300).</summary>
    public static Funds operator /(Funds a, int div)
    {
        if (div <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(div));
        }

        return new()
        {
            Wood = a.Wood / div,
            Mercury = a.Mercury / div,
            Ore = a.Ore / div,
            Sulfur = a.Sulfur / div,
            Crystal = a.Crystal / div,
            Gems = a.Gems / div,
            Gold = a.Gold / div,
        };
    }

    /// <summary><c>Funds::max( const Funds & other )</c> (resource.cpp:233-246).</summary>
    public readonly Funds Max(Funds other) => new()
    {
        Wood = Math.Max(Wood, other.Wood),
        Mercury = Math.Max(Mercury, other.Mercury),
        Ore = Math.Max(Ore, other.Ore),
        Sulfur = Math.Max(Sulfur, other.Sulfur),
        Crystal = Math.Max(Crystal, other.Crystal),
        Gems = Math.Max(Gems, other.Gems),
        Gold = Math.Max(Gold, other.Gold),
    };

    /// <summary><c>Funds::getLowestQuotient( const Funds & divisor )</c> (resource.cpp:248-268).</summary>
    public readonly int GetLowestQuotient(Funds divisor)
    {
        int result = divisor.Gold != 0 ? Gold / divisor.Gold : Gold;

        void DivisionLambda(int left, int right)
        {
            if (right > 0)
            {
                int value = left / right;
                if (value < result)
                {
                    result = value;
                }
            }
        }

        DivisionLambda(Wood, divisor.Wood);
        DivisionLambda(Ore, divisor.Ore);
        DivisionLambda(Crystal, divisor.Crystal);
        DivisionLambda(Gems, divisor.Gems);
        DivisionLambda(Mercury, divisor.Mercury);
        DivisionLambda(Sulfur, divisor.Sulfur);

        return result;
    }

    /// <summary>
    /// <c>Funds::getFirstValidResource()</c> (resource.cpp:538-571): returns the first positive
    /// resource in wood, ore, mercury, sulfur, crystal, gems, gold order.
    /// </summary>
    public readonly (int Type, int Amount) GetFirstValidResource()
    {
        if (Wood > 0)
        {
            return (Resource.WOOD, Wood);
        }

        if (Ore > 0)
        {
            return (Resource.ORE, Ore);
        }

        if (Mercury > 0)
        {
            return (Resource.MERCURY, Mercury);
        }

        if (Sulfur > 0)
        {
            return (Resource.SULFUR, Sulfur);
        }

        if (Crystal > 0)
        {
            return (Resource.CRYSTAL, Crystal);
        }

        if (Gems > 0)
        {
            return (Resource.GEMS, Gems);
        }

        if (Gold > 0)
        {
            return (Resource.GOLD, Gold);
        }

        // Should not be reached for valid Funds (reference asserts).
        return (Resource.UNKNOWN, 0);
    }

    /// <summary><c>Funds::operator==( const Funds & other )</c> (resource.cpp:315-319).</summary>
    public static bool operator ==(Funds a, Funds b)
        => a.Wood == b.Wood && a.Mercury == b.Mercury && a.Ore == b.Ore && a.Sulfur == b.Sulfur
            && a.Crystal == b.Crystal && a.Gems == b.Gems && a.Gold == b.Gold;

    /// <summary><c>Funds::operator!=</c> (C++20 rewrite of operator==).</summary>
    public static bool operator !=(Funds a, Funds b) => !(a == b);

    /// <summary><c>Funds::operator>=( const Funds & other )</c> (resource.cpp:321-325).</summary>
    public static bool operator >=(Funds a, Funds b)
        => a.Wood >= b.Wood && a.Mercury >= b.Mercury && a.Ore >= b.Ore && a.Sulfur >= b.Sulfur
            && a.Crystal >= b.Crystal && a.Gems >= b.Gems && a.Gold >= b.Gold;

    /// <summary><c>Funds::operator&lt;( const Funds & other )</c> (resource.h:106-109).</summary>
    public static bool operator <(Funds a, Funds b) => !(a >= b);

    /// <summary><c>Funds::operator&gt;</c> (C++20 rewrite of operator&lt;).</summary>
    public static bool operator >(Funds a, Funds b) => b < a;

    /// <summary><c>Funds::operator&lt;=</c> (C++20 rewrite of operator&gt;=).</summary>
    public static bool operator <=(Funds a, Funds b) => b >= a;

    public readonly bool Equals(Funds other) => this == other;

    public override readonly bool Equals(object? obj) => obj is Funds other && this == other;

    public override readonly int GetHashCode() => HashCode.Combine(Wood, Mercury, Ore, Sulfur, Crystal, Gems, Gold);

    /// <summary><c>Funds::String()</c> (resource.cpp:327-333).</summary>
    public readonly string String()
        => $"ore: {Ore}, wood: {Wood}, mercury: {Mercury}, sulfur: {Sulfur}, crystal: {Crystal}, gems: {Gems}, gold: {Gold}";

    public override readonly string ToString() => String();

    /// <summary><c>Funds::Get( const int type )</c> (resource.cpp:141-162).</summary>
    public readonly int Get(int type) => type switch
    {
        Resource.ORE => Ore,
        Resource.WOOD => Wood,
        Resource.MERCURY => Mercury,
        Resource.SULFUR => Sulfur,
        Resource.GEMS => Gems,
        Resource.CRYSTAL => Crystal,
        Resource.GOLD => Gold,
        _ => 0,
    };

    /// <summary><c>Funds::GetValidItems</c> (resource.cpp:476-496).</summary>
    public readonly int GetValidItems()
    {
        int rs = 0;
        if (Wood != 0)
        {
            rs |= Resource.WOOD;
        }

        if (Ore != 0)
        {
            rs |= Resource.ORE;
        }

        if (Mercury != 0)
        {
            rs |= Resource.MERCURY;
        }

        if (Sulfur != 0)
        {
            rs |= Resource.SULFUR;
        }

        if (Crystal != 0)
        {
            rs |= Resource.CRYSTAL;
        }

        if (Gems != 0)
        {
            rs |= Resource.GEMS;
        }

        if (Gold != 0)
        {
            rs |= Resource.GOLD;
        }

        return rs;
    }

    /// <summary><c>Funds::GetValidItemsCount</c> (resource.cpp:498-518).</summary>
    public readonly uint GetValidItemsCount()
    {
        uint result = 0;

        if (Wood != 0)
        {
            ++result;
        }

        if (Ore != 0)
        {
            ++result;
        }

        if (Mercury != 0)
        {
            ++result;
        }

        if (Sulfur != 0)
        {
            ++result;
        }

        if (Crystal != 0)
        {
            ++result;
        }

        if (Gems != 0)
        {
            ++result;
        }

        if (Gold != 0)
        {
            ++result;
        }

        return result;
    }

    /// <summary><c>Funds::Reset</c> (resource.cpp:573-583).</summary>
    public void Reset() => Wood = Mercury = Ore = Sulfur = Crystal = Gems = Gold = 0;

    /// <summary><c>Funds::Trim</c> (resource.cpp:520-537): every negative amount becomes 0.</summary>
    public void Trim()
    {
        if (Wood < 0)
        {
            Wood = 0;
        }

        if (Mercury < 0)
        {
            Mercury = 0;
        }

        if (Ore < 0)
        {
            Ore = 0;
        }

        if (Sulfur < 0)
        {
            Sulfur = 0;
        }

        if (Crystal < 0)
        {
            Crystal = 0;
        }

        if (Gems < 0)
        {
            Gems = 0;
        }

        if (Gold < 0)
        {
            Gold = 0;
        }
    }
}

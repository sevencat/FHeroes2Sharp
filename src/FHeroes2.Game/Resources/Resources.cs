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

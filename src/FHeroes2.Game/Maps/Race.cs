using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Race::</c> (<c>src/fheroes2/kingdom/race.h:30-42</c>): the race bit flags. The values match
/// the map format.
/// </summary>
public static class Race
{
    public const int NONE = 0x00;
    public const int KNGT = 0x01;
    public const int BARB = 0x02;
    public const int SORC = 0x04;
    public const int WRLK = 0x08;
    public const int WZRD = 0x10;
    public const int NECR = 0x20;
    public const int MULT = 0x40;
    public const int RAND = 0x80;
    public const int ALL = KNGT | BARB | SORC | WRLK | WZRD | NECR;

    /// <summary><c>Race::String</c> (race.cpp:30-57): the translated race name.</summary>
    public static string String(int race, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return race switch
        {
            KNGT => text.GetText("Knight"),
            BARB => text.GetText("Barbarian"),
            SORC => text.GetText("Sorceress"),
            WRLK => text.GetText("Warlock"),
            WZRD => text.GetText("Wizard"),
            NECR => text.GetText("Necromancer"),
            MULT => text.GetText("Multi"),
            RAND => text.GetText("race|Random"),
            _ => text.GetText("race|Neutral"),
        };
    }

    /// <summary><c>Race::DoubleLinedString</c> (race.cpp:60-88): the race name for player counts &gt; 4.</summary>
    public static string DoubleLinedString(int race, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return race switch
        {
            KNGT => text.GetText("doubleLined|Knight"),
            BARB => text.GetText("doubleLined|Barbarian"),
            SORC => text.GetText("doubleLined|Sorceress"),
            WRLK => text.GetText("doubleLined|Warlock"),
            WZRD => text.GetText("doubleLined|Wizard"),
            NECR => text.GetText("doubleLined|Necro-\nmancer"),
            MULT => text.GetText("doubleLinedRace|Multi"),
            RAND => text.GetText("doubleLinedRace|Random"),
            _ => text.GetText("doubleLinedRace|Neutral"),
        };
    }

    /// <summary><c>Race::getRaceIcnIndex</c> (race.cpp:176-212): the NGEXTRA icon of a race.</summary>
    public static uint GetRaceIcnIndex(int race, bool isActivePlayer) => race switch
    {
        KNGT => isActivePlayer ? 51u : 70u,
        BARB => isActivePlayer ? 52u : 71u,
        SORC => isActivePlayer ? 53u : 72u,
        WRLK => isActivePlayer ? 54u : 73u,
        WZRD => isActivePlayer ? 55u : 74u,
        NECR => isActivePlayer ? 56u : 75u,
        MULT => isActivePlayer ? 57u : 76u,
        _ => 58u,
    };

    /// <summary><c>Race::isMagicalRace( race )</c> (race.cpp:110-124): Sorceress, Warlock, Wizard and Necromancer.</summary>
    public static bool IsMagicalRace(int race) => race switch
    {
        KNGT or BARB => false,
        SORC or WRLK or WZRD or NECR => true,
        _ => false,
    };

    /// <summary><c>Race::Rand()</c> (race.cpp:90-108): <c>Rand::Get( 1, 6 )</c> mapped to a race.</summary>
    public static int Rand(Core.Random.Pcg32? random = null)
    {
        random ??= new Core.Random.Pcg32();
        return random.NextInclusive(1, 6) switch
        {
            1 => KNGT,
            2 => BARB,
            3 => SORC,
            4 => WRLK,
            5 => WZRD,
            _ => NECR,
        };
    }

    /// <summary><c>Race::isEvilRace( const int race )</c> (race.cpp:126-148).</summary>
    public static bool IsEvilRace(int race) => race switch
    {
        BARB or WRLK or NECR => true,
        KNGT or SORC or WZRD or MULT or RAND => false,
        _ => false,
    };

    /// <summary><c>Race::getNextRace( const int race )</c> (race.cpp:214-240).</summary>
    public static int GetNextRace(int race) => race switch
    {
        KNGT => BARB,
        BARB => SORC,
        SORC => WRLK,
        WRLK => WZRD,
        WZRD => NECR,
        NECR => RAND,
        RAND => KNGT,
        _ => NONE,
    };

    /// <summary><c>Race::getPreviousRace( const int race )</c> (race.cpp:242-252).</summary>
    public static int GetPreviousRace(int race) => race switch
    {
        KNGT => RAND,
        BARB => KNGT,
        SORC => BARB,
        WRLK => SORC,
        WZRD => WRLK,
        NECR => WZRD,
        RAND => NECR,
        _ => NONE,
    };

    /// <summary><c>Race::IndexToRace( index )</c> (race.cpp:150-174).</summary>
    public static int IndexToRace(int index) => index switch
    {
        0 => KNGT,
        1 => BARB,
        2 => SORC,
        3 => WRLK,
        4 => WZRD,
        5 => NECR,
        6 => MULT,
        7 => RAND,
        _ => NONE,
    };
}

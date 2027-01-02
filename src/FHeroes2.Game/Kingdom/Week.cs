using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary><c>WeekName</c> (fheroes2 <c>src/fheroes2/kingdom/week.h:34-72</c>).</summary>
public enum WeekName : int
{
    UNNAMED = 0,

    // A regular week (Week Of ...)
    SQUIRREL,
    RABBIT,
    GOPHER,
    BADGER,
    RAT,
    EAGLE,
    WEASEL,
    RAVEN,
    MONGOOSE,
    DOG,
    AARDVARK,
    LIZARD,
    TORTOISE,
    HEDGEHOG,
    CONDOR,

    // A regular first week of the month (Month Of ...)
    ANT,
    GRASSHOPPER,
    DRAGONFLY,
    SPIDER,
    BUTTERFLY,
    BUMBLEBEE,
    LOCUST,
    EARTHWORM,
    HORNET,
    BEETLE,

    // The Week of a monster (the Month of a monster, if it's the first week of the month)
    MONSTERS,

    // The Month of the Plague
    PLAGUE,
}

/// <summary>
/// <c>Week</c> (fheroes2 <c>src/fheroes2/kingdom/week.h:74-94</c>, <c>week.cpp:26-206</c>).
/// </summary>
public readonly struct Week
{
    public Week(WeekName type = WeekName.UNNAMED, int monster = Monster.Unknown)
    {
        WeekType = type;
        MonsterType = monster;
    }

    public WeekName WeekType { get; }

    public int MonsterType { get; }

    /// <summary><c>Week::GetType()</c> (week.h:80-83); renamed because <see cref="object.GetType"/> exists.</summary>
    public new WeekName GetType() => WeekType;

    /// <summary><c>Week::GetMonster()</c> (week.h:85-88).</summary>
    public int GetMonster() => MonsterType;

    /// <summary><c>Week::GetName()</c> (week.cpp:116-189).</summary>
    public string GetName(GameText? text = null)
    {
        text ??= Settings.Get().Text;

        switch (WeekType)
        {
            case WeekName.UNNAMED:
                break;
            case WeekName.SQUIRREL:
                return text.GetText("week|Squirrel");
            case WeekName.RABBIT:
                return text.GetText("week|Rabbit");
            case WeekName.GOPHER:
                return text.GetText("week|Gopher");
            case WeekName.BADGER:
                return text.GetText("week|Badger");
            case WeekName.RAT:
                return text.GetText("week|Rat");
            case WeekName.EAGLE:
                return text.GetText("week|Eagle");
            case WeekName.WEASEL:
                return text.GetText("week|Weasel");
            case WeekName.RAVEN:
                return text.GetText("week|Raven");
            case WeekName.MONGOOSE:
                return text.GetText("week|Mongoose");
            case WeekName.DOG:
                return text.GetText("week|Dog");
            case WeekName.AARDVARK:
                return text.GetText("week|Aardvark");
            case WeekName.LIZARD:
                return text.GetText("week|Lizard");
            case WeekName.TORTOISE:
                return text.GetText("week|Tortoise");
            case WeekName.HEDGEHOG:
                return text.GetText("week|Hedgehog");
            case WeekName.CONDOR:
                return text.GetText("week|Condor");
            case WeekName.ANT:
                return text.GetText("week|Ant");
            case WeekName.GRASSHOPPER:
                return text.GetText("week|Grasshopper");
            case WeekName.DRAGONFLY:
                return text.GetText("week|Dragonfly");
            case WeekName.SPIDER:
                return text.GetText("week|Spider");
            case WeekName.BUTTERFLY:
                return text.GetText("week|Butterfly");
            case WeekName.BUMBLEBEE:
                return text.GetText("week|Bumblebee");
            case WeekName.LOCUST:
                return text.GetText("week|Locust");
            case WeekName.EARTHWORM:
                return text.GetText("week|Earthworm");
            case WeekName.HORNET:
                return text.GetText("week|Hornet");
            case WeekName.BEETLE:
                return text.GetText("week|Beetle");
            case WeekName.MONSTERS:
                return new MonsterInstance(MonsterType).GetName(text);
            case WeekName.PLAGUE:
                return text.GetText("week|PLAGUE");
            default:
                break;
        }

        return text.GetText("week|Unnamed");
    }

    /// <summary><c>Week::RandomWeek( const bool isNewMonth, const uint32_t weekSeed )</c> (week.cpp:191-205).</summary>
    public static Week RandomWeek(bool isNewMonth, uint weekSeed)
    {
        WeekName weekName = isNewMonth ? MonthRand(weekSeed) : WeekRand(weekSeed);

        if (weekName == WeekName.MONSTERS)
        {
            if (isNewMonth)
            {
                return new Week(weekName, RandomMonsterMonthOf(weekSeed));
            }

            return new Week(weekName, RandomMonsterWeekOf(weekSeed));
        }

        return new Week(weekName, Monster.Unknown);
    }

    // week.cpp:32-52 WeekRand().
    private static WeekName WeekRand(uint seed)
    {
        uint weekTypeSeed = seed;
        Core.Random.Rand.CombineSeedWithValueHash(ref weekTypeSeed, 367245); // Salt

        uint weekType = Core.Random.Rand.GetWithSeed(0, 3, weekTypeSeed);

        // A regular week, probability 75%
        if (weekType < 3)
        {
            uint weekSeed = seed;
            Core.Random.Rand.CombineSeedWithValueHash(ref weekSeed, 1946256); // Salt

            return (WeekName)Core.Random.Rand.GetWithSeed((uint)WeekName.SQUIRREL, (uint)WeekName.CONDOR, weekSeed);
        }

        // The Week of a monster, probability 25%
        return WeekName.MONSTERS;
    }

    // week.cpp:54-78 MonthRand().
    private static WeekName MonthRand(uint seed)
    {
        uint monthTypeSeed = seed;
        Core.Random.Rand.CombineSeedWithValueHash(ref monthTypeSeed, 9536582); // Salt

        uint monthType = Core.Random.Rand.GetWithSeed(0, 9, monthTypeSeed);

        // A regular month, probability 50%
        if (monthType < 5)
        {
            uint monthSeed = seed;
            Core.Random.Rand.CombineSeedWithValueHash(ref monthSeed, 5544783); // Salt

            return (WeekName)Core.Random.Rand.GetWithSeed((uint)WeekName.ANT, (uint)WeekName.BEETLE, monthSeed);
        }

        // The Month of a monster, probability 40%
        if (monthType < 9)
        {
            return WeekName.MONSTERS;
        }

        // The Month of the Plague, probability 10%
        return WeekName.PLAGUE;
    }

    // week.cpp:80-87 RandomMonsterWeekOf().
    private static int RandomMonsterWeekOf(uint seed)
    {
        uint monsterSeed = seed;
        Core.Random.Rand.CombineSeedWithValueHash(ref monsterSeed, 886473); // Salt

        return (int)Core.Random.Rand.GetWithSeed((uint)Monster.Peasant, (uint)Monster.BoneDragon, monsterSeed);
    }

    // week.cpp:89-114 RandomMonsterMonthOf().
    private static int RandomMonsterMonthOf(uint seed)
    {
        uint monsterSeed = seed;
        Core.Random.Rand.CombineSeedWithValueHash(ref monsterSeed, 1130906); // Salt

        return Core.Random.Rand.GetWithSeed(1, 12, monsterSeed) switch
        {
            1 => Monster.Peasant,
            2 => Monster.Wolf,
            3 => Monster.Ogre,
            4 => Monster.Troll,
            5 => Monster.Dwarf,
            6 => Monster.Druid,
            7 => Monster.Unicorn,
            8 => Monster.Centaur,
            9 => Monster.Gargoyle,
            10 => Monster.Roc,
            11 => Monster.Vampire,
            12 => Monster.Lich,
            _ => Monster.Unknown,
        };
    }
}

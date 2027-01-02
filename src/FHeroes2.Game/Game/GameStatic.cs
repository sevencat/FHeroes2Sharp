using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>GameStatic</c> (fheroes2 <c>src/fheroes2/game/game_static.cpp</c>): static gameplay tables.
/// Only the tables used by <c>maps_tiles_helper.cpp</c> are ported here; the rest comes with M5.
/// </summary>
public static class GameStatic
{
    /// <summary><c>GameStatic::FogDiscoveryType</c> (game_static.h:44-50).</summary>
    public enum FogDiscoveryType
    {
        CASTLE,
        HEROES,
        OBSERVATION_TOWER,
        MAGI_EYES,
    }

    /// <summary><c>GameStatic::getFogDiscoveryDistance( const FogDiscoveryType type )</c> (game_static.cpp:112-128).</summary>
    public static int GetFogDiscoveryDistance(FogDiscoveryType type) => type switch
    {
        FogDiscoveryType.CASTLE => 5,
        FogDiscoveryType.HEROES => 4,
        FogDiscoveryType.OBSERVATION_TOWER => 19,
        FogDiscoveryType.MAGI_EYES => 9,
        _ => 0,
    };

    /// <summary>
    /// <c>secondarySkillValuesPerLevel</c> table and <c>GameStatic::GetSecondarySkillValuesPerLevel</c>
    /// (game_static.cpp:91-104, 227-263): the bonus value of each secondary skill per level
    /// (basic, advanced, expert). Unknown skills return 0.
    /// </summary>
    private static readonly int[][] SecondarySkillValuesPerLevel =
    [
        [25, 50, 100], // PATHFINDING
        [10, 25, 50],  // ARCHERY
        [10, 20, 30],  // LOGISTICS
        [1, 2, 3],     // SCOUTING
        [25, 50, 100], // DIPLOMACY
        [33, 66, 100], // NAVIGATION
        [1, 2, 3],     // LEADERSHIP
        [3, 4, 5],     // WISDOM
        [1, 2, 3],     // MYSTICISM
        [1, 2, 3],     // LUCK
        [0, 0, 0],     // BALLISTICS
        [20, 30, 40],  // EAGLE_EYE
        [10, 20, 30],  // NECROMANCY
        [100, 250, 500], // ESTATES
    ];

    /// <summary>
    /// <c>Skill::Secondary::GetValue()</c> (skill.cpp:119-138) for a skill id and level
    /// (<c>Skill::Level::BASIC=1</c>, <c>ADVANCED=2</c>, <c>EXPERT=3</c>): the per level value of
    /// the skill, 0 for an unknown skill or level.
    /// </summary>
    public static uint GetSecondarySkillValue(int skill, int level)
    {
        if (skill <= SecondarySkill.UNKNOWN || skill > SecondarySkill.ESTATES)
        {
            return 0;
        }

        int[] values = SecondarySkillValuesPerLevel[skill - 1];
        return level switch
        {
            Skill.Level.BASIC => (uint)values[0],
            Skill.Level.ADVANCED => (uint)values[1],
            Skill.Level.EXPERT => (uint)values[2],
            _ => 0,
        };
    }

    /// <summary>
    /// <c>GameStatic::getSecondarySkillsForWitchsHut</c> (game_static.cpp:265-271): every skill
    /// except Leadership and Necromancy.
    /// </summary>
    public static List<int> GetSecondarySkillsForWitchsHut() =>
    [
        SecondarySkill.PATHFINDING, SecondarySkill.ARCHERY, SecondarySkill.LOGISTICS, SecondarySkill.SCOUTING,
        SecondarySkill.DIPLOMACY, SecondarySkill.NAVIGATION, SecondarySkill.WISDOM, SecondarySkill.MYSTICISM,
        SecondarySkill.LUCK, SecondarySkill.BALLISTICS, SecondarySkill.EAGLE_EYE, SecondarySkill.ESTATES,
    ];

    /// <summary>
    /// <c>factionProperties</c> (game_static.cpp:34-99): the six playable factions in race order
    /// (Knight, Barbarian, Sorceress, Warlock, Wizard, Necromancer).
    /// </summary>
    private static readonly Skill.FactionProperties[] FactionProperties =
    [
        new()
        {
            Id = "knight",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(1, 1, 1, 1),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(2, 2, 1, 1),
            InitialSpell = 0,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(35, 45, 10, 10),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(25, 25, 25, 25),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(2, 4, 3, 1, 3, 5, 3, 1, 1, 2, 0, 3, 2, 2),
        },
        new()
        {
            Id = "barbarian",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(1, 1, 1, 1),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(3, 1, 1, 1),
            InitialSpell = 0,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(55, 35, 5, 5),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(30, 30, 20, 20),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(3, 3, 2, 1, 2, 3, 3, 2, 1, 3, 0, 4, 4, 1),
        },
        new()
        {
            Id = "sorceress",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(0, 0, 2, 2),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(0, 0, 2, 3),
            InitialSpell = 15,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 1),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(10, 10, 30, 50),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(20, 20, 30, 30),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(3, 3, 2, 2, 2, 1, 2, 3, 3, 4, 0, 2, 1, 4),
        },
        new()
        {
            Id = "warlock",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(0, 0, 2, 2),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(0, 0, 3, 2),
            InitialSpell = 19,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(10, 10, 50, 30),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(20, 20, 30, 30),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(1, 3, 2, 3, 2, 1, 2, 1, 3, 2, 1, 2, 4, 5),
        },
        new()
        {
            Id = "wizard",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(0, 0, 2, 2),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(0, 1, 2, 2),
            InitialSpell = 17,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(10, 10, 40, 40),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(20, 20, 30, 30),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(1, 3, 2, 3, 2, 2, 2, 2, 4, 2, 0, 2, 2, 5),
        },
        new()
        {
            Id = "necromancer",
            CaptainPrimarySkills = new Skill.PrimarySkillValues(0, 0, 2, 2),
            HeroInitialPrimarySkills = new Skill.PrimarySkillValues(1, 0, 2, 2),
            InitialSpell = 10,
            HeroInitialSecondarySkills = new Skill.SecondarySkillValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1),
            BoundaryBetweenLowAndHighLevels = 10,
            WeightsOfPrimarySkillsForLowLevels = new Skill.PrimarySkillValues(15, 15, 35, 35),
            WeightsOfPrimarySkillsForHighLevels = new Skill.PrimarySkillValues(25, 25, 25, 25),
            WeightsOfSecondarySkills = new Skill.SecondarySkillValues(1, 3, 2, 3, 2, 0, 2, 1, 3, 2, 5, 3, 1, 4),
        },
    ];

    /// <summary>
    /// <c>GameStatic::getCastleWallRangedPenalty()</c> (game_static.cpp:278-281): the percentage
    /// penalty for the damage dealt by shooters firing at targets protected by castle walls.
    /// </summary>
    public static int GetCastleWallRangedPenalty() => 50;

    /// <summary><c>GameStatic::GetFactionProperties( race )</c> (game_static.cpp:205-225).</summary>
    public static Skill.FactionProperties? GetFactionProperties(int race) => race switch
    {
        Race.KNGT => FactionProperties[0],
        Race.BARB => FactionProperties[1],
        Race.SORC => FactionProperties[2],
        Race.WRLK => FactionProperties[3],
        Race.WZRD => FactionProperties[4],
        Race.NECR => FactionProperties[5],
        _ => null,
    };
}

/// <summary>
/// <c>Skill::Secondary::*</c> ids (fheroes2 <c>src/fheroes2/heroes/skill.h:72-86</c>): the
/// secondary skill enumeration used by the Witch's Hut and artifact conditions. The Skill system
/// (levels, names) is ported in M5.
/// </summary>
public static class SecondarySkill
{
    public const int UNKNOWN = 0;
    public const int PATHFINDING = 1;
    public const int ARCHERY = 2;
    public const int LOGISTICS = 3;
    public const int SCOUTING = 4;
    public const int DIPLOMACY = 5;
    public const int NAVIGATION = 6;
    public const int LEADERSHIP = 7;
    public const int WISDOM = 8;
    public const int MYSTICISM = 9;
    public const int LUCK = 10;
    public const int BALLISTICS = 11;
    public const int EAGLE_EYE = 12;
    public const int NECROMANCY = 13;
    public const int ESTATES = 14;
}

namespace FHeroes2.Game;

/// <summary>
/// <c>GameStatic</c> (fheroes2 <c>src/fheroes2/game/game_static.cpp</c>): static gameplay tables.
/// Only the tables used by <c>maps_tiles_helper.cpp</c> are ported here; the rest comes with M5.
/// </summary>
public static class GameStatic
{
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

using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>Skill::</c> (fheroes2 <c>src/fheroes2/heroes/skill.h</c>, <c>skill.cpp</c>): the primary /
/// secondary skill ids, the skill levels and their names. Only the name tables needed by the
/// campaign data are ported here; the skill mechanics (bonuses, <c>SecSkills</c>) belong to
/// M5.1 (fheroes2sharp-3443e9.6.1).
/// </summary>
public static class Skill
{
    /// <summary><c>Skill::Primary</c> (skill.h:160-167, skill.cpp:262-280): the four primary skills.</summary>
    public static class Primary
    {
        public const int ATTACK = 1;
        public const int DEFENSE = 2;
        public const int POWER = 3;
        public const int KNOWLEDGE = 4;

        /// <summary><c>Skill::Primary::String( const int skillType )</c> (skill.cpp:262-280).</summary>
        public static string String(int skillType, GameText? text = null)
        {
            text ??= Settings.Get().Text;
            return skillType switch
            {
                ATTACK => text.GetText("Attack Skill"),
                DEFENSE => text.GetText("Defense Skill"),
                POWER => text.GetText("Spell Power"),
                KNOWLEDGE => text.GetText("Knowledge"),
                _ => "Unknown",
            };
        }
    }

    /// <summary><c>Skill::Level</c> (skill.h:55-68, skill.cpp:325-341).</summary>
    public static class Level
    {
        public const int NONE = 0;
        public const int BASIC = 1;
        public const int ADVANCED = 2;
        public const int EXPERT = 3;

        /// <summary><c>Skill::Level::String( int level )</c> (skill.cpp:325-341).</summary>
        public static string String(int level, GameText? text = null)
        {
            text ??= Settings.Get().Text;
            return level switch
            {
                BASIC => text.GetText("skill|Basic"),
                ADVANCED => text.GetText("skill|Advanced"),
                EXPERT => text.GetText("skill|Expert"),
                _ => "None",
            };
        }
    }

    /// <summary>
    /// <c>Skill::Secondary</c> (skill.h:70-125, skill.cpp:417-471): the secondary skill ids and
    /// their names. The id constants are shared with <see cref="SecondarySkill"/>.
    /// </summary>
    public static class Secondary
    {
        public const int UNKNOWN = SecondarySkill.UNKNOWN;
        public const int PATHFINDING = SecondarySkill.PATHFINDING;
        public const int ARCHERY = SecondarySkill.ARCHERY;
        public const int LOGISTICS = SecondarySkill.LOGISTICS;
        public const int SCOUTING = SecondarySkill.SCOUTING;
        public const int DIPLOMACY = SecondarySkill.DIPLOMACY;
        public const int NAVIGATION = SecondarySkill.NAVIGATION;
        public const int LEADERSHIP = SecondarySkill.LEADERSHIP;
        public const int WISDOM = SecondarySkill.WISDOM;
        public const int MYSTICISM = SecondarySkill.MYSTICISM;
        public const int LUCK = SecondarySkill.LUCK;
        public const int BALLISTICS = SecondarySkill.BALLISTICS;
        public const int EAGLE_EYE = SecondarySkill.EAGLE_EYE;
        public const int NECROMANCY = SecondarySkill.NECROMANCY;
        public const int ESTATES = SecondarySkill.ESTATES;

        /// <summary><c>Skill::Secondary::String( int skill )</c> (skill.cpp:417-455).</summary>
        public static string String(int skill, GameText? text = null)
        {
            text ??= Settings.Get().Text;
            return skill switch
            {
                PATHFINDING => text.GetText("Pathfinding"),
                ARCHERY => text.GetText("Archery"),
                LOGISTICS => text.GetText("Logistics"),
                SCOUTING => text.GetText("Scouting"),
                DIPLOMACY => text.GetText("Diplomacy"),
                NAVIGATION => text.GetText("Navigation"),
                LEADERSHIP => text.GetText("Leadership"),
                WISDOM => text.GetText("Wisdom"),
                MYSTICISM => text.GetText("Mysticism"),
                LUCK => text.GetText("Luck"),
                BALLISTICS => text.GetText("Ballistics"),
                EAGLE_EYE => text.GetText("Eagle Eye"),
                NECROMANCY => text.GetText("Necromancy"),
                ESTATES => text.GetText("Estates"),
                _ => "Unknown",
            };
        }

        /// <summary>
        /// <c>Skill::Secondary::GetName()</c> (skill.cpp:457-471):
        /// <c>name_skill[( level - 1 ) + ( skill - 1 ) * 3]</c> when the skill is valid, "unknown"
        /// otherwise. The C++ array is laid out skill by skill, three levels each.
        /// </summary>
        public static string GetName(int skill, int level, GameText? text = null)
        {
            text ??= Settings.Get().Text;
            if (skill <= UNKNOWN || skill > ESTATES || level <= Level.NONE || level > Level.EXPERT)
            {
                return "unknown";
            }

            string[] nameSkill =
            [
                "Basic Pathfinding", "Advanced Pathfinding", "Expert Pathfinding",
                "Basic Archery", "Advanced Archery", "Expert Archery",
                "Basic Logistics", "Advanced Logistics", "Expert Logistics",
                "Basic Scouting", "Advanced Scouting", "Expert Scouting",
                "Basic Diplomacy", "Advanced Diplomacy", "Expert Diplomacy",
                "Basic Navigation", "Advanced Navigation", "Expert Navigation",
                "Basic Leadership", "Advanced Leadership", "Expert Leadership",
                "Basic Wisdom", "Advanced Wisdom", "Expert Wisdom",
                "Basic Mysticism", "Advanced Mysticism", "Expert Mysticism",
                "Basic Luck", "Advanced Luck", "Expert Luck",
                "Basic Ballistics", "Advanced Ballistics", "Expert Ballistics",
                "Basic Eagle Eye", "Advanced Eagle Eye", "Expert Eagle Eye",
                "Basic Necromancy", "Advanced Necromancy", "Expert Necromancy",
                "Basic Estates", "Advanced Estates", "Expert Estates",
            ];

            return text.GetText(nameSkill[(level - 1) + ((skill - 1) * 3)]);
        }
    }
}

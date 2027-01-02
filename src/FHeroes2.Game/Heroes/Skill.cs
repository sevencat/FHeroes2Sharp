using FHeroes2.Assets.Localization;
using FHeroes2.Core.Random;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Skill::</c> (fheroes2 <c>src/fheroes2/heroes/skill.h</c>, <c>skill.cpp</c>): the primary /
/// secondary skills, their levels, the per-race faction properties and the secondary skill set.
/// </summary>
/// <remarks>
/// Ported in M5.1a: <c>Skill::Primary</c> (skill.cpp:140-260), <c>Skill::Secondary</c>
/// (skill.cpp:119-138, 352-471), <c>Skill::SecSkills</c> (skill.cpp:621-850),
/// <c>Skill::Level</c> (skill.cpp:325-341), <c>getLeadershipModifiers</c>/<c>getLuckModifiers</c>
/// (skill.cpp:852-880) and <c>GetDiplomacySurrenderCostDiscount</c> (skill.cpp:898-910).
/// The UI descriptions, modifier strings needing a hero and the Necromancy helpers follow with
/// the HeroBase/Artifact/Kingdom tasks.
/// </remarks>
public static partial class Skill
{
    /// <summary>Total number of primary skills, <c>numOfPrimarySkills</c> (skill.h:40).</summary>
    public const int NumOfPrimarySkills = 4;

    /// <summary>Total number of secondary skills, <c>numOfSecondarySkills</c> (skill.h:42).</summary>
    public const int NumOfSecondarySkills = 14;

    /// <summary>All secondary skills in id order, <c>allSecondarySkills</c> (skill.cpp:39-46).</summary>
    private static readonly int[] AllSecondarySkills =
    [
        SecondarySkill.PATHFINDING, SecondarySkill.ARCHERY, SecondarySkill.LOGISTICS, SecondarySkill.SCOUTING,
        SecondarySkill.DIPLOMACY, SecondarySkill.NAVIGATION, SecondarySkill.LEADERSHIP, SecondarySkill.WISDOM,
        SecondarySkill.MYSTICISM, SecondarySkill.LUCK, SecondarySkill.BALLISTICS, SecondarySkill.EAGLE_EYE,
        SecondarySkill.NECROMANCY, SecondarySkill.ESTATES,
    ];

    /// <summary>
    /// <c>Skill::Primary</c> (skill.h:160-236): the four primary skill values of a hero or
    /// captain and their default / level-up logic.
    /// </summary>
    public class Primary
    {
        public const int UNKNOWN = 0;
        public const int ATTACK = 1;
        public const int DEFENSE = 2;
        public const int POWER = 3;
        public const int KNOWLEDGE = 4;

        // skill.h:226-229: protected int32_t attack, defense, power, knowledge.
        public int Attack;
        public int Defense;
        public int Power;
        public int Knowledge;

        /// <summary><c>Skill::Primary::getTotalPrimarySkillLevel()</c> (skill.h:180-183).</summary>
        public int GetTotalPrimarySkillLevel() => Attack + Defense + Power + Knowledge;

        /// <summary><c>Skill::Primary::LoadDefaults( type, race )</c> (skill.cpp:140-165).</summary>
        public void LoadDefaults(int type, int race)
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            if (properties is null)
            {
                return;
            }

            switch (type)
            {
                case HeroBase.CAPTAIN:
                    Attack = properties.CaptainPrimarySkills.Attack;
                    Defense = properties.CaptainPrimarySkills.Defense;
                    Power = properties.CaptainPrimarySkills.Power;
                    Knowledge = properties.CaptainPrimarySkills.Knowledge;
                    break;
                case HeroBase.HEROES:
                    Attack = properties.HeroInitialPrimarySkills.Attack;
                    Defense = properties.HeroInitialPrimarySkills.Defense;
                    Power = properties.HeroInitialPrimarySkills.Power;
                    Knowledge = properties.HeroInitialPrimarySkills.Knowledge;
                    break;
                default:
                    break;
            }
        }

        /// <summary><c>Skill::Primary::GetInitialSpell( race )</c> (skill.cpp:167-175).</summary>
        public static int GetInitialSpell(int race)
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            return properties is not null ? properties.InitialSpell : Spell.NONE;
        }

        /// <summary><c>Skill::Primary::getHeroDefaultSkillValue( skill, race )</c> (skill.cpp:177-198).</summary>
        public static int GetHeroDefaultSkillValue(int skill, int race)
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            if (properties is not null)
            {
                switch (skill)
                {
                    case ATTACK:
                        return properties.HeroInitialPrimarySkills.Attack;
                    case DEFENSE:
                        return properties.HeroInitialPrimarySkills.Defense;
                    case POWER:
                        return properties.HeroInitialPrimarySkills.Power;
                    case KNOWLEDGE:
                        return properties.HeroInitialPrimarySkills.Knowledge;
                    default:
                        break;
                }
            }

            return skill == POWER || skill == KNOWLEDGE ? 1 : 0;
        }

        /// <summary><c>Skill::Primary::getSkillValueRange( skill )</c> (skill.cpp:200-215).</summary>
        public static (int Min, int Max) GetSkillValueRange(int skill) => skill switch
        {
            ATTACK or DEFENSE => (0, 99),
            POWER or KNOWLEDGE => (1, 99),
            _ => (0, 0),
        };

        /// <summary><c>Skill::Primary::LevelUp( race, level, seed )</c> (skill.cpp:217-260).</summary>
        public int LevelUp(int race, int level, uint seed)
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            if (properties is null)
            {
                return UNKNOWN;
            }

            RandQueue percents = new(NumOfPrimarySkills);

            if (properties.BoundaryBetweenLowAndHighLevels > level)
            {
                percents.Push(ATTACK, properties.WeightsOfPrimarySkillsForLowLevels.Attack);
                percents.Push(DEFENSE, properties.WeightsOfPrimarySkillsForLowLevels.Defense);
                percents.Push(POWER, properties.WeightsOfPrimarySkillsForLowLevels.Power);
                percents.Push(KNOWLEDGE, properties.WeightsOfPrimarySkillsForLowLevels.Knowledge);
            }
            else
            {
                percents.Push(ATTACK, properties.WeightsOfPrimarySkillsForHighLevels.Attack);
                percents.Push(DEFENSE, properties.WeightsOfPrimarySkillsForHighLevels.Defense);
                percents.Push(POWER, properties.WeightsOfPrimarySkillsForHighLevels.Power);
                percents.Push(KNOWLEDGE, properties.WeightsOfPrimarySkillsForHighLevels.Knowledge);
            }

            int result = percents.GetWithSeed(seed);

            switch (result)
            {
                case ATTACK:
                    ++Attack;
                    break;
                case DEFENSE:
                    ++Defense;
                    break;
                case POWER:
                    ++Power;
                    break;
                case KNOWLEDGE:
                    ++Knowledge;
                    break;
                default:
                    break;
            }

            return result;
        }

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

    /// <summary><c>Skill::Level</c> (skill.h:53-68, skill.cpp:325-341).</summary>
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
    /// <c>Skill::Secondary</c> (skill.h:70-125, skill.cpp:119-138, 352-471): one secondary skill
    /// with its level.
    /// </summary>
    public class Secondary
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

        private int _skill;
        private int _level;

        /// <summary><c>Skill::Secondary::Secondary()</c> (skill.cpp:352-354): UNKNOWN / NONE.</summary>
        public Secondary()
        {
            _skill = UNKNOWN;
            _level = Level.NONE;
        }

        /// <summary><c>Skill::Secondary::Secondary( skill, level )</c> (skill.cpp:356-361).</summary>
        public Secondary(int skill, int level)
        {
            _skill = UNKNOWN;
            _level = Level.NONE;
            SetSkill(skill);
            SetLevel(level);
        }

        /// <summary><c>Skill::Secondary::Reset()</c> (skill.cpp:363-367).</summary>
        public void Reset()
        {
            _skill = UNKNOWN;
            _level = Level.NONE;
        }

        /// <summary><c>Skill::Secondary::Set( const Secondary &amp; )</c> (skill.cpp:369-373).</summary>
        public void Set(Secondary skill)
        {
            ArgumentNullException.ThrowIfNull(skill);
            _skill = skill._skill;
            _level = skill._level;
        }

        /// <summary><c>Skill::Secondary::SetSkill( skill )</c> (skill.cpp:375-378).</summary>
        public void SetSkill(int skill)
        {
            _skill = skill >= UNKNOWN && skill <= ESTATES ? skill : UNKNOWN;
        }

        /// <summary><c>Skill::Secondary::SetLevel( level )</c> (skill.cpp:380-383).</summary>
        public void SetLevel(int level)
        {
            _level = level >= Level.NONE && level <= Level.EXPERT ? level : Level.NONE;
        }

        /// <summary><c>Skill::Secondary::NextLevel()</c> (skill.cpp:385-400).</summary>
        public void NextLevel()
        {
            switch (_level)
            {
                case Level.NONE:
                    _level = Level.BASIC;
                    break;
                case Level.BASIC:
                    _level = Level.ADVANCED;
                    break;
                case Level.ADVANCED:
                    _level = Level.EXPERT;
                    break;
                default:
                    break;
            }
        }

        /// <summary><c>Skill::Secondary::Level()</c> (skill.h:102-105).</summary>
        public int LevelValue => _level;

        /// <summary><c>Skill::Secondary::Skill()</c> (skill.h:97-100).</summary>
        public int SkillId => _skill;

        /// <summary><c>Skill::Secondary::isSkill( skill )</c> (skill.h:107-110).</summary>
        public bool IsSkill(int skill) => skill == _skill;

        /// <summary><c>Skill::Secondary::isValid()</c> (skill.cpp:402-405).</summary>
        public bool IsValid() => _skill != UNKNOWN && _level != Level.NONE;

        /// <summary><c>Skill::Secondary::GetIndexSprite1()</c> (skill.cpp:407-410).</summary>
        public int GetIndexSprite1() => _skill > UNKNOWN && _skill <= ESTATES ? _skill : 0;

        /// <summary><c>Skill::Secondary::GetIndexSprite2()</c> (skill.cpp:412-415).</summary>
        public int GetIndexSprite2() => _skill > UNKNOWN && _skill <= ESTATES ? _skill - 1 : 0xFF;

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
        /// <c>name_skill[( level - 1 ) + ( skill - 1 ) * 3]</c> when the skill is valid,
        /// "unknown" otherwise. The C++ array is laid out skill by skill, three levels each.
        /// </summary>
        public static string GetName(int skill, int level, GameText? text = null)
        {
            text ??= Settings.Get().Text;
            if (skill <= UNKNOWN || skill > ESTATES || level <= Skill.Level.NONE || level > Skill.Level.EXPERT)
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

        /// <summary><c>Skill::Secondary::GetName()</c> (skill.cpp:457-471) for this skill instance.</summary>
        public string GetName(GameText? text = null) => Skill.Secondary.GetName(_skill, _level, text);

        /// <summary><c>Skill::Secondary::GetValue()</c> (skill.cpp:119-138).</summary>
        public uint GetValue() => GameStatic.GetSecondarySkillValue(_skill, _level);

        /// <summary>
        /// <c>SecondaryGetWeightSkillFromRace( race, skill )</c> (skill.cpp:48-98): the faction
        /// weight of a secondary skill, 0 for an unknown race or skill.
        /// </summary>
        private static byte SecondaryGetWeightSkillFromRace(int race, int skill)
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            if (properties is null)
            {
                return 0;
            }

            SecondarySkillValues weights = properties.WeightsOfSecondarySkills;
            return skill switch
            {
                PATHFINDING => weights.Pathfinding,
                ARCHERY => weights.Archery,
                LOGISTICS => weights.Logistics,
                SCOUTING => weights.Scouting,
                DIPLOMACY => weights.Diplomacy,
                NAVIGATION => weights.Navigation,
                LEADERSHIP => weights.Leadership,
                WISDOM => weights.Wisdom,
                MYSTICISM => weights.Mysticism,
                LUCK => weights.Luck,
                BALLISTICS => weights.Ballistics,
                EAGLE_EYE => weights.EagleEye,
                NECROMANCY => weights.Necromancy,
                ESTATES => weights.Estates,
                _ => 0,
            };
        }

        /// <summary><c>SecondaryPriorityFromRace( race, blacklist, seed )</c> (skill.cpp:100-117).</summary>
        internal static int SecondaryPriorityFromRace(int race, HashSet<int> blacklist, uint seed)
        {
            RandQueue parts = new(NumOfSecondarySkills);

            foreach (int skill in AllSecondarySkills)
            {
                if (blacklist.Contains(skill))
                {
                    continue;
                }

                parts.Push(skill, SecondaryGetWeightSkillFromRace(race, skill));
            }

            if (parts.Size == 0)
            {
                return UNKNOWN;
            }

            return parts.GetWithSeed(seed);
        }
    }

    /// <summary>
    /// <c>Skill::SecSkills</c> (skill.h:128-188, skill.cpp:621-850): the secondary skills of a hero.
    /// </summary>
    public sealed class SecSkills
    {
        private readonly List<Secondary> _skills;

        /// <summary><c>Skill::SecSkills::SecSkills()</c> (skill.cpp:621-624).</summary>
        public SecSkills()
        {
            _skills = new List<Secondary>(Heroes.MaxNumOfSecSkills);
        }

        /// <summary><c>Skill::SecSkills::SecSkills( const int race )</c> (skill.cpp:626-681).</summary>
        public SecSkills(int race)
            : this()
        {
            FactionProperties? properties = GameStatic.GetFactionProperties(race);
            if (properties is null)
            {
                return;
            }

            SecondarySkillValues initial = properties.HeroInitialSecondarySkills;

            void AddIfPresent(int skill, byte level)
            {
                if (level != 0)
                {
                    AddSkill(new Secondary(skill, level));
                }
            }

            AddIfPresent(Secondary.ARCHERY, initial.Archery);
            AddIfPresent(Secondary.DIPLOMACY, initial.Diplomacy);
            AddIfPresent(Secondary.EAGLE_EYE, initial.EagleEye);
            AddIfPresent(Secondary.ESTATES, initial.Estates);
            AddIfPresent(Secondary.LOGISTICS, initial.Logistics);
            AddIfPresent(Secondary.LUCK, initial.Luck);
            AddIfPresent(Secondary.MYSTICISM, initial.Mysticism);
            AddIfPresent(Secondary.PATHFINDING, initial.Pathfinding);
            AddIfPresent(Secondary.LEADERSHIP, initial.Leadership);
            AddIfPresent(Secondary.BALLISTICS, initial.Ballistics);
            AddIfPresent(Secondary.NAVIGATION, initial.Navigation);
            AddIfPresent(Secondary.SCOUTING, initial.Scouting);
            AddIfPresent(Secondary.NECROMANCY, initial.Necromancy);
            AddIfPresent(Secondary.WISDOM, initial.Wisdom);
        }

        /// <summary><c>Skill::SecSkills::Count()</c> (skill.cpp:703-706): number of valid skills.</summary>
        public int Count()
        {
            int count = 0;
            foreach (Secondary skill in _skills)
            {
                if (skill.IsValid())
                {
                    ++count;
                }
            }

            return count;
        }

        /// <summary><c>Skill::SecSkills::GetLevel( skill )</c> (skill.cpp:683-691).</summary>
        public int GetLevel(int skill)
        {
            foreach (Secondary entry in _skills)
            {
                if (entry.IsSkill(skill))
                {
                    return entry.LevelValue;
                }
            }

            return Level.NONE;
        }

        /// <summary><c>Skill::SecSkills::GetValue( skill )</c> (skill.cpp:693-701).</summary>
        public uint GetValue(int skill)
        {
            foreach (Secondary entry in _skills)
            {
                if (entry.IsSkill(skill))
                {
                    return entry.GetValue();
                }
            }

            return 0;
        }

        /// <summary><c>Skill::SecSkills::GetTotalLevel()</c> (skill.cpp:708-717).</summary>
        public int GetTotalLevel()
        {
            int result = 0;
            foreach (Secondary skill in _skills)
            {
                if (skill.IsValid())
                {
                    result += skill.LevelValue;
                }
            }

            return result;
        }

        /// <summary><c>Skill::SecSkills::AddSkill( const Secondary &amp; )</c> (skill.cpp:719-743).</summary>
        public void AddSkill(Secondary skill)
        {
            ArgumentNullException.ThrowIfNull(skill);
            if (!skill.IsValid())
            {
                return;
            }

            // If there is already such a skill, then just update its level.
            foreach (Secondary entry in _skills)
            {
                if (entry.IsSkill(skill.SkillId))
                {
                    entry.SetLevel(skill.LevelValue);
                    return;
                }
            }

            // If there is an invalid skill, then replace it with the given skill.
            foreach (Secondary entry in _skills)
            {
                if (!entry.IsValid())
                {
                    entry.Set(skill);
                    return;
                }
            }

            if (_skills.Count < Heroes.MaxNumOfSecSkills)
            {
                _skills.Add(new Secondary(skill.SkillId, skill.LevelValue));
            }
        }

        /// <summary><c>Skill::SecSkills::FindSkill( skill )</c> (skill.cpp:745-749).</summary>
        public Secondary? FindSkill(int skill)
        {
            foreach (Secondary entry in _skills)
            {
                if (entry.IsSkill(skill))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary><c>Skill::SecSkills::ToVector()</c> (skill.cpp:751-761).</summary>
        public List<Secondary> ToVector() => _skills;

        /// <summary><c>Skill::SecSkills::String()</c> (skill.cpp:763-773).</summary>
        public string String()
        {
            string output = string.Empty;
            foreach (Secondary entry in _skills)
            {
                output += entry.GetName();
                output += ", ";
            }

            return output;
        }

        /// <summary><c>Skill::SecSkills::FillMax( const Secondary &amp; )</c> (skill.cpp:775-780).</summary>
        public void FillMax(Secondary skill)
        {
            ArgumentNullException.ThrowIfNull(skill);
            if (_skills.Count < Heroes.MaxNumOfSecSkills)
            {
                while (_skills.Count < Heroes.MaxNumOfSecSkills)
                {
                    _skills.Add(new Secondary(skill.SkillId, skill.LevelValue));
                }
            }
        }

        /// <summary><c>Skill::SecSkills::FindSkillsForLevelUp( race, firstSeed, secondSeed )</c> (skill.cpp:782-850).</summary>
        public (Secondary First, Secondary Second) FindSkillsForLevelUp(int race, uint firstSkillSeed, uint secondSkillSeed)
        {
            HashSet<int> blacklist = [];

            foreach (Secondary skill in _skills)
            {
                if (skill.LevelValue == Level.EXPERT)
                {
                    blacklist.Add(skill.SkillId);
                }
            }

            if (Count() >= Heroes.MaxNumOfSecSkills)
            {
                foreach (int skill in AllSecondarySkills)
                {
                    if (GetLevel(skill) != Level.NONE)
                    {
                        continue;
                    }

                    blacklist.Add(skill);
                }
            }

            // Wisdom should be offered to the heroes of "magic" classes on a mandatory basis at
            // least once every three level-ups.
            bool isWisdomPriority = Race.IsMagicalRace(race)
                && GetTotalLevel() % 3 == 0
                && !blacklist.Contains(Secondary.WISDOM);

            Secondary LevelUpSingleSkill(int skillId)
            {
                if (skillId == Secondary.UNKNOWN)
                {
                    return new Secondary();
                }

                Secondary result = new(skillId, GetLevel(skillId));
                result.NextLevel();
                return result;
            }

            Secondary first = LevelUpSingleSkill(
                isWisdomPriority ? Secondary.WISDOM : Secondary.SecondaryPriorityFromRace(race, blacklist, firstSkillSeed));
            if (first.SkillId == Secondary.UNKNOWN)
            {
                return (first, new Secondary());
            }

            blacklist.Add(first.SkillId);

            Secondary second = LevelUpSingleSkill(Secondary.SecondaryPriorityFromRace(race, blacklist, secondSkillSeed));
            return (first, second);
        }
    }

    /// <summary><c>Skill::getLeadershipModifiers( level, strs )</c> (skill.cpp:852-865).</summary>
    public static int GetLeadershipModifiers(int level, ref string? strs)
    {
        Secondary skill = new(Secondary.LEADERSHIP, level);
        int skillValue = (int)skill.GetValue();

        if (skillValue != 0)
        {
            strs += skill.GetName();
            FHeroes2.Core.Tools.AppendModifierToString(ref strs, skillValue);
            strs += "\n";
        }

        return skillValue;
    }

    /// <summary><c>Skill::getLeadershipModifiers( level )</c> (skill.cpp:852-865) without text.</summary>
    public static int GetLeadershipModifiers(int level)
    {
        Secondary skill = new(Secondary.LEADERSHIP, level);
        return (int)skill.GetValue();
    }

    /// <summary><c>Skill::getLuckModifiers( level, strs )</c> (skill.cpp:867-880).</summary>
    public static int GetLuckModifiers(int level, ref string? strs)
    {
        Secondary skill = new(Secondary.LUCK, level);
        int skillValue = (int)skill.GetValue();

        if (skillValue != 0)
        {
            strs += skill.GetName();
            FHeroes2.Core.Tools.AppendModifierToString(ref strs, skillValue);
            strs += "\n";
        }

        return skillValue;
    }

    /// <summary><c>Skill::getLuckModifiers( level )</c> (skill.cpp:867-880) without text.</summary>
    public static int GetLuckModifiers(int level)
    {
        Secondary skill = new(Secondary.LUCK, level);
        return (int)skill.GetValue();
    }

    /// <summary><c>Skill::GetDiplomacySurrenderCostDiscount( level )</c> (skill.cpp:898-910).</summary>
    public static uint GetDiplomacySurrenderCostDiscount(int level) => level switch
    {
        Level.BASIC => 40,
        Level.ADVANCED => 30,
        Level.EXPERT => 20,
        _ => 0,
    };
}

namespace FHeroes2.Game;

/// <summary>
/// Data structures of the <c>Skill::</c> namespace (fheroes2
/// <c>src/fheroes2/heroes/skill_static.h:27-76</c>): the per-race faction properties and the
/// secondary skill value tables used by <see cref="GameStatic"/> and <see cref="Skill"/>.
/// </summary>
public static partial class Skill
{
    /// <summary><c>Skill::PrimarySkillValues</c> (skill_static.h:39-45).</summary>
    public sealed class PrimarySkillValues
    {
        public byte Attack;
        public byte Defense;
        public byte Power;
        public byte Knowledge;

        public PrimarySkillValues()
        {
        }

        public PrimarySkillValues(byte attack, byte defense, byte power, byte knowledge)
        {
            Attack = attack;
            Defense = defense;
            Power = power;
            Knowledge = knowledge;
        }
    }

    /// <summary><c>Skill::SecondarySkillValues</c> (skill_static.h:47-63).</summary>
    public sealed class SecondarySkillValues
    {
        public byte Archery;
        public byte Ballistics;
        public byte Diplomacy;
        public byte EagleEye;
        public byte Estates;
        public byte Leadership;
        public byte Logistics;
        public byte Luck;
        public byte Mysticism;
        public byte Navigation;
        public byte Necromancy;
        public byte Pathfinding;
        public byte Scouting;
        public byte Wisdom;

        public SecondarySkillValues()
        {
        }

        public SecondarySkillValues(
            byte archery,
            byte ballistics,
            byte diplomacy,
            byte eagleEye,
            byte estates,
            byte leadership,
            byte logistics,
            byte luck,
            byte mysticism,
            byte navigation,
            byte necromancy,
            byte pathfinding,
            byte scouting,
            byte wisdom)
        {
            Archery = archery;
            Ballistics = ballistics;
            Diplomacy = diplomacy;
            EagleEye = eagleEye;
            Estates = estates;
            Leadership = leadership;
            Logistics = logistics;
            Luck = luck;
            Mysticism = mysticism;
            Navigation = navigation;
            Necromancy = necromancy;
            Pathfinding = pathfinding;
            Scouting = scouting;
            Wisdom = wisdom;
        }
    }

    /// <summary><c>Skill::FactionProperties</c> (skill_static.h:65-76).</summary>
    public sealed class FactionProperties
    {
        public string Id = string.Empty;
        public PrimarySkillValues CaptainPrimarySkills = new();
        public PrimarySkillValues HeroInitialPrimarySkills = new();
        public byte InitialSpell;
        public SecondarySkillValues HeroInitialSecondarySkills = new();
        public byte BoundaryBetweenLowAndHighLevels;
        public PrimarySkillValues WeightsOfPrimarySkillsForLowLevels = new();
        public PrimarySkillValues WeightsOfPrimarySkillsForHighLevels = new();
        public SecondarySkillValues WeightsOfSecondarySkills = new();
    }
}

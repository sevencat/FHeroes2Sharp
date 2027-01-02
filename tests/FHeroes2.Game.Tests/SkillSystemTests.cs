using FHeroes2.Core;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1a tests for the Skill system core (skill.cpp): the per-race faction properties
/// (game_static.cpp:34-225), <c>Skill::Primary</c>, <c>Skill::Secondary</c>, <c>Skill::SecSkills</c>
/// and the leadership / luck / diplomacy helpers.
/// </summary>
[Collection("WorldState")]
public sealed class SkillSystemTests
{
    [Fact]
    public void FactionProperties_MatchTheReferenceTables()
    {
        Skill.FactionProperties? knight = GameStatic.GetFactionProperties(Race.KNGT);
        Assert.NotNull(knight);
        Assert.Equal("knight", knight!.Id);
        Assert.Equal(2, knight.HeroInitialPrimarySkills.Attack);
        Assert.Equal(2, knight.HeroInitialPrimarySkills.Defense);
        Assert.Equal(1, knight.HeroInitialPrimarySkills.Power);
        Assert.Equal(1, knight.HeroInitialPrimarySkills.Knowledge);
        Assert.Equal(1, knight.CaptainPrimarySkills.Attack);
        Assert.Equal(0, knight.InitialSpell);
        Assert.Equal(10, knight.BoundaryBetweenLowAndHighLevels);
        Assert.Equal(1, knight.HeroInitialSecondarySkills.Ballistics);
        Assert.Equal(1, knight.HeroInitialSecondarySkills.Leadership);
        Assert.Equal(35, knight.WeightsOfPrimarySkillsForLowLevels.Attack);
        Assert.Equal(25, knight.WeightsOfPrimarySkillsForHighLevels.Attack);
        Assert.Equal(5, knight.WeightsOfSecondarySkills.Leadership);

        Skill.FactionProperties? barbarian = GameStatic.GetFactionProperties(Race.BARB);
        Assert.Equal("barbarian", barbarian!.Id);
        Assert.Equal(3, barbarian.HeroInitialPrimarySkills.Attack);
        Assert.Equal(2, barbarian.HeroInitialSecondarySkills.Pathfinding);

        Skill.FactionProperties? sorceress = GameStatic.GetFactionProperties(Race.SORC);
        Assert.Equal("sorceress", sorceress!.Id);
        Assert.Equal(15, sorceress.InitialSpell);
        Assert.Equal(3, sorceress.HeroInitialPrimarySkills.Knowledge);
        Assert.Equal(2, sorceress.HeroInitialSecondarySkills.Navigation);
        Assert.Equal(1, sorceress.HeroInitialSecondarySkills.Wisdom);

        Skill.FactionProperties? warlock = GameStatic.GetFactionProperties(Race.WRLK);
        Assert.Equal("warlock", warlock!.Id);
        Assert.Equal(19, warlock.InitialSpell);
        Assert.Equal(3, warlock.HeroInitialPrimarySkills.Power);
        Assert.Equal(2, warlock.HeroInitialSecondarySkills.Scouting);

        Skill.FactionProperties? wizard = GameStatic.GetFactionProperties(Race.WZRD);
        Assert.Equal("wizard", wizard!.Id);
        Assert.Equal(17, wizard.InitialSpell);
        Assert.Equal(2, wizard.HeroInitialSecondarySkills.Wisdom);

        Skill.FactionProperties? necromancer = GameStatic.GetFactionProperties(Race.NECR);
        Assert.Equal("necromancer", necromancer!.Id);
        Assert.Equal(10, necromancer.InitialSpell);
        Assert.Equal(1, necromancer.HeroInitialPrimarySkills.Attack);
        Assert.Equal(1, necromancer.HeroInitialSecondarySkills.Necromancy);
        Assert.Equal(1, necromancer.HeroInitialSecondarySkills.Wisdom);

        Assert.Null(GameStatic.GetFactionProperties(Race.NONE));
        Assert.Null(GameStatic.GetFactionProperties(Race.MULT));
        Assert.Null(GameStatic.GetFactionProperties(0x100));
    }

    [Fact]
    public void PrimarySkills_LoadDefaultsAndInitialSpells()
    {
        Skill.Primary knightHero = new();
        knightHero.LoadDefaults(HeroBase.HEROES, Race.KNGT);
        Assert.Equal(2, knightHero.Attack);
        Assert.Equal(2, knightHero.Defense);
        Assert.Equal(1, knightHero.Power);
        Assert.Equal(1, knightHero.Knowledge);
        Assert.Equal(6, knightHero.GetTotalPrimarySkillLevel());

        Skill.Primary knightCaptain = new();
        knightCaptain.LoadDefaults(HeroBase.CAPTAIN, Race.KNGT);
        Assert.Equal(1, knightCaptain.Attack);
        Assert.Equal(1, knightCaptain.Defense);
        Assert.Equal(1, knightCaptain.Power);
        Assert.Equal(1, knightCaptain.Knowledge);

        Skill.Primary sorceress = new();
        sorceress.LoadDefaults(HeroBase.HEROES, Race.SORC);
        Assert.Equal(0, sorceress.Attack);
        Assert.Equal(0, sorceress.Defense);
        Assert.Equal(2, sorceress.Power);
        Assert.Equal(3, sorceress.Knowledge);

        // Unknown race leaves the values unchanged.
        Skill.Primary untouched = new();
        untouched.LoadDefaults(HeroBase.HEROES, Race.MULT);
        Assert.Equal(0, untouched.GetTotalPrimarySkillLevel());

        // skill.cpp:167-198.
        Assert.Equal(0, Skill.Primary.GetInitialSpell(Race.KNGT));
        Assert.Equal(0, Skill.Primary.GetInitialSpell(Race.BARB));
        Assert.Equal(15, Skill.Primary.GetInitialSpell(Race.SORC));
        Assert.Equal(19, Skill.Primary.GetInitialSpell(Race.WRLK));
        Assert.Equal(17, Skill.Primary.GetInitialSpell(Race.WZRD));
        Assert.Equal(10, Skill.Primary.GetInitialSpell(Race.NECR));
        Assert.Equal(Spell.NONE, Skill.Primary.GetInitialSpell(Race.MULT));

        Assert.Equal(2, Skill.Primary.GetHeroDefaultSkillValue(Skill.Primary.ATTACK, Race.KNGT));
        Assert.Equal(3, Skill.Primary.GetHeroDefaultSkillValue(Skill.Primary.POWER, Race.WRLK));
        // Fallback when the race has no properties (skill.cpp:195).
        Assert.Equal(1, Skill.Primary.GetHeroDefaultSkillValue(Skill.Primary.POWER, 0x100));
        Assert.Equal(0, Skill.Primary.GetHeroDefaultSkillValue(Skill.Primary.ATTACK, 0x100));

        Assert.Equal((0, 99), Skill.Primary.GetSkillValueRange(Skill.Primary.ATTACK));
        Assert.Equal((0, 99), Skill.Primary.GetSkillValueRange(Skill.Primary.DEFENSE));
        Assert.Equal((1, 99), Skill.Primary.GetSkillValueRange(Skill.Primary.POWER));
        Assert.Equal((1, 99), Skill.Primary.GetSkillValueRange(Skill.Primary.KNOWLEDGE));
    }

    [Fact]
    public void PrimarySkills_LevelUp_UsesSeededLowAndHighLevelWeights()
    {
        // skill.cpp:217-260: knight low level weights {35, 45, 10, 10}, high {25, 25, 25, 25}.
        int[] expectedLow = [35, 45, 10, 10];
        int[] expectedHigh = [25, 25, 25, 25];

        for (uint seed = 0; seed < 16; ++seed)
        {
            Skill.Primary low = new();
            int selectedLow = low.LevelUp(Race.KNGT, 9, seed);
            int expectedLowSkill = PickWeighted(expectedLow, 100, seed);
            Assert.Equal(expectedLowSkill, selectedLow);
            Assert.Equal(1, low.GetTotalPrimarySkillLevel());
            Assert.Equal(expectedLowSkill == Skill.Primary.ATTACK ? 1 : 0, low.Attack);

            // Boundary: level >= 10 uses the high level weights.
            Skill.Primary high = new();
            int selectedHigh = high.LevelUp(Race.KNGT, 10, seed);
            int expectedHighSkill = PickWeighted(expectedHigh, 100, seed);
            Assert.Equal(expectedHighSkill, selectedHigh);
            Assert.Equal(1, high.GetTotalPrimarySkillLevel());
            Assert.Equal(expectedHighSkill == Skill.Primary.KNOWLEDGE ? 1 : 0, high.Knowledge);
        }

        // Unknown race returns UNKNOWN and does not change anything.
        Skill.Primary invalid = new();
        Assert.Equal(Skill.Primary.UNKNOWN, invalid.LevelUp(Race.MULT, 1, 0));
        Assert.Equal(0, invalid.GetTotalPrimarySkillLevel());
    }

    private static int PickWeighted(int[] weights, uint total, uint seed)
    {
        uint rand = Core.Random.Rand.GetWithSeed(0u, total - 1, seed);
        for (int index = 0; index < weights.Length; ++index)
        {
            if (rand < (uint)weights[index])
            {
                return index + 1;
            }

            rand -= (uint)weights[index];
        }

        return 0;
    }

    [Fact]
    public void SecondarySkill_StateTransitionsAndValues()
    {
        Skill.Secondary empty = new();
        Assert.Equal(Skill.Secondary.UNKNOWN, empty.SkillId);
        Assert.Equal(Skill.Level.NONE, empty.LevelValue);
        Assert.False(empty.IsValid());
        Assert.Equal("unknown", empty.GetName());

        Skill.Secondary skill = new(Skill.Secondary.PATHFINDING, Skill.Level.BASIC);
        Assert.True(skill.IsValid());
        Assert.Equal(Skill.Secondary.PATHFINDING, skill.SkillId);
        Assert.Equal(Skill.Level.BASIC, skill.LevelValue);
        Assert.Equal(25u, skill.GetValue());
        Assert.Equal("Basic Pathfinding", skill.GetName());
        Assert.Equal(Skill.Secondary.PATHFINDING, skill.GetIndexSprite1());
        Assert.Equal(Skill.Secondary.PATHFINDING - 1, skill.GetIndexSprite2());

        skill.NextLevel();
        Assert.Equal(Skill.Level.ADVANCED, skill.LevelValue);
        Assert.Equal(50u, skill.GetValue());
        skill.NextLevel();
        Assert.Equal(Skill.Level.EXPERT, skill.LevelValue);
        Assert.Equal(100u, skill.GetValue());
        skill.NextLevel();
        Assert.Equal(Skill.Level.EXPERT, skill.LevelValue);

        // Invalid skill / level ids are clamped to UNKNOWN / NONE (skill.cpp:375-383).
        skill.SetSkill(99);
        Assert.Equal(Skill.Secondary.UNKNOWN, skill.SkillId);
        skill.SetLevel(99);
        Assert.Equal(Skill.Level.NONE, skill.LevelValue);
        Assert.False(skill.IsValid());
        Assert.Equal(0, skill.GetIndexSprite1());
        Assert.Equal(0xFF, skill.GetIndexSprite2());

        Assert.Equal(100u, new Skill.Secondary(Skill.Secondary.ESTATES, Skill.Level.BASIC).GetValue());
        Assert.Equal(250u, new Skill.Secondary(Skill.Secondary.ESTATES, Skill.Level.ADVANCED).GetValue());
        Assert.Equal(500u, new Skill.Secondary(Skill.Secondary.ESTATES, Skill.Level.EXPERT).GetValue());
        Assert.Equal(0u, new Skill.Secondary(Skill.Secondary.BALLISTICS, Skill.Level.EXPERT).GetValue());
    }

    [Fact]
    public void SecSkills_RaceInitialSkillsAndAddSkill()
    {
        Skill.SecSkills knight = new(Race.KNGT);
        Assert.Equal(2, knight.Count());
        Assert.Equal(Skill.Level.BASIC, knight.GetLevel(Skill.Secondary.LEADERSHIP));
        Assert.Equal(Skill.Level.BASIC, knight.GetLevel(Skill.Secondary.BALLISTICS));
        Assert.Equal(Skill.Level.NONE, knight.GetLevel(Skill.Secondary.PATHFINDING));
        Assert.Equal(2, knight.GetTotalLevel());
        Assert.Equal(1u, knight.GetValue(Skill.Secondary.LEADERSHIP));
        // skill.cpp:652-670 adds leadership before ballistics for the knight.
        Assert.Equal(Skill.Secondary.LEADERSHIP, knight.ToVector()[0].SkillId);
        Assert.Equal(Skill.Secondary.BALLISTICS, knight.ToVector()[1].SkillId);

        Skill.SecSkills sorceress = new(Race.SORC);
        Assert.Equal(Skill.Level.ADVANCED, sorceress.GetLevel(Skill.Secondary.NAVIGATION));
        Assert.Equal(Skill.Level.BASIC, sorceress.GetLevel(Skill.Secondary.WISDOM));
        Assert.Equal(66u, sorceress.GetValue(Skill.Secondary.NAVIGATION));
        Assert.Equal(3u, sorceress.GetValue(Skill.Secondary.WISDOM));

        Skill.SecSkills barbarian = new(Race.BARB);
        Assert.Equal(1, barbarian.Count());
        Assert.Equal(Skill.Level.ADVANCED, barbarian.GetLevel(Skill.Secondary.PATHFINDING));

        Skill.SecSkills warlock = new(Race.WRLK);
        Assert.Equal(Skill.Level.ADVANCED, warlock.GetLevel(Skill.Secondary.SCOUTING));
        Assert.Equal(Skill.Level.BASIC, warlock.GetLevel(Skill.Secondary.WISDOM));

        Skill.SecSkills wizard = new(Race.WZRD);
        Assert.Equal(1, wizard.Count());
        Assert.Equal(Skill.Level.ADVANCED, wizard.GetLevel(Skill.Secondary.WISDOM));

        Skill.SecSkills necromancer = new(Race.NECR);
        Assert.Equal(2, necromancer.Count());
        Assert.Equal(Skill.Level.BASIC, necromancer.GetLevel(Skill.Secondary.NECROMANCY));
        Assert.Equal(Skill.Level.BASIC, necromancer.GetLevel(Skill.Secondary.WISDOM));

        Skill.SecSkills empty = new();
        Assert.Equal(0, empty.Count());

        // Upgrading an existing skill replaces its level (skill.cpp:732-737).
        Skill.Secondary? leadership = empty.FindSkill(Skill.Secondary.LEADERSHIP);
        Assert.Null(leadership);
        empty.AddSkill(new Skill.Secondary(Skill.Secondary.LEADERSHIP, Skill.Level.BASIC));
        Assert.NotNull(empty.FindSkill(Skill.Secondary.LEADERSHIP));
        empty.AddSkill(new Skill.Secondary(Skill.Secondary.LEADERSHIP, Skill.Level.EXPERT));
        Assert.Equal(1, empty.Count());
        Assert.Equal(Skill.Level.EXPERT, empty.GetLevel(Skill.Secondary.LEADERSHIP));

        // Invalid skills are ignored.
        empty.AddSkill(new Skill.Secondary());
        Assert.Equal(1, empty.Count());

        // Max 8 secondary skills.
        for (int skill = Skill.Secondary.PATHFINDING; skill <= Skill.Secondary.ESTATES; ++skill)
        {
            empty.AddSkill(new Skill.Secondary(skill, Skill.Level.BASIC));
        }

        Assert.Equal(Heroes.MaxNumOfSecSkills, empty.Count());
        Assert.Equal(Heroes.MaxNumOfSecSkills, empty.ToVector().Count);
        Assert.Contains("Basic", empty.String());
    }

    [Fact]
    public void SecSkills_FindSkillsForLevelUp_MatchesSeededReference()
    {
        // Empty skill set, knight weights mapped to allSecondarySkills order:
        // pathfinding 3, archery 2, logistics 3, scouting 2, diplomacy 3, navigation 2,
        // leadership 5, wisdom 2, mysticism 1, luck 1, ballistics 4, eagle eye 1,
        // necromancy 0, estates 3.
        int[] knightWeights =
        [
            3, 2, 3, 2, 3, 2, 5, 2, 1, 1, 4, 1, 0, 3,
        ];
        int[] allSkills =
        [
            Skill.Secondary.PATHFINDING, Skill.Secondary.ARCHERY, Skill.Secondary.LOGISTICS, Skill.Secondary.SCOUTING,
            Skill.Secondary.DIPLOMACY, Skill.Secondary.NAVIGATION, Skill.Secondary.LEADERSHIP, Skill.Secondary.WISDOM,
            Skill.Secondary.MYSTICISM, Skill.Secondary.LUCK, Skill.Secondary.BALLISTICS, Skill.Secondary.EAGLE_EYE,
            Skill.Secondary.NECROMANCY, Skill.Secondary.ESTATES,
        ];

        for (uint seed = 0; seed < 8; ++seed)
        {
            Skill.SecSkills skills = new();
            (Skill.Secondary first, Skill.Secondary second) = skills.FindSkillsForLevelUp(Race.KNGT, seed, seed + 100);

            int expectedFirstSkill = PickSkill(allSkills, knightWeights, seed);
            Assert.Equal(expectedFirstSkill, first.SkillId);
            Assert.Equal(Skill.Level.BASIC, first.LevelValue);

            // The second pick excludes the first selected skill.
            List<int> remaining = [];
            List<int> remainingWeights = [];
            for (int i = 0; i < allSkills.Length; ++i)
            {
                if (allSkills[i] == expectedFirstSkill)
                {
                    continue;
                }

                remaining.Add(allSkills[i]);
                remainingWeights.Add(knightWeights[i]);
            }

            int expectedSecondSkill = PickSkill(remaining.ToArray(), remainingWeights.ToArray(), seed + 100);
            Assert.Equal(expectedSecondSkill, second.SkillId);
            Assert.NotEqual(first.SkillId, second.SkillId);
        }

        // A magical race with a total level divisible by 3 gets Wisdom as the first choice
        // (skill.cpp:800-825).
        Skill.SecSkills sorceress = new();
        sorceress.AddSkill(new Skill.Secondary(Skill.Secondary.ARCHERY, Skill.Level.ADVANCED));
        sorceress.AddSkill(new Skill.Secondary(Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
        Assert.Equal(3, sorceress.GetTotalLevel());

        (Skill.Secondary wisdom, Skill.Secondary other) = sorceress.FindSkillsForLevelUp(Race.SORC, 0, 1);
        Assert.Equal(Skill.Secondary.WISDOM, wisdom.SkillId);
        Assert.Equal(Skill.Level.BASIC, wisdom.LevelValue);
        Assert.NotEqual(Skill.Secondary.WISDOM, other.SkillId);
        Assert.NotEqual(Skill.Secondary.ARCHERY, other.SkillId);
        Assert.NotEqual(Skill.Secondary.LOGISTICS, other.SkillId);

        // A non-magical race has no Wisdom priority.
        Skill.SecSkills knight = new();
        knight.AddSkill(new Skill.Secondary(Skill.Secondary.ARCHERY, Skill.Level.ADVANCED));
        knight.AddSkill(new Skill.Secondary(Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
        (Skill.Secondary knightFirst, _) = knight.FindSkillsForLevelUp(Race.KNGT, 0, 1);
        Assert.NotEqual(Skill.Secondary.WISDOM, knightFirst.SkillId);
        Assert.NotNull(knightFirst);
    }

    private static int PickSkill(int[] skills, int[] weights, uint seed)
    {
        uint total = 0;
        foreach (int weight in weights)
        {
            total += (uint)weight;
        }

        uint rand = Core.Random.Rand.GetWithSeed(0u, total - 1, seed);
        for (int i = 0; i < skills.Length; ++i)
        {
            if (rand < (uint)weights[i])
            {
                return skills[i];
            }

            rand -= (uint)weights[i];
        }

        return 0;
    }

    [Fact]
    public void LeadershipLuckAndDiplomacyHelpers_MatchTheReference()
    {
        string? text = null;
        Assert.Equal(1, Skill.GetLeadershipModifiers(Skill.Level.BASIC, ref text));
        Assert.Equal("Basic Leadership +1\n", text);

        text = null;
        Assert.Equal(2, Skill.GetLuckModifiers(Skill.Level.ADVANCED, ref text));
        Assert.Equal("Advanced Luck +2\n", text);

        text = null;
        Assert.Equal(0, Skill.GetLeadershipModifiers(Skill.Level.NONE, ref text));
        Assert.Null(text);

        Assert.Equal(1, Skill.GetLeadershipModifiers(Skill.Level.BASIC));
        Assert.Equal(3, Skill.GetLuckModifiers(Skill.Level.EXPERT));

        Assert.Equal(40u, Skill.GetDiplomacySurrenderCostDiscount(Skill.Level.BASIC));
        Assert.Equal(30u, Skill.GetDiplomacySurrenderCostDiscount(Skill.Level.ADVANCED));
        Assert.Equal(20u, Skill.GetDiplomacySurrenderCostDiscount(Skill.Level.EXPERT));
        Assert.Equal(0u, Skill.GetDiplomacySurrenderCostDiscount(Skill.Level.NONE));
    }
}

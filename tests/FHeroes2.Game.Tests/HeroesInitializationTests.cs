using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1c tests for the Heroes constructor / primary skills / initial spell / initial army
/// (heroes.cpp:243-286, 830-1030, 1490-1650, army.cpp:1343-1378, monster.cpp:338-570).
/// </summary>
[Collection("WorldState")]
public sealed class HeroesInitializationTests
{
    [Fact]
    public void HeroesConstructor_SetsPrimarySkillsSecondarySkillsSpellAndMovePoints()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World.Get().GenerateUninitializedMap(8);

            // Knight hero: primary 2/2/1/1, ballistics + leadership basic, no initial spell.
            Heroes knight = new(Heroes.LORDKILBURN, Race.KNGT);
            Assert.Equal(HeroBase.HEROES, knight.GetType());
            Assert.True(knight.IsHeroes());
            Assert.False(knight.IsCaptain());
            Assert.True(knight.IsValid());
            Assert.Equal(Race.KNGT, knight.GetRace());
            Assert.Equal(2, knight.GetAttack());
            Assert.Equal(2, knight.GetDefense());
            Assert.Equal(1, knight.GetPower());
            Assert.Equal(1, knight.GetKnowledge());
            Assert.Equal(Skill.Level.BASIC, knight.GetLevelSkill(Skill.Secondary.BALLISTICS));
            Assert.Equal(Skill.Level.BASIC, knight.GetLevelSkill(Skill.Secondary.LEADERSHIP));
            Assert.Equal(Skill.Level.NONE, knight.GetLevelSkill(Skill.Secondary.PATHFINDING));
            Assert.False(knight.HaveSpellBook());

            // Slowest starting stack is Peasant (VERYSLOW) -> 1000 move points, 10 spell points.
            Assert.Equal(10u, knight.GetMaxSpellPoints());
            Assert.Equal(10u, knight.GetSpellPoints());
            Assert.Equal(1000u, knight.GetMaxMovePoints(false));
            Assert.Equal(1000u, knight.GetMovePoints());
            Assert.Equal(1500u, knight.GetMaxMovePoints(true));

            // Sorceress hero: 0/0/2/3 and Navigation advanced + Wisdom basic; initial spell 15.
            Heroes sorceress = new(Heroes.GEM, Race.SORC);
            Assert.Equal(0, sorceress.GetAttack());
            Assert.Equal(0, sorceress.GetDefense());
            Assert.Equal(2, sorceress.GetPower());
            Assert.Equal(3, sorceress.GetKnowledge());
            Assert.Equal(Skill.Level.ADVANCED, sorceress.GetLevelSkill(Skill.Secondary.NAVIGATION));
            Assert.Equal(Skill.Level.BASIC, sorceress.GetLevelSkill(Skill.Secondary.WISDOM));
            Assert.True(sorceress.HaveSpellBook());
            Assert.True(sorceress.HaveSpell(Skill.Primary.GetInitialSpell(Race.SORC)));
            Assert.Equal(30u, sorceress.GetSpellPoints());

            // Wizard: 0/1/2/2; Warlock: 0/0/3/2.
            Heroes wizard = new(Heroes.SOLMYR, Race.WZRD);
            Assert.Equal(1, wizard.GetDefense());
            Assert.Equal(2, wizard.GetPower());
            Assert.Equal(2, wizard.GetKnowledge());
            Assert.True(wizard.HaveSpell(17));

            Heroes warlock = new(Heroes.SANDRO, Race.WRLK);
            Assert.Equal(3, warlock.GetPower());
            Assert.Equal(2, warlock.GetKnowledge());
            Assert.True(warlock.HaveSpell(19));
            Assert.Equal(Skill.Level.ADVANCED, warlock.GetLevelSkill(Skill.Secondary.SCOUTING));

            Heroes necromancer = new(Heroes.SANDRO, Race.NECR);
            Assert.Equal(2, necromancer.GetPower());
            Assert.Equal(2, necromancer.GetKnowledge());
            Assert.True(necromancer.HaveSpell(10));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void HeroesConstructor_CreatesTheDefaultFactionArmy()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World.Get().GenerateUninitializedMap(8);

            (int HeroId, int Race, int FirstMonster, uint MinCount, uint MaxCount)[] races =
            [
                (Heroes.LORDKILBURN, Race.KNGT, Monster.Peasant, 30, 50),
                (Heroes.THUNDAX, Race.BARB, Monster.Goblin, 15, 25),
                (Heroes.GEM, Race.SORC, Monster.Sprite, 10, 20),
                (Heroes.SANDRO, Race.WRLK, Monster.Centaur, 6, 10),
                (Heroes.SOLMYR, Race.WZRD, Monster.Halfling, 6, 10),
                (Heroes.VESPER, Race.NECR, Monster.Skeleton, 6, 10),
            ];

            foreach ((int heroId, int race, int firstMonster, uint minCount, uint maxCount) in races)
            {
                Heroes hero = new(heroId, race);
                Army army = hero.GetArmy();
                Assert.True(army.IsValid());
                Assert.InRange(army.GetOccupiedSlotCount(), 1u, 2u);
                uint firstCount = army.GetCountMonsters(firstMonster);
                Assert.InRange(firstCount, minCount, maxCount);

                // The first stack is always the level 1 dwelling monster.
                Assert.Equal(firstMonster, army.GetTroop(0).GetId());

                // The second stack (when rolled 2..10) is the level 2 dwelling monster.
                if (army.GetOccupiedSlotCount() == 2)
                {
                    int secondMonster = Monster.FromDwelling(race, Monster.DWELLING_MONSTER2).Id;
                    Assert.Equal(secondMonster, army.GetTroop(1).GetId());
                    uint min2 = secondMonster is Monster.Archer or Monster.Orc ? 3u : 2u;
                    uint max2 = secondMonster is Monster.Archer or Monster.Orc ? 5u : 4u;
                    Assert.InRange(army.GetTroop(1).GetCount(), min2, max2);
                }
            }

            // The commander is bound to the hero and Reset(false) gives a minimum army.
            Heroes knightHero = new(Heroes.LORDKILBURN, Race.KNGT);
            Assert.Same(knightHero, knightHero.GetArmy().GetCommander());
            knightHero.GetArmy().Clean();
            knightHero.GetArmy().Reset(false);
            Assert.Equal(1u, knightHero.GetArmy().GetOccupiedSlotCount());
            Assert.Equal(Monster.Peasant, knightHero.GetArmy().GetTroop(0).GetId());
            Assert.Equal(1u, knightHero.GetArmy().GetTroop(0).GetCount());
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void DebugHero_HasTheSpecialInventoryAndSkills()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World.Get().GenerateUninitializedMap(8);

            Heroes debug = new(Heroes.DEBUG_HERO, Race.KNGT);
            Assert.Equal(2, debug.GetAttack());
            Assert.Equal(2, debug.GetDefense());
            Assert.Equal(777u, debug.GetExperience());
            Assert.Equal(120u, debug.GetSpellPoints());
            Assert.Equal(Skill.Level.ADVANCED, debug.GetLevelSkill(Skill.Secondary.PATHFINDING));
            Assert.Equal(Skill.Level.ADVANCED, debug.GetLevelSkill(Skill.Secondary.LOGISTICS));
            Assert.Equal(Skill.Level.BASIC, debug.GetLevelSkill(Skill.Secondary.SCOUTING));
            Assert.Equal(Skill.Level.BASIC, debug.GetLevelSkill(Skill.Secondary.MYSTICISM));

            Army army = debug.GetArmy();
            Assert.Equal(2u, army.GetOccupiedSlotCount());
            Assert.Equal(Monster.BlackDragon, army.GetTroop(0).GetId());
            Assert.Equal(2u, army.GetTroop(0).GetCount());
            Assert.Equal(Monster.RedDragon, army.GetTroop(1).GetId());
            Assert.Equal(3u, army.GetTroop(1).GetCount());

            // Note: HeroBase::HaveSpellBook() checks the MAGIC_BOOK artifact only; the debug hero's
            // 5 starting artifacts do not include it (heroes.cpp:255-280).
            Assert.Equal(5u, debug.GetBagArtifacts().CountArtifacts());

            // Debug hero has advanced Logistics (20% bonus); the slowest troop is Red Dragon
            // (FAST, 1300 base) -> 1300 + 20 * 1300 / 100 = 1560 move points.
            Assert.Equal(1560u, debug.GetMaxMovePoints(false));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetMaxMovePoints_AppliesLogisticsAndNavigation()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World.Get().GenerateUninitializedMap(8);
            Heroes hero = new(Heroes.LORDKILBURN, Race.KNGT);
            hero.GetArmy().Clean();
            hero.GetArmy().GetTroop(0).Set(Monster.Peasant, 1);

            Assert.Equal(1000u, hero.GetMaxMovePoints(false));
            Assert.Equal(1500u, hero.GetMaxMovePoints(true));

            // Logistics ADVANCED (20) -> 1000 + 20 * 1000 / 100 = 1200.
            hero.SetSecondarySkill(Skill.Secondary.LOGISTICS, Skill.Level.ADVANCED, 0);
            Assert.Equal(1200u, hero.GetMaxMovePoints(false));

            // Logistics EXPERT (30) -> 1300.
            hero.SetSecondarySkill(Skill.Secondary.LOGISTICS, Skill.Level.EXPERT, 0);
            Assert.Equal(1300u, hero.GetMaxMovePoints(false));

            // Navigation special cases: 33 -> *4/3 (2000), 66 -> *5/3 (2500), 100 -> +100% (3000).
            hero.SetSecondarySkill(Skill.Secondary.NAVIGATION, Skill.Level.BASIC, 0);
            Assert.Equal(2000u, hero.GetMaxMovePoints(true));
            hero.SetSecondarySkill(Skill.Secondary.NAVIGATION, Skill.Level.ADVANCED, 0);
            Assert.Equal(2500u, hero.GetMaxMovePoints(true));
            hero.SetSecondarySkill(Skill.Secondary.NAVIGATION, Skill.Level.EXPERT, 0);
            Assert.Equal(3000u, hero.GetMaxMovePoints(true));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void ExperienceLevelBoundaries_MatchTheReferenceTable()
    {
        Assert.Equal(0u, Heroes.GetExperienceFromLevel(0));
        Assert.Equal(1000u, Heroes.GetExperienceFromLevel(1));
        Assert.Equal(2000u, Heroes.GetExperienceFromLevel(2));
        Assert.Equal(3200u, Heroes.GetExperienceFromLevel(3));

        Assert.Equal(1, Heroes.GetLevelFromExperience(0));
        Assert.Equal(1, Heroes.GetLevelFromExperience(999));
        Assert.Equal(2, Heroes.GetLevelFromExperience(1000));
        Assert.Equal(2, Heroes.GetLevelFromExperience(1999));
        Assert.Equal(3, Heroes.GetLevelFromExperience(2000));
        Assert.Equal(3, Heroes.GetLevelFromExperience(3199));
        Assert.Equal(4, Heroes.GetLevelFromExperience(3200));
    }

    [Fact]
    public void MonsterFromDwelling_MapsRacesAndDwellings()
    {
        Assert.Equal(Monster.Peasant, Monster.FromDwelling(Race.KNGT, Monster.DWELLING_MONSTER1).Id);
        Assert.Equal(Monster.Goblin, Monster.FromDwelling(Race.BARB, Monster.DWELLING_MONSTER1).Id);
        Assert.Equal(Monster.Sprite, Monster.FromDwelling(Race.SORC, Monster.DWELLING_MONSTER1).Id);
        Assert.Equal(Monster.Centaur, Monster.FromDwelling(Race.WRLK, Monster.DWELLING_MONSTER1).Id);
        Assert.Equal(Monster.Halfling, Monster.FromDwelling(Race.WZRD, Monster.DWELLING_MONSTER1).Id);
        Assert.Equal(Monster.Skeleton, Monster.FromDwelling(Race.NECR, Monster.DWELLING_MONSTER1).Id);

        Assert.Equal(Monster.Archer, Monster.FromDwelling(Race.KNGT, Monster.DWELLING_MONSTER2).Id);
        Assert.Equal(Monster.Orc, Monster.FromDwelling(Race.BARB, Monster.DWELLING_MONSTER2).Id);
        Assert.Equal(Monster.Dwarf, Monster.FromDwelling(Race.SORC, Monster.DWELLING_MONSTER2).Id);
        Assert.Equal(Monster.Gargoyle, Monster.FromDwelling(Race.WRLK, Monster.DWELLING_MONSTER2).Id);
        Assert.Equal(Monster.Boar, Monster.FromDwelling(Race.WZRD, Monster.DWELLING_MONSTER2).Id);
        Assert.Equal(Monster.Zombie, Monster.FromDwelling(Race.NECR, Monster.DWELLING_MONSTER2).Id);

        Assert.Equal(Monster.Crusader, Monster.FromDwelling(Race.KNGT, Monster.DWELLING_UPGRADE6).Id);
        Assert.Equal(Monster.BlackDragon, Monster.FromDwelling(Race.WRLK, Monster.DWELLING_UPGRADE7).Id);
        Assert.Equal(Monster.Titan, Monster.FromDwelling(Race.WZRD, Monster.DWELLING_UPGRADE7).Id);
        Assert.Equal(Monster.BoneDragon, Monster.FromDwelling(Race.NECR, Monster.DWELLING_UPGRADE7).Id);
        Assert.Equal(Monster.Unknown, Monster.FromDwelling(Race.KNGT, 1).Id);
        Assert.Equal(Monster.Unknown, Monster.FromDwelling(Race.MULT, Monster.DWELLING_MONSTER1).Id);
    }
}

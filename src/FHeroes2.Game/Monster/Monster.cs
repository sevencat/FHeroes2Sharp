namespace FHeroes2.Game;

/// <summary>
/// <c>Monster::MonsterType</c> (fheroes2 <c>src/fheroes2/monster/monster.h:53-134</c>):
/// monster ids 0..71. 1..66 are the real creatures in troop order, 67..71 the editor random
/// monster entries. The values are stored in save files and used by
/// <c>populateMonsters</c> (map_object_info.cpp:5961-6013), so the order is fixed.
/// </summary>
public static class Monster
{
    public const int Unknown = 0;
    public const int Peasant = 1;
    public const int Archer = 2;
    public const int Ranger = 3;
    public const int Pikeman = 4;
    public const int VeteranPikeman = 5;
    public const int Swordsman = 6;
    public const int MasterSwordsman = 7;
    public const int Cavalry = 8;
    public const int Champion = 9;
    public const int Paladin = 10;
    public const int Crusader = 11;
    public const int Goblin = 12;
    public const int Orc = 13;
    public const int OrcChief = 14;
    public const int Wolf = 15;
    public const int Ogre = 16;
    public const int OgreLord = 17;
    public const int Troll = 18;
    public const int WarTroll = 19;
    public const int Cyclops = 20;
    public const int Sprite = 21;
    public const int Dwarf = 22;
    public const int BattleDwarf = 23;
    public const int Elf = 24;
    public const int GrandElf = 25;
    public const int Druid = 26;
    public const int GreaterDruid = 27;
    public const int Unicorn = 28;
    public const int Phoenix = 29;
    public const int Centaur = 30;
    public const int Gargoyle = 31;
    public const int Griffin = 32;
    public const int Minotaur = 33;
    public const int MinotaurKing = 34;
    public const int Hydra = 35;
    public const int GreenDragon = 36;
    public const int RedDragon = 37;
    public const int BlackDragon = 38;
    public const int Halfling = 39;
    public const int Boar = 40;
    public const int IronGolem = 41;
    public const int SteelGolem = 42;
    public const int Roc = 43;
    public const int Mage = 44;
    public const int Archmage = 45;
    public const int Giant = 46;
    public const int Titan = 47;
    public const int Skeleton = 48;
    public const int Zombie = 49;
    public const int MutantZombie = 50;
    public const int Mummy = 51;
    public const int RoyalMummy = 52;
    public const int Vampire = 53;
    public const int VampireLord = 54;
    public const int Lich = 55;
    public const int PowerLich = 56;
    public const int BoneDragon = 57;
    public const int Rogue = 58;
    public const int Nomad = 59;
    public const int Ghost = 60;
    public const int Genie = 61;
    public const int Medusa = 62;
    public const int EarthElement = 63;
    public const int AirElement = 64;
    public const int FireElement = 65;
    public const int WaterElement = 66;

    /// <summary>Editor-related monsters (monster.h:125-131).</summary>
    public const int RandomMonster = 67;
    public const int RandomMonsterLevel1 = 68;
    public const int RandomMonsterLevel2 = 69;
    public const int RandomMonsterLevel3 = 70;
    public const int RandomMonsterLevel4 = 71;
    public const int MonsterCount = 72;

    // Castle dwelling bit flags (castle.h:94-104) used by Monster::FromDwelling.
    public const uint DWELLING_MONSTER1 = 0x00100000;
    public const uint DWELLING_MONSTER2 = 0x00200000;
    public const uint DWELLING_MONSTER3 = 0x00400000;
    public const uint DWELLING_MONSTER4 = 0x00800000;
    public const uint DWELLING_MONSTER5 = 0x01000000;
    public const uint DWELLING_MONSTER6 = 0x02000000;
    public const uint DWELLING_UPGRADE2 = 0x04000000;
    public const uint DWELLING_UPGRADE3 = 0x08000000;
    public const uint DWELLING_UPGRADE4 = 0x10000000;
    public const uint DWELLING_UPGRADE5 = 0x20000000;
    public const uint DWELLING_UPGRADE6 = 0x40000000;
    public const uint DWELLING_UPGRADE7 = 0x80000000;

    /// <summary>
    /// <c>Monster::FromDwelling( race, dwelling )</c> (monster.cpp:338-570): the monster of a
    /// race dwelling; Unknown when the race or dwelling is not valid.
    /// </summary>
    public static MonsterInstance FromDwelling(int race, uint dwelling) => dwelling switch
    {
        DWELLING_MONSTER1 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Peasant),
            Maps.Race.BARB => new MonsterInstance(Goblin),
            Maps.Race.SORC => new MonsterInstance(Sprite),
            Maps.Race.WRLK => new MonsterInstance(Centaur),
            Maps.Race.WZRD => new MonsterInstance(Halfling),
            Maps.Race.NECR => new MonsterInstance(Skeleton),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_MONSTER2 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Archer),
            Maps.Race.BARB => new MonsterInstance(Orc),
            Maps.Race.SORC => new MonsterInstance(Dwarf),
            Maps.Race.WRLK => new MonsterInstance(Gargoyle),
            Maps.Race.WZRD => new MonsterInstance(Boar),
            Maps.Race.NECR => new MonsterInstance(Zombie),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE2 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Ranger),
            Maps.Race.BARB => new MonsterInstance(OrcChief),
            Maps.Race.SORC => new MonsterInstance(BattleDwarf),
            Maps.Race.WRLK => new MonsterInstance(Gargoyle),
            Maps.Race.WZRD => new MonsterInstance(Boar),
            Maps.Race.NECR => new MonsterInstance(MutantZombie),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_MONSTER3 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Pikeman),
            Maps.Race.BARB => new MonsterInstance(Wolf),
            Maps.Race.SORC => new MonsterInstance(Elf),
            Maps.Race.WRLK => new MonsterInstance(Griffin),
            Maps.Race.WZRD => new MonsterInstance(IronGolem),
            Maps.Race.NECR => new MonsterInstance(Mummy),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE3 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(VeteranPikeman),
            Maps.Race.BARB => new MonsterInstance(Wolf),
            Maps.Race.SORC => new MonsterInstance(GrandElf),
            Maps.Race.WRLK => new MonsterInstance(Griffin),
            Maps.Race.WZRD => new MonsterInstance(SteelGolem),
            Maps.Race.NECR => new MonsterInstance(RoyalMummy),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_MONSTER4 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Swordsman),
            Maps.Race.BARB => new MonsterInstance(Ogre),
            Maps.Race.SORC => new MonsterInstance(Druid),
            Maps.Race.WRLK => new MonsterInstance(Minotaur),
            Maps.Race.WZRD => new MonsterInstance(Roc),
            Maps.Race.NECR => new MonsterInstance(Vampire),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE4 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(MasterSwordsman),
            Maps.Race.BARB => new MonsterInstance(OgreLord),
            Maps.Race.SORC => new MonsterInstance(GreaterDruid),
            Maps.Race.WRLK => new MonsterInstance(MinotaurKing),
            Maps.Race.WZRD => new MonsterInstance(Roc),
            Maps.Race.NECR => new MonsterInstance(VampireLord),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_MONSTER5 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Cavalry),
            Maps.Race.BARB => new MonsterInstance(Troll),
            Maps.Race.SORC => new MonsterInstance(Unicorn),
            Maps.Race.WRLK => new MonsterInstance(Hydra),
            Maps.Race.WZRD => new MonsterInstance(Mage),
            Maps.Race.NECR => new MonsterInstance(Lich),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE5 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Champion),
            Maps.Race.BARB => new MonsterInstance(WarTroll),
            Maps.Race.SORC => new MonsterInstance(Unicorn),
            Maps.Race.WRLK => new MonsterInstance(Hydra),
            Maps.Race.WZRD => new MonsterInstance(Archmage),
            Maps.Race.NECR => new MonsterInstance(PowerLich),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_MONSTER6 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Paladin),
            Maps.Race.BARB => new MonsterInstance(Cyclops),
            Maps.Race.SORC => new MonsterInstance(Phoenix),
            Maps.Race.WRLK => new MonsterInstance(GreenDragon),
            Maps.Race.WZRD => new MonsterInstance(Giant),
            Maps.Race.NECR => new MonsterInstance(BoneDragon),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE6 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Crusader),
            Maps.Race.BARB => new MonsterInstance(Cyclops),
            Maps.Race.SORC => new MonsterInstance(Phoenix),
            Maps.Race.WRLK => new MonsterInstance(RedDragon),
            Maps.Race.WZRD => new MonsterInstance(Titan),
            Maps.Race.NECR => new MonsterInstance(BoneDragon),
            _ => new MonsterInstance(Unknown),
        },
        DWELLING_UPGRADE7 => race switch
        {
            Maps.Race.KNGT => new MonsterInstance(Crusader),
            Maps.Race.BARB => new MonsterInstance(Cyclops),
            Maps.Race.SORC => new MonsterInstance(Phoenix),
            Maps.Race.WRLK => new MonsterInstance(BlackDragon),
            Maps.Race.WZRD => new MonsterInstance(Titan),
            Maps.Race.NECR => new MonsterInstance(BoneDragon),
            _ => new MonsterInstance(Unknown),
        },
        _ => new MonsterInstance(Unknown),
    };
}

/// <summary>
/// The <c>Monster</c> instance methods needed by <c>maps_tiles_helper.cpp</c>
/// (fheroes2 <c>src/fheroes2/monster/monster.h:53-330</c>). The class is a plain value type in
/// the reference; here the monster id is the only state. The full monster data table (battle
/// stats, growth, level) belongs to M5; the level table below is taken from
/// <c>monster_info.cpp:306-391</c> (<c>generalStats.level</c>) so <see cref="GetRndSize"/> matches.
/// </summary>
public readonly struct MonsterInstance
{
    public readonly int Id;

    public MonsterInstance(int id)
    {
        Id = id;
    }

    /// <summary><c>Monster::isValid()</c> (monster.h:222-225).</summary>
    public bool IsValid => Id != Monster.Unknown && Id < Monster.MonsterCount && Id < Monster.RandomMonster;

    /// <summary><c>Monster::isRandomMonster()</c> (monster.h:227-230).</summary>
    public bool IsRandomMonster => Id >= Monster.RandomMonster && Id <= Monster.RandomMonsterLevel4;

    /// <summary><c>Monster::isElemental()</c> (monster.h:232-235; monster_info.cpp:531-557: the four elementals only).</summary>
    public bool IsElemental => Id is Monster.EarthElement or Monster.AirElement or Monster.FireElement or Monster.WaterElement;

    /// <summary><c>Monster::GetSpriteIndex()</c> (monster.h:301-304).</summary>
    public uint GetSpriteIndex() => Id > Monster.Unknown ? (uint)(Id - 1) : 0u;

    /// <summary><c>Monster::GetMonsterLevel()</c> (monster.h:209-212): <c>generalStats.level</c> (monster_info.cpp:306-391).</summary>
    public int GetMonsterLevel() => LevelTable[Math.Clamp(Id, 0, Monster.MonsterCount - 1)];

    /// <summary><c>Monster::GetAttack()</c> (monster.cpp:116-119): <c>battleStats.attack</c>.</summary>
    public uint GetAttack() => MonsterInfo.GetMonsterData(Id).BattleStats.Attack;

    /// <summary><c>Monster::GetDefense()</c> (monster.cpp:121-124): <c>battleStats.defense</c>.</summary>
    public uint GetDefense() => MonsterInfo.GetMonsterData(Id).BattleStats.Defense;

    /// <summary><c>Monster::GetDamageMin()</c> (monster.h:182-185): <c>battleStats.damageMin</c>.</summary>
    public uint GetDamageMin() => MonsterInfo.GetMonsterData(Id).BattleStats.DamageMin;

    /// <summary><c>Monster::GetDamageMax()</c> (monster.h:187-190): <c>battleStats.damageMax</c>.</summary>
    public uint GetDamageMax() => MonsterInfo.GetMonsterData(Id).BattleStats.DamageMax;

    /// <summary><c>Monster::GetHitPoints()</c> (monster.h:194-197): <c>battleStats.hp</c>.</summary>
    public uint GetHitPoints() => MonsterInfo.GetMonsterData(Id).BattleStats.Hp;

    /// <summary><c>Monster::GetSpeed()</c> (monster.h:199-202): <c>battleStats.speed</c>.</summary>
    public uint GetSpeed() => MonsterInfo.GetMonsterData(Id).BattleStats.Speed;

    /// <summary><c>Monster::GetShots()</c> (monster.cpp:141-144): <c>battleStats.shots</c>.</summary>
    public uint GetShots() => MonsterInfo.GetMonsterData(Id).BattleStats.Shots;

    /// <summary><c>Monster::isAllowUpgrade()</c> (monster.h:257-260): <c>id != GetUpgrade().id</c>.</summary>
    public bool IsAllowUpgrade() => Id != GetUpgrade().Id;

    /// <summary><c>Monster::isArchers()</c> (monster.h:252-255): <c>GetShots() &gt; 0</c>.</summary>
    public bool IsArchers() => GetShots() > 0;

    /// <summary><c>Monster::isAbilityPresent</c> (monster.h:293, monster.cpp:222-225).</summary>
    public bool IsAbilityPresent(MonsterAbilityType abilityType)
    {
        foreach (MonsterAbility ability in MonsterInfo.GetMonsterData(Id).BattleStats.Abilities)
        {
            if (ability.Type == abilityType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Monster::isUndead()</c> (monster.h:237-240).</summary>
    public bool IsUndead() => IsAbilityPresent(MonsterAbilityType.UNDEAD);

    /// <summary><c>Monster::isAffectedByMorale()</c> (monster.h:287-291): <c>!(isUndead() || isElemental())</c>.</summary>
    public bool IsAffectedByMorale() => !(IsUndead() || IsElemental);

    /// <summary>
    /// <c>Monster::GetMonsterStrength( int attack = -1, int defense = -1 )</c> (monster.cpp:146-163):
    /// <c>( 1.0 + attack * 0.1 + defense * 0.05 ) * battleStats.monsterBaseStrength</c>.
    /// </summary>
    public double GetMonsterStrength(int attack = -1, int defense = -1)
    {
        if (attack < 0)
        {
            attack = (int)GetAttack();
        }

        if (defense < 0)
        {
            defense = (int)GetDefense();
        }

        double attackDefense = 1.0 + attack * 0.1 + defense * 0.05;
        return attackDefense * MonsterInfo.GetMonsterData(Id).BattleStats.MonsterBaseStrength;
    }

    /// <summary><c>Monster::GetMonsterStrength()</c> without the attack / defense factor: the base strength (monster_info.cpp:45-132).</summary>
    public double GetBaseStrength() => MonsterInfo.GetMonsterData(Id).BattleStats.MonsterBaseStrength;

    // monster_info.cpp:306-391: the level column of monsterGeneralStats.
    private static readonly int[] LevelTable =
    [
        0, // Unknown
        1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, // Knight
        1, 2, 2, 3, 4, 4, 5, 5, 6, // Barbarian
        1, 2, 2, 3, 3, 4, 4, 5, 6, // Sorceress
        1, 2, 3, 4, 4, 5, 6, 6, 6, // Warlock
        1, 2, 3, 3, 4, 5, 5, 6, 6, // Wizard
        1, 2, 2, 3, 3, 4, 4, 5, 5, 6, // Necromancer
        1, 2, 3, 6, 4, // Rogue, Nomad, Ghost, Genie, Medusa
        4, 4, 4, 4, // Earth, Air, Fire, Water elementals
        0, 1, 2, 3, 4, // random monsters
    ];

    /// <summary><c>Monster::GetName()</c> (monster.cpp:782-785): <c>_( generalStats.untranslatedName )</c>.</summary>
    public string GetName(Assets.Localization.GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText(MonsterNames.Names[Math.Clamp(Id, 0, Monster.MonsterCount - 1)]);
    }

    /// <summary><c>Monster::GetMultiName()</c> (monster.cpp:787-790): <c>_( generalStats.untranslatedPluralName )</c>.</summary>
    public string GetMultiName(Assets.Localization.GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText(MonsterNames.PluralNames[Math.Clamp(Id, 0, Monster.MonsterCount - 1)]);
    }

    /// <summary><c>Monster::GetPluralName( uint32_t count )</c> (monster.cpp:792-796).</summary>
    public string GetPluralName(uint count, Assets.Localization.GameText? text = null)
    {
        text ??= Settings.Get().Text;
        int index = Math.Clamp(Id, 0, Monster.MonsterCount - 1);
        return count == 1 ? text.GetText(MonsterNames.Names[index]) : text.GetText(MonsterNames.PluralNames[index]);
    }

    /// <summary><c>Monster::GetUpgrade()</c> (monster.cpp:285-335): the upgraded monster or itself.</summary>
    public MonsterInstance GetUpgrade() => Id switch
    {
        Monster.Archer => new MonsterInstance(Monster.Ranger),
        Monster.Pikeman => new MonsterInstance(Monster.VeteranPikeman),
        Monster.Swordsman => new MonsterInstance(Monster.MasterSwordsman),
        Monster.Cavalry => new MonsterInstance(Monster.Champion),
        Monster.Paladin => new MonsterInstance(Monster.Crusader),
        Monster.Orc => new MonsterInstance(Monster.OrcChief),
        Monster.Ogre => new MonsterInstance(Monster.OgreLord),
        Monster.Troll => new MonsterInstance(Monster.WarTroll),
        Monster.Dwarf => new MonsterInstance(Monster.BattleDwarf),
        Monster.Elf => new MonsterInstance(Monster.GrandElf),
        Monster.Druid => new MonsterInstance(Monster.GreaterDruid),
        Monster.Zombie => new MonsterInstance(Monster.MutantZombie),
        Monster.Mummy => new MonsterInstance(Monster.RoyalMummy),
        Monster.Vampire => new MonsterInstance(Monster.VampireLord),
        Monster.Lich => new MonsterInstance(Monster.PowerLich),
        Monster.Minotaur => new MonsterInstance(Monster.MinotaurKing),
        Monster.GreenDragon => new MonsterInstance(Monster.RedDragon),
        Monster.RedDragon => new MonsterInstance(Monster.BlackDragon),
        Monster.IronGolem => new MonsterInstance(Monster.SteelGolem),
        Monster.Mage => new MonsterInstance(Monster.Archmage),
        Monster.Giant => new MonsterInstance(Monster.Titan),
        _ => this,
    };

    /// <summary><c>Monster::GetRNDSize()</c> (monster.cpp:165-223).</summary>
    public uint GetRndSize()
    {
        if (!IsValid)
        {
            return 0;
        }

        uint[] defaultArmySizePerLevel = [0, 50, 30, 25, 25, 12, 8];
        uint result;
        switch (Id)
        {
            case Monster.Peasant:
                result = 80;
                break;
            case Monster.Rogue:
                result = 40;
                break;
            case Monster.Pikeman:
            case Monster.VeteranPikeman:
            case Monster.Wolf:
            case Monster.Elf:
            case Monster.GrandElf:
                result = 30;
                break;
            case Monster.Gargoyle:
                result = 25;
                break;
            case Monster.Ghost:
            case Monster.Medusa:
                result = 20;
                break;
            case Monster.Minotaur:
            case Monster.MinotaurKing:
            case Monster.Roc:
            case Monster.Vampire:
            case Monster.VampireLord:
            case Monster.Unicorn:
                result = 16;
                break;
            case Monster.Cavalry:
            case Monster.Champion:
                result = 18;
                break;
            case Monster.Paladin:
            case Monster.Crusader:
            case Monster.Cyclops:
            case Monster.Phoenix:
                result = 12;
                break;
            default:
                result = defaultArmySizePerLevel[GetMonsterLevel()];
                break;
        }

        return result > 1 ? Core.Random.Rand.Get(result / 2, result) : 1u;
    }
}

/// <summary>
/// <c>Monster::LevelType</c> (monster.h:44-50) and <c>Monster::Rand</c> (monster.cpp:576-589,
/// <c>GetRandomUnitLevel</c> 591-690). The random monster tables are built once lazily.
/// </summary>
public static class MonsterRand
{
    public const int LEVEL_ANY = 0;
    public const int LEVEL_1 = 1;
    public const int LEVEL_2 = 2;
    public const int LEVEL_3 = 3;
    public const int LEVEL_4 = 4;

    private static List<int>[]? _monstersVec;

    /// <summary><c>Monster::GetRandomUnitLevel()</c> (monster.cpp:591-690).</summary>
    public static int GetRandomUnitLevel(int id)
    {
        switch (id)
        {
            case Monster.Peasant:
            case Monster.Archer:
            case Monster.Goblin:
            case Monster.Orc:
            case Monster.Sprite:
            case Monster.Centaur:
            case Monster.Halfling:
            case Monster.Skeleton:
            case Monster.Zombie:
            case Monster.Rogue:
            case Monster.RandomMonsterLevel1:
                return LEVEL_1;

            case Monster.Ranger:
            case Monster.Pikeman:
            case Monster.VeteranPikeman:
            case Monster.OrcChief:
            case Monster.Wolf:
            case Monster.Dwarf:
            case Monster.BattleDwarf:
            case Monster.Elf:
            case Monster.GrandElf:
            case Monster.Gargoyle:
            case Monster.Boar:
            case Monster.IronGolem:
            case Monster.MutantZombie:
            case Monster.Mummy:
            case Monster.Nomad:
            case Monster.RandomMonsterLevel2:
                return LEVEL_2;

            case Monster.Swordsman:
            case Monster.MasterSwordsman:
            case Monster.Cavalry:
            case Monster.Champion:
            case Monster.Ogre:
            case Monster.OgreLord:
            case Monster.Troll:
            case Monster.WarTroll:
            case Monster.Druid:
            case Monster.GreaterDruid:
            case Monster.Griffin:
            case Monster.Minotaur:
            case Monster.MinotaurKing:
            case Monster.SteelGolem:
            case Monster.Roc:
            case Monster.Mage:
            case Monster.Archmage:
            case Monster.RoyalMummy:
            case Monster.Vampire:
            case Monster.VampireLord:
            case Monster.Lich:
            case Monster.Ghost:
            case Monster.Medusa:
            case Monster.EarthElement:
            case Monster.AirElement:
            case Monster.FireElement:
            case Monster.WaterElement:
            case Monster.RandomMonsterLevel3:
                return LEVEL_3;

            case Monster.Paladin:
            case Monster.Crusader:
            case Monster.Cyclops:
            case Monster.Unicorn:
            case Monster.Phoenix:
            case Monster.Hydra:
            case Monster.GreenDragon:
            case Monster.RedDragon:
            case Monster.BlackDragon:
            case Monster.Giant:
            case Monster.Titan:
            case Monster.PowerLich:
            case Monster.BoneDragon:
            case Monster.Genie:
            case Monster.RandomMonsterLevel4:
                return LEVEL_4;

            case Monster.RandomMonster:
                switch (Core.Random.Rand.Get(0u, 3u))
                {
                    case 1:
                        return LEVEL_2;
                    case 2:
                        return LEVEL_3;
                    case 3:
                        return LEVEL_4;
                    default:
                        return LEVEL_1;
                }

            default:
                return LEVEL_ANY;
        }
    }

    /// <summary><c>Monster::Rand( const LevelType type )</c> (monster.cpp:576-589).</summary>
    public static int Rand(int type)
    {
        if (type == LEVEL_ANY)
        {
            return (int)Core.Random.Rand.Get((uint)Monster.Peasant, (uint)Monster.WaterElement);
        }

        if (_monstersVec is null)
        {
            List<int>[] vec =
            [
                [],
                [],
                [],
                [],
            ];
            for (int i = Monster.Peasant; i <= Monster.WaterElement; ++i)
            {
                int level = GetRandomUnitLevel(i);
                if (level > LEVEL_ANY)
                {
                    vec[level - 1].Add(i);
                }
            }

            _monstersVec = vec;
        }

        List<int> table = _monstersVec[type - 1];
        return table[(int)Core.Random.Rand.Get(0u, (uint)(table.Count - 1))];
    }
}

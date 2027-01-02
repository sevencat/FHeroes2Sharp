namespace FHeroes2.Game;

/// <summary><c>Speed::*</c> (fheroes2 <c>src/fheroes2/kingdom/speed.h:30-42</c>).</summary>
public static partial class SpeedType
{
    public const uint STANDING = 0;
    public const uint CRAWLING = 1;
    public const uint VERYSLOW = 2;
    public const uint SLOW = 3;
    public const uint AVERAGE = 4;
    public const uint FAST = 5;
    public const uint VERYFAST = 6;
    public const uint ULTRAFAST = 7;
    public const uint BLAZING = 8;
    public const uint INSTANT = 9;
}

/// <summary>
/// <c>fheroes2::MonsterAbilityType</c> (fheroes2 <c>src/fheroes2/monster/monster_info.h:35-72</c>).
/// </summary>
public enum MonsterAbilityType
{
    NONE = 0,
    DOUBLE_HEX_SIZE,
    FLYING,
    DRAGON,
    EARTH_CREATURE,
    AIR_CREATURE,
    FIRE_CREATURE,
    WATER_CREATURE,
    UNDEAD,
    ELEMENTAL,
    DOUBLE_SHOOTING,
    DOUBLE_MELEE_ATTACK,
    DOUBLE_DAMAGE_TO_UNDEAD,
    MAGIC_RESISTANCE,
    MIND_SPELL_IMMUNITY,
    ELEMENTAL_SPELL_IMMUNITY,
    FIRE_SPELL_IMMUNITY,
    COLD_SPELL_IMMUNITY,
    IMMUNE_TO_CERTAIN_SPELL,
    ELEMENTAL_SPELL_DAMAGE_REDUCTION,
    CERTAIN_SPELL_DAMAGE_REDUCTION,
    SPELL_CASTER,
    HP_REGENERATION,
    TWO_CELL_MELEE_ATTACK,
    UNLIMITED_RETALIATION,
    ALL_ADJACENT_CELL_MELEE_ATTACK,
    NO_MELEE_PENALTY,
    NO_ENEMY_RETALIATION,
    HP_DRAIN,
    AREA_SHOT,
    MORAL_DECREMENT,
    ENEMY_HALVING,
    SOUL_EATER,
}

/// <summary><c>fheroes2::MonsterWeaknessType</c> (monster_info.h:74-86).</summary>
public enum MonsterWeaknessType
{
    NONE = 0,
    DOUBLE_DAMAGE_FROM_EARTH_CREATURES,
    DOUBLE_DAMAGE_FROM_AIR_CREATURES,
    DOUBLE_DAMAGE_FROM_FIRE_CREATURES,
    DOUBLE_DAMAGE_FROM_WATER_CREATURES,
    DOUBLE_DAMAGE_FROM_FIRE_SPELLS,
    DOUBLE_DAMAGE_FROM_COLD_SPELLS,
    EXTRA_DAMAGE_FROM_CERTAIN_SPELL,
}

/// <summary><c>fheroes2::MonsterAbility</c> (monster_info.h:88-121).</summary>
public readonly struct MonsterAbility
{
    public readonly MonsterAbilityType Type;
    public readonly uint Percentage;
    public readonly uint Value;

    public MonsterAbility(MonsterAbilityType type, uint percentage = 0, uint value = 0)
    {
        Type = type;
        Percentage = percentage;
        Value = value;
    }
}

/// <summary><c>fheroes2::MonsterWeakness</c> (monster_info.h:123-161).</summary>
public readonly struct MonsterWeakness
{
    public readonly MonsterWeaknessType Type;
    public readonly uint Percentage;
    public readonly uint Value;

    public MonsterWeakness(MonsterWeaknessType type, uint percentage = 0, uint value = 0)
    {
        Type = type;
        Percentage = percentage;
        Value = value;
    }
}

/// <summary>
/// <c>fheroes2::MonsterBattleStats</c> (monster_info.h:163-177): the battle statistics of a
/// monster, the abilities / weaknesses and the derived <c>monsterBaseStrength</c>.
/// </summary>
public sealed class MonsterBattleStats
{
    public uint Attack;
    public uint Defense;
    public uint DamageMin;
    public uint DamageMax;
    public uint Hp;
    public uint Speed;
    public uint Shots;

    public double MonsterBaseStrength;

    public List<MonsterAbility> Abilities = [];
    public List<MonsterWeakness> Weaknesses = [];
}

/// <summary>
/// <c>fheroes2::MonsterData</c> (monster_info.h:203-225) as far as the battle statistics are
/// needed (<c>Monster::GetAttack/GetDefense/GetShots/GetMonsterStrength</c>). The ICN id, sounds,
/// binary frame file name and the general stats are ported with the battle/audio layer (M7/M10).
/// </summary>
public sealed class MonsterData
{
    public MonsterBattleStats BattleStats = new();
}

/// <summary>
/// <c>fheroes2::getMonsterData</c> and the monster data table (fheroes2
/// <c>src/fheroes2/monster/monster_info.cpp:45-132</c> <c>getMonsterBaseStrength</c>,
/// <c>:134-569</c> <c>populateMonsterData</c>, <c>:597-609</c> <c>getMonsterData</c>).
/// The data is built lazily like the reference; <c>MonsterData.cs</c> also carries the
/// <c>Monster::GetMonsterStrength</c> / <c>Troop::GetStrength</c> formulas (monster.cpp:146-163,
/// army_troop.cpp:76-86).
/// </summary>
public static class MonsterInfo
{
    private static readonly object PopulateLock = new();
    private static MonsterData[]? _monsterData;

    /// <summary><c>fheroes2::getMonsterData( int )</c> (monster_info.cpp:597-609).</summary>
    public static MonsterData GetMonsterData(int monsterId)
    {
        MonsterData[] data = _monsterData ?? PopulateLocked();
        System.Diagnostics.Debug.Assert(monsterId >= 0 && monsterId < data.Length);
        if (monsterId < 0 || monsterId >= data.Length)
        {
            return data[0];
        }

        return data[monsterId];
    }

    private static MonsterData[] PopulateLocked()
    {
        lock (PopulateLock)
        {
            return _monsterData ??= PopulateMonsterData();
        }
    }

    /// <summary><c>getMonsterBaseStrength</c> (monster_info.cpp:45-132).</summary>
    private static double GetMonsterBaseStrength(MonsterBattleStats battleStats)
    {
        List<MonsterAbility> abilities = battleStats.Abilities;

        double effectiveHP = battleStats.Hp * (HasAbility(abilities, MonsterAbilityType.NO_ENEMY_RETALIATION) ? 1.4 : 1.0);
        bool isArchers = battleStats.Shots > 0;

        double damagePotential = (battleStats.DamageMin + battleStats.DamageMax) / 2.0;

        if (HasAbility(abilities, MonsterAbilityType.DOUBLE_SHOOTING))
        {
            // How can it be that this ability is assigned not to a shooter?
            System.Diagnostics.Debug.Assert(isArchers);
            damagePotential *= 2;
        }
        else if (HasAbility(abilities, MonsterAbilityType.DOUBLE_MELEE_ATTACK))
        {
            // Melee attacker will lose potential on second attack after retaliation
            damagePotential *= HasAbility(abilities, MonsterAbilityType.NO_ENEMY_RETALIATION) ? 2 : 1.75;
        }

        if (HasAbility(abilities, MonsterAbilityType.DOUBLE_DAMAGE_TO_UNDEAD))
        {
            damagePotential *= 1.15; // 15% of all Monsters are Undead, deals double damage.
        }

        if (HasAbility(abilities, MonsterAbilityType.TWO_CELL_MELEE_ATTACK))
        {
            damagePotential *= 1.2;
        }

        if (HasAbility(abilities, MonsterAbilityType.UNLIMITED_RETALIATION))
        {
            damagePotential *= 1.25;
        }

        if (HasAbility(abilities, MonsterAbilityType.ALL_ADJACENT_CELL_MELEE_ATTACK) || HasAbility(abilities, MonsterAbilityType.AREA_SHOT))
        {
            damagePotential *= 1.3;
        }

        double monsterSpecial = 1.0;

        if (isArchers)
        {
            monsterSpecial += HasAbility(abilities, MonsterAbilityType.NO_MELEE_PENALTY) ? 0.5 : 0.4;
        }

        if (HasAbility(abilities, MonsterAbilityType.FLYING))
        {
            monsterSpecial += 0.3;
        }

        if (HasAbility(abilities, MonsterAbilityType.ENEMY_HALVING))
        {
            monsterSpecial += 1;
        }

        if (HasAbility(abilities, MonsterAbilityType.SOUL_EATER))
        {
            monsterSpecial += 2;
        }

        if (HasAbility(abilities, MonsterAbilityType.HP_DRAIN))
        {
            monsterSpecial += 0.3;
        }

        foreach (MonsterAbility ability in abilities)
        {
            if (ability.Type != MonsterAbilityType.SPELL_CASTER)
            {
                continue;
            }

            // This is a tricky evaluation. Spell casting ability depends on a type of spell and chance to inflict the spell.
            switch (ability.Value)
            {
                case Spell.PARALYZE:
                case Spell.BLIND:
                case Spell.PETRIFY:
                    monsterSpecial += ability.Percentage / 100.0;
                    break;
                case Spell.DISPEL:
                case Spell.CURSE:
                    // These spell are very weak and do not impact much during battle.
                    monsterSpecial += ability.Percentage / 100.0 / 10.0;
                    break;
                default:
                    // Did you add a new spell casting ability? Add the logic above!
                    System.Diagnostics.Debug.Assert(false);
                    break;
            }

            break; // std::find returns the first matching ability.
        }

        // Higher speed gives initiative advantage/first attack. Remap speed value to -0.2...+0.15, AVERAGE is 0
        // Punish slow speeds more as unit won't participate in first rounds and slows down strategic army
        int speedDiff = (int)battleStats.Speed - (int)SpeedType.AVERAGE;
        monsterSpecial += speedDiff < 0 ? speedDiff * 0.1 : speedDiff * 0.05;

        // Additional HP and Damage effectiveness diminishes with every combat round; strictly x4 HP == x2 unit count
        return Math.Sqrt(damagePotential * effectiveHP) * monsterSpecial;
    }

    /// <summary><c>fheroes2::isAbilityPresent</c> (monster_info.cpp:942-945).</summary>
    private static bool HasAbility(List<MonsterAbility> abilities, MonsterAbilityType abilityType)
    {
        foreach (MonsterAbility ability in abilities)
        {
            if (ability.Type == abilityType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>populateMonsterData</c> (monster_info.cpp:134-569).</summary>
    private static MonsterData[] PopulateMonsterData()
    {
        const int VerySlow = (int)SpeedType.VERYSLOW;

        // attack | defense | damageMin | damageMax | hp | speed | shots
        (uint attack, uint defense, uint damageMin, uint damageMax, uint hp, uint speed, uint shots)[] table =
        [
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Unknown Monster
            (1, 1, 1, 1, 1, (uint)VerySlow, 0), // Peasant
            (5, 3, 2, 3, 10, (uint)VerySlow, 12), // Archer
            (5, 3, 2, 3, 10, (uint)SpeedType.AVERAGE, 24), // Ranger
            (5, 9, 3, 4, 15, (uint)SpeedType.AVERAGE, 0), // Pikeman
            (5, 9, 3, 4, 20, (uint)SpeedType.FAST, 0), // Veteran Pikeman
            (7, 9, 4, 6, 25, (uint)SpeedType.AVERAGE, 0), // Swordsman
            (7, 9, 4, 6, 30, (uint)SpeedType.FAST, 0), // Master Swordsman
            (10, 9, 5, 10, 30, (uint)SpeedType.VERYFAST, 0), // Cavalry
            (10, 9, 5, 10, 40, (uint)SpeedType.ULTRAFAST, 0), // Champion
            (11, 12, 10, 20, 50, (uint)SpeedType.FAST, 0), // Paladin
            (11, 12, 10, 20, 65, (uint)SpeedType.VERYFAST, 0), // Crusader
            (3, 1, 1, 2, 3, (uint)SpeedType.AVERAGE, 0), // Goblin
            (3, 4, 2, 3, 10, (uint)VerySlow, 8), // Orc
            (3, 4, 3, 4, 15, (uint)SpeedType.SLOW, 16), // Orc Chief
            (6, 2, 3, 5, 20, (uint)SpeedType.VERYFAST, 0), // Wolf
            (9, 5, 4, 6, 40, (uint)VerySlow, 0), // Ogre
            (9, 5, 5, 7, 60, (uint)SpeedType.AVERAGE, 0), // Ogre Lord
            (10, 5, 5, 7, 40, (uint)SpeedType.AVERAGE, 8), // Troll
            (10, 5, 7, 9, 40, (uint)SpeedType.FAST, 16), // War Troll
            (12, 9, 12, 24, 80, (uint)SpeedType.FAST, 0), // Cyclops
            (4, 2, 1, 2, 2, (uint)SpeedType.AVERAGE, 0), // Sprite
            (6, 5, 2, 4, 20, (uint)VerySlow, 0), // Dwarf
            (6, 6, 2, 4, 20, (uint)SpeedType.AVERAGE, 0), // Battle Dwarf
            (4, 3, 2, 3, 15, (uint)SpeedType.AVERAGE, 24), // Elf
            (5, 5, 2, 3, 15, (uint)SpeedType.VERYFAST, 24), // Grand Elf
            (7, 5, 5, 8, 25, (uint)SpeedType.FAST, 8), // Druid
            (7, 7, 5, 8, 25, (uint)SpeedType.VERYFAST, 16), // Greater Druid
            (10, 9, 7, 14, 40, (uint)SpeedType.FAST, 0), // Unicorn
            (12, 10, 20, 40, 100, (uint)SpeedType.ULTRAFAST, 0), // Phoenix
            (3, 1, 1, 2, 5, (uint)SpeedType.AVERAGE, 8), // Centaur
            (4, 7, 2, 3, 15, (uint)SpeedType.VERYFAST, 0), // Gargoyle
            (6, 6, 3, 5, 25, (uint)SpeedType.AVERAGE, 0), // Griffin
            (9, 8, 5, 10, 35, (uint)SpeedType.AVERAGE, 0), // Minotaur
            (9, 8, 5, 10, 45, (uint)SpeedType.VERYFAST, 0), // Minotaur King
            (8, 9, 6, 12, 75, (uint)VerySlow, 0), // Hydra
            (12, 12, 25, 50, 200, (uint)SpeedType.AVERAGE, 0), // Green Dragon
            (13, 13, 25, 50, 250, (uint)SpeedType.FAST, 0), // Red Dragon
            (14, 14, 25, 50, 300, (uint)SpeedType.VERYFAST, 0), // Black Dragon
            (2, 1, 1, 3, 3, (uint)SpeedType.SLOW, 12), // Halfling
            (5, 4, 2, 3, 15, (uint)SpeedType.VERYFAST, 0), // Boar
            (5, 10, 4, 5, 30, (uint)VerySlow, 0), // Iron Golem
            (7, 10, 4, 5, 35, (uint)SpeedType.SLOW, 0), // Steel Golem
            (7, 7, 4, 8, 40, (uint)SpeedType.AVERAGE, 0), // Roc
            (11, 7, 7, 9, 30, (uint)SpeedType.FAST, 12), // Mage
            (12, 8, 7, 9, 35, (uint)SpeedType.VERYFAST, 24), // Archmage
            (13, 10, 20, 30, 150, (uint)SpeedType.AVERAGE, 0), // Giant
            (15, 15, 20, 30, 300, (uint)SpeedType.VERYFAST, 24), // Titan
            (4, 3, 2, 3, 4, (uint)SpeedType.AVERAGE, 0), // Skeleton
            (5, 2, 2, 3, 15, (uint)VerySlow, 0), // Zombie
            (5, 2, 2, 3, 20, (uint)SpeedType.AVERAGE, 0), // Mutant Zombie
            (6, 6, 3, 4, 25, (uint)SpeedType.AVERAGE, 0), // Mummy
            (6, 6, 3, 4, 30, (uint)SpeedType.FAST, 0), // Royal Mummy
            (8, 6, 5, 7, 30, (uint)SpeedType.AVERAGE, 0), // Vampire
            (8, 6, 5, 7, 40, (uint)SpeedType.FAST, 0), // Vampire Lord
            (7, 12, 8, 10, 25, (uint)SpeedType.FAST, 12), // Lich
            (7, 13, 8, 10, 35, (uint)SpeedType.VERYFAST, 24), // Power Lich
            (11, 9, 25, 45, 150, (uint)SpeedType.AVERAGE, 0), // Bone Dragon
            (6, 1, 1, 2, 4, (uint)SpeedType.FAST, 0), // Rogue
            (7, 6, 2, 5, 20, (uint)SpeedType.VERYFAST, 0), // Nomad
            (8, 7, 4, 6, 20, (uint)SpeedType.FAST, 0), // Ghost
            (10, 9, 20, 30, 50, (uint)SpeedType.VERYFAST, 0), // Genie
            (8, 9, 6, 10, 35, (uint)SpeedType.AVERAGE, 0), // Medusa
            (8, 8, 4, 5, 50, (uint)SpeedType.SLOW, 0), // Earth Elemental
            (7, 7, 2, 8, 35, (uint)SpeedType.VERYFAST, 0), // Air Elemental
            (8, 6, 4, 6, 40, (uint)SpeedType.FAST, 0), // Fire Elemental
            (6, 8, 3, 7, 45, (uint)SpeedType.AVERAGE, 0), // Water Elemental
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Random Monster
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Random Monster 1
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Random Monster 2
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Random Monster 3
            (0, 0, 0, 0, 0, (uint)VerySlow, 0), // Random Monster 4
        ];

        System.Diagnostics.Debug.Assert(table.Length == Monster.MonsterCount);

        MonsterBattleStats[] battleStats = new MonsterBattleStats[Monster.MonsterCount];
        for (int i = 0; i < Monster.MonsterCount; ++i)
        {
            battleStats[i] = new MonsterBattleStats
            {
                Attack = table[i].attack,
                Defense = table[i].defense,
                DamageMin = table[i].damageMin,
                DamageMax = table[i].damageMax,
                Hp = table[i].hp,
                Speed = table[i].speed,
                Shots = table[i].shots,
            };
        }

        // Add monster abilities and weaknesses (monster_info.cpp:390-561). Weaknesses do not
        // affect the base strength but are kept for the battle layer.
        Add(Monster.Ranger, new MonsterAbility(MonsterAbilityType.DOUBLE_SHOOTING));
        Add(Monster.Cavalry, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Champion, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Paladin, new MonsterAbility(MonsterAbilityType.DOUBLE_MELEE_ATTACK));
        Add(Monster.Crusader, new MonsterAbility(MonsterAbilityType.DOUBLE_MELEE_ATTACK));
        Add(Monster.Crusader, new MonsterAbility(MonsterAbilityType.DOUBLE_DAMAGE_TO_UNDEAD));
        Add(Monster.Crusader, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.CURSE));
        Add(Monster.Crusader, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.MASSCURSE));
        Add(Monster.Wolf, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Wolf, new MonsterAbility(MonsterAbilityType.DOUBLE_MELEE_ATTACK));
        Add(Monster.Troll, new MonsterAbility(MonsterAbilityType.HP_REGENERATION));
        Add(Monster.WarTroll, new MonsterAbility(MonsterAbilityType.HP_REGENERATION));
        Add(Monster.Cyclops, new MonsterAbility(MonsterAbilityType.TWO_CELL_MELEE_ATTACK));
        Add(Monster.Cyclops, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 20, Spell.PARALYZE));
        Add(Monster.Sprite, new MonsterAbility(MonsterAbilityType.NO_ENEMY_RETALIATION));
        Add(Monster.Sprite, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Dwarf, new MonsterAbility(MonsterAbilityType.MAGIC_RESISTANCE, 25, 0));
        Add(Monster.BattleDwarf, new MonsterAbility(MonsterAbilityType.MAGIC_RESISTANCE, 25, 0));
        Add(Monster.Elf, new MonsterAbility(MonsterAbilityType.DOUBLE_SHOOTING));
        Add(Monster.GrandElf, new MonsterAbility(MonsterAbilityType.DOUBLE_SHOOTING));
        Add(Monster.Unicorn, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Unicorn, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 20, Spell.BLIND));
        Add(Monster.Phoenix, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Phoenix, new MonsterAbility(MonsterAbilityType.TWO_CELL_MELEE_ATTACK));
        Add(Monster.Phoenix, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Phoenix, new MonsterAbility(MonsterAbilityType.ELEMENTAL_SPELL_IMMUNITY));
        Add(Monster.Centaur, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Gargoyle, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Griffin, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Griffin, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Griffin, new MonsterAbility(MonsterAbilityType.UNLIMITED_RETALIATION));
        Add(Monster.Hydra, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Hydra, new MonsterAbility(MonsterAbilityType.ALL_ADJACENT_CELL_MELEE_ATTACK));
        Add(Monster.Hydra, new MonsterAbility(MonsterAbilityType.NO_ENEMY_RETALIATION));
        Add(Monster.GreenDragon, new MonsterAbility(MonsterAbilityType.DRAGON));
        Add(Monster.GreenDragon, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.GreenDragon, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.GreenDragon, new MonsterAbility(MonsterAbilityType.MAGIC_RESISTANCE, 100, 0));
        Add(Monster.GreenDragon, new MonsterAbility(MonsterAbilityType.TWO_CELL_MELEE_ATTACK));
        Add(Monster.RedDragon, new MonsterAbility(MonsterAbilityType.DRAGON));
        Add(Monster.RedDragon, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.RedDragon, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.RedDragon, new MonsterAbility(MonsterAbilityType.MAGIC_RESISTANCE, 100, 0));
        Add(Monster.RedDragon, new MonsterAbility(MonsterAbilityType.TWO_CELL_MELEE_ATTACK));
        Add(Monster.BlackDragon, new MonsterAbility(MonsterAbilityType.DRAGON));
        Add(Monster.BlackDragon, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.BlackDragon, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.BlackDragon, new MonsterAbility(MonsterAbilityType.MAGIC_RESISTANCE, 100, 0));
        Add(Monster.BlackDragon, new MonsterAbility(MonsterAbilityType.TWO_CELL_MELEE_ATTACK));
        Add(Monster.Boar, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.IronGolem, new MonsterAbility(MonsterAbilityType.ELEMENTAL_SPELL_DAMAGE_REDUCTION, 50, 0));
        Add(Monster.IronGolem, new MonsterAbility(MonsterAbilityType.CERTAIN_SPELL_DAMAGE_REDUCTION, 50, Spell.ARMAGEDDON));
        Add(Monster.SteelGolem, new MonsterAbility(MonsterAbilityType.ELEMENTAL_SPELL_DAMAGE_REDUCTION, 50, 0));
        Add(Monster.SteelGolem, new MonsterAbility(MonsterAbilityType.CERTAIN_SPELL_DAMAGE_REDUCTION, 50, Spell.ARMAGEDDON));
        Add(Monster.Roc, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Roc, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Mage, new MonsterAbility(MonsterAbilityType.NO_MELEE_PENALTY));
        Add(Monster.Archmage, new MonsterAbility(MonsterAbilityType.NO_MELEE_PENALTY));
        Add(Monster.Archmage, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 20, Spell.DISPEL));
        Add(Monster.Giant, new MonsterAbility(MonsterAbilityType.MIND_SPELL_IMMUNITY));
        Add(Monster.Titan, new MonsterAbility(MonsterAbilityType.NO_MELEE_PENALTY));
        Add(Monster.Titan, new MonsterAbility(MonsterAbilityType.MIND_SPELL_IMMUNITY));
        Add(Monster.Skeleton, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Zombie, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.MutantZombie, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Mummy, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Mummy, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 20, Spell.CURSE));
        Add(Monster.RoyalMummy, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.RoyalMummy, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 30, Spell.CURSE));
        Add(Monster.Vampire, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Vampire, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Vampire, new MonsterAbility(MonsterAbilityType.NO_ENEMY_RETALIATION));
        Add(Monster.VampireLord, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.VampireLord, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.VampireLord, new MonsterAbility(MonsterAbilityType.NO_ENEMY_RETALIATION));
        Add(Monster.VampireLord, new MonsterAbility(MonsterAbilityType.HP_DRAIN));
        Add(Monster.Lich, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Lich, new MonsterAbility(MonsterAbilityType.AREA_SHOT));
        Add(Monster.PowerLich, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.PowerLich, new MonsterAbility(MonsterAbilityType.AREA_SHOT));
        Add(Monster.BoneDragon, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.BoneDragon, new MonsterAbility(MonsterAbilityType.DRAGON));
        Add(Monster.BoneDragon, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.BoneDragon, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.BoneDragon, new MonsterAbility(MonsterAbilityType.MORAL_DECREMENT, 100, 1));
        Add(Monster.Rogue, new MonsterAbility(MonsterAbilityType.NO_ENEMY_RETALIATION));
        Add(Monster.Ghost, new MonsterAbility(MonsterAbilityType.SOUL_EATER));
        Add(Monster.Ghost, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Ghost, new MonsterAbility(MonsterAbilityType.UNDEAD));
        Add(Monster.Genie, new MonsterAbility(MonsterAbilityType.ENEMY_HALVING, 10, 0));
        Add(Monster.Genie, new MonsterAbility(MonsterAbilityType.FLYING));
        Add(Monster.Medusa, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));
        Add(Monster.Medusa, new MonsterAbility(MonsterAbilityType.SPELL_CASTER, 20, Spell.PETRIFY));
        Add(Monster.Nomad, new MonsterAbility(MonsterAbilityType.DOUBLE_HEX_SIZE));

        Add(Monster.AirElement, new MonsterAbility(MonsterAbilityType.ELEMENTAL));
        Add(Monster.AirElement, new MonsterAbility(MonsterAbilityType.AIR_CREATURE));
        Add(Monster.AirElement, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.METEORSHOWER));
        AddWeakness(Monster.AirElement, new MonsterWeakness(MonsterWeaknessType.EXTRA_DAMAGE_FROM_CERTAIN_SPELL, 100, Spell.CHAINLIGHTNING));
        AddWeakness(Monster.AirElement, new MonsterWeakness(MonsterWeaknessType.EXTRA_DAMAGE_FROM_CERTAIN_SPELL, 100, Spell.ELEMENTALSTORM));
        AddWeakness(Monster.AirElement, new MonsterWeakness(MonsterWeaknessType.EXTRA_DAMAGE_FROM_CERTAIN_SPELL, 100, Spell.LIGHTNINGBOLT));
        AddWeakness(Monster.AirElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_EARTH_CREATURES));

        Add(Monster.EarthElement, new MonsterAbility(MonsterAbilityType.ELEMENTAL));
        Add(Monster.EarthElement, new MonsterAbility(MonsterAbilityType.EARTH_CREATURE));
        Add(Monster.EarthElement, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.CHAINLIGHTNING));
        Add(Monster.EarthElement, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.ELEMENTALSTORM));
        Add(Monster.EarthElement, new MonsterAbility(MonsterAbilityType.IMMUNE_TO_CERTAIN_SPELL, 100, Spell.LIGHTNINGBOLT));
        AddWeakness(Monster.EarthElement, new MonsterWeakness(MonsterWeaknessType.EXTRA_DAMAGE_FROM_CERTAIN_SPELL, 100, Spell.METEORSHOWER));
        AddWeakness(Monster.EarthElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_AIR_CREATURES));

        Add(Monster.FireElement, new MonsterAbility(MonsterAbilityType.ELEMENTAL));
        Add(Monster.FireElement, new MonsterAbility(MonsterAbilityType.FIRE_CREATURE));
        Add(Monster.FireElement, new MonsterAbility(MonsterAbilityType.FIRE_SPELL_IMMUNITY));
        AddWeakness(Monster.FireElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_COLD_SPELLS));
        AddWeakness(Monster.FireElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_WATER_CREATURES));

        Add(Monster.WaterElement, new MonsterAbility(MonsterAbilityType.ELEMENTAL));
        Add(Monster.WaterElement, new MonsterAbility(MonsterAbilityType.WATER_CREATURE));
        Add(Monster.WaterElement, new MonsterAbility(MonsterAbilityType.COLD_SPELL_IMMUNITY));
        AddWeakness(Monster.WaterElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_FIRE_SPELLS));
        AddWeakness(Monster.WaterElement, new MonsterWeakness(MonsterWeaknessType.DOUBLE_DAMAGE_FROM_FIRE_CREATURES));

        // Calculate base value of monster strength (monster_info.cpp:563-566).
        for (int i = 0; i < battleStats.Length; ++i)
        {
            battleStats[i].MonsterBaseStrength = GetMonsterBaseStrength(battleStats[i]);
        }

        MonsterData[] monsterData = new MonsterData[Monster.MonsterCount];
        for (int i = 0; i < Monster.MonsterCount; ++i)
        {
            monsterData[i] = new MonsterData { BattleStats = battleStats[i] };
        }

        return monsterData;

        void Add(int monsterId, MonsterAbility ability)
        {
            battleStats[monsterId].Abilities.Add(ability);
        }

        void AddWeakness(int monsterId, MonsterWeakness weakness)
        {
            battleStats[monsterId].Weaknesses.Add(weakness);
        }
    }
}

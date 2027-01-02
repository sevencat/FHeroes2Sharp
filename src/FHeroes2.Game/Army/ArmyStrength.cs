using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Troop</c> (fheroes2 <c>src/fheroes2/army/army_troop.h:39-126</c>): a monster stack.
/// Only the state and the strength methods are ported here (M4.4e); the battle / cost /
/// upgrade parts belong to M5/M7.
/// </summary>
public sealed class Troop
{
    private int _id = Monster.Unknown;
    private uint _count;

    /// <summary><c>Troop()</c> (army_troop.h:42-46): an empty Unknown troop.</summary>
    public Troop()
    {
    }

    /// <summary><c>Troop( const Monster &amp; mons, const uint32_t count )</c> (army_troop.h:48-53).</summary>
    public Troop(int monsterId, uint count)
    {
        _id = monsterId;
        _count = count;
    }

    /// <summary><c>Troop::GetID()</c> (monster.h:195-198): the monster id.</summary>
    public int GetId() => _id;

    /// <summary><c>Troop::GetCount()</c> (army_troop.h:78-81).</summary>
    public uint GetCount() => _count;

    /// <summary><c>Troop::GetMonster()</c> (army_troop.h:85-88).</summary>
    public MonsterInstance GetMonster() => new(_id);

    /// <summary><c>Troop::isValid()</c> (army_troop.cpp:88-91): <c>Monster::isValid() &amp;&amp; _count</c>.</summary>
    public bool IsValid() => GetMonster().IsValid && _count != 0;

    /// <summary><c>Troop::isEmpty()</c> (army_troop.h:99-102).</summary>
    public bool IsEmpty() => !IsValid();

    /// <summary><c>Troop::isMonster( mons )</c> (army_troop.cpp:34-37).</summary>
    public bool IsMonster(int monsterId) => GetId() == monsterId;

    /// <summary><c>Troop::SetCount( count )</c> (army_troop.h:69-72).</summary>
    public void SetCount(uint count) => _count = count;

    /// <summary><c>Troop::Set( const Monster &amp; mons, const uint32_t count )</c> (army_troop.cpp:46-49, 40-44).</summary>
    public void Set(int monsterId, uint count)
    {
        _id = monsterId;
        _count = count;
    }

    /// <summary><c>Troop::Set( const Troop &amp; troop )</c> (army_troop.cpp:40-44).</summary>
    public void Set(Troop troop)
    {
        _id = troop.GetId();
        _count = troop.GetCount();
    }

    /// <summary><c>Troop::Reset()</c> (army_troop.h:69-73).</summary>
    public void Reset()
    {
        _id = Monster.Unknown;
        _count = 0;
    }

    /// <summary><c>Troop::GetHitPoints()</c> (army_troop.cpp:61-64): <c>Monster::GetHitPoints() * _count</c>.</summary>
    public uint GetHitPoints() => GetMonster().GetHitPoints() * _count;

    /// <summary><c>Troop::GetDamageMin()</c> (army_troop.cpp:66-69): <c>Monster::GetDamageMin() * _count</c>.</summary>
    public uint GetDamageMin() => GetMonster().GetDamageMin() * _count;

    /// <summary><c>Troop::GetDamageMax()</c> (army_troop.cpp:71-74): <c>Monster::GetDamageMax() * _count</c>.</summary>
    public uint GetDamageMax() => GetMonster().GetDamageMax() * _count;

    /// <summary><c>Troop::GetSpeed()</c> (army_troop.cpp:148-151): <c>Monster::GetSpeed()</c>.</summary>
    public uint GetSpeed() => GetMonster().GetSpeed();

    /// <summary><c>Troop::GetStrength()</c> (army_troop.cpp:76-79): <c>GetMonsterStrength() * _count</c>.</summary>
    public double GetStrength() => GetMonster().GetMonsterStrength() * _count;

    /// <summary><c>Troop::GetMonsterStrength()</c> (monster.h:297): the single monster strength.</summary>
    public double GetMonsterStrength() => GetMonster().GetMonsterStrength();

    /// <summary><c>Troop::GetStrengthWithBonus( bonusAttack, bonusDefense )</c> (army_troop.cpp:81-86).</summary>
    public double GetStrengthWithBonus(int bonusAttack, int bonusDefense)
    {
        System.Diagnostics.Debug.Assert(bonusAttack >= 0 && bonusDefense >= 0);

        MonsterInstance monster = GetMonster();
        return monster.GetMonsterStrength((int)monster.GetAttack() + bonusAttack, (int)monster.GetDefense() + bonusDefense) * _count;
    }

    /// <summary><c>Troop::isAllowUpgrade()</c> (monster.h:257-260) through the monster upgrade table.</summary>
    public bool IsAllowUpgrade() => GetMonster().IsAllowUpgrade();

    /// <summary><c>Troop::Upgrade()</c> (monster.h:168-171): replaces the monster id by its upgraded form.</summary>
    public void Upgrade() => _id = GetMonster().GetUpgrade().Id;
}

/// <summary>
/// The <c>Troops::GetStrength()</c> loop of <c>Army::GetStrength</c> (fheroes2
/// <c>src/fheroes2/army/army.cpp:1299-1341</c>) for a list of stacks without a commander
/// (bonus attack / defense 0, morale and luck 0).
/// </summary>
public static class ArmyStrength
{
    /// <summary>
    /// <c>Army::GetStrength()</c> for a commander-less army (army.cpp:1299-1341): the sum of
    /// <c>Troop::GetStrengthWithBonus( 0, 0 )</c> over the non-empty stacks. The hero bonuses
    /// (commander attack / defense / archery, morale, luck, <c>GetMagicStrategicValue</c>)
    /// need the Heroes layer (M5) and are zero here, which is exactly the reference behaviour
    /// for <c>commander == nullptr</c> and neutral (NORMAL) morale / luck.
    /// </summary>
    public static double GetStrength(IReadOnlyList<Troop> troops)
    {
        double result = 0;

        foreach (Troop troop in troops)
        {
            System.Diagnostics.Debug.Assert(troop is not null);
            if (troop is null || troop.IsEmpty())
            {
                continue;
            }

            double strength = troop.GetStrengthWithBonus(0, 0);
            result += strength;
        }

        return result;
    }
}

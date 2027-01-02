namespace FHeroes2.Game;

/// <summary>
/// <c>Army</c> (fheroes2 <c>src/fheroes2/army/army.h:139-328</c>): the five monster stacks of a
/// hero. Only the minimum needed by the AI pathfinder (<c>Heroes::GetArmy().GetStrength()</c>)
/// is ported here; the troop operations, the commander bonuses (attack / defense / archery /
/// morale / luck / <c>GetMagicStrategicValue</c>) and the tile army belong to M5.1
/// (fheroes2sharp-3443e9.6.1).
/// </summary>
public sealed class Army
{
    /// <summary><c>Army::maximumTroopCount</c> (army.h:164).</summary>
    public const int MaximumTroopCount = 5;

    private readonly Troop[] _troops = new Troop[MaximumTroopCount];

    public Army()
    {
        for (int i = 0; i < MaximumTroopCount; ++i)
        {
            _troops[i] = new Troop();
        }
    }

    /// <summary><c>Army::GetTroop( slot )</c> (army.h:215-218).</summary>
    public Troop GetTroop(int slot) => _troops[slot];

    public Troop this[int slot] => _troops[slot];

    public IReadOnlyList<Troop> Troops => _troops;

    /// <summary>
    /// <c>Army::GetStrength</c> (army.cpp:1299-1341): the sum of the stack strengths. The
    /// commander bonuses are zero here (commander == nullptr in M4.4d; the hero commander
    /// and <c>HeroBase::GetMagicStrategicValue</c> are ported in M5.1).
    /// </summary>
    public double GetStrength() => ArmyStrength.GetStrength(_troops);

    /// <summary><c>Troops::Size()</c> (army.h:67-70): the number of fixed slots, <c>maximumTroopCount</c>.</summary>
    public int Size => MaximumTroopCount;

    /// <summary><c>Troops::isValid()</c> (army.cpp:374-379): at least one valid stack.</summary>
    public bool IsValid()
    {
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Troops::Clean()</c> (army.cpp:523-530): resets every stack.</summary>
    public void Clean()
    {
        foreach (Troop troop in _troops)
        {
            troop.Reset();
        }
    }

    /// <summary><c>Troops::GetOccupiedSlotCount()</c> (army.cpp:381-389).</summary>
    public uint GetOccupiedSlotCount()
    {
        uint result = 0;
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid())
            {
                ++result;
            }
        }

        return result;
    }

    /// <summary><c>Troops::CanJoinTroop( const Monster &amp; )</c> (army.cpp:431-435).</summary>
    public bool CanJoinTroop(int monsterId)
    {
        foreach (Troop troop in _troops)
        {
            if (troop.GetId() == monsterId)
            {
                return true;
            }
        }

        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <c>Troops::JoinTroop( const Monster &amp; mons, count, emptySlotFirst )</c>
    /// (army.cpp:437-476): adds the monsters to the existing stack or an empty slot.
    /// </summary>
    public bool JoinTroop(int monsterId, uint count, bool emptySlotFirst)
    {
        MonsterInstance monster = new(monsterId);
        if (!monster.IsValid || count == 0)
        {
            return false;
        }

        Troop? target = null;

        if (emptySlotFirst)
        {
            foreach (Troop troop in _troops)
            {
                if (troop.IsEmpty())
                {
                    target = troop;
                    break;
                }
            }

            if (target is null)
            {
                foreach (Troop troop in _troops)
                {
                    if (troop.IsValid() && troop.GetId() == monsterId)
                    {
                        target = troop;
                        break;
                    }
                }
            }
        }
        else
        {
            foreach (Troop troop in _troops)
            {
                if (troop.IsValid() && troop.GetId() == monsterId)
                {
                    target = troop;
                    break;
                }
            }

            if (target is null)
            {
                foreach (Troop troop in _troops)
                {
                    if (troop.IsEmpty())
                    {
                        target = troop;
                        break;
                    }
                }
            }
        }

        if (target is null)
        {
            return false;
        }

        if (target.IsValid())
        {
            target.Set(target.GetId(), target.GetCount() + count);
        }
        else
        {
            target.Set(monsterId, count);
        }

        return true;
    }

    /// <summary><c>Troops::JoinTroop( const Troop &amp; troop )</c> (army.cpp:478-485).</summary>
    public bool JoinTroop(Troop troop)
    {
        if (!troop.IsValid())
        {
            return false;
        }

        return JoinTroop(troop.GetId(), troop.GetCount(), false);
    }

    /// <summary><c>Troops::Assign( const Troops &amp; troops )</c> (army.cpp:274-286).</summary>
    public void Assign(Army troops)
    {
        Clean();

        for (int i = 0; i < MaximumTroopCount && i < Army.MaximumTroopCount; ++i)
        {
            if (troops[i].IsValid())
            {
                _troops[i].Set(troops[i]);
            }
        }
    }

    /// <summary>
    /// <c>Army::isStrongerThan( const Army &amp; target, safetyRatio )</c> (army.cpp:1581-1593).
    /// </summary>
    public bool IsStrongerThan(Army target, double safetyRatio = 1.0)
    {
        if (!target.IsValid())
        {
            return true;
        }

        double armyStrength = GetStrength();
        double targetStrength = target.GetStrength() * safetyRatio;
        return armyStrength > targetStrength;
    }

    /// <summary>
    /// <c>Army::Reset( const bool defaultArmy )</c> (army.cpp:1343-1378): the default starting
    /// army of the hero's race (<c>getNumberOfMonstersInStartingArmy</c>, <c>DWELLING_MONSTER1/2</c>)
    /// depends on the hero commander and the faction table of M5.1. For now the army is only
    /// cleaned so that callers (campaign awards, dismiss) leave no stale stacks.
    /// </summary>
    public void Reset(bool defaultArmy = false)
    {
        _ = defaultArmy;
        Clean();
    }
}

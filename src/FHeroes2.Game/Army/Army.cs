using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Army</c> (fheroes2 <c>src/fheroes2/army/army.h:139-328</c>) and the <c>Troops</c> container
/// operations (army.h:45-137, army.cpp:242-1039). The commander bonuses (attack / defense /
/// archery / morale / luck / <c>GetMagicStrategicValue</c>) and the tile army belong to
/// M5.1d / M5.1e.
/// </summary>
public sealed class Army
{
    /// <summary><c>Army::maximumTroopCount</c> (army.h:164).</summary>
    public const int MaximumTroopCount = 5;

    private readonly List<Troop> _troops = new(MaximumTroopCount);
    private HeroBase? _commander;

    /// <summary><c>Army::Army( HeroBase * cmdr = nullptr )</c> (army.cpp:1018-1026).</summary>
    public Army(HeroBase? commander = null)
    {
        _commander = commander;
        for (int i = 0; i < MaximumTroopCount; ++i)
        {
            _troops.Add(new Troop());
        }
    }

    /// <summary><c>Army::SetCommander( c )</c> (army.h:225-228).</summary>
    public void SetCommander(HeroBase? commander) => _commander = commander;

    /// <summary><c>Army::GetCommander()</c> (army.cpp:1380-1393).</summary>
    public HeroBase? GetCommander() =>
        _commander is null || (_commander.IsCaptain() && !_commander.IsValid()) ? null : _commander;

    /// <summary><c>Army::GetTroop( slot )</c> (army.h:215-218).</summary>
    public Troop GetTroop(int slot) => _troops[slot];

    public Troop this[int slot] => _troops[slot];

    public IReadOnlyList<Troop> Troops => _troops;

    /// <summary><c>Troops::Size()</c> (army.h:67-70): the number of stack slots.</summary>
    public int Size => _troops.Count;

    /// <summary><c>Troops::isFullHouse()</c> (army.h:119-122): <c>GetOccupiedSlotCount() == Size()</c>.</summary>
    public bool IsFullHouse => GetOccupiedSlotCount() == (uint)Size;

    /// <summary><c>Army::GetStrongestMonster()</c> (army.cpp:1771-1780): the strongest valid stack's monster.</summary>
    public MonsterInstance GetStrongestMonster()
    {
        MonsterInstance monster = new(Monster.Unknown);
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid() && troop.GetMonster().GetMonsterStrength() > monster.GetMonsterStrength())
            {
                monster = new MonsterInstance(troop.GetId());
            }
        }

        return monster;
    }

    /// <summary>
    /// <c>Army::GetStrength</c> (army.cpp:1299-1341): the sum of the stack strengths. The
    /// commander bonuses are zero here (commander == nullptr until M5.1d/M5.1e).
    /// </summary>
    public double GetStrength() => ArmyStrength.GetStrength(_troops);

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
            target.SetCount(target.GetCount() + count);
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
        ArgumentNullException.ThrowIfNull(troop);
        if (!troop.IsValid())
        {
            return false;
        }

        return JoinTroop(troop.GetId(), troop.GetCount(), false);
    }

    /// <summary><c>Troops::Assign( const Troop * begin, const Troop * end )</c> (army.cpp:263-272).</summary>
    public void Assign(IReadOnlyList<Troop> troops)
    {
        ArgumentNullException.ThrowIfNull(troops);
        Clean();

        for (int i = 0; i < Size && i < troops.Count; ++i)
        {
            if (troops[i].IsValid())
            {
                _troops[i].Set(troops[i]);
            }
        }
    }

    /// <summary><c>Troops::Assign( const Troops &amp; troops )</c> (army.cpp:274-286).</summary>
    public void Assign(Army troops)
    {
        ArgumentNullException.ThrowIfNull(troops);
        Assign(troops.Troops);
    }

    /// <summary><c>Troops::Insert( const Troops &amp; troops )</c> (army.cpp:289-296).</summary>
    public void Insert(Army troops)
    {
        ArgumentNullException.ThrowIfNull(troops);
        foreach (Troop troop in troops.Troops)
        {
            _troops.Add(new Troop(troop.GetId(), troop.GetCount()));
        }
    }

    /// <summary><c>Troops::PushBack( const Monster &amp; mons, count )</c> (army.cpp:298-301).</summary>
    public void PushBack(int monsterId, uint count) => _troops.Add(new Troop(monsterId, count));

    /// <summary><c>Troops::PopBack()</c> (army.cpp:303-312).</summary>
    public void PopBack()
    {
        if (_troops.Count == 0)
        {
            return;
        }

        _troops.RemoveAt(_troops.Count - 1);
    }

    /// <summary><c>Troops::GetTroop( pos )</c> (army.cpp:314-322): null when out of range.</summary>
    public Troop? FindTroop(int pos) => pos >= 0 && pos < _troops.Count ? _troops[pos] : null;

    /// <summary><c>Troops::UpgradeMonsters( const Monster &amp; m )</c> (army.cpp:324-331).</summary>
    public void UpgradeMonsters(int monsterId)
    {
        foreach (Troop troop in _troops)
        {
            if (troop.GetId() == monsterId && troop.IsValid())
            {
                troop.Upgrade();
            }
        }
    }

    /// <summary><c>Troops::GetCountMonsters( const Monster &amp; mons )</c> (army.cpp:333-348).</summary>
    public uint GetCountMonsters(int monsterId)
    {
        uint result = 0;
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid() && troop.IsMonster(monsterId))
            {
                result += troop.GetCount();
            }
        }

        return result;
    }

    /// <summary><c>Troops::getReinforcementValue( const Troops &amp; reinforcement )</c> (army.cpp:350-366).</summary>
    public double GetReinforcementValue(Army reinforcement)
    {
        ArgumentNullException.ThrowIfNull(reinforcement);

        // NB: all entries in the temporary list are plain Troop copies, so the strength is
        // computed without hero bonuses (army.cpp:352-354).
        List<Troop> combined = [];
        foreach (Troop troop in _troops)
        {
            combined.Add(new Troop(troop.GetId(), troop.GetCount()));
        }

        double initialValue = ArmyStrength.GetStrength(combined);

        foreach (Troop optimized in reinforcement.GetOptimized())
        {
            combined.Add(new Troop(optimized.GetId(), optimized.GetCount()));
        }

        MergeSameMonsterTroops(combined);
        SortStrongest(combined);

        while (combined.Count > MaximumTroopCount)
        {
            combined.RemoveAt(combined.Count - 1);
        }

        return ArmyStrength.GetStrength(combined) - initialValue;
    }

    /// <summary><c>Troops::areAllTroopsUnique()</c> (army.cpp:384-400).</summary>
    public bool AreAllTroopsUnique()
    {
        HashSet<int> monsterIds = [];
        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            if (!monsterIds.Add(troop.GetId()))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary><c>Troops::HasMonster( const Monster &amp; mons )</c> (army.cpp:402-411).</summary>
    public bool HasMonster(int monsterId)
    {
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid() && troop.IsMonster(monsterId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Troops::AllTroopsAreUndead()</c> (army.cpp:413-429).</summary>
    public bool AllTroopsAreUndead()
    {
        bool isValidArmy = false;
        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            isValidArmy = true;
            if (!troop.GetMonster().IsUndead())
            {
                return false;
            }
        }

        // If army has no units then the army cannot be marked as undead.
        return isValidArmy;
    }

    /// <summary><c>Troops::AllTroopsAreTheSame()</c> (army.cpp:487-501).</summary>
    public bool AllTroopsAreTheSame()
    {
        int firstMonsterId = Monster.Unknown;
        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            if (firstMonsterId == Monster.Unknown)
            {
                firstMonsterId = troop.GetId();
            }
            else if (troop.GetId() != firstMonsterId)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// <c>Troops::getTotalHP()</c> (army.cpp:513-521): the reference multiplies the stack count
    /// with <c>Troop::GetHitPoints()</c> (which already includes the count).
    /// </summary>
    public uint GetTotalHP()
    {
        uint hp = 0;
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid())
            {
                hp += troop.GetCount() * troop.GetHitPoints();
            }
        }

        return hp;
    }

    /// <summary><c>Troops::GetFirstValid()</c> (army.cpp:562-569).</summary>
    public Troop? GetFirstValid()
    {
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid())
            {
                return troop;
            }
        }

        return null;
    }

    /// <summary><c>Troops::getBestMatchToCondition( condition )</c> (army.cpp:571-596).</summary>
    private Troop? GetBestMatchToCondition(Func<Troop, Troop, bool> condition)
    {
        int bestIndex = -1;
        for (int i = 0; i < _troops.Count; ++i)
        {
            if (_troops[i].IsValid())
            {
                bestIndex = i;
                break;
            }
        }

        if (bestIndex < 0)
        {
            return null;
        }

        for (int i = bestIndex + 1; i < _troops.Count; ++i)
        {
            if (_troops[i].IsValid() && condition(_troops[i], _troops[bestIndex]))
            {
                bestIndex = i;
            }
        }

        return _troops[bestIndex];
    }

    /// <summary><c>Troops::GetWeakestTroop()</c> (army.cpp:598-601).</summary>
    public Troop? GetWeakestTroop() => GetBestMatchToCondition(WeakestTroop);

    /// <summary><c>Troops::GetSlowestTroop()</c> (army.cpp:603-606).</summary>
    public Troop? GetSlowestTroop() => GetBestMatchToCondition(SlowestTroop);

    /// <summary><c>Troops::GetFastestTroop()</c> (army.cpp:608-611).</summary>
    public Troop? GetFastestTroop() => GetBestMatchToCondition(FastestTroop);

    /// <summary><c>Troops::MergeSameMonsterTroops()</c> (army.cpp:613-636).</summary>
    public void MergeSameMonsterTroops() => MergeSameMonsterTroops(_troops);

    private static void MergeSameMonsterTroops(List<Troop> troops)
    {
        for (int slot = 0; slot < troops.Count; ++slot)
        {
            Troop troop = troops[slot];
            if (!troop.IsValid())
            {
                continue;
            }

            int monsterId = troop.GetId();
            for (int otherSlot = slot + 1; otherSlot < troops.Count; ++otherSlot)
            {
                Troop otherTroop = troops[otherSlot];
                if (otherTroop.IsValid() && otherTroop.IsMonster(monsterId))
                {
                    troop.SetCount(troop.GetCount() + otherTroop.GetCount());
                    otherTroop.Reset();
                }
            }
        }
    }

    /// <summary><c>Troops::MergeSameMonsterOnce()</c> (army.cpp:638-665).</summary>
    public bool MergeSameMonsterOnce() => MergeSameMonsterOnce(_troops);

    private static bool MergeSameMonsterOnce(List<Troop> troops)
    {
        for (int slot = 0; slot < troops.Count; ++slot)
        {
            Troop troop = troops[slot];
            if (!troop.IsValid())
            {
                continue;
            }

            int monsterId = troop.GetId();
            for (int otherSlot = slot + 1; otherSlot < troops.Count; ++otherSlot)
            {
                Troop otherTroop = troops[otherSlot];
                if (otherTroop.IsValid() && otherTroop.IsMonster(monsterId))
                {
                    troop.SetCount(troop.GetCount() + otherTroop.GetCount());
                    otherTroop.Reset();
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary><c>Troops::GetOptimized()</c> (army.cpp:667-695): a merged copy of the valid stacks.</summary>
    public List<Troop> GetOptimized()
    {
        List<Troop> result = new(_troops.Count);

        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            Troop? existing = result.Find(item => item.IsMonster(troop.GetId()));
            if (existing is null)
            {
                result.Add(new Troop(troop.GetId(), troop.GetCount()));
            }
            else
            {
                existing.SetCount(existing.GetCount() + troop.GetCount());
            }
        }

        return result;
    }

    /// <summary><c>Troops::SortStrongest()</c> (army.cpp:697-700).</summary>
    public void SortStrongest() => SortStrongest(_troops);

    private static void SortStrongest(List<Troop> troops)
    {
        // Strongest first (back() is the weakest, as expected by JoinStrongest).
        troops.Sort((left, right) =>
        {
            if (StrongestTroop(left, right))
            {
                return -1;
            }

            return StrongestTroop(right, left) ? 1 : 0;
        });
    }

    /// <summary><c>Troops::JoinStrongest( giverArmy, keepAtLeastOneSlotForGiver )</c> (army.cpp:702-832).</summary>
    public void JoinStrongest(Army giverArmy, bool keepAtLeastOneSlotForGiver)
    {
        ArgumentNullException.ThrowIfNull(giverArmy);
        if (ReferenceEquals(this, giverArmy))
        {
            return;
        }

        // Validate the size (can be different from maximumTroopCount).
        while (giverArmy._troops.Count < _troops.Count)
        {
            giverArmy._troops.Add(new Troop());
        }

        // First try to keep units in the same slots.
        for (int slot = 0; slot < _troops.Count; ++slot)
        {
            Troop leftTroop = _troops[slot];
            Troop rightTroop = giverArmy._troops[slot];
            if (!rightTroop.IsValid())
            {
                continue;
            }

            if (!leftTroop.IsValid())
            {
                // If slot is empty, simply move the unit.
                leftTroop.Set(rightTroop);
                rightTroop.Reset();
            }
            else if (leftTroop.GetId() == rightTroop.GetId())
            {
                leftTroop.SetCount(leftTroop.GetCount() + rightTroop.GetCount());
                rightTroop.Reset();
            }
        }

        // There are still unmerged units left and there is empty room for them.
        for (int slot = 0; slot < giverArmy._troops.Count; ++slot)
        {
            Troop rightTroop = giverArmy._troops[slot];
            if (rightTroop.IsValid() && JoinTroop(rightTroop.GetId(), rightTroop.GetCount(), false))
            {
                rightTroop.Reset();
            }
        }

        // If there are more units than slots, start optimizing.
        if (giverArmy.GetOccupiedSlotCount() > 0)
        {
            List<Troop> rightPriority = giverArmy.GetOptimized();
            giverArmy.Clean();
            // Strongest at the end (weakest first).
            SortWeakest(rightPriority);

            // 1. Merge any remaining stacks to free some space.
            MergeSameMonsterTroops();

            // 2. Fill empty slots with best troops (if there are any).
            uint count = GetOccupiedSlotCount();
            while (count < MaximumTroopCount && rightPriority.Count > 0)
            {
                Troop candidate = rightPriority[^1];
                if (!JoinTroop(candidate))
                {
                    System.Diagnostics.Debug.Assert(false);
                }

                rightPriority.RemoveAt(rightPriority.Count - 1);
                ++count;
            }

            // 3. Swap weakest and strongest unit until there is nothing left.
            while (rightPriority.Count > 0)
            {
                Troop? weakest = GetWeakestTroop();
                Troop strongestOfGiver = rightPriority[^1];

                if (weakest is null || StrongestTroop(weakest, strongestOfGiver))
                {
                    // We are done processing if the second army units are weaker.
                    break;
                }

                SwapTroops(weakest, strongestOfGiver);
                SortWeakest(rightPriority);
            }

            // 4. The rest goes back to the second army.
            while (rightPriority.Count > 0)
            {
                Troop candidate = rightPriority[^1];
                if (!giverArmy.JoinTroop(candidate))
                {
                    System.Diagnostics.Debug.Assert(false);
                }

                rightPriority.RemoveAt(rightPriority.Count - 1);
            }
        }

        if (!keepAtLeastOneSlotForGiver || giverArmy.IsValid())
        {
            // Either the giver army does not need an extra army or it already has some.
            return;
        }

        Troop? remainingWeakest = GetWeakestTroop();
        if (remainingWeakest is null || !remainingWeakest.IsValid())
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        // First check if the weakest troop is actually worth keeping.
        double weakestStrength = remainingWeakest.GetStrength();
        double totalArmyStrength = GetStrength();
        double strengthLimit = totalArmyStrength / 20;

        if (weakestStrength < strengthLimit)
        {
            if (!giverArmy.JoinTroop(remainingWeakest.GetId(), remainingWeakest.GetCount(), false))
            {
                System.Diagnostics.Debug.Assert(false);
            }

            remainingWeakest.Reset();
        }
        else
        {
            uint acceptableCount = (uint)(strengthLimit / weakestStrength * remainingWeakest.GetCount());
            System.Diagnostics.Debug.Assert(acceptableCount <= remainingWeakest.GetCount());
            if (acceptableCount > remainingWeakest.GetCount() / 2)
            {
                acceptableCount = remainingWeakest.GetCount() / 2;
            }

            if (acceptableCount < 1)
            {
                acceptableCount = 1;
            }

            if (!giverArmy.JoinTroop(remainingWeakest.GetId(), acceptableCount, false))
            {
                System.Diagnostics.Debug.Assert(false);
            }

            remainingWeakest.SetCount(remainingWeakest.GetCount() - acceptableCount);
        }
    }

    private static void SortWeakest(List<Troop> troops)
    {
        troops.Sort((left, right) =>
        {
            if (WeakestTroop(left, right))
            {
                return -1;
            }

            return WeakestTroop(right, left) ? 1 : 0;
        });
    }

    /// <summary><c>Troops::SplitTroopIntoFreeSlots( troop, selectedSlot, slots )</c> (army.cpp:834-844).</summary>
    public void SplitTroopIntoFreeSlots(Troop troop, Troop selectedSlot, uint slots)
    {
        ArgumentNullException.ThrowIfNull(troop);
        ArgumentNullException.ThrowIfNull(selectedSlot);

        bool isPartOfArmy = false;
        foreach (Troop entry in _troops)
        {
            if (ReferenceEquals(entry, selectedSlot))
            {
                isPartOfArmy = true;
                break;
            }
        }

        if (!isPartOfArmy)
        {
            return;
        }

        AddNewTroopsToFreeSlots(troop, slots);
    }

    /// <summary><c>Troops::addNewTroopsToFreeSlots( troop, maxSlots )</c> (army.cpp:846-877).</summary>
    public void AddNewTroopsToFreeSlots(Troop troop, uint maxSlots)
    {
        ArgumentNullException.ThrowIfNull(troop);

        if (maxSlots < 1 || GetOccupiedSlotCount() >= (uint)Size)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        if (maxSlots > (uint)Size - GetOccupiedSlotCount())
        {
            maxSlots = (uint)Size - GetOccupiedSlotCount();
        }

        uint chunk = troop.GetCount() / maxSlots;
        uint remainingCount = troop.GetCount() % maxSlots;
        uint remainingSlots = maxSlots;

        for (int i = 0; i < Size; ++i)
        {
            if (remainingSlots <= 0)
            {
                return;
            }

            Troop newTroop = _troops[i];
            if (newTroop.IsValid())
            {
                continue;
            }

            newTroop.Set(troop.GetId(), remainingCount > 0 ? chunk + 1 : chunk);
            --remainingSlots;

            if (remainingCount > 0)
            {
                --remainingCount;
            }
        }
    }

    /// <summary><c>Troops::mergeWeakestTroopsIfNeeded()</c> (army.cpp:879-944).</summary>
    public bool MergeWeakestTroopsIfNeeded()
    {
        if (!IsFullHouse)
        {
            return true;
        }

        Dictionary<int, uint> monsterIdVsSlotCount = [];
        Dictionary<int, double> monsterIdVsStrength = [];

        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            int id = troop.GetId();
            if (monsterIdVsStrength.ContainsKey(id))
            {
                monsterIdVsStrength[id] += troop.GetStrength();
                ++monsterIdVsSlotCount[id];
            }
            else
            {
                monsterIdVsSlotCount[id] = 1;
                monsterIdVsStrength[id] = troop.GetStrength();
            }
        }

        if (monsterIdVsStrength.Count == Size)
        {
            return false;
        }

        System.Diagnostics.Debug.Assert(monsterIdVsSlotCount.Count == monsterIdVsStrength.Count);

        List<(int Id, double Strength)> sortedMultiSlot = [];
        foreach ((int id, uint slotCount) in monsterIdVsSlotCount)
        {
            if (slotCount > 1)
            {
                sortedMultiSlot.Add((id, monsterIdVsStrength[id]));
            }
        }

        System.Diagnostics.Debug.Assert(sortedMultiSlot.Count > 0);

        sortedMultiSlot.Sort((left, right) => left.Strength.CompareTo(right.Strength));
        int weakestMonsterToMerge = sortedMultiSlot[0].Id;

        // Reset the slots.
        uint monsterCount = 0;
        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            if (troop.GetId() == weakestMonsterToMerge)
            {
                monsterCount += troop.GetCount();
                troop.Reset();
            }
        }

        AddNewTroopsToFreeSlots(
            new Troop(weakestMonsterToMerge, monsterCount),
            monsterIdVsSlotCount[weakestMonsterToMerge] - 1);

        return true;
    }

    /// <summary><c>Troops::splitStackOfWeakestUnitsIntoFreeSlots()</c> (army.cpp:946-981).</summary>
    public void SplitStackOfWeakestUnitsIntoFreeSlots()
    {
        uint occupiedSlotCount = GetOccupiedSlotCount();
        if (occupiedSlotCount == (uint)Size)
        {
            return;
        }

        Troop? stackOfWeakestUnits = null;
        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            if (stackOfWeakestUnits is null || stackOfWeakestUnits.GetMonsterStrength() > troop.GetMonsterStrength())
            {
                stackOfWeakestUnits = troop;
            }
        }

        System.Diagnostics.Debug.Assert(stackOfWeakestUnits is not null);
        System.Diagnostics.Debug.Assert(stackOfWeakestUnits!.GetCount() > 0);

        uint count = Math.Min((uint)Size - occupiedSlotCount, stackOfWeakestUnits.GetCount() - 1);
        if (count == 0)
        {
            return;
        }

        stackOfWeakestUnits.SetCount(stackOfWeakestUnits.GetCount() - count);
        AddNewTroopsToFreeSlots(new Troop(stackOfWeakestUnits.GetId(), count), count);
    }

    /// <summary><c>Troops::AssignToFirstFreeSlot( troopToAssign, count )</c> (army.cpp:983-995).</summary>
    public void AssignToFirstFreeSlot(Troop troopToAssign, uint count)
    {
        ArgumentNullException.ThrowIfNull(troopToAssign);
        foreach (Troop troop in _troops)
        {
            if (troop.IsValid())
            {
                continue;
            }

            troop.Set(troopToAssign.GetId(), count);
            break;
        }
    }

    /// <summary><c>Troops::JoinAllTroopsOfType( const Troop &amp; targetTroop )</c> (army.cpp:997-1038).</summary>
    public void JoinAllTroopsOfType(Troop targetTroop)
    {
        ArgumentNullException.ThrowIfNull(targetTroop);
        int troopId = targetTroop.GetId();
        uint totalMonsterCount = GetCountMonsters(troopId);

        foreach (Troop troop in _troops)
        {
            if (!troop.IsValid() || troop.GetId() != troopId)
            {
                continue;
            }

            if (ReferenceEquals(troop, targetTroop))
            {
                troop.SetCount(totalMonsterCount);
            }
            else
            {
                troop.Reset();
            }
        }
    }

    /// <summary><c>Army::WeakestTroop( t1, t2 )</c> (army.cpp:1741-1744).</summary>
    public static bool WeakestTroop(Troop t1, Troop t2) => t1.GetStrength() < t2.GetStrength();

    /// <summary><c>Army::StrongestTroop( t1, t2 )</c> (army.cpp:1746-1749).</summary>
    public static bool StrongestTroop(Troop t1, Troop t2) => t1.GetStrength() > t2.GetStrength();

    /// <summary><c>Army::SlowestTroop( t1, t2 )</c> (army.cpp:1751-1754).</summary>
    public static bool SlowestTroop(Troop t1, Troop t2) => t1.GetSpeed() < t2.GetSpeed();

    /// <summary><c>Army::FastestTroop( t1, t2 )</c> (army.cpp:1756-1759).</summary>
    public static bool FastestTroop(Troop t1, Troop t2) => t1.GetSpeed() > t2.GetSpeed();

    /// <summary><c>Army::SwapTroops( t1, t2 )</c> (army.cpp:1761-1764).</summary>
    public static void SwapTroops(Troop t1, Troop t2)
    {
        ArgumentNullException.ThrowIfNull(t1);
        ArgumentNullException.ThrowIfNull(t2);
        int id1 = t1.GetId();
        uint count1 = t1.GetCount();
        t1.Set(t2.GetId(), t2.GetCount());
        t2.Set(id1, count1);
    }

    /// <summary>
    /// <c>Army::isStrongerThan( const Army &amp; target, safetyRatio )</c> (army.cpp:1581-1593).
    /// </summary>
    public bool IsStrongerThan(Army target, double safetyRatio = 1.0)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.IsValid())
        {
            return true;
        }

        double armyStrength = GetStrength();
        double targetStrength = target.GetStrength() * safetyRatio;
        return armyStrength > targetStrength;
    }

    /// <summary>
    /// <c>Army::Reset( const bool defaultArmy )</c> (army.cpp:1343-1378): creates the minimum or
    /// default starting army of the commanding hero's faction.
    /// </summary>
    public void Reset(bool defaultArmy = false)
    {
        Clean();

        if (_commander is null || !_commander.IsHeroes())
        {
            return;
        }

        int race = _commander.GetRace();
        // Sometimes heroes created solely for the purpose of showing an avatar may not have a race.
        if (race == Race.NONE)
        {
            return;
        }

        if (!defaultArmy)
        {
            int single = Monster.FromDwelling(race, Monster.DWELLING_MONSTER1).Id;
            JoinTroop(single, 1, false);
            return;
        }

        JoinStartingMonsters(Monster.FromDwelling(race, Monster.DWELLING_MONSTER1).Id);

        if (Core.Random.Rand.Get(1, 10) == 1)
        {
            return;
        }

        JoinStartingMonsters(Monster.FromDwelling(race, Monster.DWELLING_MONSTER2).Id);
    }

    private void JoinStartingMonsters(int monsterId)
    {
        (uint min, uint max) = GetNumberOfMonstersInStartingArmy(monsterId);
        if (!JoinTroop(monsterId, Core.Random.Rand.Get(min, max), false))
        {
            System.Diagnostics.Debug.Assert(false);
        }
    }

    /// <summary><c>getNumberOfMonstersInStartingArmy( monster )</c> (army.cpp:126-152).</summary>
    private static (uint Min, uint Max) GetNumberOfMonstersInStartingArmy(int monsterId)
    {
        MonsterInstance monster = new(monsterId);
        switch (monster.GetMonsterLevel())
        {
            case 1:
                return monsterId switch
                {
                    Monster.Peasant => (30u, 50u),
                    Monster.Goblin => (15u, 25u),
                    Monster.Sprite => (10u, 20u),
                    _ => (6u, 10u),
                };
            case 2:
                return monsterId is Monster.Archer or Monster.Orc ? (3u, 5u) : (2u, 4u);
            default:
                System.Diagnostics.Debug.Assert(false);
                return (0u, 0u);
        }
    }
}

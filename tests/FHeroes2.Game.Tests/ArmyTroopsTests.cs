namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1b tests for the monster / troop basic attributes and the <c>Troops</c> container
/// operations of <c>army.cpp:242-1039</c> and <c>army_troop.cpp</c>.
/// </summary>
public sealed class ArmyTroopsTests
{
    [Fact]
    public void MonsterAndTroopBasicAttributes_MatchTheDataTable()
    {
        MonsterInstance peasant = new(Monster.Peasant);
        Assert.Equal(1u, peasant.GetHitPoints());
        Assert.Equal(1u, peasant.GetDamageMin());
        Assert.Equal(1u, peasant.GetDamageMax());
        Assert.Equal(SpeedType.VERYSLOW, peasant.GetSpeed());
        Assert.Equal(1u, peasant.GetAttack());
        Assert.Equal(1u, peasant.GetDefense());
        Assert.False(peasant.IsAllowUpgrade());

        MonsterInstance archer = new(Monster.Archer);
        Assert.Equal(10u, archer.GetHitPoints());
        Assert.Equal(2u, archer.GetDamageMin());
        Assert.Equal(3u, archer.GetDamageMax());
        Assert.Equal(SpeedType.VERYSLOW, archer.GetSpeed());
        Assert.True(archer.IsAllowUpgrade());

        Troop troop = new(Monster.Archer, 3);
        Assert.True(troop.IsValid());
        Assert.True(troop.IsMonster(Monster.Archer));
        Assert.False(troop.IsMonster(Monster.Ranger));
        // Troop::GetHitPoints / GetDamageMin / GetDamageMax include the stack count
        // (army_troop.cpp:61-74).
        Assert.Equal(30u, troop.GetHitPoints());
        Assert.Equal(6u, troop.GetDamageMin());
        Assert.Equal(9u, troop.GetDamageMax());
        Assert.Equal(SpeedType.VERYSLOW, troop.GetSpeed());
        Assert.Equal(archer.GetMonsterStrength() * 3, troop.GetStrength());

        troop.SetCount(5);
        Assert.Equal(5u, troop.GetCount());
        Assert.Equal(50u, troop.GetHitPoints());

        // Troop::Upgrade() replaces the monster by its upgraded form (monster.h:168-171).
        troop.Upgrade();
        Assert.Equal(Monster.Ranger, troop.GetId());
        Assert.False(troop.IsAllowUpgrade());
        Assert.Equal(50u, troop.GetHitPoints());
    }

    [Fact]
    public void Troops_JoinAssignInsertAndCounts()
    {
        Army army = new();
        Assert.Equal(Army.MaximumTroopCount, army.Size);
        Assert.False(army.IsValid());
        Assert.Equal(0u, army.GetOccupiedSlotCount());

        Assert.True(army.JoinTroop(Monster.Peasant, 10, false));
        Assert.True(army.JoinTroop(Monster.Peasant, 5, false));
        Assert.Equal(1u, army.GetOccupiedSlotCount());
        Assert.Equal(15u, army.GetTroop(0).GetCount());
        Assert.Equal(15u, army.GetCountMonsters(Monster.Peasant));
        Assert.True(army.HasMonster(Monster.Peasant));
        Assert.False(army.HasMonster(Monster.Archer));

        // emptySlotFirst puts a new monster into the first free slot even if the slot list has
        // room; a same-monster stack is used only after no empty slot remains.
        Assert.True(army.JoinTroop(Monster.Archer, 3, true));
        Assert.Equal(Monster.Archer, army.GetTroop(1).GetId());
        Assert.True(army.JoinTroop(Monster.Archer, 2, false));
        Assert.Equal(5u, army.GetTroop(1).GetCount());
        Assert.Equal(2u, army.GetOccupiedSlotCount());

        Army other = new();
        other.JoinTroop(Monster.Pikeman, 7, false);
        army.Assign(other);
        Assert.Equal(1u, army.GetOccupiedSlotCount());
        Assert.Equal(Monster.Pikeman, army.GetTroop(0).GetId());
        Assert.Equal(7u, army.GetTroop(0).GetCount());
        Assert.False(army.GetTroop(1).IsValid());

        // Insert / PushBack / PopBack behave like the vector operations of Troops.
        army.PushBack(Monster.Goblin, 4);
        Assert.Equal(Army.MaximumTroopCount + 1, army.Size);
        Assert.Equal(Monster.Goblin, army.GetTroop(Army.MaximumTroopCount).GetId());
        army.PopBack();
        Assert.Equal(Army.MaximumTroopCount, army.Size);

        Army second = new();
        second.JoinTroop(Monster.Wolf, 2, false);
        army.Insert(second);
        Assert.Equal(Army.MaximumTroopCount + Army.MaximumTroopCount, army.Size);
        Assert.Equal(Monster.Wolf, army.GetTroop(Army.MaximumTroopCount).GetId());

        // UpgradeMonsters upgrades all valid stacks of the given monster.
        army.UpgradeMonsters(Monster.Pikeman);
        Assert.Equal(Monster.VeteranPikeman, army.GetTroop(0).GetId());
        Assert.Equal(7u, army.GetTroop(0).GetCount());
    }

    [Fact]
    public void Troops_UniqueUndeadSameAndTotalHP()
    {
        Army army = new();
        army.JoinTroop(Monster.Peasant, 2, false);
        // Force a second duplicate stack into slot 1.
        army.GetTroop(1).Set(Monster.Peasant, 3);
        Assert.False(army.AreAllTroopsUnique());
        Assert.True(army.AllTroopsAreTheSame());
        Assert.False(army.AllTroopsAreUndead());
        // army.cpp:513-521 multiplies the count with Troop::GetHitPoints() (count * hp).
        Assert.Equal(
            (2u * army.GetTroop(0).GetHitPoints()) + (3u * army.GetTroop(1).GetHitPoints()),
            army.GetTotalHP());

        Army undead = new();
        undead.JoinTroop(Monster.Skeleton, 4, false);
        Assert.True(undead.AreAllTroopsUnique());
        Assert.True(undead.AllTroopsAreUndead());
        Assert.True(undead.AllTroopsAreTheSame());

        Army empty = new();
        Assert.False(empty.AllTroopsAreUndead());
        Assert.True(empty.AllTroopsAreTheSame());

        Army mixed = new();
        mixed.JoinTroop(Monster.Peasant, 2, false);
        mixed.JoinTroop(Monster.Archer, 2, false);
        Assert.False(mixed.AllTroopsAreTheSame());
        Assert.True(mixed.AreAllTroopsUnique());
        Assert.NotNull(mixed.GetFirstValid());
        Assert.Equal(Monster.Peasant, mixed.GetFirstValid()!.GetId());
    }

    [Fact]
    public void Troops_WeakestStrongestSlowestFastest()
    {
        Army army = new();
        army.JoinTroop(Monster.BlackDragon, 1, false);
        army.JoinTroop(Monster.Peasant, 1, false);
        army.JoinTroop(Monster.Griffin, 1, false);

        Troop? weakest = army.GetWeakestTroop();
        Troop? fastest = army.GetFastestTroop();
        Troop? slowest = army.GetSlowestTroop();

        Assert.NotNull(weakest);
        Assert.Equal(Monster.Peasant, weakest!.GetId());
        Assert.NotNull(slowest);
        Assert.Equal(Monster.Peasant, slowest!.GetId());
        Assert.NotNull(fastest);

        MonsterInstance fastestMonster = fastest!.GetMonster();
        foreach (Troop troop in army.Troops)
        {
            if (!troop.IsValid())
            {
                continue;
            }

            Assert.True(weakest.GetStrength() <= troop.GetStrength());
            Assert.True(fastestMonster.GetSpeed() >= troop.GetSpeed());
            Assert.True(slowest.GetSpeed() <= troop.GetSpeed());
        }

        Assert.True(Army.WeakestTroop(new Troop(Monster.Peasant, 1), new Troop(Monster.BlackDragon, 1)));
        Assert.True(Army.StrongestTroop(new Troop(Monster.BlackDragon, 1), new Troop(Monster.Peasant, 1)));
        Assert.True(Army.SlowestTroop(new Troop(Monster.Peasant, 1), new Troop(Monster.BlackDragon, 1)));
        Assert.True(Army.FastestTroop(new Troop(Monster.BlackDragon, 1), new Troop(Monster.Peasant, 1)));
    }

    [Fact]
    public void Troops_MergeAndGetOptimized()
    {
        Army army = new();
        army.JoinTroop(Monster.Peasant, 10, false); // slot 0
        // Force duplicate stacks into slots 1 and 2.
        army.GetTroop(1).Set(Monster.Peasant, 5);
        army.GetTroop(2).Set(Monster.Archer, 2);

        Assert.True(army.MergeSameMonsterOnce());
        Assert.Equal(15u, army.GetTroop(0).GetCount());
        Assert.False(army.GetTroop(1).IsValid());
        Assert.False(army.MergeSameMonsterOnce());

        army.GetTroop(1).Set(Monster.Peasant, 3);
        army.MergeSameMonsterTroops();
        Assert.Equal(18u, army.GetTroop(0).GetCount());
        Assert.False(army.GetTroop(1).IsValid());
        Assert.Equal(Monster.Archer, army.GetTroop(2).GetId());

        army.GetTroop(1).Set(Monster.Archer, 4);
        List<Troop> optimized = army.GetOptimized();
        Assert.Equal(2, optimized.Count);
        Assert.Equal(18u, optimized.Find(t => t.GetId() == Monster.Peasant)!.GetCount());
        Assert.Equal(6u, optimized.Find(t => t.GetId() == Monster.Archer)!.GetCount());
    }

    [Fact]
    public void Troops_SplitAndFillFreeSlots()
    {
        Army army = new();
        army.JoinTroop(Monster.Peasant, 10, false);
        army.AddNewTroopsToFreeSlots(new Troop(Monster.Peasant, 10), 4);
        Assert.Equal(5u, army.GetOccupiedSlotCount());
        Assert.Equal(new uint[] { 10, 3, 3, 2, 2 }, army.Troops.Select(t => t.GetCount()).ToArray());

        Army army2 = new();
        army2.JoinTroop(Monster.Peasant, 10, false);
        Troop selected = army2.GetTroop(0);
        army2.SplitTroopIntoFreeSlots(new Troop(Monster.Peasant, 8), selected, 2);
        Assert.Equal(new uint[] { 10, 4, 4, 0, 0 }, army2.Troops.Select(t => t.GetCount()).ToArray());

        // A selected slot that is not part of the army does nothing (army.cpp:836-842).
        Army army3 = new();
        army3.JoinTroop(Monster.Peasant, 10, false);
        army3.SplitTroopIntoFreeSlots(new Troop(Monster.Peasant, 8), new Troop(Monster.Peasant, 1), 2);
        Assert.Equal(1u, army3.GetOccupiedSlotCount());

        // splitStackOfWeakestUnitsIntoFreeSlots: weakest stack 10 split into 4 slots -> 6 + 1*4.
        Army army4 = new();
        army4.JoinTroop(Monster.Peasant, 10, false);
        army4.JoinTroop(Monster.BlackDragon, 2, false);
        army4.SplitStackOfWeakestUnitsIntoFreeSlots();
        Assert.Equal(5u, army4.GetOccupiedSlotCount());
        // 3 free slots: the peasant stack of 10 becomes 7 + 1 + 1 + 1.
        Assert.Equal(7u, army4.GetTroop(0).GetCount());
        Assert.Equal(10u, army4.GetCountMonsters(Monster.Peasant));
        Assert.Equal(4, army4.Troops.Count(t => t.IsValid() && t.GetId() == Monster.Peasant));

        Army army5 = new();
        army5.JoinTroop(Monster.Peasant, 10, false);
        army5.AssignToFirstFreeSlot(new Troop(Monster.Archer, 1), 7);
        Assert.Equal(Monster.Archer, army5.GetTroop(1).GetId());
        Assert.Equal(7u, army5.GetTroop(1).GetCount());
    }

    [Fact]
    public void Troops_MergeWeakestAndJoinAllOfType()
    {
        Army full = new();
        full.JoinTroop(Monster.Peasant, 5, false); // slot 0
        full.GetTroop(1).Set(Monster.Peasant, 5);
        full.GetTroop(2).Set(Monster.Archer, 10);
        full.GetTroop(3).Set(Monster.Pikeman, 5);
        full.GetTroop(4).Set(Monster.Swordsman, 5);
        Assert.True(full.IsFullHouse);

        Assert.True(full.MergeWeakestTroopsIfNeeded());
        Assert.False(full.IsFullHouse);
        Assert.Equal(10u, full.GetCountMonsters(Monster.Peasant));
        Assert.Equal(4u, full.GetOccupiedSlotCount());

        Army unique = new();
        unique.GetTroop(0).Set(Monster.Peasant, 1);
        unique.GetTroop(1).Set(Monster.Archer, 1);
        unique.GetTroop(2).Set(Monster.Pikeman, 1);
        unique.GetTroop(3).Set(Monster.Swordsman, 1);
        unique.GetTroop(4).Set(Monster.Cavalry, 1);
        Assert.False(unique.MergeWeakestTroopsIfNeeded());

        Army army = new();
        army.GetTroop(0).Set(Monster.Peasant, 10);
        army.GetTroop(2).Set(Monster.Peasant, 5);
        army.GetTroop(3).Set(Monster.Archer, 3);
        Troop target = army.GetTroop(0);
        army.JoinAllTroopsOfType(target);
        Assert.Equal(15u, army.GetTroop(0).GetCount());
        Assert.False(army.GetTroop(2).IsValid());
        Assert.Equal(Monster.Archer, army.GetTroop(3).GetId());
    }

    [Fact]
    public void Troops_ReinforcementValueAndJoinStrongest()
    {
        Army main = new();
        main.JoinTroop(Monster.Peasant, 10, false);
        Army reinforcement = new();
        reinforcement.JoinTroop(Monster.Archer, 5, false);

        // The reinforcement value is the strength difference after inserting the optimized
        // reinforcement into a copy of this army (army.cpp:350-366).
        double expected = reinforcement.GetTroop(0).GetStrength();
        Assert.Equal(expected, main.GetReinforcementValue(reinforcement), 6);

        // A reinforcement that cannot enter the 5 slots contributes nothing: the main army
        // holds five distinct strong stacks, so merging cannot free a slot for the peasant.
        Army fullMain = new();
        int[] strongMonsters = [Monster.BlackDragon, Monster.RedDragon, Monster.GreenDragon, Monster.Titan, Monster.Phoenix];
        for (int i = 0; i < Army.MaximumTroopCount; ++i)
        {
            fullMain.GetTroop(i).Set(strongMonsters[i], 100);
        }

        Army weak = new();
        weak.JoinTroop(Monster.Peasant, 1, false);
        Assert.Equal(0.0, fullMain.GetReinforcementValue(weak), 6);

        // JoinStrongest moves/merges same-slot stacks first, then fills empty slots.
        Army receiver = new();
        receiver.GetTroop(0).Set(Monster.Peasant, 10);
        Army giver = new();
        giver.GetTroop(0).Set(Monster.Peasant, 5);
        giver.GetTroop(1).Set(Monster.Archer, 4);

        receiver.JoinStrongest(giver, false);
        Assert.Equal(15u, receiver.GetTroop(0).GetCount());
        Assert.Equal(Monster.Archer, receiver.GetTroop(1).GetId());
        Assert.Equal(4u, receiver.GetTroop(1).GetCount());
        Assert.Equal(0u, giver.GetOccupiedSlotCount());

        // keepAtLeastOneSlotForGiver leaves at least one stack to the giver.
        Army receiver2 = new();
        receiver2.GetTroop(0).Set(Monster.Peasant, 10);
        receiver2.GetTroop(1).Set(Monster.Archer, 4);
        Army giver2 = new();
        giver2.GetTroop(0).Set(Monster.Peasant, 5);
        giver2.GetTroop(1).Set(Monster.Archer, 4);

        receiver2.JoinStrongest(giver2, true);
        Assert.True(giver2.IsValid());
        Assert.True(receiver2.IsValid());

        // SwapTroops exchanges the two stack definitions.
        Troop a = new(Monster.Peasant, 1);
        Troop b = new(Monster.BlackDragon, 2);
        Army.SwapTroops(a, b);
        Assert.Equal(Monster.BlackDragon, a.GetId());
        Assert.Equal(2u, a.GetCount());
        Assert.Equal(Monster.Peasant, b.GetId());
        Assert.Equal(1u, b.GetCount());
    }
}

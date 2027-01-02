using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1g3 tests for <c>Artifact</c> behavior, <c>BagArtifacts</c> and <c>UltimateArtifact</c>
/// (<c>artifact.cpp:95-1512</c>, <c>artifact_ultimate.cpp:30-67</c>).
/// </summary>
[Collection("WorldState")]
public sealed class ArtifactBagTests
{
    [Fact]
    public void Artifact_SpellBookAndFreeSpellUsage()
    {
        Artifact scroll = new(Artifact.SPELL_SCROLL);
        Assert.Equal(Spell.NONE, scroll.GetSpellId());
        scroll.SetSpell(Spell.FIREBALL);
        Assert.Equal(Spell.FIREBALL, scroll.GetSpellId());
        Assert.Equal(Spell.FIREBALL, scroll.GetSpellId());
        Assert.Equal(0, scroll.GetUsageCount());

        // SetSpell is only valid for SPELL_SCROLL (artifact.cpp:404-410).
        Artifact sword = new(Artifact.ULTIMATE_SWORD);
        int before = sword.GetSpellId();
        sword.SetSpell(Spell.FIREBALL);
        Assert.Equal(before, sword.GetSpellId());
        Assert.Equal(Spell.NONE, sword.GetSpellId());

        // Battle Garb has a fixed ADD_SPELL bonus (Town Portal).
        Artifact battleGarb = new(Artifact.BATTLE_GARB);
        Assert.Equal(Spell.TOWNPORTAL, battleGarb.GetSpellId());

        // Scroll of the Depths: ADD_FREE_SPELL bonus fills extraInfo in the constructor (artifact.cpp:98-105).
        Artifact depths = new(Artifact.SCROLL_OF_THE_DEPTHS);
        Assert.Equal(Spell.SUMMONWELEMENT, depths.GetSpellId());
        Assert.Equal(5, depths.GetUsageCount());
        depths.DecreaseUsageCount();
        Assert.Equal(4, depths.GetUsageCount());
        for (int i = 0; i < 10; ++i)
        {
            depths.DecreaseUsageCount();
        }

        Assert.Equal(0, depths.GetUsageCount());

        depths.Reset();
        Assert.Equal(Artifact.UNKNOWN, depths.GetID());
        Assert.Equal(Spell.NONE, depths.GetSpellId());
        Assert.Equal(0, depths.GetUsageCount());
    }

    [Fact]
    public void Artifact_BasicPropertiesDescriptionsAndValues()
    {
        Artifact unknown = new();
        Assert.Equal(Artifact.UNKNOWN, unknown.GetID());
        Assert.Equal(255u, unknown.IndexSprite32());
        Assert.Equal(0u, unknown.IndexSprite64());
        Assert.False(unknown.IsValid);

        Artifact sword = new(Artifact.ULTIMATE_SWORD);
        Assert.Equal(Artifact.ULTIMATE_SWORD - 1, (int)sword.IndexSprite32());
        Assert.Equal((uint)Artifact.ULTIMATE_SWORD, sword.IndexSprite64());
        Assert.True(sword.IsValid);
        Assert.True(sword.IsUltimate);
        Assert.False(sword.ContainsCurses());
        Assert.True(new Artifact(Artifact.FIZBIN_MISFORTUNE).ContainsCurses());

        Assert.Equal(12.0, sword.GetArtifactValue());
        Assert.Equal(1.25, new Artifact(Artifact.ENDLESS_SACK_GOLD).GetArtifactValue());
        Assert.Equal(-2.0, new Artifact(Artifact.FIZBIN_MISFORTUNE).GetArtifactValue());
        Assert.Equal(-1.25, new Artifact(Artifact.TAX_LIEN).GetArtifactValue());
        Assert.Equal(3.5, new Artifact(Artifact.TRUE_COMPASS_MOBILITY).GetArtifactValue());
        Assert.Equal(22.0, new Artifact(Artifact.BATTLE_GARB).GetArtifactValue());
        Assert.Equal(1.0, new Artifact(Artifact.STATESMAN_QUILL).GetArtifactValue());
        // Arm of the Martyr: +3 spell power - 1 (undead morale penalty) = 2.
        Assert.Equal(2.0, new Artifact(Artifact.ARM_MARTYR).GetArtifactValue());
        Assert.Equal(1.0, new Artifact(Artifact.SCROLL_OF_THE_DEPTHS).GetArtifactValue());

        Assert.Contains("Ultimate Sword of Dominion", sword.GetDescription());
        Assert.Contains("Town Portal", new Artifact(Artifact.BATTLE_GARB).GetDescription());
        Assert.Equal(
            "You find an elaborate container which houses an old vellum scroll.",
            Artifact.GetDiscoveryDescription(new Artifact(Artifact.SPELL_SCROLL)).Split('.')[0] + ".");
        Assert.Equal(string.Empty, Artifact.GetDiscoveryDescription(new Artifact(Artifact.UNKNOWN)));

        Assert.True(Artifact.IsPriceOfLoyaltyArtifact(Artifact.SPELL_SCROLL));
        Assert.True(Artifact.IsPriceOfLoyaltyArtifact(Artifact.SPADE_NECROMANCY));
        Assert.False(Artifact.IsPriceOfLoyaltyArtifact(Artifact.MAGIC_BOOK));
        Assert.False(Artifact.IsPriceOfLoyaltyArtifact(Artifact.SCROLL_OF_THE_DEPTHS));

        Assert.Equal(1000u, Artifact.GoldInsteadArtifact(Mp2ObjectType.Skeleton));
        Assert.Equal(1000u, Artifact.GoldInsteadArtifact(Mp2ObjectType.TreasureChest));
        Assert.Equal(1500u, Artifact.GoldInsteadArtifact(Mp2ObjectType.SeaChest));
        Assert.Equal(2000u, Artifact.GoldInsteadArtifact(Mp2ObjectType.Graveyard));
        Assert.Equal(5000u, Artifact.GoldInsteadArtifact(Mp2ObjectType.Shipwreck));
        Assert.Equal(0u, Artifact.GoldInsteadArtifact(Mp2ObjectType.Resource));
    }

    [Fact]
    public void Bag_PushRemoveMagicBookAndCapacity()
    {
        BagArtifacts bag = new();
        Assert.Equal(BagArtifacts.MaxCapacity, bag.Size);
        Assert.Equal(0u, bag.CountArtifacts());
        Assert.False(bag.IsFull());

        // Magic Book goes to the first slot and shifts existing artifacts right (artifact.cpp:921-927).
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.Equal(Artifact.ULTIMATE_SWORD, bag[0].GetID());
        Assert.True(bag.PushArtifact(new Artifact(Artifact.MAGIC_BOOK)));
        Assert.Equal(Artifact.MAGIC_BOOK, bag[0].GetID());
        Assert.Equal(Artifact.ULTIMATE_SWORD, bag[1].GetID());
        Assert.False(bag.PushArtifact(new Artifact(Artifact.MAGIC_BOOK)));
        Assert.Equal(2u, bag.CountArtifacts());
        Assert.True(bag.IsPresentArtifact(new Artifact(Artifact.MAGIC_BOOK)));
        Assert.True(bag.IsPresentArtifact(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.False(bag.IsPresentArtifact(new Artifact(Artifact.ULTIMATE_BOOK)));

        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.Equal(2u, bag.Count(new Artifact(Artifact.ULTIMATE_SWORD)));

        bag.RemoveArtifact(new Artifact(Artifact.ULTIMATE_SWORD));
        Assert.Equal(1u, bag.Count(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.Equal(2u, bag.CountArtifacts());

        // Fill the remaining 12 slots.
        int[] fillers =
        [
            Artifact.ULTIMATE_BOOK, Artifact.ULTIMATE_CLOAK, Artifact.ULTIMATE_WAND,
            Artifact.ULTIMATE_SHIELD, Artifact.ULTIMATE_STAFF, Artifact.ULTIMATE_CROWN,
            Artifact.GOLDEN_GOOSE, Artifact.ARCANE_NECKLACE, Artifact.CASTER_BRACELET,
            Artifact.MAGE_RING, Artifact.WITCHES_BROACH,
        ];
        foreach (int id in fillers)
        {
            Assert.True(bag.PushArtifact(new Artifact(id)), $"failed to push artifact {id}");
        }

        Assert.False(bag.IsFull());
        Assert.True(bag.PushArtifact(new Artifact(Artifact.MEDAL_VALOR)));
        Assert.True(bag.IsFull());
        Assert.Equal((uint)BagArtifacts.MaxCapacity, bag.CountArtifacts());
        Assert.False(bag.PushArtifact(new Artifact(Artifact.MEDAL_COURAGE)));
    }

    [Fact]
    public void Bag_ContainSpellAndBonusCursePresence()
    {
        BagArtifacts bag = new();
        Artifact scroll = new(Artifact.SPELL_SCROLL);
        scroll.SetSpell(Spell.FIREBALL);
        Assert.True(bag.PushArtifact(scroll));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.SCROLL_OF_THE_DEPTHS)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.HELMET_ANDURAN)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.SWORD_ANDURAN)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.BREASTPLATE_ANDURAN)));

        Assert.True(bag.ContainSpell(Spell.FIREBALL));
        Assert.True(bag.ContainSpell(Spell.SUMMONWELEMENT));
        Assert.False(bag.ContainSpell(Spell.HASTE));

        Assert.True(bag.IsArtifactBonusPresent(ArtifactBonusType.ATTACK_SKILL));
        Assert.False(bag.IsArtifactBonusPresent(ArtifactBonusType.LUCK));
        Assert.True(bag.IsArtifactCursePresent(ArtifactCurseType.MORALE));
        Assert.False(bag.IsArtifactCursePresent(ArtifactCurseType.GOLD_PENALTY));

        // Three Anduran parts assemble into the Battle Garb (artifact.cpp:1461-1490).
        List<ArtifactSetData> assembled = bag.AssembleArtifactSetIfPossible();
        Assert.Single(assembled);
        Assert.Equal(Artifact.BATTLE_GARB, assembled[0].AssembledArtifactID);
        Assert.Equal("The three Anduran artifacts magically combine into one.", assembled[0].AssembleMessage);
        Assert.True(bag.IsPresentArtifact(new Artifact(Artifact.BATTLE_GARB)));
        Assert.False(bag.IsPresentArtifact(new Artifact(Artifact.HELMET_ANDURAN)));
        Assert.False(bag.IsPresentArtifact(new Artifact(Artifact.SWORD_ANDURAN)));
        Assert.False(bag.IsPresentArtifact(new Artifact(Artifact.BREASTPLATE_ANDURAN)));
        Assert.Empty(bag.AssembleArtifactSetIfPossible());
    }

    [Fact]
    public void Bag_TotalEffectsMultipliedPercentAndFirstArtifact()
    {
        BagArtifacts bag = new();
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_BOOK)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_BOOK)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.MEDAL_VALOR)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.MEDAL_VALOR)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.MEDAL_COURAGE)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.TAX_LIEN)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.TAX_LIEN)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.BROACH_SHIELDING)));

        // Cumulative bonus: every copy adds its value (artifact.cpp:641-649).
        Assert.Equal(24, bag.GetTotalArtifactEffectValue(ArtifactBonusType.KNOWLEDGE_SKILL));
        string bonusDescription = string.Empty;
        Assert.Equal(24, bag.GetTotalArtifactEffectValue(ArtifactBonusType.KNOWLEDGE_SKILL, ref bonusDescription));
        Assert.Equal("Ultimate Book of Knowledge +24\n", bonusDescription);

        // Unique per artifact type: copies of the same artifact do not stack (artifact.cpp:650-665).
        Assert.Equal(2, bag.GetTotalArtifactEffectValue(ArtifactBonusType.MORALE));
        string moraleDescription = string.Empty;
        Assert.Equal(2, bag.GetTotalArtifactEffectValue(ArtifactBonusType.MORALE, ref moraleDescription));
        Assert.Equal("Medal of Valor +1\nMedal of Courage +1\n", moraleDescription);

        // Cumulative curse: two Tax Liens sum to 500.
        Assert.Equal(500, bag.GetTotalArtifactEffectValue(ArtifactCurseType.GOLD_PENALTY));
        string goldPenaltyDescription = string.Empty;
        Assert.Equal(500, bag.GetTotalArtifactEffectValue(ArtifactCurseType.GOLD_PENALTY, ref goldPenaltyDescription));
        Assert.Equal("Tax Lien -500\n", goldPenaltyDescription);

        // Non-cumulative curse: two Fizbins still count once.
        Assert.Equal(2, bag.GetTotalArtifactEffectValue(ArtifactCurseType.MORALE));
        string curseMoraleDescription = string.Empty;
        Assert.Equal(2, bag.GetTotalArtifactEffectValue(ArtifactCurseType.MORALE, ref curseMoraleDescription));
        Assert.Equal("Fizbin of Misfortune -2\n", curseMoraleDescription);

        // Multiplied percent: all distinct artifact types with the bonus (artifact.cpp:814-868).
        Assert.Equal(new[] { 50 }, bag.GetTotalArtifactMultipliedPercent(ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT));
        Assert.Empty(bag.GetTotalArtifactMultipliedPercent(ArtifactBonusType.ATTACK_SKILL));
        Assert.Empty(bag.GetTotalArtifactMultipliedPercent(ArtifactCurseType.GOLD_PENALTY));

        Assert.Equal(Artifact.ULTIMATE_BOOK, bag.GetFirstArtifactWithBonus(ArtifactBonusType.KNOWLEDGE_SKILL).GetID());
        Assert.Equal(Artifact.MEDAL_VALOR, bag.GetFirstArtifactWithBonus(ArtifactBonusType.MORALE).GetID());
        Assert.Equal(Artifact.UNKNOWN, bag.GetFirstArtifactWithBonus(ArtifactBonusType.LUCK).GetID());
        Assert.Equal(Artifact.FIZBIN_MISFORTUNE, bag.GetFirstArtifactWithCurse(ArtifactCurseType.MORALE).GetID());
        Assert.Equal(Artifact.TAX_LIEN, bag.GetFirstArtifactWithCurse(ArtifactCurseType.GOLD_PENALTY).GetID());
        Assert.Equal(Artifact.UNKNOWN, bag.GetFirstArtifactWithCurse(ArtifactCurseType.NO_JOINING_ARMIES).GetID());

        Assert.True(bag.HasUsageLimitedArtifacts() == false);
        Assert.True(bag.PushArtifact(new Artifact(Artifact.SCROLL_OF_THE_DEPTHS)));
        Assert.True(bag.HasUsageLimitedArtifacts());

        // Bag value is the sum of every valid artifact's value:
        // 2x Ultimate Book (12 each), 2x Medal of Valor (1) + Medal of Courage (1),
        // 2x Fizbin (-2), 2x Tax Lien (-1.25), Broach of Shielding (bonus 1 - curse 2),
        // Scroll of the Depths (1).
        double expectedValue = 12 * 2 + 1 * 3 - 2 * 2 - 1.25 * 2 + (1.0 - 2.0) + 1.0;
        Assert.Equal(expectedValue, bag.GetArtifactValue(), 6);
    }

    [Fact]
    public void Bag_SortFromWorstToBestAndString()
    {
        BagArtifacts bag = new();
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ULTIMATE_SWORD)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
        Assert.True(bag.PushArtifact(new Artifact(Artifact.ENDLESS_SACK_GOLD)));

        bag.SortFromWorstToBest();

        // All 14 slots participate in the sort: unknown artifacts have value 0, so the
        // negative artifact stays first and the positive ones are pushed to the end.
        Assert.Equal(Artifact.FIZBIN_MISFORTUNE, bag[0].GetID());
        Assert.Equal(Artifact.UNKNOWN, bag[1].GetID());
        Assert.Equal(Artifact.UNKNOWN, bag[11].GetID());
        Assert.Equal(Artifact.ENDLESS_SACK_GOLD, bag[12].GetID());
        Assert.Equal(Artifact.ULTIMATE_SWORD, bag[13].GetID());

        Assert.Equal(
            "Fizbin of Misfortune, Endless Sack of Gold, Ultimate Sword of Dominion, ",
            bag.String());
    }

    [Fact]
    public void Bag_ExchangeArtifacts_UsesReferenceRules()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World.Get().GenerateUninitializedMap(8);

            Heroes taker = new(Heroes.LORDKILBURN, Race.KNGT);
            Heroes giver = new(Heroes.GEM, Race.SORC);

            // Giver has Necromancy: necromancy artifacts go to him.
            giver.SetSecondarySkill(SecondarySkill.NECROMANCY, Skill.Level.BASIC, 10);

            // Taker has a spell book with Fireball: a Fireball scroll is useless for him.
            Assert.True(taker.SpellBookActivate());
            taker.AppendSpellToBook(Spell.FIREBALL, true);
            Artifact fireballScroll = new(Artifact.SPELL_SCROLL);
            fireballScroll.SetSpell(Spell.FIREBALL);

            BagArtifacts takerBag = taker.GetBagArtifacts();
            BagArtifacts giverBag = giver.GetBagArtifacts();
            Assert.True(takerBag.PushArtifact(new Artifact(Artifact.ENDLESS_SACK_GOLD)));
            Assert.True(takerBag.PushArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
            Assert.True(takerBag.PushArtifact(new Artifact(Artifact.SPADE_NECROMANCY)));
            Assert.True(takerBag.PushArtifact(fireballScroll));
            Assert.True(takerBag.PushArtifact(new Artifact(Artifact.ULTIMATE_BOOK)));

            BagArtifacts.ExchangeArtifacts(taker, giver);

            // Pure cursed artifact goes to the other bag; necromancy artifact and duplicated scroll go to the giver.
            Assert.True(giverBag.IsPresentArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
            Assert.True(giverBag.IsPresentArtifact(new Artifact(Artifact.SPADE_NECROMANCY)));
            Assert.True(giverBag.IsPresentArtifact(fireballScroll));
            Assert.False(takerBag.IsPresentArtifact(new Artifact(Artifact.FIZBIN_MISFORTUNE)));
            Assert.False(takerBag.IsPresentArtifact(new Artifact(Artifact.SPADE_NECROMANCY)));
            Assert.False(takerBag.IsPresentArtifact(fireballScroll));

            // Magic Book stays in the taker's bag (exchange never moves it).
            Assert.True(takerBag.IsPresentArtifact(new Artifact(Artifact.MAGIC_BOOK)));
            // Taker keeps the best artifacts.
            Assert.True(takerBag.IsPresentArtifact(new Artifact(Artifact.ULTIMATE_BOOK)));
            Assert.True(takerBag.IsPresentArtifact(new Artifact(Artifact.ENDLESS_SACK_GOLD)));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void UltimateArtifact_SetResetAndOffset()
    {
        UltimateArtifact ultimate = new();
        Assert.Equal(-1, ultimate.GetPosition());
        Assert.False(ultimate.IsPosition(-1));
        Assert.False(ultimate.IsFound());
        Assert.False(ultimate.IsValid);
        Assert.Equal(0, ultimate.Offset.X);
        Assert.Equal(0, ultimate.Offset.Y);

        Artifact sword = new(Artifact.ULTIMATE_SWORD);
        ultimate.Set(42, sword);
        Assert.Equal(Artifact.ULTIMATE_SWORD, ultimate.GetID());
        Assert.Equal(Artifact.ULTIMATE_SWORD, ultimate.GetArtifact().GetID());
        Assert.Equal(42, ultimate.GetPosition());
        Assert.True(ultimate.IsPosition(42));
        Assert.False(ultimate.IsPosition(41));
        Assert.False(ultimate.IsFound());
        // Offset is in [-2, 2] x [-1, 1] (artifact_ultimate.cpp:40-41).
        Assert.InRange(ultimate.Offset.X, -2, 2);
        Assert.InRange(ultimate.Offset.Y, -1, 1);

        ultimate.MarkAsFound();
        Assert.True(ultimate.IsFound());
        ultimate.Reset();
        Assert.Equal(Artifact.UNKNOWN, ultimate.GetID());
        Assert.Equal(-1, ultimate.GetPosition());
        Assert.False(ultimate.IsPosition(42));
        Assert.False(ultimate.IsFound());
        Assert.Equal(0, ultimate.Offset.X);
        Assert.Equal(0, ultimate.Offset.Y);

        // Invalid artifact passed to Set picks a random ultimate artifact (artifact_ultimate.cpp:33).
        ultimate.Set(7, new Artifact(Artifact.UNKNOWN));
        Assert.True(ultimate.IsUltimate);
        Assert.True(ultimate.IsValid);

        // One low priority bug: Set with a non-ultimate valid artifact keeps it unchanged.
        ultimate.Set(8, new Artifact(Artifact.MEDAL_VALOR));
        Assert.Equal(Artifact.MEDAL_VALOR, ultimate.GetID());
    }
}

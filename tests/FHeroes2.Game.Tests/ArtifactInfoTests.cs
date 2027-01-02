using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M5.1g2 tests for <c>artifact_info.cpp</c>: the artifact data table (names, descriptions,
/// bonuses, curses), classification helpers and description formatting.
/// </summary>
public sealed class ArtifactInfoTests
{
    [Fact]
    public void Table_CoversAllArtifactIds_AndEveryArtifactHasAnEffect()
    {
        for (int id = 0; id < Artifact.ARTIFACT_COUNT; ++id)
        {
            ArtifactData data = ArtifactInfo.GetArtifactData(id);
            Assert.Equal(Artifact.Names[id], data.UntranslatedName);
            Assert.False(string.IsNullOrEmpty(data.UntranslatedBaseDescription));

            // artifact_info.cpp:822-826: an artifact with no effects cannot exist.
            Assert.True(data.Bonuses.Count + data.Curses.Count > 0, $"artifact {id} has no effect");

            foreach (ArtifactBonus bonus in data.Bonuses)
            {
                Assert.True(bonus.Value >= 0, $"artifact {id} bonus {bonus.Type} value");
                Assert.True(bonus.ExtraValue >= 0, $"artifact {id} bonus {bonus.Type} extraValue");
            }

            foreach (ArtifactCurse curse in data.Curses)
            {
                Assert.True(curse.Value >= 0, $"artifact {id} curse {curse.Type} value");
            }
        }

        // Out of range ids fall back to the invalid artifact entry (artifact_info.cpp:1008-1012).
        Assert.Same(ArtifactInfo.GetArtifactData(0), ArtifactInfo.GetArtifactData(-1));
        Assert.Same(ArtifactInfo.GetArtifactData(0), ArtifactInfo.GetArtifactData(Artifact.ARTIFACT_COUNT));
        Assert.Equal("Invalid Artifact", ArtifactInfo.GetArtifactData(-1).UntranslatedName);
    }

    [Fact]
    public void DiscoveryDescriptions_AreNullOnlyForNonTreasureEntries()
    {
        int[] noDiscovery = [0, 1, 2, 3, 4, 5, 6, 7, 8, 83, 84, 85, 86];
        for (int id = 0; id < Artifact.ARTIFACT_COUNT; ++id)
        {
            ArtifactData data = ArtifactInfo.GetArtifactData(id);
            if (noDiscovery.Contains(id))
            {
                Assert.Null(data.UntranslatedDiscoveryEventDescription);
            }
            else
            {
                Assert.False(string.IsNullOrEmpty(data.UntranslatedDiscoveryEventDescription), $"artifact {id} discovery text");
            }
        }

        Assert.Equal(
            "After rescuing a Sorceress from a cursed tomb, she rewards your heroism with an exquisite jeweled necklace.",
            ArtifactInfo.GetArtifactData(Artifact.ARCANE_NECKLACE).UntranslatedDiscoveryEventDescription);
        Assert.Equal(
            "A merchant from far away lands trades you a new invention of his people for traveling supplies. It makes distant objects appear closer, and he calls it...\n\na telescope.",
            ArtifactInfo.GetArtifactData(Artifact.TELESCOPE).UntranslatedDiscoveryEventDescription);
    }

    [Fact]
    public void UltimateArtifacts_HaveTheDocumentedBonuses()
    {
        AssertBonus(Artifact.ULTIMATE_BOOK, ArtifactBonusType.KNOWLEDGE_SKILL, 12);
        AssertBonus(Artifact.ULTIMATE_SWORD, ArtifactBonusType.ATTACK_SKILL, 12);
        AssertBonus(Artifact.ULTIMATE_CLOAK, ArtifactBonusType.DEFENSE_SKILL, 12);
        AssertBonus(Artifact.ULTIMATE_WAND, ArtifactBonusType.SPELL_POWER_SKILL, 12);
        AssertBonus(Artifact.ULTIMATE_SHIELD, ArtifactBonusType.ATTACK_SKILL, 6);
        AssertBonus(Artifact.ULTIMATE_SHIELD, ArtifactBonusType.DEFENSE_SKILL, 6);
        AssertBonus(Artifact.ULTIMATE_STAFF, ArtifactBonusType.SPELL_POWER_SKILL, 6);
        AssertBonus(Artifact.ULTIMATE_STAFF, ArtifactBonusType.KNOWLEDGE_SKILL, 6);
        AssertBonus(Artifact.ULTIMATE_CROWN, ArtifactBonusType.ATTACK_SKILL, 4);
        AssertBonus(Artifact.ULTIMATE_CROWN, ArtifactBonusType.DEFENSE_SKILL, 4);
        AssertBonus(Artifact.ULTIMATE_CROWN, ArtifactBonusType.SPELL_POWER_SKILL, 4);
        AssertBonus(Artifact.ULTIMATE_CROWN, ArtifactBonusType.KNOWLEDGE_SKILL, 4);
        AssertBonus(Artifact.GOLDEN_GOOSE, ArtifactBonusType.GOLD_INCOME, 10000);
        Assert.Empty(ArtifactInfo.GetArtifactData(Artifact.ULTIMATE_BOOK).Curses);
    }

    [Fact]
    public void StatMoraleLuckAndMobilityArtifacts_MatchTheReferenceTable()
    {
        AssertBonus(Artifact.ARCANE_NECKLACE, ArtifactBonusType.SPELL_POWER_SKILL, 4);
        AssertBonus(Artifact.CASTER_BRACELET, ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AssertBonus(Artifact.MAGE_RING, ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AssertBonus(Artifact.WITCHES_BROACH, ArtifactBonusType.SPELL_POWER_SKILL, 3);
        AssertBonus(Artifact.DRAGON_SWORD, ArtifactBonusType.ATTACK_SKILL, 3);
        AssertBonus(Artifact.DIVINE_BREASTPLATE, ArtifactBonusType.DEFENSE_SKILL, 3);
        AssertBonus(Artifact.FOREMOST_SCROLL, ArtifactBonusType.KNOWLEDGE_SKILL, 5);
        AssertBonus(Artifact.MEDAL_VALOR, ArtifactBonusType.MORALE, 1);
        AssertBonus(Artifact.FOUR_LEAF_CLOVER, ArtifactBonusType.LUCK, 1);
        AssertBonus(Artifact.NOMAD_BOOTS_MOBILITY, ArtifactBonusType.LAND_MOBILITY, 600);
        AssertBonus(Artifact.TRAVELER_BOOTS_MOBILITY, ArtifactBonusType.LAND_MOBILITY, 300);
        AssertBonus(Artifact.TRUE_COMPASS_MOBILITY, ArtifactBonusType.LAND_MOBILITY, 500);
        AssertBonus(Artifact.TRUE_COMPASS_MOBILITY, ArtifactBonusType.SEA_MOBILITY, 500);
        AssertBonus(Artifact.SAILORS_ASTROLABE_MOBILITY, ArtifactBonusType.SEA_MOBILITY, 1000);
        AssertBonus(Artifact.SPIKED_HELM, ArtifactBonusType.ATTACK_SKILL, 1);
        AssertBonus(Artifact.SPIKED_HELM, ArtifactBonusType.DEFENSE_SKILL, 1);
        AssertBonus(Artifact.BLACK_PEARL, ArtifactBonusType.KNOWLEDGE_SKILL, 2);
        AssertBonus(Artifact.BLACK_PEARL, ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AssertBonus(Artifact.GOLDEN_BOW, ArtifactBonusType.NO_SHOOTING_PENALTY, 50);
        AssertBonus(Artifact.BALLISTA, ArtifactBonusType.EXTRA_CATAPULT_SHOTS, 1);
        AssertBonus(Artifact.ENDLESS_SACK_GOLD, ArtifactBonusType.GOLD_INCOME, 1000);
        AssertBonus(Artifact.ENDLESS_BAG_GOLD, ArtifactBonusType.GOLD_INCOME, 750);
        AssertBonus(Artifact.ENDLESS_PURSE_GOLD, ArtifactBonusType.GOLD_INCOME, 500);
        AssertBonus(Artifact.ENDLESS_POUCH_SULFUR, ArtifactBonusType.SULFUR_INCOME, 1);
        AssertBonus(Artifact.ENDLESS_VIAL_MERCURY, ArtifactBonusType.MERCURY_INCOME, 1);
        AssertBonus(Artifact.ENDLESS_POUCH_GEMS, ArtifactBonusType.GEMS_INCOME, 1);
        AssertBonus(Artifact.ENDLESS_CORD_WOOD, ArtifactBonusType.WOOD_INCOME, 1);
        AssertBonus(Artifact.ENDLESS_CART_ORE, ArtifactBonusType.ORE_INCOME, 1);
        AssertBonus(Artifact.ENDLESS_POUCH_CRYSTAL, ArtifactBonusType.CRYSTAL_INCOME, 1);
    }

    [Fact]
    public void CombinationAndAnduranArtifacts_MatchTheReferenceTable()
    {
        // Battle Garb: +5 attack/defense/spell power, max morale/luck, Town Portal spell.
        ArtifactData battleGarb = ArtifactInfo.GetArtifactData(Artifact.BATTLE_GARB);
        Assert.Equal(6, battleGarb.Bonuses.Count);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.ATTACK_SKILL, 5);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.DEFENSE_SKILL, 5);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.SPELL_POWER_SKILL, 5);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.MAXIMUM_MORALE);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.MAXIMUM_LUCK);
        AssertBonus(Artifact.BATTLE_GARB, ArtifactBonusType.ADD_SPELL, Spell.TOWNPORTAL);

        AssertBonus(Artifact.SWORD_ANDURAN, ArtifactBonusType.ATTACK_SKILL, 5);
        AssertBonus(Artifact.BREASTPLATE_ANDURAN, ArtifactBonusType.DEFENSE_SKILL, 5);
        AssertBonus(Artifact.HELMET_ANDURAN, ArtifactBonusType.SPELL_POWER_SKILL, 5);
        AssertBonus(Artifact.SWORD_BREAKER, ArtifactBonusType.DEFENSE_SKILL, 4);
        AssertBonus(Artifact.SWORD_BREAKER, ArtifactBonusType.ATTACK_SKILL, 1);
        AssertBonus(Artifact.LEGENDARY_SCEPTER, ArtifactBonusType.ATTACK_SKILL, 2);
        AssertBonus(Artifact.LEGENDARY_SCEPTER, ArtifactBonusType.DEFENSE_SKILL, 2);
        AssertBonus(Artifact.LEGENDARY_SCEPTER, ArtifactBonusType.KNOWLEDGE_SKILL, 2);
        AssertBonus(Artifact.LEGENDARY_SCEPTER, ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AssertBonus(Artifact.MASTHEAD, ArtifactBonusType.SEA_BATTLE_MORALE_BOOST, 1);
        AssertBonus(Artifact.MASTHEAD, ArtifactBonusType.SEA_BATTLE_LUCK_BOOST, 1);
        AssertBonus(Artifact.CRYSTAL_BALL, ArtifactBonusType.VIEW_MONSTER_INFORMATION);
        AssertBonus(Artifact.SPHERE_NEGATION, ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING);
        AssertBonus(Artifact.AMMO_CART, ArtifactBonusType.ENDLESS_AMMUNITION);
        AssertBonus(Artifact.SPADE_NECROMANCY, ArtifactBonusType.NECROMANCY_SKILL, 10);
        AssertBonus(Artifact.STATESMAN_QUILL, ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT, 10);
        AssertBonus(Artifact.HOLY_PENDANT, ArtifactBonusType.CURSE_SPELL_IMMUNITY);
        AssertBonus(Artifact.WAND_NEGATION, ArtifactBonusType.DISPEL_SPELL_IMMUNITY);
    }

    [Fact]
    public void Curses_MatchTheReferenceTable()
    {
        ArtifactData fizbin = ArtifactInfo.GetArtifactData(Artifact.FIZBIN_MISFORTUNE);
        Assert.Single(fizbin.Curses);
        AssertCurse(Artifact.FIZBIN_MISFORTUNE, ArtifactCurseType.MORALE, 2);

        AssertCurse(Artifact.TAX_LIEN, ArtifactCurseType.GOLD_PENALTY, 250);
        AssertCurse(Artifact.HIDEOUS_MASK, ArtifactCurseType.NO_JOINING_ARMIES);

        // Arm of the Martyr: +3 spell power, undead morale penalty.
        AssertBonus(Artifact.ARM_MARTYR, ArtifactBonusType.SPELL_POWER_SKILL, 3);
        AssertCurse(Artifact.ARM_MARTYR, ArtifactCurseType.UNDEAD_MORALE_PENALTY);

        // Broach of Shielding: 50% elemental protection, -2 spell power.
        AssertBonus(Artifact.BROACH_SHIELDING, ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AssertCurse(Artifact.BROACH_SHIELDING, ArtifactCurseType.SPELL_POWER_SKILL, 2);

        // Heart of Fire / Heart of Ice cross-curses.
        AssertBonus(Artifact.HEART_FIRE, ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AssertCurse(Artifact.HEART_FIRE, ArtifactCurseType.COLD_SPELL_EXTRA_DAMAGE_PERCENT, 100);
        AssertBonus(Artifact.HEART_ICE, ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AssertCurse(Artifact.HEART_ICE, ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT, 100);
    }

    [Fact]
    public void ClassificationHelpers_MatchTheReferenceSwitches()
    {
        Assert.True(ArtifactInfo.IsBonusCumulative(ArtifactBonusType.KNOWLEDGE_SKILL));
        Assert.True(ArtifactInfo.IsBonusCumulative(ArtifactBonusType.GEMS_INCOME));
        Assert.False(ArtifactInfo.IsBonusCumulative(ArtifactBonusType.MORALE));

        Assert.True(ArtifactInfo.IsBonusMultiplied(ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT));
        Assert.True(ArtifactInfo.IsBonusMultiplied(ArtifactBonusType.SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT));
        Assert.False(ArtifactInfo.IsBonusMultiplied(ArtifactBonusType.SPELL_POWER_SKILL));

        Assert.True(ArtifactInfo.IsBonusUnique(ArtifactBonusType.DISPEL_SPELL_IMMUNITY));
        Assert.True(ArtifactInfo.IsBonusUnique(ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING));
        // MAXIMUM_MORALE / MAXIMUM_LUCK are not in the unique switch (artifact_info.cpp:897-918).
        Assert.False(ArtifactInfo.IsBonusUnique(ArtifactBonusType.MAXIMUM_MORALE));
        Assert.False(ArtifactInfo.IsBonusUnique(ArtifactBonusType.MAXIMUM_LUCK));

        Assert.True(ArtifactInfo.IsCurseCumulative(ArtifactCurseType.GOLD_PENALTY));
        Assert.True(ArtifactInfo.IsCurseCumulative(ArtifactCurseType.SPELL_POWER_SKILL));
        Assert.False(ArtifactInfo.IsCurseCumulative(ArtifactCurseType.MORALE));

        Assert.True(ArtifactInfo.IsCurseMultiplied(ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT));
        Assert.False(ArtifactInfo.IsCurseMultiplied(ArtifactCurseType.GOLD_PENALTY));

        Assert.True(ArtifactInfo.IsCurseUnique(ArtifactCurseType.NO_JOINING_ARMIES));
        Assert.True(ArtifactInfo.IsCurseUnique(ArtifactCurseType.UNDEAD_MORALE_PENALTY));
        Assert.False(ArtifactInfo.IsCurseUnique(ArtifactCurseType.MORALE));

        // ArtifactBonus / ArtifactCurse equality only compares the type.
        Assert.Equal(new ArtifactBonus(ArtifactBonusType.MORALE, 1), new ArtifactBonus(ArtifactBonusType.MORALE, 5));
        Assert.NotEqual(new ArtifactBonus(ArtifactBonusType.MORALE, 1), new ArtifactBonus(ArtifactBonusType.LUCK, 1));
        Assert.Equal(new ArtifactCurse(ArtifactCurseType.MORALE, 2), new ArtifactCurse(ArtifactCurseType.MORALE, 9));
    }

    [Fact]
    public void GetDescription_ReplacesNameCountAndSpell()
    {
        GameText text = new();

        // Regular artifact: %{name} and %{count} from the first bonus.
        Assert.Equal(
            "The Ultimate Sword of Dominion increases the hero's attack skill by 12.",
            ArtifactInfo.GetArtifactData(Artifact.ULTIMATE_SWORD).GetDescription(0, 0, text));

        // Curse-only artifact: %{count} from the first curse.
        Assert.Equal(
            "The %{name} greatly decreases the morale of the hero's army by 2.".Replace("%{name}", "Fizbin of Misfortune"),
            ArtifactInfo.GetArtifactData(Artifact.FIZBIN_MISFORTUNE).GetDescription(0, 0, text));

        // Spell Scroll: %{spell} selected by user or from the value.
        ArtifactData scroll = ArtifactInfo.GetArtifactData(Artifact.SPELL_SCROLL);
        Assert.Equal(
            "This Spell Scroll gives the hero the ability to cast the selected by user spell if the hero has a Magic Book.",
            scroll.GetDescription(Spell.NONE, 0, text));
        Assert.Equal(
            $"This Spell Scroll gives the hero the ability to cast the {Spell.GetName(Spell.FIREBALL, text)} spell if the hero has a Magic Book.",
            scroll.GetDescription(Spell.FIREBALL, 0, text));

        // Fixed ADD_SPELL value (Battle Garb -> Town Portal).
        Assert.Equal(
            "The Battle Garb of Anduran combines the powers of the three Anduran artifacts (+5 to attack, defense, and spell power). It also provides maximum luck and morale for the hero's troops and gives the hero the Town Portal spell.",
            ArtifactInfo.GetArtifactData(Artifact.BATTLE_GARB).GetDescription(0, 0, text));

        // ADD_FREE_SPELL: value/extraValue override the table values when positive.
        ArtifactData depths = ArtifactInfo.GetArtifactData(Artifact.SCROLL_OF_THE_DEPTHS);
        Assert.Equal(
            $"The Scroll of the Depths gives the hero the ability to cast {Spell.GetName(Spell.SUMMONWELEMENT, text)} 5 time(s) with no casting cost.",
            depths.GetDescription(0, 0, text));
        Assert.Equal(
            $"The Scroll of the Depths gives the hero the ability to cast {Spell.GetName(Spell.FIREBALL, text)} 3 time(s) with no casting cost.",
            depths.GetDescription(Spell.FIREBALL, 3, text));

        // Generic count replacement for a non-spell artifact (Golden Goose).
        Assert.Equal(
            "The Golden Goose brings in an income of 10000 gold per day.",
            ArtifactInfo.GetArtifactData(Artifact.GOLDEN_GOOSE).GetDescription(0, 0, text));
    }

    [Fact]
    public void GetArtifactDescription_PrintsDebugSummary()
    {
        string dump = ArtifactInfo.GetArtifactDescription(Artifact.BATTLE_GARB);
        Assert.Contains("----------\n", dump);
        Assert.Contains("Name: Battle Garb of Anduran\n", dump);
        Assert.Contains("Description: ", dump);
        Assert.Contains("Discovery event description: Out of pity for a poor peasant", dump);
        Assert.Contains("Bonuses:\n", dump);
        Assert.Contains("[ cumulative ] Add 5 to hero's Attack Skill\n", dump);
        Assert.Contains("[ cumulative per artifact type ] Gives the army maximum Morale.\n", dump);
        Assert.Contains($"[ cumulative per artifact type ] Add '{Spell.GetName(Spell.TOWNPORTAL)}' spell to hero's list of spells\n", dump);

        string noDiscovery = ArtifactInfo.GetArtifactDescription(Artifact.ULTIMATE_BOOK);
        Assert.Contains("No discovery event description\n", noDiscovery);
        Assert.Contains("Add 12 to hero's Knowledge Skill\n", noDiscovery);

        string curses = ArtifactInfo.GetArtifactDescription(Artifact.HEART_FIRE);
        Assert.Contains("Curses:\n", curses);
        Assert.Contains("[ multiplied ] Increases Damage from Cold spells by 100 percent\n", curses);
    }

    private static void AssertBonus(int artifactId, ArtifactBonusType type, int value = 0)
    {
        ArtifactData data = ArtifactInfo.GetArtifactData(artifactId);
        ArtifactBonus bonus = Assert.Single(data.Bonuses, b => b.Type == type);
        Assert.Equal(value, bonus.Value);
    }

    private static void AssertCurse(int artifactId, ArtifactCurseType type, int value = 0)
    {
        ArtifactData data = ArtifactInfo.GetArtifactData(artifactId);
        ArtifactCurse curse = Assert.Single(data.Curses, c => c.Type == type);
        Assert.Equal(value, curse.Value);
    }
}

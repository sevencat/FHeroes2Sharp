using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>fheroes2::ArtifactBonusType</c> (fheroes2 <c>src/fheroes2/resource/artifact_info.h:29-99</c>).
/// </summary>
public enum ArtifactBonusType
{
    NONE = 0,

    // These bonuses are cumulative meaning each copy of an artifact having it will add to the total value.
    KNOWLEDGE_SKILL,
    ATTACK_SKILL,
    DEFENSE_SKILL,
    SPELL_POWER_SKILL,
    GOLD_INCOME,
    WOOD_INCOME,
    MERCURY_INCOME,
    ORE_INCOME,
    SULFUR_INCOME,
    CRYSTAL_INCOME,
    GEMS_INCOME,

    // These bonuses are unique per artifact type but cumulative across multiple artifact types.
    MORALE,
    LUCK,
    SEA_BATTLE_MORALE_BOOST,
    SEA_BATTLE_LUCK_BOOST,
    LAND_MOBILITY,
    SEA_MOBILITY,
    SPELL_POINTS_DAILY_GENERATION,
    EVERY_COMBAT_SPELL_DURATION,
    EXTRA_CATAPULT_SHOTS,
    AREA_REVEAL_DISTANCE,
    ADD_SPELL,
    NECROMANCY_SKILL,
    ADD_FREE_SPELL,

    // These bonuses are unique per artifact type but the effect is multiplied with different artifact types.
    SURRENDER_COST_REDUCTION_PERCENT,

    CURSE_SPELL_COST_REDUCTION_PERCENT,
    BLESS_SPELL_COST_REDUCTION_PERCENT,
    SUMMONING_SPELL_COST_REDUCTION_PERCENT,
    MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT,

    COLD_SPELL_DAMAGE_REDUCTION_PERCENT,
    FIRE_SPELL_DAMAGE_REDUCTION_PERCENT,
    LIGHTNING_SPELL_DAMAGE_REDUCTION_PERCENT,
    ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT,

    HYPNOTIZE_SPELL_EXTRA_EFFECTIVENESS_PERCENT,
    COLD_SPELL_EXTRA_EFFECTIVENESS_PERCENT,
    FIRE_SPELL_EXTRA_EFFECTIVENESS_PERCENT,
    LIGHTNING_SPELL_EXTRA_EFFECTIVENESS_PERCENT,
    RESURRECT_SPELL_EXTRA_EFFECTIVENESS_PERCENT,
    SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT,

    // All bonuses below are unique per hero. They do not require any extra values. Only one artifact with such bonus will be used.
    CURSE_SPELL_IMMUNITY,
    HYPNOTIZE_SPELL_IMMUNITY,
    DEATH_SPELL_IMMUNITY,
    BERSERK_SPELL_IMMUNITY,
    BLIND_SPELL_IMMUNITY,
    PARALYZE_SPELL_IMMUNITY,
    HOLY_SPELL_IMMUNITY,
    DISPEL_SPELL_IMMUNITY,

    ENDLESS_AMMUNITION,
    NO_SHOOTING_PENALTY,
    VIEW_MONSTER_INFORMATION,
    DISABLE_ALL_SPELL_COMBAT_CASTING,
    MAXIMUM_MORALE,
    MAXIMUM_LUCK,
}

/// <summary>
/// <c>fheroes2::ArtifactCurseType</c> (fheroes2 <c>src/fheroes2/resource/artifact_info.h:101-117</c>).
/// </summary>
public enum ArtifactCurseType
{
    // These curses are cumulative meaning each copy of an artifact having it will add to the total value.
    GOLD_PENALTY = 0,
    SPELL_POWER_SKILL,

    // These curses are unique per artifact type but cumulative across multiple artifact types.
    MORALE,

    // These curses are unique per artifact type but the effect is multiplied with different artifact types.
    FIRE_SPELL_EXTRA_DAMAGE_PERCENT,
    COLD_SPELL_EXTRA_DAMAGE_PERCENT,

    // All curses below are unique per hero. They do not require any extra values. Only one artifact with such curse will be used.
    NO_JOINING_ARMIES,
    UNDEAD_MORALE_PENALTY,
}

/// <summary>
/// <c>fheroes2::ArtifactBonus</c> (fheroes2 <c>src/fheroes2/resource/artifact_info.h:119-154</c>).
/// Equality only compares <see cref="Type"/> (artifact_info.h:145-148).
/// </summary>
public readonly struct ArtifactBonus : IEquatable<ArtifactBonus>
{
    public ArtifactBonus(ArtifactBonusType type, int value = 0, int extraValue = 0)
    {
        Type = type;
        Value = value;
        ExtraValue = extraValue;
    }

    public ArtifactBonusType Type { get; }

    public int Value { get; }

    public int ExtraValue { get; }

    public bool Equals(ArtifactBonus another) => Type == another.Type;

    public override bool Equals(object? obj) => obj is ArtifactBonus another && Equals(another);

    public override int GetHashCode() => (int)Type;

    public static bool operator ==(ArtifactBonus left, ArtifactBonus right) => left.Equals(right);

    public static bool operator !=(ArtifactBonus left, ArtifactBonus right) => !left.Equals(right);
}

/// <summary>
/// <c>fheroes2::ArtifactCurse</c> (fheroes2 <c>src/fheroes2/resource/artifact_info.h:156-180</c>).
/// Equality only compares <see cref="Type"/> (artifact_info.h:172-175).
/// </summary>
public readonly struct ArtifactCurse : IEquatable<ArtifactCurse>
{
    public ArtifactCurse(ArtifactCurseType type, int value = 0)
    {
        Type = type;
        Value = value;
    }

    public ArtifactCurseType Type { get; }

    public int Value { get; }

    public bool Equals(ArtifactCurse another) => Type == another.Type;

    public override bool Equals(object? obj) => obj is ArtifactCurse another && Equals(another);

    public override int GetHashCode() => (int)Type;

    public static bool operator ==(ArtifactCurse left, ArtifactCurse right) => left.Equals(right);

    public static bool operator !=(ArtifactCurse left, ArtifactCurse right) => !left.Equals(right);
}

/// <summary>
/// <c>fheroes2::ArtifactData</c> (fheroes2 <c>src/fheroes2/resource/artifact_info.h:196-209</c>).
/// </summary>
public sealed class ArtifactData
{
    internal ArtifactData(string untranslatedName, string untranslatedBaseDescription, string? untranslatedDiscoveryEventDescription, ArtifactBonus[] bonuses, ArtifactCurse[] curses)
    {
        UntranslatedName = untranslatedName;
        UntranslatedBaseDescription = untranslatedBaseDescription;
        UntranslatedDiscoveryEventDescription = untranslatedDiscoveryEventDescription;
        Bonuses = [.. bonuses];
        Curses = [.. curses];
    }

    public string UntranslatedName { get; }

    /// <summary>Do not use directly; use <see cref="GetDescription"/> (artifact_info.h:200-201).</summary>
    public string UntranslatedBaseDescription { get; }

    public string? UntranslatedDiscoveryEventDescription { get; }

    public List<ArtifactBonus> Bonuses { get; }

    public List<ArtifactCurse> Curses { get; }

    /// <summary><c>ArtifactData::getDescription( value, extraValue )</c> (artifact_info.cpp:959-1000).</summary>
    public string GetDescription(int value, int extraValue = 0, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        string description = text.GetText(UntranslatedBaseDescription);

        description = description.Replace("%{name}", text.GetText(UntranslatedName));

        ArtifactBonus foundBonus = new(ArtifactBonusType.ADD_SPELL);
        bool hasAddSpell = false;
        foreach (ArtifactBonus bonus in Bonuses)
        {
            if (bonus.Type == ArtifactBonusType.ADD_SPELL)
            {
                foundBonus = bonus;
                hasAddSpell = true;
                break;
            }
        }

        if (hasAddSpell)
        {
            if (foundBonus.Value == Spell.NONE)
            {
                if (value == Spell.NONE)
                {
                    // This is a case when artifact description is viewed from list in Battle Only mode or in Editor.
                    description = description.Replace("%{spell}", text.GetText("spellBonus|selected by user"));
                }
                else
                {
                    description = description.Replace("%{spell}", Spell.GetName(value, text));
                }
            }
            else
            {
                description = description.Replace("%{spell}", Spell.GetName(foundBonus.Value, text));
            }
        }
        else
        {
            foundBonus = new ArtifactBonus(ArtifactBonusType.ADD_FREE_SPELL);
            bool hasAddFreeSpell = false;
            foreach (ArtifactBonus bonus in Bonuses)
            {
                if (bonus.Type == ArtifactBonusType.ADD_FREE_SPELL)
                {
                    foundBonus = bonus;
                    hasAddFreeSpell = true;
                    break;
                }
            }

            if (hasAddFreeSpell)
            {
                // Extra parameter is a dynamic in-game value and should be set during the gameplay.
                description = description.Replace("%{spell}", Spell.GetName(value > 0 ? value : foundBonus.Value, text));
                description = description.Replace("%{count}", (extraValue > 0 ? extraValue : foundBonus.ExtraValue).ToString());
            }
            else if (Bonuses.Count != 0)
            {
                description = description.Replace("%{count}", Bonuses[0].Value.ToString());
            }
            else if (Curses.Count != 0)
            {
                description = description.Replace("%{count}", Curses[0].Value.ToString());
            }
        }

        return description;
    }
}

/// <summary>
/// <c>fheroes2</c> artifact_info.cpp free functions: bonus/curse classification, the artifact data
/// table (<c>populateArtifactData</c>, artifact_info.cpp:39-844), <c>getArtifactData</c>
/// (artifact_info.cpp:1002-1015) and <c>getArtifactDescription</c> (artifact_info.cpp:1017-1266).
/// </summary>
public static class ArtifactInfo
{
    private static readonly Lazy<ArtifactData[]> ArtifactDataTable = new(PopulateArtifactData, isThreadSafe: true);

    /// <summary><c>fheroes2::isBonusCumulative</c> (artifact_info.cpp:849-869).</summary>
    public static bool IsBonusCumulative(ArtifactBonusType bonus) => bonus switch
    {
        ArtifactBonusType.KNOWLEDGE_SKILL or
        ArtifactBonusType.SPELL_POWER_SKILL or
        ArtifactBonusType.ATTACK_SKILL or
        ArtifactBonusType.DEFENSE_SKILL or
        ArtifactBonusType.GOLD_INCOME or
        ArtifactBonusType.WOOD_INCOME or
        ArtifactBonusType.MERCURY_INCOME or
        ArtifactBonusType.ORE_INCOME or
        ArtifactBonusType.SULFUR_INCOME or
        ArtifactBonusType.CRYSTAL_INCOME or
        ArtifactBonusType.GEMS_INCOME => true,
        _ => false,
    };

    /// <summary><c>fheroes2::isBonusMultiplied</c> (artifact_info.cpp:871-895).</summary>
    public static bool IsBonusMultiplied(ArtifactBonusType bonus) => bonus switch
    {
        ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT or
        ArtifactBonusType.CURSE_SPELL_COST_REDUCTION_PERCENT or
        ArtifactBonusType.BLESS_SPELL_COST_REDUCTION_PERCENT or
        ArtifactBonusType.SUMMONING_SPELL_COST_REDUCTION_PERCENT or
        ArtifactBonusType.MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT or
        ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT or
        ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT or
        ArtifactBonusType.LIGHTNING_SPELL_DAMAGE_REDUCTION_PERCENT or
        ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT or
        ArtifactBonusType.HYPNOTIZE_SPELL_EXTRA_EFFECTIVENESS_PERCENT or
        ArtifactBonusType.COLD_SPELL_EXTRA_EFFECTIVENESS_PERCENT or
        ArtifactBonusType.FIRE_SPELL_EXTRA_EFFECTIVENESS_PERCENT or
        ArtifactBonusType.LIGHTNING_SPELL_EXTRA_EFFECTIVENESS_PERCENT or
        ArtifactBonusType.RESURRECT_SPELL_EXTRA_EFFECTIVENESS_PERCENT or
        ArtifactBonusType.SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT => true,
        _ => false,
    };

    /// <summary><c>fheroes2::isBonusUnique</c> (artifact_info.cpp:897-918).</summary>
    public static bool IsBonusUnique(ArtifactBonusType bonus) => bonus switch
    {
        ArtifactBonusType.CURSE_SPELL_IMMUNITY or
        ArtifactBonusType.HYPNOTIZE_SPELL_IMMUNITY or
        ArtifactBonusType.DEATH_SPELL_IMMUNITY or
        ArtifactBonusType.BERSERK_SPELL_IMMUNITY or
        ArtifactBonusType.BLIND_SPELL_IMMUNITY or
        ArtifactBonusType.PARALYZE_SPELL_IMMUNITY or
        ArtifactBonusType.HOLY_SPELL_IMMUNITY or
        ArtifactBonusType.DISPEL_SPELL_IMMUNITY or
        ArtifactBonusType.ENDLESS_AMMUNITION or
        ArtifactBonusType.NO_SHOOTING_PENALTY or
        ArtifactBonusType.VIEW_MONSTER_INFORMATION or
        ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING => true,
        _ => false,
    };

    /// <summary><c>fheroes2::isCurseCumulative</c> (artifact_info.cpp:920-931).</summary>
    public static bool IsCurseCumulative(ArtifactCurseType curse) => curse switch
    {
        ArtifactCurseType.SPELL_POWER_SKILL or ArtifactCurseType.GOLD_PENALTY => true,
        _ => false,
    };

    /// <summary><c>fheroes2::isCurseMultiplied</c> (artifact_info.cpp:933-944).</summary>
    public static bool IsCurseMultiplied(ArtifactCurseType curse) => curse switch
    {
        ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT or ArtifactCurseType.COLD_SPELL_EXTRA_DAMAGE_PERCENT => true,
        _ => false,
    };

    /// <summary><c>fheroes2::isCurseUnique</c> (artifact_info.cpp:946-957).</summary>
    public static bool IsCurseUnique(ArtifactCurseType curse) => curse switch
    {
        ArtifactCurseType.NO_JOINING_ARMIES or ArtifactCurseType.UNDEAD_MORALE_PENALTY => true,
        _ => false,
    };

    /// <summary><c>fheroes2::getArtifactData( const int artifactId )</c> (artifact_info.cpp:1002-1015).</summary>
    public static ArtifactData GetArtifactData(int artifactId)
    {
        ArtifactData[] data = ArtifactDataTable.Value;
        if (artifactId < 0 || artifactId >= data.Length)
        {
            // Invalid artifact ID! (reference asserts and returns the first entry)
            return data[0];
        }

        return data[artifactId];
    }

    // artifact_info.cpp:44-583: the table's base descriptions (index = artifact id 0..104).
    private const string Invalid = "Invalid Artifact";
    private const string Knowledge = "The %{name} increases the hero's knowledge by %{count}.";
    private const string Attack = "The %{name} increases the hero's attack skill by %{count}.";
    private const string Defense = "The %{name} increases the hero's defense skill by %{count}.";
    private const string SpellPower = "The %{name} increases the hero's spell power by %{count}.";
    private const string AttackDefense = "The %{name} increases the hero's attack and defense skills by %{count} each.";
    private const string PowerKnowledge = "The %{name} increases the hero's spell power and knowledge by %{count} each.";
    private const string AllBasic = "The %{name} increases each of the hero's basic skills by %{count} points.";
    private const string GoldIncome = "The %{name} brings in an income of %{count} gold per day.";
    private const string Morale = "The %{name} increases the morale of the hero's army by %{count}.";
    private const string GoldPerDay = "The %{name} provides the hero with %{count} gold per day.";
    private const string MoveLand = "The %{name} increase the hero's movement on land.";
    private const string Luck = "The %{name} increases the luck of the hero's army by %{count}.";
    private const string ColdReduce = "The %{name} halves all damage the hero's troops receive from cold spells.";
    private const string FireReduce = "The %{name} halves all damage the hero's troops receive from fire spells.";
    private const string LightningReduce = "The %{name} halves all damage the hero's troops receive from lightning spells.";
    private const string ColdExtra = "The %{name} causes the hero's cold spells to do %{count} percent more damage to enemy troops.";
    private const string FireExtra = "The %{name} causes the hero's fire spells to do %{count} percent more damage to enemy troops.";
    private const string LightningExtra = "The %{name} causes the hero's lightning spells to do %{count} percent more damage to enemy troops.";
    private const string ImmuneCurse = "The %{name} makes all of the hero's troops immune to curse spells.";
    private const string ImmuneHypnotize = "The %{name} makes all of the hero's troops immune to hypnotize spells.";
    private const string ImmuneDeath = "The %{name} makes all of the hero's troops immune to death spells.";
    private const string ImmuneBerserk = "The %{name} makes all of the hero's troops immune to berserk spells.";
    private const string ImmuneBlind = "The %{name} makes all of the hero's troops immune to blindness spells.";
    private const string ImmuneParalyze = "The %{name} makes all of the hero's troops immune to paralyze spells.";
    private const string ImmuneHoly = "The %{name} makes all of the hero's troops immune to holy spells.";
    private const string ImmuneDispel = "The %{name} makes all of the hero's troops immune to dispel magic spells.";
    private const string SulfurPerDay = "The %{name} provides %{count} unit of sulfur per day.";
    private const string MercuryPerDay = "The %{name} provides %{count} unit of mercury per day.";
    private const string GemsPerDay = "The %{name} provides %{count} unit of gems per day.";
    private const string WoodPerDay = "The %{name} provides %{count} unit of wood per day.";
    private const string OrePerDay = "The %{name} provides %{count} unit of ore per day.";
    private const string CrystalPerDay = "The %{name} provides %{count} unit of crystal per day.";
    private const string Reserved = "The reserved artifact.";

    private static ArtifactData[] PopulateArtifactData()
    {
        // artifact_info.cpp:44-583 (names come from artifact_info.cpp too, see Artifact.Names).
        string[] names = Artifact.Names;
        string[] descriptions =
        [
            Invalid,
            Knowledge,
            Attack,
            Defense,
            SpellPower,
            AttackDefense,
            PowerKnowledge,
            AllBasic,
            GoldIncome,
            SpellPower, // 9 Arcane Necklace
            SpellPower,
            SpellPower,
            SpellPower,
            Morale, // 13 Medal of Valor
            Morale,
            Morale,
            Morale,
            "The %{name} greatly decreases the morale of the hero's army by %{count}.",
            Attack, // 18 Thunder Mace
            "The %{name} increase the hero's defense skill by %{count}.",
            Defense,
            Attack,
            "The %{name} gives the hero's catapult one extra shot per combat round.",
            Defense, // 23 Stealth Shield
            Attack,
            Attack,
            Defense,
            Knowledge, // 27 Minor Scroll
            Knowledge,
            Knowledge,
            Knowledge,
            GoldPerDay, // 31 Endless Sack
            GoldPerDay,
            GoldPerDay,
            MoveLand, // 34 Nomad Boots
            MoveLand,
            Luck, // 36 Rabbit Foot
            Luck,
            Luck,
            Luck,
            "The %{name} increases the hero's movement on land and sea.",
            "The %{name} increases the hero's movement on sea.",
            "The %{name} reduces the casting cost of curse spells by half.",
            "The %{name} extends the duration of all the hero's spells by %{count} turns.",
            "The %{name} doubles the effectiveness of the hero's hypnotize spells.",
            "The %{name} halves the casting cost of all mind influencing spells.",
            ColdReduce, // 46 Ice Cloak
            FireReduce,
            LightningReduce,
            ColdExtra, // 49 Evercold Icicle
            FireExtra,
            LightningExtra,
            "The %{name} halves the casting cost of all of the hero's bless spells.",
            "The %{name} doubles the effectiveness of all of the hero's resurrect and animate spells.",
            "The %{name} doubles the effectiveness of all of the hero's summoning spells.",
            "The %{name} halves the casting cost of all summoning spells.",
            ImmuneCurse, // 56 Holy Pendant
            ImmuneHypnotize,
            ImmuneDeath,
            ImmuneBerserk,
            ImmuneBlind,
            ImmuneParalyze,
            ImmuneHoly,
            ImmuneDispel,
            "The %{name} eliminates the %{count} percent penalty for the hero's troops shooting past obstacles (e.g. castle walls).",
            "The %{name} increases the amount of terrain the hero reveals when adventuring by %{count} extra square.",
            "The %{name} reduces the cost of surrender to %{count} percent of the total cost of troops the hero has in their army.",
            "The %{name} increases the duration of the hero's spells by %{count} turns.",
            "The %{name} returns %{count} extra spell points per day to the hero.",
            "The %{name} provides endless ammunition for all of the hero's troops that shoot.",
            "The %{name} costs the hero %{count} gold pieces per day.",
            "The %{name} prevents all 'wandering' armies from joining the hero.",
            SulfurPerDay, // 72 Endless Pouch of Sulfur
            MercuryPerDay,
            GemsPerDay,
            WoodPerDay,
            OrePerDay,
            CrystalPerDay,
            AttackDefense, // 78 Spiked Helm
            AttackDefense,
            PowerKnowledge, // 80 White Pearl
            PowerKnowledge,
            "The %{name} enables the hero to cast spells.",
            "Victory can be achieved by finding any Ultimate Artifact.",
            Reserved, // 84 Dummy 2
            Reserved,
            Reserved,
            "This %{name} gives the hero the ability to cast the %{spell} spell if the hero has a Magic Book.",
            "The %{name} increases the hero's spell power by %{count} but adds the undead morale penalty.",
            "The %{name} increases the hero's defense by %{count}.",
            "The %{name} provides %{count} percent protection from Armageddon and Elemental Storm, but decreases spell power by 2.",
            "The %{name} combines the powers of the three Anduran artifacts (+5 to attack, defense, and spell power). It also provides maximum luck and morale for the hero's troops and gives the hero the Town Portal spell.",
            "The %{name} lets the hero get more specific information about monsters, enemy heroes, and castles nearby the hero.",
            "The %{name} provides %{count} percent protection from fire, but doubles the damage taken from cold.",
            "The %{name} provides %{count} percent protection from cold, but doubles the damage taken from fire.",
            SpellPower, // 95 Helmet of Anduran
            Attack, // 96 Holy Hammer
            "The %{name} adds %{count} points to all attributes.",
            "The %{name} boosts the hero's troops' luck and morale by %{count} each in sea combat.",
            "The %{name} disables all spell casting, for both sides, in combat.",
            "The %{name} boosts the hero's spell power by %{count}.",
            "The %{name} increases the hero's defense by %{count} and attack by 1.",
            Attack, // 102 Sword of Anduran
            "The %{name} gives the hero increased necromancy skill.",
            "The %{name} gives the hero the ability to cast %{spell} %{count} time(s) with no casting cost.",
        ];

        // artifact_info.cpp:56-583: discovery event descriptions (null where the reference passes nullptr).
        string?[] discovery =
        [
            null, // 0 Invalid Artifact
            null, // 1..8 Ultimate artifacts have no discovery event description.
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            "After rescuing a Sorceress from a cursed tomb, she rewards your heroism with an exquisite jeweled necklace.", // 9
            "While searching through the rubble of a caved-in mine, you free a group of trapped Dwarves. Grateful, the leader gives you a golden bracelet.",
            "A cry of pain leads you to a Centaur, caught in a trap. Upon setting the creature free, he hands you a small pouch. Emptying the contents, you find a dazzling jeweled ring.",
            "Alongside the remains of a burnt witch lies a beautiful broach, intricately designed. Approaching the corpse with caution, you add the broach to your inventory.",
            "Freeing a virtuous maiden from the clutches of an evil overlord, you are granted a Medal of Valor by the King's herald.",
            "After saving a young boy from a vicious pack of Wolves, you return him to his father's manor. The grateful nobleman awards you with a Medal of Courage.",
            "After freeing a princess of a neighboring kingdom from the evil clutches of despicable slavers, she awards you with a Medal of Honor.",
            "Ridding the countryside of the hideous Minotaur who made a sport of eating noblemen's Knights, you are honored with the Medal of Distinction.",
            "You stumble upon a medal lying alongside the empty road. Adding the medal to your inventory, you become aware that you have acquired the undesirable Fizbin of Misfortune, greatly decreasing your army's morale.",
            "During a sudden storm, a bolt of lightning strikes a tree, splitting it. Inside the tree you find a mysterious mace.",
            "You encounter the infamous Black Knight! After a grueling duel ending in a draw, the Knight, out of respect, offers you a pair of armored gauntlets.",
            "A glint of golden light catches your eye. Upon further investigation, you find a golden helm hidden under a bush.",
            "A clumsy Giant has killed himself with his own flail. Knowing your superior skill with this weapon, you confidently remove the spectacular flail from the fallen Giant.",
            "Walking through the ruins of an ancient walled city, you find the instrument of the city's destruction, an elaborately crafted ballista.",
            "A stone statue of a warrior holds a silver shield. As you remove the shield, the statue crumbles into dust.",
            "As you are walking along a narrow path, a nearby bush suddenly bursts into flames. Before your eyes the flames become the image of a beautiful woman. She holds out a magnificent sword to you.",
            "You see a silver axe embedded deeply in the ground. After several unsuccessful attempts by your army to remove the axe, you tightly grip the handle of the axe and effortlessly pull it free.",
            "A gang of Rogues is sifting through the possessions of dead warriors. Scaring off the scavengers, you note the Rogues had overlooked a beautiful breastplate.",
            "Before you appears a levitating glass case with a scroll, perched upon a bed of crimson velvet. At your touch, the lid opens and the scroll floats into your awaiting hands.",
            "Visiting a local wiseman, you explain the intent of your journey. He reaches into a sack and withdraws a yellowed scroll and hands it to you.",
            "You come across the remains of an ancient Druid. Bones, yellowed with age, peer from the ragged folds of her robe. Searching the robe, you discover a scroll hidden in the folds.",
            "Mangled bones, yellowed with age, peer from the ragged folds of a dead Druid's robe. Searching the robe, you discover a scroll hidden within.",
            "A little leprechaun dances gleefully around a magic sack. Seeing you approach, he stops in mid-stride. The little man screams and stamps his foot ferociously, vanishing into thin air. Remembering the old leprechaun saying 'Finders Keepers', you grab the sack and leave.",
            "A noblewoman, separated from her traveling companions, asks for your help. After escorting her home, she rewards you with a bag filled with gold.",
            "In your travels, you find a leather purse filled with gold that once belonged to a great warrior king who had the ability to transform any inanimate object into gold.",
            "A Nomad trader seeks protection from a tribe of Goblins. For your assistance, he gives you a finely crafted pair of boots made from the softest leather. Looking closely, you see fascinating ancient carvings engraved on the leather.",
            "Discovering a pair of beautifully beaded boots made from the finest and softest leather, you thank the anonymous donor and add the boots to your inventory.",
            "A traveling merchant offers you a rabbit's foot, made of gleaming silver fur, for safe passage. The merchant explains the charm will increase your luck in combat.",
            "An ensnared Unicorn whinnies in fright. Murmuring soothing words, you set her free. Snorting and stamping her front hoof once, she gallops off. Looking down you see a golden horseshoe.",
            "You have captured a mischievous imp who has been terrorizing the region. In exchange for his release, he rewards you with a magical coin.",
            "In the middle of a patch of dead and dry vegetation, to your surprise you find a healthy green four-leaf clover.",
            "An old man claiming to be an inventor asks you to try his latest invention. He then hands you a compass.",
            "An old sea captain is being tortured by Ogres. You save him, and in return he rewards you with a wondrous instrument to measure the distance of a star.",
            "While venturing into a decrepit hut you find the Skeleton of a long dead witch. Investigation of the remains reveals a glass eye rolling around inside an empty skull.",
            "A surprise turn in the landscape finds you in the midst of a grisly scene: Vultures picking at the aftermath of a terrible battle. Your cursory search of the remains turns up an enchanted hourglass.",
            "In reward for helping his cart out of a ditch, a traveling potion salesman gives you a \"magic\" gold watch. Unbeknownst to him, the watch really is magical.",
            "A brief stop at an improbable rural inn yields an exchange of money, tales, and accidentally, luggage. You find a magical skullcap in your new backpack.",
            "Responding to the panicked cries of a damsel in distress, you discover a young woman fleeing from a hungry bear. You slay the beast in the nick of time, and the grateful Sorceress weaves a magic cloak from the bear's hide.",
            "You've come upon a fight between a Necromancer and a Paladin. The Necromancer blasts the Paladin with a fire bolt, bringing him to his knees. Acting quickly, you slay the evil one before the final blow. The grateful Paladin gives you the fire cloak that saved him.",
            "A traveling tinker in need of supplies offers you a helm with a thunderbolt design on its top in exchange for food and water. Curious, you accept, and later find out that the helm is magical.",
            "An icicle withstanding the full heat of the noonday sun attracts your attention. Intrigued, you break it off, and find that it does not melt in your hand.",
            "Your wanderings bring you into contact with a tribe of ape-like beings using a magical lava rock that never cools to light their fires. You take pity on them and teach them to make fire with sticks. Believing you to be a god, the apes give you their rock.",
            "While waiting out a storm, a lighting bolt strikes a nearby cottage's lightning rod, which melts and falls to the ground. The tip of the rod, however, survives intact and makes your hair stand on end when you touch it. Hmm...",
            "You've found an oddly shaped ring on the finger of a long dead traveler. The ring looks like a snake biting its own tail.",
            "A fierce windstorm reveals the entrance to a buried tomb. Your investigation reveals that the tomb has already been looted, but the thieves overlooked an ankh on a silver chain in the dark.",
            "You come across a conjurer who begs to accompany you and your army awhile for safety. You agree, and he offers as payment a copy of the book of the elements.",
            "While pausing to rest, you notice a bobcat climbing a short tree to get at a crow's nest. On impulse, you climb the tree yourself and scare off the cat. When you look in the nest, you find a collection of shiny stones and a ring.",
            "In your wanderings you come across a hermit living in a small, tidy hut. Impressed with your mission, he takes time out from his meditations to bless and give you a charm against curses.",
            "Responding to cries for help, you find river Sprites making a sport of dunking an old man. Feeling vengeful, you rescue the man and drag a Sprite onto dry land for awhile. The Sprite, uncomfortable in the air, gives you a magic pendant to let him go.",
            "A brief roadside encounter with a small caravan and a game of knucklebones wins a magic pendant. Its former owner says that it protects from Necromancers' death spells.",
            "The sounds of combat draw you to the scene of a fight between an old Barbarian and an eight-headed Hydra. Your timely intervention swings the battle in favor of the man, and he rewards you with a pendant he used to use to calm his mind for battle.",
            "You come upon a very old woman, long blind from cataracts and dying alone. You tend to her final needs and promise a proper burial. Grateful, she gives you a magic pendant emblazoned with a stylized eye. It lets you see with your eyes closed.",
            "You come across a golem wearing a glowing pendant and blocking your way. Acting on a hunch, you cut the pendant from its neck. Deprived of its power source, the golem breaks down, leaving you with the magical pendant.",
            "A quick and deadly battle with a Necromancer wins you his magical pendant. Later, a Wizard tells you that the pendant protects undead under your control from holy word spells.",
            "You meet an old Wizard friend of yours traveling in the opposite direction. He presents  you with a gift: A wand that prevents the use of the dispel magic spell on your allies.",
            "A chance meeting with a famous Archer finds you in a game of knucklebones pitting his bow against your horse. You win.",
            "A merchant from far away lands trades you a new invention of his people for traveling supplies. It makes distant objects appear closer, and he calls it...\n\na telescope.",
            "You pause to help a diplomat with a broken axle fix his problem. In gratitude, he gives you a writing quill with magical properties which he says will \"help people see things your way\".",
            "You see a Wizard fleeing from a Griffin and riding like the wind. The Wizard opens a portal and rides through, getting his hat knocked off by the edge of the gate. The Griffin follows; the gate closes. You pick the hat up, dust it off, and put it on.",
            "You find a small tree that closely resembles the great Warlock Carnauth with a ring around one of its twigs. Scraps of clothing and rotting leather lead you to suspect that it IS Carnauth, transformed. Since you can't help him, you take the magic ring.",
            "An ammunition cart in the middle of an old battlefield catches your eye. Inspection shows it to be in good working order, so  you take it along.",
            "Your big spending habits have earned you a massive tax bill that you can't hope to pay. The tax man takes pity and agrees to only take 250 gold a day from your account for life. Check here if you want one dollar to go to the presidential campaign election fund.",
            "Your looting of the grave of Sinfilas Gardolad, the famous shapeshifting Warlock, unearths his fabled mask. Trembling, you put it on and it twists your visage into an awful grimace! Oh no! It's actually the hideous mask of Gromluck Greene, and you are stuck with it.",
            "You visit an alchemist who, upon seeing your army, is swayed by the righteousness of your cause. The newly loyal subject gives you his endless pouch of sulfur to help with the war effort.",
            "A brief stop at a hastily abandoned Wizard's tower turns up a magical vial of mercury that always has a little left on the bottom. Recognizing a treasure when you see one, you cap it and slip it in your pocket.",
            "A short rainstorm brings forth a rainbow...and you can see the end of it. Riding quickly, you seize the pot of gold you find there. The leprechaun who owns it, unable to stop you from taking it, offers an endless pouch of gems for the return of his gold. You accept.",
            "Pausing to rest and light a cook fire, you pull wood out of a nearby pile of dead wood. As you keep pulling wood from the pile, you notice that it doesn't shrink. You realize to your delight that the wood is enchanted, so you take it along.",
            "You've found a Goblin weapon smithy making weapons for use against humans. With a tremendous yell you and your army descend upon their camp and drive them away. A search finds a magic ore cart that never runs out of iron.",
            "Taking shelter from a storm in a small cave, you notice a small patch of crystal in one corner. Curious, you break a piece off and notice that the original crystal grows the lost piece back. You decide to stuff the entire patch into a pouch and take it with you.",
            "Your army is ambushed by a small tribe of wild (and none too bright) Orcs. You fend them off easily and the survivors flee in all directions. One of the Orcs was wearing a polished spiked helm. Figuring it will make a good souvenir, you take it.",
            "You come upon a bridge spanning a dry gully. Before you can cross, a Troll steps out from under the bridge and demands payment before it will permit you to pass. You refuse, and the Troll charges, forcing you to slay it. You take its spiked shield as a trophy.",
            "A walk across a dry saltwater lake bed yields an unlikely prize: A white pearl amidst shattered shells and debris.",
            "Rumors of a Griffin of unusual size preying upon the countryside lead you to its cave lair. A quick, brutal fight dispatches the beast, and a search of its foul nest turns up a huge black pearl.",
            "A young man approaches you: \"My Lord, allow me to show you my latest invention for spreading knowledge!\" You follow the man into his workshop and immediately observe a large apparatus with levers and cranks. \"This here is it!\" he says eagerly, \"The Printing Press.\" And before you get to say a word, he hands you a Magic Book.",
            null, // 83 Ultimate Artifact (editor only)
            null, // 84 Dummy 2
            null, // 85 Dummy 3
            null, // 86 Dummy 4
            "You find an elaborate container which houses an old vellum scroll. The runes on the container are very old, and the artistry with which it was put together is stunning. As you pull the scroll out, you feel imbued with magical power.",
            "One of the less intelligent members of your party picks up an arm off of the ground. Despite its missing a body, it is still moving. Your troops find the dismembered arm repulsive, but you cannot bring yourself to drop it: it seems to hold some sort of magical power that influences your decision making.",
            "You come upon a sign. It reads: \"Here lies the body of Anduran. Bow and swear fealty, and you shall be rewarded.\" You decide to do as it says. As you stand up, you feel a coldness against your skin. Looking down, you find that you are suddenly wearing a gleaming, ornate breastplate.",
            "A kindly Sorceress thinks that your army's defenses could use a magical boost. She offers to enchant the Broach that you wear on your cloak, and you accept.",
            "Out of pity for a poor peasant, you purchase a chest of old junk they are hawking for too much gold. Later, as you search through it, you find it contains the 3 pieces of the legendary battle garb of Anduran!",
            "You come upon a caravan of gypsies who are feasting and fortifying their bodies with mead. They call you forward and say \"If you prove that you can dance the Rama-Buta, we will reward you.\" You don't know it, but try anyway. They laugh hysterically, but admire your bravery, giving you a Crystal Ball.",
            "You enter a recently burned glade and come upon a Fire Elemental sitting atop a rock. It looks up, its flaming face contorted in a look of severe pain. It then tosses a glowing object at you. You put up your hands to block it, but it passes right through them and sears itself into your chest.",
            "Suddenly, a biting coldness engulfs your body. You seize up, falling from your horse. The pain subsides, but you still feel as if your chest is frozen. As you pick yourself up off of the ground, you hear hearty laughter. You turn around just in time to see a Frost Giant run off into the woods and disappear.",
            "You spy a gleaming object poking up out of the ground. You send a member of your party over to investigate. He comes back with a golden helmet in his hands. You realize that it must be the helmet of the legendary Anduran, the only man who was known to wear solid gold armor.",
            "You come upon a battle where a Paladin has been mortally wounded by a group of Zombies. He asks you to take his hammer and finish what he started. As you pick it up, it begins to hum, and then everything becomes a blur. The Zombies lie dead, the hammer dripping with blood. You strap it to your belt.",
            "Upon cresting a small hill, you come upon a ridiculous looking sight. A Sprite is attempting to carry a Scepter that is almost as big as it is. Trying not to laugh, you ask, \"Need help?\" The Sprite glares at you and answers: \"You think this is funny? Fine. You can carry it. I much prefer flying anyway.\"",
            "An old seaman tells you a tale of an enchanted masthead that he used in his youth to rally his crew during times of trouble. He then hands you a faded map that shows where he hid it. After much exploring, you find it stashed underneath a nearby dock.",
            "You stop to help a Peasant catch a runaway mare. To show his gratitude, he hands you a tiny sphere. As soon as you grasp it, you feel the magical energy drain from your limbs...",
            "While out scaring up game, your troops find a mysterious staff levitating about three feet off of the ground. They hand it to you, and you notice an inscription. It reads: \"Brains best brawn and magic beats might. Heed my words, and you'll win every fight.\"",
            "A former Captain of the Guard admires your quest and gives you the enchanted Sword Breaker that he relied on during his tour of duty.",
            "A Troll stops you and says: \"Pay me 5,000 gold, or the Sword of Anduran will slay you where you stand.\" You refuse. The troll grabs the sword hanging from its belt, screams in pain, and runs away. Picking up the fabled sword, you give thanks that half-witted Trolls tend to grab the wrong end of sharp objects.",
            "A dirty shovel has been thrust into a dirt mound nearby. Upon investigation, you discover it to be the enchanted shovel of the Gravediggers, long thought lost by mortals.",
            "You meet an old sea captain who lost his ship to the abyss. Upon hearing your tale, he gives you a scroll ensconced in a cerulean tube. Brine & steam drifts out from its seaweed parchment.",
        ];

        if (names.Length != Artifact.ARTIFACT_COUNT || descriptions.Length != Artifact.ARTIFACT_COUNT || discovery.Length != Artifact.ARTIFACT_COUNT)
        {
            throw new InvalidOperationException("Artifact info table size does not match Artifact::ARTIFACT_COUNT.");
        }

        ArtifactData[] data = new ArtifactData[Artifact.ARTIFACT_COUNT];
        for (int i = 0; i < data.Length; ++i)
        {
            data[i] = new ArtifactData(names[i], descriptions[i], discovery[i], [], []);
        }

        // artifact_info.cpp:590-820: bonuses and curses.
        AddBonus(data[Artifact.UNKNOWN], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.ULTIMATE_BOOK], ArtifactBonusType.KNOWLEDGE_SKILL, 12);
        AddBonus(data[Artifact.ULTIMATE_SWORD], ArtifactBonusType.ATTACK_SKILL, 12);
        AddBonus(data[Artifact.ULTIMATE_CLOAK], ArtifactBonusType.DEFENSE_SKILL, 12);
        AddBonus(data[Artifact.ULTIMATE_WAND], ArtifactBonusType.SPELL_POWER_SKILL, 12);
        AddBonus(data[Artifact.ULTIMATE_SHIELD], ArtifactBonusType.ATTACK_SKILL, 6);
        AddBonus(data[Artifact.ULTIMATE_SHIELD], ArtifactBonusType.DEFENSE_SKILL, 6);
        AddBonus(data[Artifact.ULTIMATE_STAFF], ArtifactBonusType.SPELL_POWER_SKILL, 6);
        AddBonus(data[Artifact.ULTIMATE_STAFF], ArtifactBonusType.KNOWLEDGE_SKILL, 6);
        AddBonus(data[Artifact.ULTIMATE_CROWN], ArtifactBonusType.ATTACK_SKILL, 4);
        AddBonus(data[Artifact.ULTIMATE_CROWN], ArtifactBonusType.DEFENSE_SKILL, 4);
        AddBonus(data[Artifact.ULTIMATE_CROWN], ArtifactBonusType.SPELL_POWER_SKILL, 4);
        AddBonus(data[Artifact.ULTIMATE_CROWN], ArtifactBonusType.KNOWLEDGE_SKILL, 4);
        AddBonus(data[Artifact.GOLDEN_GOOSE], ArtifactBonusType.GOLD_INCOME, 10000);
        AddBonus(data[Artifact.ARCANE_NECKLACE], ArtifactBonusType.SPELL_POWER_SKILL, 4);
        AddBonus(data[Artifact.CASTER_BRACELET], ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AddBonus(data[Artifact.MAGE_RING], ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AddBonus(data[Artifact.WITCHES_BROACH], ArtifactBonusType.SPELL_POWER_SKILL, 3);
        AddBonus(data[Artifact.MEDAL_VALOR], ArtifactBonusType.MORALE, 1);
        AddBonus(data[Artifact.MEDAL_COURAGE], ArtifactBonusType.MORALE, 1);
        AddBonus(data[Artifact.MEDAL_HONOR], ArtifactBonusType.MORALE, 1);
        AddBonus(data[Artifact.MEDAL_DISTINCTION], ArtifactBonusType.MORALE, 1);
        AddCurse(data[Artifact.FIZBIN_MISFORTUNE], ArtifactCurseType.MORALE, 2);
        AddBonus(data[Artifact.THUNDER_MACE], ArtifactBonusType.ATTACK_SKILL, 1);
        AddBonus(data[Artifact.ARMORED_GAUNTLETS], ArtifactBonusType.DEFENSE_SKILL, 1);
        AddBonus(data[Artifact.DEFENDER_HELM], ArtifactBonusType.DEFENSE_SKILL, 1);
        AddBonus(data[Artifact.GIANT_FLAIL], ArtifactBonusType.ATTACK_SKILL, 1);
        AddBonus(data[Artifact.BALLISTA], ArtifactBonusType.EXTRA_CATAPULT_SHOTS, 1);
        AddBonus(data[Artifact.STEALTH_SHIELD], ArtifactBonusType.DEFENSE_SKILL, 2);
        AddBonus(data[Artifact.DRAGON_SWORD], ArtifactBonusType.ATTACK_SKILL, 3);
        AddBonus(data[Artifact.POWER_AXE], ArtifactBonusType.ATTACK_SKILL, 2);
        AddBonus(data[Artifact.DIVINE_BREASTPLATE], ArtifactBonusType.DEFENSE_SKILL, 3);
        AddBonus(data[Artifact.MINOR_SCROLL], ArtifactBonusType.KNOWLEDGE_SKILL, 2);
        AddBonus(data[Artifact.MAJOR_SCROLL], ArtifactBonusType.KNOWLEDGE_SKILL, 3);
        AddBonus(data[Artifact.SUPERIOR_SCROLL], ArtifactBonusType.KNOWLEDGE_SKILL, 4);
        AddBonus(data[Artifact.FOREMOST_SCROLL], ArtifactBonusType.KNOWLEDGE_SKILL, 5);
        AddBonus(data[Artifact.ENDLESS_SACK_GOLD], ArtifactBonusType.GOLD_INCOME, 1000);
        AddBonus(data[Artifact.ENDLESS_BAG_GOLD], ArtifactBonusType.GOLD_INCOME, 750);
        AddBonus(data[Artifact.ENDLESS_PURSE_GOLD], ArtifactBonusType.GOLD_INCOME, 500);
        AddBonus(data[Artifact.NOMAD_BOOTS_MOBILITY], ArtifactBonusType.LAND_MOBILITY, 600);
        AddBonus(data[Artifact.TRAVELER_BOOTS_MOBILITY], ArtifactBonusType.LAND_MOBILITY, 300);
        AddBonus(data[Artifact.RABBIT_FOOT], ArtifactBonusType.LUCK, 1);
        AddBonus(data[Artifact.GOLDEN_HORSESHOE], ArtifactBonusType.LUCK, 1);
        AddBonus(data[Artifact.GAMBLER_LUCKY_COIN], ArtifactBonusType.LUCK, 1);
        AddBonus(data[Artifact.FOUR_LEAF_CLOVER], ArtifactBonusType.LUCK, 1);
        AddBonus(data[Artifact.TRUE_COMPASS_MOBILITY], ArtifactBonusType.LAND_MOBILITY, 500);
        AddBonus(data[Artifact.TRUE_COMPASS_MOBILITY], ArtifactBonusType.SEA_MOBILITY, 500);
        AddBonus(data[Artifact.SAILORS_ASTROLABE_MOBILITY], ArtifactBonusType.SEA_MOBILITY, 1000);
        AddBonus(data[Artifact.EVIL_EYE], ArtifactBonusType.CURSE_SPELL_COST_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.ENCHANTED_HOURGLASS], ArtifactBonusType.EVERY_COMBAT_SPELL_DURATION, 2);
        AddBonus(data[Artifact.GOLD_WATCH], ArtifactBonusType.HYPNOTIZE_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 100);
        AddBonus(data[Artifact.SKULLCAP], ArtifactBonusType.MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.ICE_CLOAK], ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.FIRE_CLOAK], ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.LIGHTNING_HELM], ArtifactBonusType.LIGHTNING_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.EVERCOLD_ICICLE], ArtifactBonusType.COLD_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 50);
        AddBonus(data[Artifact.EVERHOT_LAVA_ROCK], ArtifactBonusType.FIRE_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 50);
        AddBonus(data[Artifact.LIGHTNING_ROD], ArtifactBonusType.LIGHTNING_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 50);
        AddBonus(data[Artifact.SNAKE_RING], ArtifactBonusType.BLESS_SPELL_COST_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.ANKH], ArtifactBonusType.RESURRECT_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 100);
        AddBonus(data[Artifact.BOOK_ELEMENTS], ArtifactBonusType.SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT, 100);
        AddBonus(data[Artifact.ELEMENTAL_RING], ArtifactBonusType.SUMMONING_SPELL_COST_REDUCTION_PERCENT, 50);
        AddBonus(data[Artifact.HOLY_PENDANT], ArtifactBonusType.CURSE_SPELL_IMMUNITY);
        AddBonus(data[Artifact.PENDANT_FREE_WILL], ArtifactBonusType.HYPNOTIZE_SPELL_IMMUNITY);
        AddBonus(data[Artifact.PENDANT_LIFE], ArtifactBonusType.DEATH_SPELL_IMMUNITY);
        AddBonus(data[Artifact.SERENITY_PENDANT], ArtifactBonusType.BERSERK_SPELL_IMMUNITY);
        AddBonus(data[Artifact.SEEING_EYE_PENDANT], ArtifactBonusType.BLIND_SPELL_IMMUNITY);
        AddBonus(data[Artifact.KINETIC_PENDANT], ArtifactBonusType.PARALYZE_SPELL_IMMUNITY);
        AddBonus(data[Artifact.PENDANT_DEATH], ArtifactBonusType.HOLY_SPELL_IMMUNITY);
        AddBonus(data[Artifact.WAND_NEGATION], ArtifactBonusType.DISPEL_SPELL_IMMUNITY);
        AddBonus(data[Artifact.GOLDEN_BOW], ArtifactBonusType.NO_SHOOTING_PENALTY, GameStatic.GetCastleWallRangedPenalty());
        AddBonus(data[Artifact.TELESCOPE], ArtifactBonusType.AREA_REVEAL_DISTANCE, 1);
        AddBonus(data[Artifact.STATESMAN_QUILL], ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT, 10);
        AddBonus(data[Artifact.WIZARD_HAT], ArtifactBonusType.EVERY_COMBAT_SPELL_DURATION, 10);
        AddBonus(data[Artifact.POWER_RING], ArtifactBonusType.SPELL_POINTS_DAILY_GENERATION, 2);
        AddBonus(data[Artifact.AMMO_CART], ArtifactBonusType.ENDLESS_AMMUNITION);
        AddCurse(data[Artifact.TAX_LIEN], ArtifactCurseType.GOLD_PENALTY, 250);
        AddCurse(data[Artifact.HIDEOUS_MASK], ArtifactCurseType.NO_JOINING_ARMIES);
        AddBonus(data[Artifact.ENDLESS_POUCH_SULFUR], ArtifactBonusType.SULFUR_INCOME, 1);
        AddBonus(data[Artifact.ENDLESS_VIAL_MERCURY], ArtifactBonusType.MERCURY_INCOME, 1);
        AddBonus(data[Artifact.ENDLESS_POUCH_GEMS], ArtifactBonusType.GEMS_INCOME, 1);
        AddBonus(data[Artifact.ENDLESS_CORD_WOOD], ArtifactBonusType.WOOD_INCOME, 1);
        AddBonus(data[Artifact.ENDLESS_CART_ORE], ArtifactBonusType.ORE_INCOME, 1);
        AddBonus(data[Artifact.ENDLESS_POUCH_CRYSTAL], ArtifactBonusType.CRYSTAL_INCOME, 1);
        AddBonus(data[Artifact.SPIKED_HELM], ArtifactBonusType.ATTACK_SKILL, 1);
        AddBonus(data[Artifact.SPIKED_HELM], ArtifactBonusType.DEFENSE_SKILL, 1);
        AddBonus(data[Artifact.SPIKED_SHIELD], ArtifactBonusType.ATTACK_SKILL, 2);
        AddBonus(data[Artifact.SPIKED_SHIELD], ArtifactBonusType.DEFENSE_SKILL, 2);
        AddBonus(data[Artifact.WHITE_PEARL], ArtifactBonusType.KNOWLEDGE_SKILL, 1);
        AddBonus(data[Artifact.WHITE_PEARL], ArtifactBonusType.SPELL_POWER_SKILL, 1);
        AddBonus(data[Artifact.BLACK_PEARL], ArtifactBonusType.KNOWLEDGE_SKILL, 2);
        AddBonus(data[Artifact.BLACK_PEARL], ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AddBonus(data[Artifact.MAGIC_BOOK], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.EDITOR_ANY_ULTIMATE_ARTIFACT], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.UNUSED_84], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.UNUSED_85], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.UNUSED_86], ArtifactBonusType.NONE);
        AddBonus(data[Artifact.SPELL_SCROLL], ArtifactBonusType.ADD_SPELL, Spell.NONE);
        AddBonus(data[Artifact.ARM_MARTYR], ArtifactBonusType.SPELL_POWER_SKILL, 3);
        AddCurse(data[Artifact.ARM_MARTYR], ArtifactCurseType.UNDEAD_MORALE_PENALTY);
        AddBonus(data[Artifact.BREASTPLATE_ANDURAN], ArtifactBonusType.DEFENSE_SKILL, 5);
        AddBonus(data[Artifact.BROACH_SHIELDING], ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddCurse(data[Artifact.BROACH_SHIELDING], ArtifactCurseType.SPELL_POWER_SKILL, 2);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.ATTACK_SKILL, 5);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.DEFENSE_SKILL, 5);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.SPELL_POWER_SKILL, 5);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.MAXIMUM_MORALE);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.MAXIMUM_LUCK);
        AddBonus(data[Artifact.BATTLE_GARB], ArtifactBonusType.ADD_SPELL, Spell.TOWNPORTAL);
        AddBonus(data[Artifact.CRYSTAL_BALL], ArtifactBonusType.VIEW_MONSTER_INFORMATION);
        AddBonus(data[Artifact.HEART_FIRE], ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddCurse(data[Artifact.HEART_FIRE], ArtifactCurseType.COLD_SPELL_EXTRA_DAMAGE_PERCENT, 100);
        AddBonus(data[Artifact.HEART_ICE], ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT, 50);
        AddCurse(data[Artifact.HEART_ICE], ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT, 100);
        AddBonus(data[Artifact.HELMET_ANDURAN], ArtifactBonusType.SPELL_POWER_SKILL, 5);
        AddBonus(data[Artifact.HOLY_HAMMER], ArtifactBonusType.ATTACK_SKILL, 5);
        AddBonus(data[Artifact.LEGENDARY_SCEPTER], ArtifactBonusType.ATTACK_SKILL, 2);
        AddBonus(data[Artifact.LEGENDARY_SCEPTER], ArtifactBonusType.DEFENSE_SKILL, 2);
        AddBonus(data[Artifact.LEGENDARY_SCEPTER], ArtifactBonusType.KNOWLEDGE_SKILL, 2);
        AddBonus(data[Artifact.LEGENDARY_SCEPTER], ArtifactBonusType.SPELL_POWER_SKILL, 2);
        AddBonus(data[Artifact.MASTHEAD], ArtifactBonusType.SEA_BATTLE_MORALE_BOOST, 1);
        AddBonus(data[Artifact.MASTHEAD], ArtifactBonusType.SEA_BATTLE_LUCK_BOOST, 1);
        AddBonus(data[Artifact.SPHERE_NEGATION], ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING);
        AddBonus(data[Artifact.STAFF_WIZARDRY], ArtifactBonusType.SPELL_POWER_SKILL, 5);
        AddBonus(data[Artifact.SWORD_BREAKER], ArtifactBonusType.DEFENSE_SKILL, 4);
        AddBonus(data[Artifact.SWORD_BREAKER], ArtifactBonusType.ATTACK_SKILL, 1);
        AddBonus(data[Artifact.SWORD_ANDURAN], ArtifactBonusType.ATTACK_SKILL, 5);
        AddBonus(data[Artifact.SPADE_NECROMANCY], ArtifactBonusType.NECROMANCY_SKILL, 10);
        // Resurrection artifacts: Free Summon Water Elementals spell for 5 times.
        AddBonus(data[Artifact.SCROLL_OF_THE_DEPTHS], ArtifactBonusType.ADD_FREE_SPELL, Spell.SUMMONWELEMENT, 5);

        return data;
    }

    private static void AddBonus(ArtifactData data, ArtifactBonusType type, int value = 0, int extraValue = 0)
        => data.Bonuses.Add(new ArtifactBonus(type, value, extraValue));

    private static void AddCurse(ArtifactData data, ArtifactCurseType type, int value = 0)
        => data.Curses.Add(new ArtifactCurse(type, value));

    /// <summary><c>fheroes2::getArtifactDescription( const int artifactId )</c> (artifact_info.cpp:1017-1266).</summary>
    public static string GetArtifactDescription(int artifactId)
    {
        ArtifactData data = GetArtifactData(artifactId);

        System.Text.StringBuilder os = new();
        os.Append("----------\n");
        os.Append("Name: ").Append(data.UntranslatedName).Append('\n');
        os.Append("Description: ").Append(data.GetDescription(Spell.RANDOM)).Append('\n');

        if (data.UntranslatedDiscoveryEventDescription is not null)
        {
            os.Append("Discovery event description: ").Append(data.UntranslatedDiscoveryEventDescription).Append('\n');
        }
        else
        {
            os.Append("No discovery event description\n");
        }

        if (data.Bonuses.Count != 0)
        {
            os.Append("Bonuses:\n");
            foreach (ArtifactBonus bonus in data.Bonuses)
            {
                os.Append("   ");
                if (IsBonusCumulative(bonus.Type))
                {
                    os.Append("[ cumulative ] ");
                }
                else if (IsBonusMultiplied(bonus.Type))
                {
                    os.Append("[ multiplied ] ");
                }
                else if (IsBonusUnique(bonus.Type))
                {
                    os.Append("[ unique ] ");
                }
                else
                {
                    os.Append("[ cumulative per artifact type ] ");
                }

                switch (bonus.Type)
                {
                    case ArtifactBonusType.NONE:
                        os.Append("None\n");
                        break;
                    case ArtifactBonusType.KNOWLEDGE_SKILL:
                        os.Append("Add ").Append(bonus.Value).Append(" to hero's Knowledge Skill\n");
                        break;
                    case ArtifactBonusType.ATTACK_SKILL:
                        os.Append("Add ").Append(bonus.Value).Append(" to hero's Attack Skill\n");
                        break;
                    case ArtifactBonusType.DEFENSE_SKILL:
                        os.Append("Add ").Append(bonus.Value).Append(" to hero's Defense Skill\n");
                        break;
                    case ArtifactBonusType.SPELL_POWER_SKILL:
                        os.Append("Add ").Append(bonus.Value).Append(" to hero's Spell Power Skill\n");
                        break;
                    case ArtifactBonusType.GOLD_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" gold\n");
                        break;
                    case ArtifactBonusType.WOOD_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" wood\n");
                        break;
                    case ArtifactBonusType.MERCURY_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" mercury\n");
                        break;
                    case ArtifactBonusType.ORE_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" ore\n");
                        break;
                    case ArtifactBonusType.SULFUR_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" sulfur\n");
                        break;
                    case ArtifactBonusType.CRYSTAL_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" crystal\n");
                        break;
                    case ArtifactBonusType.GEMS_INCOME:
                        os.Append("Increase daily kingdom's income by ").Append(bonus.Value).Append(" gem\n");
                        break;
                    case ArtifactBonusType.SPELL_POINTS_DAILY_GENERATION:
                        os.Append("Restore ").Append(bonus.Value).Append(" spell points for a hero\n");
                        break;
                    case ArtifactBonusType.LAND_MOBILITY:
                        os.Append("Add ").Append(bonus.Value).Append(" move points to a hero on Land\n");
                        break;
                    case ArtifactBonusType.SEA_MOBILITY:
                        os.Append("Add ").Append(bonus.Value).Append(" move points to a hero on Sea\n");
                        break;
                    case ArtifactBonusType.MORALE:
                        os.Append("Increase army Morale by ").Append(bonus.Value).Append('\n');
                        break;
                    case ArtifactBonusType.LUCK:
                        os.Append("Increase army Luck by ").Append(bonus.Value).Append('\n');
                        break;
                    case ArtifactBonusType.EVERY_COMBAT_SPELL_DURATION:
                        os.Append("Increase every combat spell duration by ").Append(bonus.Value).Append(" rounds\n");
                        break;
                    case ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT:
                        os.Append("Reduce Surrender cost to ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.CURSE_SPELL_COST_REDUCTION_PERCENT:
                        os.Append("Reduce Curse spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.BLESS_SPELL_COST_REDUCTION_PERCENT:
                        os.Append("Reduce Bless spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.SUMMONING_SPELL_COST_REDUCTION_PERCENT:
                        os.Append("Reduce Summoning spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT:
                        os.Append("Reduce Mind Influence related spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT:
                        os.Append("Reduce Cold spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT:
                        os.Append("Reduce Fire spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.LIGHTNING_SPELL_DAMAGE_REDUCTION_PERCENT:
                        os.Append("Reduce Lightning spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT:
                        os.Append("Reduce Elemental Storm and Armageddon spell cost by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.HYPNOTIZE_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Hypnotize spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.COLD_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Cold spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.FIRE_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Fire spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.LIGHTNING_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Lightning spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.RESURRECT_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Resurrection spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                        os.Append("Improve Summoning spell effectiveness by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.CURSE_SPELL_IMMUNITY:
                        os.Append("Add immunity to Curse spells\n");
                        break;
                    case ArtifactBonusType.HYPNOTIZE_SPELL_IMMUNITY:
                        os.Append("Add immunity to Hypnotize spells\n");
                        break;
                    case ArtifactBonusType.DEATH_SPELL_IMMUNITY:
                        os.Append("Add immunity to Death spells\n");
                        break;
                    case ArtifactBonusType.BERSERK_SPELL_IMMUNITY:
                        os.Append("Add immunity to Berserk spells\n");
                        break;
                    case ArtifactBonusType.BLIND_SPELL_IMMUNITY:
                        os.Append("Add immunity to Blind spells\n");
                        break;
                    case ArtifactBonusType.PARALYZE_SPELL_IMMUNITY:
                        os.Append("Add immunity to Paralyze spells\n");
                        break;
                    case ArtifactBonusType.HOLY_SPELL_IMMUNITY:
                        os.Append("Add immunity to Holy spells\n");
                        break;
                    case ArtifactBonusType.DISPEL_SPELL_IMMUNITY:
                        os.Append("Add immunity to Dispel spells\n");
                        break;
                    case ArtifactBonusType.ENDLESS_AMMUNITION:
                        os.Append("Shooters have unlimited number of shots\n");
                        break;
                    case ArtifactBonusType.NO_SHOOTING_PENALTY:
                        os.Append("Shooters have no penalty over obstacles\n");
                        break;
                    case ArtifactBonusType.EXTRA_CATAPULT_SHOTS:
                        os.Append("Add ").Append(bonus.Value).Append(" shots for catapult\n");
                        break;
                    case ArtifactBonusType.AREA_REVEAL_DISTANCE:
                        os.Append("Increase fog reveal area by ").Append(bonus.Value).Append('\n');
                        break;
                    case ArtifactBonusType.ADD_SPELL:
                        os.Append("Add '").Append(Spell.GetName(bonus.Value)).Append("' spell to hero's list of spells\n");
                        break;
                    case ArtifactBonusType.VIEW_MONSTER_INFORMATION:
                        os.Append("Add ability to view monster information\n");
                        break;
                    case ArtifactBonusType.SEA_BATTLE_MORALE_BOOST:
                        os.Append("Increase army's Morale by ").Append(bonus.Value).Append(" when in Sea\n");
                        break;
                    case ArtifactBonusType.SEA_BATTLE_LUCK_BOOST:
                        os.Append("Increase army's Luck by ").Append(bonus.Value).Append(" when in Sea\n");
                        break;
                    case ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING:
                        os.Append("Disable all spell casting during battle\n");
                        break;
                    case ArtifactBonusType.NECROMANCY_SKILL:
                        os.Append("Increase Necromancy Skill by ").Append(bonus.Value).Append(" percent\n");
                        break;
                    case ArtifactBonusType.MAXIMUM_MORALE:
                        os.Append("Gives the army maximum Morale.\n");
                        break;
                    case ArtifactBonusType.MAXIMUM_LUCK:
                        os.Append("Gives the army maximum Luck.\n");
                        break;
                    default:
                        break;
                }
            }
        }

        if (data.Curses.Count != 0)
        {
            os.Append("Curses:\n");
            foreach (ArtifactCurse curse in data.Curses)
            {
                os.Append("   ");
                if (IsCurseCumulative(curse.Type))
                {
                    os.Append("[ cumulative ] ");
                }
                else if (IsCurseMultiplied(curse.Type))
                {
                    os.Append("[ multiplied ] ");
                }
                else if (IsCurseUnique(curse.Type))
                {
                    os.Append("[ unique ] ");
                }
                else
                {
                    os.Append("[ cumulative per artifact type ] ");
                }

                switch (curse.Type)
                {
                    case ArtifactCurseType.NO_JOINING_ARMIES:
                        os.Append("No army can join hero\n");
                        break;
                    case ArtifactCurseType.MORALE:
                        os.Append("Decreases army's Morale by ").Append(curse.Value).Append('\n');
                        break;
                    case ArtifactCurseType.UNDEAD_MORALE_PENALTY:
                        os.Append("Add Undead Penalty to army's Morale\n");
                        break;
                    case ArtifactCurseType.GOLD_PENALTY:
                        os.Append("Deducts ").Append(curse.Value).Append(" gold from kingdom daily\n");
                        break;
                    case ArtifactCurseType.SPELL_POWER_SKILL:
                        os.Append("Reduces Spell Power by ").Append(curse.Value).Append('\n');
                        break;
                    case ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT:
                        os.Append("Increases Damage from Fire spells by ").Append(curse.Value).Append(" percent\n");
                        break;
                    case ArtifactCurseType.COLD_SPELL_EXTRA_DAMAGE_PERCENT:
                        os.Append("Increases Damage from Cold spells by ").Append(curse.Value).Append(" percent\n");
                        break;
                    default:
                        break;
                }
            }
        }

        return os.ToString();
    }
}

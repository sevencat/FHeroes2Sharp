namespace FHeroes2.Game;

/// <summary>
/// <c>Spell</c> (fheroes2 <c>src/fheroes2/spell/spell.h:38-125</c>, <c>spell.cpp:284-370, 536-575</c>):
/// the spell ids and the level / random spell helpers needed by <c>setInitialObjectInfo</c>.
/// The full spell system (spellbook, casting, descriptions) is ported in M5.
/// </summary>
public static partial class Spell
{
    public const int NONE = 0;
    public const int FIREBALL = 1;
    public const int FIREBLAST = 2;
    public const int LIGHTNINGBOLT = 3;
    public const int CHAINLIGHTNING = 4;
    public const int TELEPORT = 5;
    public const int CURE = 6;
    public const int MASSCURE = 7;
    public const int RESURRECT = 8;
    public const int RESURRECTTRUE = 9;
    public const int HASTE = 10;
    public const int MASSHASTE = 11;
    public const int SLOW = 12;
    public const int MASSSLOW = 13;
    public const int BLIND = 14;
    public const int BLESS = 15;
    public const int MASSBLESS = 16;
    public const int STONESKIN = 17;
    public const int STEELSKIN = 18;
    public const int CURSE = 19;
    public const int MASSCURSE = 20;
    public const int HOLYWORD = 21;
    public const int HOLYSHOUT = 22;
    public const int ANTIMAGIC = 23;
    public const int DISPEL = 24;
    public const int MASSDISPEL = 25;
    public const int ARROW = 26;
    public const int BERSERKER = 27;
    public const int ARMAGEDDON = 28;
    public const int ELEMENTALSTORM = 29;
    public const int METEORSHOWER = 30;
    public const int PARALYZE = 31;
    public const int HYPNOTIZE = 32;
    public const int COLDRAY = 33;
    public const int COLDRING = 34;
    public const int DISRUPTINGRAY = 35;
    public const int DEATHRIPPLE = 36;
    public const int DEATHWAVE = 37;
    public const int DRAGONSLAYER = 38;
    public const int BLOODLUST = 39;
    public const int ANIMATEDEAD = 40;
    public const int MIRRORIMAGE = 41;
    public const int SHIELD = 42;
    public const int MASSSHIELD = 43;
    public const int SUMMONEELEMENT = 44;
    public const int SUMMONAELEMENT = 45;
    public const int SUMMONFELEMENT = 46;
    public const int SUMMONWELEMENT = 47;
    public const int EARTHQUAKE = 48;
    public const int VIEWMINES = 49;
    public const int VIEWRESOURCES = 50;
    public const int VIEWARTIFACTS = 51;
    public const int VIEWTOWNS = 52;
    public const int VIEWHEROES = 53;
    public const int VIEWALL = 54;
    public const int IDENTIFYHERO = 55;
    public const int SUMMONBOAT = 56;
    public const int DIMENSIONDOOR = 57;
    public const int TOWNGATE = 58;
    public const int TOWNPORTAL = 59;
    public const int VISIONS = 60;
    public const int HAUNT = 61;
    public const int SETEGUARDIAN = 62;
    public const int SETAGUARDIAN = 63;
    public const int SETFGUARDIAN = 64;
    public const int SETWGUARDIAN = 65;
    public const int RANDOM = 66;
    public const int RANDOM1 = 67;
    public const int RANDOM2 = 68;
    public const int RANDOM3 = 69;
    public const int RANDOM4 = 70;
    public const int RANDOM5 = 71;
    public const int PETRIFY = 72;
    public const int SPELL_COUNT = 73;

    /// <summary><c>Spell::Spell( int32_t )</c> clamping (spell.h:123).</summary>
    public static int Clamp(int id) => id < 0 || id >= SPELL_COUNT ? NONE : id;

    /// <summary><c>Spell::Level()</c> (spell.cpp:284-370).</summary>
    public static int Level(int id)
    {
        switch (id)
        {
            case BLESS:
            case BLOODLUST:
            case CURE:
            case CURSE:
            case DISPEL:
            case HASTE:
            case ARROW:
            case SHIELD:
            case SLOW:
            case STONESKIN:
            case VIEWMINES:
            case VIEWRESOURCES:
                return 1;
            case BLIND:
            case COLDRAY:
            case DEATHRIPPLE:
            case DISRUPTINGRAY:
            case DRAGONSLAYER:
            case LIGHTNINGBOLT:
            case STEELSKIN:
            case HAUNT:
            case SUMMONBOAT:
            case VIEWARTIFACTS:
            case VISIONS:
                return 2;
            case ANIMATEDEAD:
            case ANTIMAGIC:
            case COLDRING:
            case DEATHWAVE:
            case EARTHQUAKE:
            case FIREBALL:
            case HOLYWORD:
            case MASSBLESS:
            case MASSCURSE:
            case MASSDISPEL:
            case MASSHASTE:
            case PARALYZE:
            case TELEPORT:
            case IDENTIFYHERO:
            case VIEWHEROES:
            case VIEWTOWNS:
                return 3;
            case BERSERKER:
            case CHAINLIGHTNING:
            case ELEMENTALSTORM:
            case FIREBLAST:
            case HOLYSHOUT:
            case MASSCURE:
            case MASSSHIELD:
            case MASSSLOW:
            case METEORSHOWER:
            case RESURRECT:
            case SETEGUARDIAN:
            case SETAGUARDIAN:
            case SETFGUARDIAN:
            case SETWGUARDIAN:
            case TOWNGATE:
            case VIEWALL:
                return 4;
            case ARMAGEDDON:
            case HYPNOTIZE:
            case MIRRORIMAGE:
            case RESURRECTTRUE:
            case SUMMONEELEMENT:
            case SUMMONAELEMENT:
            case SUMMONFELEMENT:
            case SUMMONWELEMENT:
            case DIMENSIONDOOR:
            case TOWNPORTAL:
                return 5;
            default:
                return 0;
        }
    }

    /// <summary><c>Spell::getAllSpellIdsSuitableForSpellBook</c> (spell.cpp:547-575).</summary>
    public static List<int> GetAllSpellIdsSuitableForSpellBook(int spellLevel)
    {
        List<int> result = [];
        for (int spellId = NONE + 1; spellId < SPELL_COUNT; ++spellId)
        {
            int level = Level(spellId);
            if ((spellLevel != -1 && level != spellLevel) || level < 1)
            {
                continue;
            }

            result.Add(spellId);
        }

        return result;
    }

    /// <summary><c>Spell::getRandomSpell</c> (spell.cpp:536-545).</summary>
    public static int GetRandomSpell(int level)
    {
        System.Diagnostics.Debug.Assert(level >= 1 && level <= 5);
        List<int> validSpells = GetAllSpellIdsSuitableForSpellBook(level);
        System.Diagnostics.Debug.Assert(validSpells.Count > 0);
        return validSpells.Count == 0 ? NONE : validSpells[(int)Core.Random.Rand.Get(0u, (uint)(validSpells.Count - 1))];
    }

    /// <summary><c>Spell::isValid()</c> (spell.h:126-129): <c>id != NONE</c> (the <c>Spell</c> constructor already clamps the id).</summary>
    public static bool IsValid(int id) => Clamp(id) != NONE;

    /// <summary>
    /// The <c>spells</c> table (spell.cpp:55-150) and the <c>Spell</c> instance methods:
    /// <c>spellPoints()</c> (spell.cpp:173-234, without hero bonuses),
    /// <c>movePoints()</c> (spell.cpp:163-166), <c>minMovePoints()</c> (spell.cpp:168-171),
    /// <c>ExtraValue()</c> (spell.cpp:494-497).
    /// </summary>
    private static readonly (int Id, int SpellPoints, int MovePoints, int MinMovePoints, int ImageId, int ExtraValue)[] SpellTable =
    [
        (DIMENSIONDOOR, 10, 225, 69, 47, 0),
                (FIREBALL, 9, 0, 0, 8, 10),
                (FIREBLAST, 15, 0, 0, 9, 10),
                (LIGHTNINGBOLT, 7, 0, 0, 4, 25),
                (CHAINLIGHTNING, 15, 0, 0, 5, 40),
                (TELEPORT, 9, 0, 0, 10, 0),
                (CURE, 6, 0, 0, 6, 5),
                (MASSCURE, 15, 0, 0, 60, 5),
                (RESURRECT, 12, 0, 0, 13, 50),
                (RESURRECTTRUE, 15, 0, 0, 12, 50),
                (HASTE, 3, 0, 0, 14, 2),
                (MASSHASTE, 10, 0, 0, 61, 2),
                (SLOW, 3, 0, 0, 1, 0),
                (MASSSLOW, 15, 0, 0, 62, 0),
                (BLIND, 6, 0, 0, 21, 50),
                (BLESS, 3, 0, 0, 7, 0),
                (MASSBLESS, 12, 0, 0, 63, 0),
                (STONESKIN, 3, 0, 0, 31, 3),
                (STEELSKIN, 6, 0, 0, 30, 5),
                (CURSE, 3, 0, 0, 3, 0),
                (MASSCURSE, 12, 0, 0, 64, 0),
                (HOLYWORD, 9, 0, 0, 22, 10),
                (HOLYSHOUT, 12, 0, 0, 23, 20),
                (ANTIMAGIC, 7, 0, 0, 17, 0),
                (DISPEL, 5, 0, 0, 18, 0),
                (MASSDISPEL, 12, 0, 0, 73, 0),
                (ARROW, 3, 0, 0, 38, 10),
                (BERSERKER, 12, 0, 0, 19, 0),
                (ARMAGEDDON, 20, 0, 0, 16, 50),
                (ELEMENTALSTORM, 15, 0, 0, 11, 25),
                (METEORSHOWER, 15, 0, 0, 24, 25),
                (PARALYZE, 9, 0, 0, 20, 0),
                (HYPNOTIZE, 15, 0, 0, 37, 25),
                (COLDRAY, 6, 0, 0, 36, 20),
                (COLDRING, 9, 0, 0, 35, 10),
                (DISRUPTINGRAY, 7, 0, 0, 34, 3),
                (DEATHRIPPLE, 6, 0, 0, 29, 5),
                (DEATHWAVE, 10, 0, 0, 28, 10),
                (DRAGONSLAYER, 6, 0, 0, 32, 5),
                (BLOODLUST, 3, 0, 0, 27, 3),
                (ANIMATEDEAD, 10, 0, 0, 25, 50),
                (MIRRORIMAGE, 25, 0, 0, 26, 0),
                (SHIELD, 3, 0, 0, 15, 2),
                (MASSSHIELD, 7, 0, 0, 65, 0),
                (SUMMONEELEMENT, 30, 0, 0, 56, 3),
                (SUMMONAELEMENT, 30, 0, 0, 57, 3),
                (SUMMONFELEMENT, 30, 0, 0, 58, 3),
                (SUMMONWELEMENT, 30, 0, 0, 59, 3),
                (EARTHQUAKE, 15, 0, 0, 33, 0),
                (VIEWMINES, 1, 0, 0, 39, 0),
                (VIEWRESOURCES, 1, 0, 0, 40, 0),
                (VIEWARTIFACTS, 2, 0, 0, 41, 0),
                (VIEWTOWNS, 2, 0, 0, 42, 0),
                (VIEWHEROES, 2, 0, 0, 43, 0),
                (VIEWALL, 3, 0, 0, 44, 0),
                (IDENTIFYHERO, 3, 0, 0, 45, 0),
                (SUMMONBOAT, 5, 0, 0, 46, 0),
                // DIMENSIONDOOR is listed above with the other movement spells
                (TOWNGATE, 10, 225, 69, 48, 0),
                (TOWNPORTAL, 20, 225, 69, 49, 0),
                (VISIONS, 6, 0, 0, 50, 3),
                (HAUNT, 8, 0, 0, 51, 4),
                (SETEGUARDIAN, 15, 0, 0, 52, 4),
                (SETAGUARDIAN, 15, 0, 0, 53, 4),
                (SETFGUARDIAN, 15, 0, 0, 54, 4),
                (SETWGUARDIAN, 15, 0, 0, 55, 4),
    ];

    /// <summary>The <c>Spell( int32_t )</c> id clamp (spell.h:122-126): out-of-range ids become NONE.</summary>
    private static SpellEntry Entry(int id)
    {
        int clamped = Clamp(id);
        foreach ((int Id, int SpellPoints, int MovePoints, int MinMovePoints, int ImageId, int ExtraValue) row in SpellTable)
        {
            if (row.Id == clamped)
            {
                return new SpellEntry(row.Id, row.SpellPoints, row.MovePoints, row.MinMovePoints, row.ImageId, row.ExtraValue);
            }
        }

        // Unknown (the Random* / Petrify entries are not listed in the table above, their
        // spellPoints / extraValue are 0 like in spell.cpp:142-149).
        return new SpellEntry(clamped, 0, 0, 0, 0, 0);
    }

    private readonly struct SpellEntry
    {
        public readonly int Id;
        public readonly int SpellPoints;
        public readonly int MovePoints;
        public readonly int MinMovePoints;
        public readonly int ImageId;
        public readonly int ExtraValue;

        public SpellEntry(int id, int spellPoints, int movePoints, int minMovePoints, int imageId, int extraValue)
        {
            Id = id;
            SpellPoints = spellPoints;
            MovePoints = movePoints;
            MinMovePoints = minMovePoints;
            ImageId = imageId;
            ExtraValue = extraValue;
        }
    }

    /// <summary><c>Spell::spellPoints()</c> (spell.cpp:173-177 without a hero): <c>spells[id].spellPoints</c>.</summary>
    public static uint SpellPointsOf(int id) => (uint)Entry(id).SpellPoints;

    /// <summary>
    /// <c>Spell::spellPoints( const HeroBase * hero )</c> (spell.cpp:173-234): without a hero
    /// (or with zero artifact bonuses) the cost is the base <c>spells[id].spellPoints</c>. The
    /// artifact free spell / cost reduction bonuses need the artifact bag and are ported in M5.1.
    /// </summary>
    public static uint SpellPoints(int id, HeroBase? hero)
    {
        _ = hero;

        // spell.cpp:181-233: the artifact bonuses (ADD_FREE_SPELL, BLESS_SPELL_COST_REDUCTION_PERCENT,
        // SUMMONING_SPELL_COST_REDUCTION_PERCENT, CURSE_SPELL_COST_REDUCTION_PERCENT,
        // MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT) belong to M5.1.
        return SpellPointsOf(id);
    }

    /// <summary><c>Spell::movePoints()</c> (spell.cpp:163-166).</summary>
    public static uint MovePoints(int id) => (uint)Entry(id).MovePoints;

    /// <summary><c>Spell::minMovePoints()</c> (spell.cpp:168-171).</summary>
    public static uint MinMovePoints(int id) => (uint)Entry(id).MinMovePoints;

    /// <summary><c>Spell::ExtraValue()</c> (spell.cpp:494-497).</summary>
    public static uint ExtraValue(int id) => (uint)Entry(id).ExtraValue;

    /// <summary><c>Spell::IndexSprite()</c> (spell.cpp:460-463): <c>spells[id].imageId</c>.</summary>
    public static uint IndexSprite(int id) => (uint)Entry(id).ImageId;

    /// <summary><c>Spell::isCombat</c> (spell.cpp:374-400).</summary>
    public static bool IsCombat(int id) => Clamp(id) switch
    {
        NONE or VIEWMINES or VIEWRESOURCES or VIEWARTIFACTS or VIEWTOWNS or VIEWHEROES or VIEWALL or IDENTIFYHERO or SUMMONBOAT
            or DIMENSIONDOOR or TOWNGATE or TOWNPORTAL or VISIONS or HAUNT or SETEGUARDIAN or SETAGUARDIAN or SETFGUARDIAN or SETWGUARDIAN => false,
        _ => true,
    };

    /// <summary><c>Spell::isAdventure</c> (spell.h:191-194): <c>!isCombat()</c>.</summary>
    public static bool IsAdventure(int id) => !IsCombat(id);

    /// <summary><c>Spell::isGuardianType</c> (spell.cpp:402-416).</summary>
    public static bool IsGuardianType(int id) => Clamp(id) is HAUNT or SETEGUARDIAN or SETAGUARDIAN or SETFGUARDIAN or SETWGUARDIAN;

    /// <summary><c>Spell::Damage()</c> (spell.cpp:418-442).</summary>
    public static uint Damage(int id) => Clamp(id) switch
    {
        ARROW or FIREBALL or FIREBLAST or LIGHTNINGBOLT or COLDRING or DEATHWAVE or HOLYWORD or CHAINLIGHTNING or ARMAGEDDON
            or ELEMENTALSTORM or METEORSHOWER or COLDRAY or HOLYSHOUT or DEATHRIPPLE => ExtraValue(id),
        _ => 0,
    };

    /// <summary><c>Spell::isDamage</c> (spell.h:196-199): <c>Damage() != 0</c>.</summary>
    public static bool IsDamage(int id) => Damage(id) != 0;

    /// <summary><c>Spell::isMindInfluence</c> (spell.cpp:444-458).</summary>
    public static bool IsMindInfluence(int id) => Clamp(id) is BLIND or PARALYZE or BERSERKER or HYPNOTIZE;

    /// <summary><c>Spell::Restore()</c> (spell.cpp:465-477).</summary>
    public static uint Restore(int id) => Clamp(id) is CURE or MASSCURE ? ExtraValue(id) : 0u;

    /// <summary><c>Spell::Resurrect()</c> (spell.cpp:479-492).</summary>
    public static uint Resurrect(int id) => Clamp(id) is ANIMATEDEAD or RESURRECT or RESURRECTTRUE ? ExtraValue(id) : 0u;

    /// <summary><c>Spell::isResurrect</c> (spell.h:208-211): <c>Resurrect() != 0</c>.</summary>
    public static bool IsResurrect(int id) => Resurrect(id) != 0;

    /// <summary><c>Spell::isRestore</c> (spell.h:203-206): <c>Restore() != 0</c>.</summary>
    public static bool IsRestore(int id) => Restore(id) != 0;

    /// <summary><c>Spell::isUndeadOnly</c> (spell.cpp:577-590).</summary>
    public static bool IsUndeadOnly(int id) => Clamp(id) is ANIMATEDEAD or HOLYWORD or HOLYSHOUT;

    /// <summary><c>Spell::isAliveOnly</c> (spell.cpp:592-610).</summary>
    public static bool IsAliveOnly(int id) => Clamp(id) is BLESS or MASSBLESS or CURSE or MASSCURSE or DEATHRIPPLE or DEATHWAVE or RESURRECT or RESURRECTTRUE;

    /// <summary><c>Spell::isSingleTarget</c> (spell.cpp:612-647).</summary>
    public static bool IsSingleTarget(int id) => Clamp(id) is LIGHTNINGBOLT or TELEPORT or CURE or RESURRECT or RESURRECTTRUE or HASTE or SLOW or BLIND
        or BLESS or STONESKIN or STEELSKIN or CURSE or ANTIMAGIC or DISPEL or ARROW or BERSERKER or PARALYZE or HYPNOTIZE or COLDRAY
        or DISRUPTINGRAY or DRAGONSLAYER or BLOODLUST or ANIMATEDEAD or MIRRORIMAGE or SHIELD;

    /// <summary><c>Spell::isApplyWithoutFocusObject</c> (spell.cpp:649-669).</summary>
    public static bool IsApplyWithoutFocusObject(int id) => IsMassActions(id) || IsSummon(id) || Clamp(id) is DEATHRIPPLE or DEATHWAVE or EARTHQUAKE
        or HOLYWORD or HOLYSHOUT or ARMAGEDDON or ELEMENTALSTORM;

    /// <summary><c>Spell::isSummon</c> (spell.cpp:671-685).</summary>
    public static bool IsSummon(int id) => Clamp(id) is SUMMONEELEMENT or SUMMONAELEMENT or SUMMONFELEMENT or SUMMONWELEMENT;

    /// <summary><c>Spell::isEffectDispel</c> (spell.cpp:687-701).</summary>
    public static bool IsEffectDispel(int id) => Clamp(id) is CURE or MASSCURE or DISPEL or MASSDISPEL;

    /// <summary><c>Spell::isApplyToAnyTroops</c> (spell.cpp:703-715).</summary>
    public static bool IsApplyToAnyTroops(int id) => Clamp(id) is DISPEL or MASSDISPEL;

    /// <summary><c>Spell::isApplyToFriends</c> (spell.cpp:717-746).</summary>
    public static bool IsApplyToFriends(int id) => Clamp(id) is BLESS or BLOODLUST or CURE or HASTE or SHIELD or STONESKIN or DRAGONSLAYER or STEELSKIN
        or ANIMATEDEAD or ANTIMAGIC or TELEPORT or RESURRECT or MIRRORIMAGE or RESURRECTTRUE or MASSBLESS or MASSCURE or MASSHASTE or MASSSHIELD;

    /// <summary><c>Spell::isMassActions</c> (spell.cpp:748-765).</summary>
    public static bool IsMassActions(int id) => Clamp(id) is MASSCURE or MASSHASTE or MASSSLOW or MASSBLESS or MASSCURSE or MASSDISPEL or MASSSHIELD;

    /// <summary><c>Spell::isApplyToEnemies</c> (spell.cpp:767-791).</summary>
    public static bool IsApplyToEnemies(int id) => Clamp(id) is MASSSLOW or MASSCURSE or CURSE or ARROW or SLOW or BLIND or COLDRAY or DISRUPTINGRAY
        or LIGHTNINGBOLT or CHAINLIGHTNING or PARALYZE or BERSERKER or HYPNOTIZE;

    /// <summary><c>Spell::getTotalSpellsPerLevel</c> (spell.cpp:799-825).</summary>
    public static uint GetTotalSpellsPerLevel(int level)
    {
        System.Diagnostics.Debug.Assert(level >= 1 && level <= 5);
        uint[] counts = new uint[5];
        for (int i = NONE; i < SPELL_COUNT; ++i)
        {
            if (!IsValid(i))
            {
                continue;
            }

            int spellLevel = Level(i);
            if (spellLevel == 0)
            {
                continue;
            }

            ++counts[spellLevel - 1];
        }

        return counts[Math.Clamp(level, 1, 5) - 1];
    }

    /// <summary>
    /// <c>Spell::getStrategicValue</c> (spell.cpp:236-282). The summon branch uses
    /// <c>Monster( id ).GetMonsterStrength()</c> - the spell ids of the summon spells coincide
    /// with the elemental monster ids (44..47 = Earth/Air/Fire/Water Elemental).
    /// </summary>
    public static double GetStrategicValue(int id, double armyStrength, uint currentSpellPoints, int spellPower)
    {
        uint spellCost = SpellPointsOf(id);
        uint casts = spellCost != 0 ? Math.Min(10u, currentSpellPoints / spellCost) : 0u;
        if (casts == 0)
        {
            // The spell cannot be casted.
            return 0;
        }

        // use quadratic formula to diminish returns from subsequent spell casts, (up to x5 when spell has 10 uses)
        double amountModifier = casts == 1 ? 1 : casts - (0.05 * casts * casts);

        if (IsAdventure(id))
        {
            return Clamp(id) switch
            {
                DIMENSIONDOOR => 500 * amountModifier,
                TOWNGATE or TOWNPORTAL => 250 * amountModifier,
                VIEWALL => 500,
                _ => 0,
            };
        }

        if (IsDamage(id))
        {
            // Benchmark for Lightning for 20 power * 20 knowledge (maximum uses) is 2500.0
            return amountModifier * Damage(id) * spellPower;
        }

        // These high impact spells can turn tide of battle
        if (IsResurrect(id) || IsMassActions(id) || Clamp(id) == BLIND || Clamp(id) == PARALYZE)
        {
            return armyStrength * 0.1 * amountModifier;
        }

        if (IsSummon(id))
        {
            // Summoning spells can be effective only per single turn as a summoned stack of monster could be killed within the same turn.
            // Also if the opponent targets the army's monsters and kill all of them the battle would be lost for this hero.
            return new MonsterInstance(id).GetMonsterStrength() * ExtraValue(id) * spellPower;
        }

        return armyStrength * 0.04 * amountModifier;
    }

    /// <summary><c>Spell::CalculateDimensionDoorDistance</c> (spell.cpp:793-797).</summary>
    public static int CalculateDimensionDoorDistance() => 14;
}

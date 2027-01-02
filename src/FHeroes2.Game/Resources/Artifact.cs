using FHeroes2.Assets.Localization;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Artifact</c> (fheroes2 <c>src/fheroes2/resource/artifact.h:50-300</c>): artifact ids and
/// levels. The ids are one bigger than in the original game (artifact.h:69-70). Only the parts
/// needed by the adventure map object catalog (<c>populateAdventureArtifacts</c>,
/// map_object_info.cpp:3825-3873) are ported here; the remaining methods come with M5 (Artifact).
/// </summary>
public partial class Artifact
{
    // artifact.h:56-67 ArtLevel.
    public const int ArtNone = 0;
    public const int ArtLevelTreasure = 0x01;
    public const int ArtLevelMinor = 0x02;
    public const int ArtLevelMajor = 0x04;
    public const int ArtLevelAllNormal = ArtLevelTreasure | ArtLevelMinor | ArtLevelMajor;
    public const int ArtUltimate = 0x08;
    public const int ArtLoyalty = 0x10;
    public const int ArtNoRandom = 0x20;
    public const int ArtTypeResurrection = 0x40;

    // artifact.h:71-193 Artifact::* ids (values follow the enum order).
    public const int UNKNOWN = 0;

    // The Succession Wars artifacts.
    public const int ULTIMATE_BOOK = 1;
    public const int ULTIMATE_SWORD = 2;
    public const int ULTIMATE_CLOAK = 3;
    public const int ULTIMATE_WAND = 4;
    public const int ULTIMATE_SHIELD = 5;
    public const int ULTIMATE_STAFF = 6;
    public const int ULTIMATE_CROWN = 7;
    public const int GOLDEN_GOOSE = 8;
    public const int ARCANE_NECKLACE = 9;
    public const int CASTER_BRACELET = 10;
    public const int MAGE_RING = 11;
    public const int WITCHES_BROACH = 12;
    public const int MEDAL_VALOR = 13;
    public const int MEDAL_COURAGE = 14;
    public const int MEDAL_HONOR = 15;
    public const int MEDAL_DISTINCTION = 16;
    public const int FIZBIN_MISFORTUNE = 17;
    public const int THUNDER_MACE = 18;
    public const int ARMORED_GAUNTLETS = 19;
    public const int DEFENDER_HELM = 20;
    public const int GIANT_FLAIL = 21;
    public const int BALLISTA = 22;
    public const int STEALTH_SHIELD = 23;
    public const int DRAGON_SWORD = 24;
    public const int POWER_AXE = 25;
    public const int DIVINE_BREASTPLATE = 26;
    public const int MINOR_SCROLL = 27;
    public const int MAJOR_SCROLL = 28;
    public const int SUPERIOR_SCROLL = 29;
    public const int FOREMOST_SCROLL = 30;
    public const int ENDLESS_SACK_GOLD = 31;
    public const int ENDLESS_BAG_GOLD = 32;
    public const int ENDLESS_PURSE_GOLD = 33;
    public const int NOMAD_BOOTS_MOBILITY = 34;
    public const int TRAVELER_BOOTS_MOBILITY = 35;
    public const int RABBIT_FOOT = 36;
    public const int GOLDEN_HORSESHOE = 37;
    public const int GAMBLER_LUCKY_COIN = 38;
    public const int FOUR_LEAF_CLOVER = 39;
    public const int TRUE_COMPASS_MOBILITY = 40;
    public const int SAILORS_ASTROLABE_MOBILITY = 41;
    public const int EVIL_EYE = 42;
    public const int ENCHANTED_HOURGLASS = 43;
    public const int GOLD_WATCH = 44;
    public const int SKULLCAP = 45;
    public const int ICE_CLOAK = 46;
    public const int FIRE_CLOAK = 47;
    public const int LIGHTNING_HELM = 48;
    public const int EVERCOLD_ICICLE = 49;
    public const int EVERHOT_LAVA_ROCK = 50;
    public const int LIGHTNING_ROD = 51;
    public const int SNAKE_RING = 52;
    public const int ANKH = 53;
    public const int BOOK_ELEMENTS = 54;
    public const int ELEMENTAL_RING = 55;
    public const int HOLY_PENDANT = 56;
    public const int PENDANT_FREE_WILL = 57;
    public const int PENDANT_LIFE = 58;
    public const int SERENITY_PENDANT = 59;
    public const int SEEING_EYE_PENDANT = 60;
    public const int KINETIC_PENDANT = 61;
    public const int PENDANT_DEATH = 62;
    public const int WAND_NEGATION = 63;
    public const int GOLDEN_BOW = 64;
    public const int TELESCOPE = 65;
    public const int STATESMAN_QUILL = 66;
    public const int WIZARD_HAT = 67;
    public const int POWER_RING = 68;
    public const int AMMO_CART = 69;
    public const int TAX_LIEN = 70;
    public const int HIDEOUS_MASK = 71;
    public const int ENDLESS_POUCH_SULFUR = 72;
    public const int ENDLESS_VIAL_MERCURY = 73;
    public const int ENDLESS_POUCH_GEMS = 74;
    public const int ENDLESS_CORD_WOOD = 75;
    public const int ENDLESS_CART_ORE = 76;
    public const int ENDLESS_POUCH_CRYSTAL = 77;
    public const int SPIKED_HELM = 78;
    public const int SPIKED_SHIELD = 79;
    public const int WHITE_PEARL = 80;
    public const int BLACK_PEARL = 81;
    public const int MAGIC_BOOK = 82;

    /// <summary>artifact.h:160: used in the editor for the special victory conditions.</summary>
    public const int EDITOR_ANY_ULTIMATE_ARTIFACT = 83;

    /// <summary>artifact.h:162-168: original editor Ultimate / Random artifact entries (never on the map).</summary>
    public const int UNUSED_84 = 84;
    public const int UNUSED_85 = 85;
    public const int UNUSED_86 = 86;

    // The Price of Loyalty artifacts (artifact.h:170-186).
    public const int SPELL_SCROLL = 87;
    public const int ARM_MARTYR = 88;
    public const int BREASTPLATE_ANDURAN = 89;
    public const int BROACH_SHIELDING = 90;
    public const int BATTLE_GARB = 91;
    public const int CRYSTAL_BALL = 92;
    public const int HEART_FIRE = 93;
    public const int HEART_ICE = 94;
    public const int HELMET_ANDURAN = 95;
    public const int HOLY_HAMMER = 96;
    public const int LEGENDARY_SCEPTER = 97;
    public const int MASTHEAD = 98;
    public const int SPHERE_NEGATION = 99;
    public const int STAFF_WIZARDRY = 100;
    public const int SWORD_BREAKER = 101;
    public const int SWORD_ANDURAN = 102;
    public const int SPADE_NECROMANCY = 103;

    // Resurrection artifacts (artifact.h:188-189).
    public const int SCROLL_OF_THE_DEPTHS = 104;

    /// <summary>artifact.h:193 <c>ARTIFACT_COUNT</c>.</summary>
    public const int ARTIFACT_COUNT = 105;

    /// <summary><c>artifactGlobalStatus</c> (artifact.cpp:69-75): random artifact status per artifact id.</summary>
    private static readonly byte[] ArtifactGlobalStatus = new byte[ARTIFACT_COUNT];

    private const byte ArtRndDisabled = 0x01;
    private const byte ArtRndUsed = 0x02;

    /// <summary><c>fheroes2::ResetArtifactStats</c> (artifact.cpp:1163-1166).</summary>
    public static void ResetArtifactStats()
    {
        Array.Fill(ArtifactGlobalStatus, (byte)0);
    }

    /// <summary><c>fheroes2::ExcludeArtifactFromRandom( const int artifactID )</c> (artifact.cpp:1168-1175).</summary>
    public static void ExcludeArtifactFromRandom(int artifactId)
    {
        if (artifactId < 0 || artifactId >= ARTIFACT_COUNT)
        {
            return;
        }

        ArtifactGlobalStatus[artifactId] |= ArtRndDisabled;
    }

    /// <summary><c>fheroes2::isPriceOfLoyaltyArtifact( const int artifactID )</c> (artifact.cpp:1177-1180).</summary>
    public static bool IsPriceOfLoyaltyArtifact(int artifactId)
        => artifactId >= SPELL_SCROLL && artifactId <= SPADE_NECROMANCY;

    /// <summary><c>GoldInsteadArtifact( const MP2::MapObjectType objectType )</c> (artifact.cpp:1144-1161).</summary>
    public static uint GoldInsteadArtifact(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Skeleton or Mp2ObjectType.TreasureChest or Mp2ObjectType.ShipwreckSurvivor => 1000,
        Mp2ObjectType.SeaChest => 1500,
        Mp2ObjectType.Graveyard => 2000,
        Mp2ObjectType.Shipwreck => 5000,
        _ => 0,
    };

    /// <summary><c>Artifact::getDiscoveryDescription( const Artifact & )</c> (artifact.cpp:559-562).</summary>
    public static string GetDiscoveryDescription(Artifact art, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText(ArtifactInfo.GetArtifactData(art.Id).UntranslatedDiscoveryEventDescription ?? string.Empty);
    }

    /// <summary><c>Artifact::Rand( ArtLevel lvl )</c> (artifact.cpp:488-516).</summary>
    public static int Rand(int lvl)
    {
        List<int> v = new(25);

        // if possibly: make unique on map
        for (int art = UNKNOWN + 1; art < ARTIFACT_COUNT; ++art)
        {
            Artifact artifact = new(art);
            if (artifact.IsValid && (lvl & artifact.Level()) != 0 && (ArtifactGlobalStatus[art] & ArtRndDisabled) == 0 && (ArtifactGlobalStatus[art] & ArtRndUsed) == 0)
            {
                v.Add(art);
            }
        }

        if (v.Count == 0)
        {
            for (int art = UNKNOWN + 1; art < ARTIFACT_COUNT; ++art)
            {
                Artifact artifact = new(art);
                if (artifact.IsValid && (lvl & artifact.Level()) != 0 && (ArtifactGlobalStatus[art] & ArtRndDisabled) == 0)
                {
                    v.Add(art);
                }
            }
        }

        int res = v.Count != 0 ? Core.Random.Rand.Get(v) : UNKNOWN;
        ArtifactGlobalStatus[res] |= ArtRndUsed;
        return res;
    }

    /// <summary><c>Artifact::getArtifactFromMapSpriteIndex</c> (artifact.cpp:518-559).</summary>
    public static Artifact GetArtifactFromMapSpriteIndex(uint index)
    {
        // Add 1 to all values to properly convert from the old map format.
        const uint lastArtifactSpriteIndex = ARTIFACT_COUNT * 2 - 2;
        if (index < 162 || (Settings.Get().IsPriceOfLoyaltySupported() && index > 171 && index < lastArtifactSpriteIndex))
        {
            return new Artifact((int)((index - 1) / 2) + 1);
        }

        // The Resurrection map format allows to place a Magic Book with its own sprite.
        const uint magicBookSpriteIndex = ARTIFACT_COUNT * 2 - 1;
        if (Settings.Get().GetCurrentMapInfo().Version == GameVersion.RESURRECTION && index == magicBookSpriteIndex)
        {
            return new Artifact(MAGIC_BOOK);
        }

        if (index == 163)
        {
            return new Artifact(Rand(ArtLevelAllNormal));
        }

        if (index == 164)
        {
            return new Artifact(Rand(ArtUltimate));
        }

        if (index == 167)
        {
            return new Artifact(Rand(ArtLevelTreasure));
        }

        if (index == 169)
        {
            return new Artifact(Rand(ArtLevelMinor));
        }

        if (index == 171)
        {
            return new Artifact(Rand(ArtLevelMajor));
        }

        return new Artifact(UNKNOWN);
    }

    /// <summary><c>Artifact::id</c> (artifact.h:275): clamped like the constructor (artifact.cpp:95-97).</summary>
    public int Id { get; private set; }

    /// <summary>
    /// <c>extraInfo</c> (artifact.h:278): dynamic configuration such as the spell carried by a
    /// Spell Scroll (extraInfo[0]) and the usage count of an ADD_FREE_SPELL artifact (extraInfo[1]).
    /// </summary>
    private readonly int[] _extraInfo = new int[2];

    /// <summary><c>Artifact( int32_t art = UNKNOWN )</c> (artifact.cpp:95-106).</summary>
    public Artifact(int art = UNKNOWN)
    {
        Id = art > UNKNOWN && art < ARTIFACT_COUNT ? art : UNKNOWN;

        // artifact.cpp:98-105: ADD_FREE_SPELL artifacts carry their spell and usage count in extraInfo.
        foreach (ArtifactBonus bonus in ArtifactInfo.GetArtifactData(Id).Bonuses)
        {
            if (bonus.Type == ArtifactBonusType.ADD_FREE_SPELL)
            {
                _extraInfo[0] = bonus.Value;
                _extraInfo[1] = bonus.ExtraValue;
                break;
            }
        }
    }

    /// <summary><c>Artifact::operator==</c> / <c>operator!=</c> (artifact.h:198-206): compares ids.</summary>
    public static bool operator ==(Artifact? left, Artifact? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return left.Id == right.Id;
    }

    public static bool operator !=(Artifact? left, Artifact? right) => !(left == right);

    public override bool Equals(object? obj) => obj is Artifact other && Id == other.Id;

    public override int GetHashCode() => Id;

    /// <summary><c>Artifact::Reset()</c> (artifact.h:225-229).</summary>
    public virtual void Reset()
    {
        Id = UNKNOWN;
        _extraInfo[0] = 0;
        _extraInfo[1] = 0;
    }

    /// <summary>Copies the artifact part of <c>operator=</c> used by <c>UltimateArtifact::Set</c> (artifact_ultimate.cpp:30-34).</summary>
    protected void CopyFrom(Artifact other)
    {
        Id = other.Id;
        _extraInfo[0] = other._extraInfo[0];
        _extraInfo[1] = other._extraInfo[1];
    }

    /// <summary>C++ value semantics for <c>Artifact</c> copies (bag slots, <c>exchangeArtifacts</c>).</summary>
    public Artifact Clone()
    {
        Artifact copy = new(Id);
        copy._extraInfo[0] = _extraInfo[0];
        copy._extraInfo[1] = _extraInfo[1];
        return copy;
    }

    /// <summary><c>Artifact::containsCurses</c> (artifact.h:215-218).</summary>
    public bool ContainsCurses() => ArtifactInfo.GetArtifactData(Id).Curses.Count != 0;

    /// <summary><c>Artifact::IndexSprite32</c> (artifact.h:237-244): artfx.icn index.</summary>
    public uint IndexSprite32() => Id == UNKNOWN ? 255u : (uint)(Id - 1);

    /// <summary><c>Artifact::IndexSprite64</c> (artifact.h:247-250): artifact.icn index.</summary>
    public uint IndexSprite64() => (uint)Id;

    /// <summary><c>Artifact::GetDescription()</c> (artifact.h:262-265).</summary>
    public string GetDescription(GameText? text = null)
        => ArtifactInfo.GetArtifactData(Id).GetDescription(_extraInfo[0], _extraInfo[1], text);

    /// <summary><c>Artifact::SetSpell( const int spellId )</c> (artifact.cpp:404-435).</summary>
    public void SetSpell(int spellId)
    {
        if (Id != SPELL_SCROLL)
        {
            // This method must be called only for Spell Scroll artifact.
            return;
        }

        switch (spellId)
        {
            case Spell.RANDOM:
                _extraInfo[0] = Spell.GetRandomSpell((int)Core.Random.Rand.Get(1, 5));
                break;
            case Spell.RANDOM1:
                _extraInfo[0] = Spell.GetRandomSpell(1);
                break;
            case Spell.RANDOM2:
                _extraInfo[0] = Spell.GetRandomSpell(2);
                break;
            case Spell.RANDOM3:
                _extraInfo[0] = Spell.GetRandomSpell(3);
                break;
            case Spell.RANDOM4:
                _extraInfo[0] = Spell.GetRandomSpell(4);
                break;
            case Spell.RANDOM5:
                _extraInfo[0] = Spell.GetRandomSpell(5);
                break;
            default:
                _extraInfo[0] = spellId;
                break;
        }
    }

    /// <summary><c>Artifact::getSpellId()</c> (artifact.cpp:437-458).</summary>
    public int GetSpellId()
    {
        foreach (ArtifactBonus bonus in ArtifactInfo.GetArtifactData(Id).Bonuses)
        {
            if (bonus.Type == ArtifactBonusType.ADD_SPELL)
            {
                int spellId = bonus.Value;
                if (spellId == Spell.NONE)
                {
                    spellId = _extraInfo[0];
                }

                return spellId;
            }

            if (bonus.Type == ArtifactBonusType.ADD_FREE_SPELL)
            {
                return _extraInfo[0];
            }
        }

        return Spell.NONE;
    }

    /// <summary><c>Artifact::getUsageCount()</c> (artifact.cpp:460-470): only for limited-use artifacts.</summary>
    public int GetUsageCount()
    {
        foreach (ArtifactBonus bonus in ArtifactInfo.GetArtifactData(Id).Bonuses)
        {
            if (bonus.Type == ArtifactBonusType.ADD_FREE_SPELL)
            {
                return _extraInfo[1];
            }
        }

        return 0;
    }

    /// <summary><c>Artifact::decreaseUsageCount()</c> (artifact.cpp:472-486).</summary>
    public void DecreaseUsageCount()
    {
        foreach (ArtifactBonus bonus in ArtifactInfo.GetArtifactData(Id).Bonuses)
        {
            if (bonus.Type == ArtifactBonusType.ADD_FREE_SPELL)
            {
                if (_extraInfo[1] <= 0)
                {
                    // This artifact must be removed!
                    return;
                }

                --_extraInfo[1];
            }
        }
    }

    /// <summary><c>Artifact::getArtifactValue()</c> (artifact.cpp:288-401).</summary>
    public double GetArtifactValue()
    {
        double artifactValue = 0;
        ArtifactData data = ArtifactInfo.GetArtifactData(Id);

        foreach (ArtifactBonus bonus in data.Bonuses)
        {
            switch (bonus.Type)
            {
                case ArtifactBonusType.GOLD_INCOME:
                    artifactValue += bonus.Value / 800.0;
                    break;
                case ArtifactBonusType.SEA_MOBILITY:
                    artifactValue += bonus.Value / 500.0;
                    break;
                case ArtifactBonusType.LAND_MOBILITY:
                    artifactValue += bonus.Value / 200.0;
                    break;
                case ArtifactBonusType.CURSE_SPELL_COST_REDUCTION_PERCENT:
                case ArtifactBonusType.BLESS_SPELL_COST_REDUCTION_PERCENT:
                case ArtifactBonusType.SUMMONING_SPELL_COST_REDUCTION_PERCENT:
                case ArtifactBonusType.MIND_INFLUENCE_SPELL_COST_REDUCTION_PERCENT:
                case ArtifactBonusType.COLD_SPELL_DAMAGE_REDUCTION_PERCENT:
                case ArtifactBonusType.FIRE_SPELL_DAMAGE_REDUCTION_PERCENT:
                case ArtifactBonusType.LIGHTNING_SPELL_DAMAGE_REDUCTION_PERCENT:
                case ArtifactBonusType.ELEMENTAL_SPELL_DAMAGE_REDUCTION_PERCENT:
                case ArtifactBonusType.HYPNOTIZE_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                case ArtifactBonusType.COLD_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                case ArtifactBonusType.FIRE_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                case ArtifactBonusType.LIGHTNING_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                case ArtifactBonusType.RESURRECT_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                case ArtifactBonusType.SUMMONING_SPELL_EXTRA_EFFECTIVENESS_PERCENT:
                    artifactValue += bonus.Value / 50.0;
                    break;
                case ArtifactBonusType.NECROMANCY_SKILL:
                case ArtifactBonusType.SURRENDER_COST_REDUCTION_PERCENT:
                    artifactValue += bonus.Value / 10.0;
                    break;
                case ArtifactBonusType.EVERY_COMBAT_SPELL_DURATION:
                case ArtifactBonusType.SPELL_POINTS_DAILY_GENERATION:
                    artifactValue += bonus.Value / 2.0;
                    break;
                case ArtifactBonusType.CURSE_SPELL_IMMUNITY:
                case ArtifactBonusType.HYPNOTIZE_SPELL_IMMUNITY:
                case ArtifactBonusType.DEATH_SPELL_IMMUNITY:
                case ArtifactBonusType.BERSERK_SPELL_IMMUNITY:
                case ArtifactBonusType.BLIND_SPELL_IMMUNITY:
                case ArtifactBonusType.PARALYZE_SPELL_IMMUNITY:
                case ArtifactBonusType.HOLY_SPELL_IMMUNITY:
                case ArtifactBonusType.DISPEL_SPELL_IMMUNITY:
                case ArtifactBonusType.ENDLESS_AMMUNITION:
                case ArtifactBonusType.NO_SHOOTING_PENALTY:
                case ArtifactBonusType.VIEW_MONSTER_INFORMATION:
                case ArtifactBonusType.ADD_SPELL:
                case ArtifactBonusType.EXTRA_CATAPULT_SHOTS:
                case ArtifactBonusType.ADD_FREE_SPELL:
                    artifactValue += 1;
                    break;
                case ArtifactBonusType.MAXIMUM_MORALE:
                case ArtifactBonusType.DISABLE_ALL_SPELL_COMBAT_CASTING:
                case ArtifactBonusType.MAXIMUM_LUCK:
                    artifactValue += 3;
                    break;
                case ArtifactBonusType.KNOWLEDGE_SKILL:
                case ArtifactBonusType.ATTACK_SKILL:
                case ArtifactBonusType.DEFENSE_SKILL:
                case ArtifactBonusType.SPELL_POWER_SKILL:
                case ArtifactBonusType.MORALE:
                case ArtifactBonusType.LUCK:
                case ArtifactBonusType.AREA_REVEAL_DISTANCE:
                case ArtifactBonusType.CRYSTAL_INCOME:
                case ArtifactBonusType.MERCURY_INCOME:
                case ArtifactBonusType.ORE_INCOME:
                case ArtifactBonusType.GEMS_INCOME:
                case ArtifactBonusType.WOOD_INCOME:
                case ArtifactBonusType.SULFUR_INCOME:
                case ArtifactBonusType.SEA_BATTLE_LUCK_BOOST:
                case ArtifactBonusType.SEA_BATTLE_MORALE_BOOST:
                    artifactValue += bonus.Value;
                    break;
                case ArtifactBonusType.NONE:
                    break;
                default:
                    break;
            }
        }

        foreach (ArtifactCurse curse in data.Curses)
        {
            switch (curse.Type)
            {
                case ArtifactCurseType.GOLD_PENALTY:
                    artifactValue -= curse.Value / 200.0;
                    break;
                case ArtifactCurseType.COLD_SPELL_EXTRA_DAMAGE_PERCENT:
                case ArtifactCurseType.FIRE_SPELL_EXTRA_DAMAGE_PERCENT:
                    artifactValue -= curse.Value / 100.0;
                    break;
                case ArtifactCurseType.NO_JOINING_ARMIES:
                case ArtifactCurseType.UNDEAD_MORALE_PENALTY:
                    artifactValue -= 1;
                    break;
                case ArtifactCurseType.MORALE:
                case ArtifactCurseType.SPELL_POWER_SKILL:
                    artifactValue -= curse.Value;
                    break;
                default:
                    break;
            }
        }

        return artifactValue;
    }

    /// <summary><c>Artifact::isValid()</c> (artifact.h:220-223).</summary>
    public bool IsValid => Id != UNKNOWN && Id != EDITOR_ANY_ULTIMATE_ARTIFACT && Id < ARTIFACT_COUNT && (Id < UNUSED_84 || Id > UNUSED_86);

    /// <summary><c>Artifact::isUltimate()</c> (artifact.cpp:113-130).</summary>
    public bool IsUltimate =>
        Id == ULTIMATE_BOOK || Id == ULTIMATE_SWORD || Id == ULTIMATE_CLOAK || Id == ULTIMATE_WAND ||
        Id == ULTIMATE_SHIELD || Id == ULTIMATE_STAFF || Id == ULTIMATE_CROWN || Id == GOLDEN_GOOSE;

    /// <summary>
    /// <c>Artifact::LoyaltyLevel()</c> (artifact.cpp:132-163).
    /// </summary>
    public int LoyaltyLevel()
    {
        switch (Id)
        {
            case MASTHEAD:
            case SPADE_NECROMANCY:
            case HEART_FIRE:
            case HEART_ICE:
                return ArtLevelMinor;

            case ARM_MARTYR:
            case HOLY_HAMMER:
            case LEGENDARY_SCEPTER:
            case STAFF_WIZARDRY:
            case SWORD_BREAKER:
            case CRYSTAL_BALL:
                return ArtLevelMajor;

            case SPELL_SCROLL:
            case BROACH_SHIELDING:
            case SWORD_ANDURAN:
            case BREASTPLATE_ANDURAN:
            case BATTLE_GARB:
            case HELMET_ANDURAN:
            case SPHERE_NEGATION:
                return ArtNoRandom;

            default:
                return ArtNone;
        }
    }

    /// <summary>
    /// <c>Artifact::Level()</c> (artifact.cpp:165-283). The Price of Loyalty artifacts use the
    /// current map version (Settings::Get().getCurrentMapInfo().version); the catalog
    /// (<c>populateAdventureArtifacts</c>) only tests against <see cref="ArtTypeResurrection"/>.
    /// </summary>
    public int Level()
    {
        if (IsUltimate)
        {
            return ArtUltimate;
        }

        switch (Id)
        {
            case MEDAL_VALOR:
            case MEDAL_COURAGE:
            case MEDAL_HONOR:
            case MEDAL_DISTINCTION:
            case THUNDER_MACE:
            case ARMORED_GAUNTLETS:
            case DEFENDER_HELM:
            case GIANT_FLAIL:
            case RABBIT_FOOT:
            case GOLDEN_HORSESHOE:
            case GAMBLER_LUCKY_COIN:
            case FOUR_LEAF_CLOVER:
            case ENCHANTED_HOURGLASS:
            case ICE_CLOAK:
            case FIRE_CLOAK:
            case LIGHTNING_HELM:
            case SNAKE_RING:
            case HOLY_PENDANT:
            case PENDANT_FREE_WILL:
            case PENDANT_LIFE:
            case SERENITY_PENDANT:
            case SEEING_EYE_PENDANT:
            case KINETIC_PENDANT:
            case PENDANT_DEATH:
            case GOLDEN_BOW:
            case TELESCOPE:
            case STATESMAN_QUILL:
                return ArtLevelTreasure;

            case CASTER_BRACELET:
            case MAGE_RING:
            case STEALTH_SHIELD:
            case POWER_AXE:
            case MINOR_SCROLL:
            case ENDLESS_PURSE_GOLD:
            case SAILORS_ASTROLABE_MOBILITY:
            case EVIL_EYE:
            case GOLD_WATCH:
            case SKULLCAP:
            case EVERCOLD_ICICLE:
            case EVERHOT_LAVA_ROCK:
            case LIGHTNING_ROD:
            case ANKH:
            case BOOK_ELEMENTS:
            case ELEMENTAL_RING:
            case POWER_RING:
            case AMMO_CART:
            case ENDLESS_CORD_WOOD:
            case ENDLESS_CART_ORE:
            case SPIKED_HELM:
            case WHITE_PEARL:
                return ArtLevelMinor;

            case ARCANE_NECKLACE:
            case WITCHES_BROACH:
            case BALLISTA:
            case DRAGON_SWORD:
            case DIVINE_BREASTPLATE:
            case MAJOR_SCROLL:
            case SUPERIOR_SCROLL:
            case FOREMOST_SCROLL:
            case ENDLESS_SACK_GOLD:
            case ENDLESS_BAG_GOLD:
            case NOMAD_BOOTS_MOBILITY:
            case TRAVELER_BOOTS_MOBILITY:
            case TRUE_COMPASS_MOBILITY:
            case WAND_NEGATION:
            case WIZARD_HAT:
            case ENDLESS_POUCH_SULFUR:
            case ENDLESS_VIAL_MERCURY:
            case ENDLESS_POUCH_GEMS:
            case ENDLESS_POUCH_CRYSTAL:
            case SPIKED_SHIELD:
            case BLACK_PEARL:
                return ArtLevelMajor;

            // no random
            case MAGIC_BOOK:
            case FIZBIN_MISFORTUNE:
            case TAX_LIEN:
            case HIDEOUS_MASK:
                return ArtNoRandom;

            // Price of Loyalty
            case SPELL_SCROLL:
            case ARM_MARTYR:
            case BREASTPLATE_ANDURAN:
            case BROACH_SHIELDING:
            case BATTLE_GARB:
            case CRYSTAL_BALL:
            case HELMET_ANDURAN:
            case HOLY_HAMMER:
            case LEGENDARY_SCEPTER:
            case MASTHEAD:
            case SPHERE_NEGATION:
            case STAFF_WIZARDRY:
            case SWORD_BREAKER:
            case SWORD_ANDURAN:
            case SPADE_NECROMANCY:
            case HEART_FIRE:
            case HEART_ICE:
                {
                    GameVersion version = Settings.Get().GetCurrentMapInfo().Version;
                    return version == GameVersion.PRICE_OF_LOYALTY || version == GameVersion.RESURRECTION ? ArtLoyalty | LoyaltyLevel() : ArtLoyalty;
                }

            case SCROLL_OF_THE_DEPTHS:
                return ArtTypeResurrection;

            default:
                return ArtNone;
        }
    }
}

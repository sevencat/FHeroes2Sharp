namespace FHeroes2.Game;

/// <summary>
/// <c>Spell</c> (fheroes2 <c>src/fheroes2/spell/spell.h:38-125</c>, <c>spell.cpp:284-370, 536-575</c>):
/// the spell ids and the level / random spell helpers needed by <c>setInitialObjectInfo</c>.
/// The full spell system (spellbook, casting, descriptions) is ported in M5.
/// </summary>
public static class Spell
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

    /// <summary><c>Spell::isValid()</c> (spell.h:126-129).</summary>
    public static bool IsValid(int id) => id != NONE && id < SPELL_COUNT;
}

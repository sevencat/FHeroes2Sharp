using FHeroes2.Core;
using FHeroes2.Core.Random;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Battle::RESULT_*</c> (fheroes2 <c>src/fheroes2/battle/battle.h:34-41</c>): the battle result
/// flags passed to <c>Heroes::Dismiss</c> / <c>Battle::Loader</c>.
/// </summary>
public static class BattleConst
{
    public const int RESULT_LOSS = 0x01;
    public const int RESULT_RETREAT = 0x02;
    public const int RESULT_SURRENDER = 0x04;
    public const int RESULT_WINS = 0x80;
}

/// <summary>
/// The hero model parts needed by the campaign flow (<c>game_campaign.cpp</c>) and by the
/// Battle-Only setup (<c>battle_only.cpp</c>): primary skills, experience, artifact pickup,
/// secondary skills, recruiting, dismissal and the hero state copy. The full hero model
/// (items, movement calculation, level up choices, AI roles, portraits) belongs to M5.1
/// (fheroes2sharp-3443e9.6.1).
/// </summary>
public sealed partial class Heroes
{
    /// <summary><c>Heroes( heroId, race, additionalExperience )</c> (heroes.h:288-292): <c>Heroes( heroId, race )</c> plus starting experience.</summary>
    public Heroes(int heroId, int race, uint additionalExperience)
        : this(heroId, race)
    {
        _experience += additionalExperience;
    }

    // Skill::Primary (heroes.h: skill.h:162-167). The fields mirror Skill::Primary::attack /
    // defense / power / knowledge (heroes.h:660-663); _knowledge lives in Heroes.cs.
    private int _attack;
    private int _defense;
    private int _power;
    private int _portrait;
    private uint _experience;

    /// <summary><c>Heroes::GetAttack()</c> (heroes.cpp:902-911) without the artifact / castle modifiers of M5.1.</summary>
    public int GetAttack() => Math.Clamp(_attack, 0, 255);

    /// <summary><c>Heroes::GetDefense()</c> (heroes.cpp:913-922) without the artifact / castle modifiers of M5.1.</summary>
    public int GetDefense() => Math.Clamp(_defense, 0, 255);

    /// <summary><c>Heroes::GetPower()</c> (heroes.cpp:924-933) without the artifact / castle modifiers of M5.1.</summary>
    public int GetPower() => Math.Clamp(_power, 1, 255);

    /// <summary><c>Heroes::GetKnowledge()</c> (heroes.cpp:935-944) without the artifact / castle modifiers of M5.1.</summary>
    public int GetKnowledge() => Math.Clamp(_knowledge, 0, 255);

    /// <summary><c>Heroes::IncreasePrimarySkill( const int skill )</c> (heroes.cpp:946-966).</summary>
    public void IncreasePrimarySkill(int skill)
    {
        switch (skill)
        {
            case Skill.Primary.ATTACK:
                ++_attack;
                break;
            case Skill.Primary.DEFENSE:
                ++_defense;
                break;
            case Skill.Primary.POWER:
                ++_power;
                break;
            case Skill.Primary.KNOWLEDGE:
                ++_knowledge;
                break;
            default:
                break;
        }
    }

    /// <summary><c>Heroes::getPortraitId</c> (heroes.h:361-364).</summary>
    public int GetPortraitId() => _portrait;

    /// <summary><c>Heroes::GetExperience()</c> (heroes.h:643-646).</summary>
    public uint GetExperience() => _experience;

    void SetExperience(uint experience) => _experience = experience;

    /// <summary><c>Heroes::GetLevel()</c> (heroes.h:400-403).</summary>
    public int GetLevel() => GetLevelFromExperience(_experience);

    /// <summary><c>Heroes::GetLevelFromExperience( experience )</c> (heroes.cpp:1491-1500).</summary>
    public static int GetLevelFromExperience(uint experience)
    {
        for (int lvl = 1; lvl < 255; ++lvl)
        {
            if (experience < GetExperienceFromLevel(lvl))
            {
                return lvl;
            }
        }

        return 0;
    }

    /// <summary>
    /// <c>Heroes::GetExperienceFromLevel( level )</c> (heroes.cpp:1511-1648): the hard-coded
    /// table up to level 39 and the +20% formula above it.
    /// </summary>
    public static uint GetExperienceFromLevel(int level)
    {
        switch (level)
        {
            case 0: return 0;
            case 1: return 1000;
            case 2: return 2000;
            case 3: return 3200;
            case 4: return 4500;
            case 5: return 6000;
            case 6: return 7700;
            case 7: return 9000;
            case 8: return 11000;
            case 9: return 13200;
            case 10: return 15500;
            case 11: return 18500;
            case 12: return 22100;
            case 13: return 26400;
            case 14: return 31600;
            case 15: return 37800;
            case 16: return 45300;
            case 17: return 54200;
            case 18: return 65000;
            case 19: return 78000;
            case 20: return 93600;
            case 21: return 112300;
            case 22: return 134700;
            case 23: return 161600;
            case 24: return 193900;
            case 25: return 232700;
            case 26: return 279300;
            case 27: return 335200;
            case 28: return 402300;
            case 29: return 482800;
            case 30: return 579400;
            case 31: return 695300;
            case 32: return 834400;
            case 33: return 1001300;
            case 34: return 1201600;
            case 35: return 1442000;
            case 36: return 1730500;
            case 37: return 2076700;
            case 38: return 2492100;
            case 39: return 2990600;
            default:
                break;
        }

        // heroes.cpp:1644-1647: GetExperienceFromLevel( level - 1 ) + round( ( l1 - l2 ) * 1.2 / 100 ) * 100.
        uint l1 = GetExperienceFromLevel(level - 1);
        uint l2 = GetExperienceFromLevel(level - 2);
        return l1 + (uint)(Math.Round((l1 - l2) * 1.2 / 100, MidpointRounding.AwayFromZero) * 100);
    }

    /// <summary>
    /// <c>Heroes::_getStartingXp()</c> (heroes.cpp:2008-2011): <c>Rand::Get( 40, 90 )</c>.
    /// </summary>
    private static uint GetStartingXp() => Rand.Get(40u, 90u);

    /// <summary>
    /// <c>Heroes::IncreaseExperience( amount, autoselect )</c> (heroes.cpp:1481-1509): the
    /// experience is always added; the level-up picks (<c>_levelUp</c>, the primary / secondary
    /// skill selection dialog) belong to M5.1 and are recorded as TODO here.
    /// </summary>
    public void IncreaseExperience(uint amount, bool autoselect = false)
    {
        // heroes.cpp:1483-1501: the reference steps through every intermediate level so that each
        // level-up is resolved at its own experience threshold. Without the level-up logic the
        // observable experience value is simply the sum.
        _ = autoselect;
        _experience += amount;
    }

    /// <summary>
    /// <c>Heroes::PickupArtifact( const Artifact &amp; art )</c> (heroes.cpp:1404-1479): pushes the
    /// artifact into the bag, assembles artifact sets and returns false when the bag is full.
    /// The artifact-set dialog, the scouting area reveal and the AI artifact sorting belong to
    /// M5.1.
    /// </summary>
    public bool PickupArtifact(Artifact art)
    {
        if (!art.IsValid)
        {
            return false;
        }

        if (!_bagArtifacts.PushArtifact(art))
        {
            // heroes.cpp:1413-1435: the "bag is full" standard text messages are shown here.
            return false;
        }

        // heroes.cpp:1439-1443: assemble artifact sets and notify the player.
        List<int> assembledArtifacts = _bagArtifacts.AssembleArtifactSetIfPossible();
        _ = assembledArtifacts;

        // heroes.cpp:1446-1449: jail heroes do not scout.
        if (Modes(JAIL))
        {
            return true;
        }

        // heroes.cpp:1451-1479: the AREA_REVEAL_DISTANCE artifact bonus scouting and the AI
        // artifact sorting belong to M5.1.
        return true;
    }

    /// <summary>
    /// <c>Heroes::LearnSkill( const Skill::Secondary &amp; )</c> (heroes.cpp:1741-1746) and
    /// <c>Skill::SecSkills::AddSkill</c> (skill.cpp:719-735): an existing skill updates its level.
    /// </summary>
    public void LearnSkill(int skill, int level)
    {
        if (skill <= Skill.Secondary.UNKNOWN || skill > Skill.Secondary.ESTATES || level <= Skill.Level.NONE || level > Skill.Level.EXPERT)
        {
            return;
        }

        uint value = GameStatic.GetSecondarySkillValue(skill, level);
        SetSecondarySkill(skill, level, value);
    }

    /// <summary>
    /// <c>Heroes::Recruit( const PlayerColor col, const Point &amp; pt )</c> (heroes.cpp:1104-1149):
    /// the state changes needed by the Battle-Only flow. The tile update, the scouting reveal,
    /// the kingdom recruits refresh and the alpha value belong to the adventure map / M5.1.
    /// </summary>
    public bool Recruit(PlayerColor col, Core.Geometry.Point pt)
    {
        if (GetColor() != PlayerColor.NONE)
        {
            return false;
        }

        Kingdom kingdom = World.Get().GetKingdom(col);

        if (!kingdom.AllowRecruitHero(false))
        {
            return false;
        }

        ResetModes(RECRUIT);
        ResetModes(JAIL);

        SetColor(col);

        // heroes.cpp:1121: setAlphaValue( 255 ) is a sprite state of M5.1.
        SetCenter(pt);

        if (!Modes(SAVEMP))
        {
            SetMovePoints(GetMaxMovePoints(false));
        }

        if (!_army.IsValid())
        {
            _army.Reset(false);
        }

        // heroes.cpp:1137-1139: world.getTile( pt ).setHero( this ) is handled by the map tile
        // ownership in M5.1.

        kingdom.AddHero(this);

        // heroes.cpp:1143-1148: kingdom.GetRecruits() and Scout() belong to M5.1.
        return true;
    }

    /// <summary>
    /// <c>Heroes::Dismiss( const int reason )</c> (heroes.cpp:1958-2004): removal from the
    /// kingdom and reset of the hero state. The tile / path / alpha reset belongs to the
    /// adventure map (M5.1).
    /// </summary>
    public void Dismiss(int reason)
    {
        if (IsAvailableForHire())
        {
            return;
        }

        // heroes.cpp:1964-1971: reset the army for non-surrender dismissals.
        if ((reason & BattleConst.RESULT_SURRENDER) == 0)
        {
            _army.Reset(true);
        }
        else if (!_army.IsValid())
        {
            _army.Reset(false);
        }

        PlayerColor heroColor = GetColor();
        Kingdom kingdom = GetKingdom();

        if (heroColor != PlayerColor.NONE)
        {
            kingdom.RemoveHero(this);
        }

        SetColor(PlayerColor.NONE);

        // heroes.cpp:1983-1991: world.getTile( GetIndex() ).setHero( nullptr ), SetIndex( -1 ).
        SetIndex(-1);

        // modes = 0 (heroes.cpp:1993).
        _modes = 0;

        // heroes.cpp:1995-2000: _path.Hide(), _path.Reset(), SetMove( false ) belong to the
        // pathfinding / adventure map.

        SetModes(ACTION);

        // heroes.cpp:2004-2010: SAVEMP for retreat / surrender; appendSurrenderedHero belongs
        // to the kingdom recruits of M5.1.
        if ((BattleConst.RESULT_RETREAT | BattleConst.RESULT_SURRENDER & reason) != 0)
        {
            SetModes(SAVEMP);
        }
    }

    /// <summary><c>Heroes::isAvailableForHire</c> (heroes.cpp:1951-1954).</summary>
    public bool IsAvailableForHire() => IsValid() && GetColor() == PlayerColor.NONE && !Modes(JAIL);

    /// <summary>
    /// <c>Battle::Only::copyHero( const Heroes &amp; in, Heroes &amp; out )</c> (battle_only.cpp:770-786):
    /// copies the primary skills, ids, secondary skills, army, bag artifacts and spell book and
    /// refills the spell points to the maximum.
    /// </summary>
    internal void CopyStateFrom(Heroes input)
    {
        _attack = input._attack;
        _defense = input._defense;
        _knowledge = input._knowledge;
        _power = input._power;
        _id = input._id;
        _portrait = input._portrait;
        _race = input._race;

        for (int i = 0; i < _secondarySkillLevels.Length; ++i)
        {
            _secondarySkillLevels[i] = input._secondarySkillLevels[i];
            _secondarySkillValues[i] = input._secondarySkillValues[i];
        }

        _army.Assign(input._army);

        _bagArtifacts.CopyFrom(input._bagArtifacts);
        CopySpellBookFrom(input);

        SetSpellPoints(GetMaxSpellPoints());
    }
}

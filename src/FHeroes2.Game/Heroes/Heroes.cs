using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>HeroBase</c> (fheroes2 <c>src/fheroes2/heroes/heroes_base.h:66-180</c>,
/// <c>heroes_base.cpp</c>): the common state of a hero and a captain. Only the parts needed by
/// the AI pathfinder (<c>AIWorldPathfinder::reEvaluateIfNeeded( const Heroes &amp; )</c> and
/// <c>CanCastSpell</c> for the Town Gate / Town Portal spells) are ported here; the full hero
/// model (primary / secondary skills, artifacts, spell book UI, battle captain) belongs to M5.1
/// (fheroes2sharp-3443e9.6.1).
/// </summary>
public abstract class HeroBase : MapPosition
{
    protected readonly Army _army = new();
    private readonly HashSet<int> _spellBook = [];
    protected readonly BagArtifacts _bagArtifacts = new();
    private bool _hasSpellBook;
    private uint _spellPoints;
    private uint _movePoints;

    /// <summary><c>HeroBase::GetArmy</c> (heroes_base.h:86-87).</summary>
    public Army GetArmy() => _army;

    /// <summary><c>HeroBase::GetSpellPoints</c> (heroes_base.h:113-116).</summary>
    public uint GetSpellPoints() => _spellPoints;

    /// <summary><c>HeroBase::SetSpellPoints</c> (heroes_base.h:127-130).</summary>
    public void SetSpellPoints(uint points) => _spellPoints = points;

    /// <summary><c>Heroes::GetMovePoints</c> (heroes.h:441-444).</summary>
    public uint GetMovePoints() => _movePoints;

    /// <summary><c>Heroes::SetMovePoints</c> / <c>ResetMovePoints</c> (heroes.h:446-454) - the M4.4d setter.</summary>
    public void SetMovePoints(uint points) => _movePoints = points;

    /// <summary>
    /// <c>HeroBase::HaveSpellBook</c> (heroes_base.h:149-152):
    /// <c>hasArtifact( Artifact::MAGIC_BOOK )</c>. Until the artifact bag (M5.1) is ported the
    /// flag is set directly by the hero loader / tests.
    /// </summary>
    public bool HaveSpellBook() => _hasSpellBook || _bagArtifacts.IsPresentArtifact(new Artifact(Artifact.MAGIC_BOOK));

    public void SetSpellBook(bool hasSpellBook) => _hasSpellBook = hasSpellBook;

    /// <summary><c>HeroBase::GetBagArtifacts</c> (heroes_base.h:163-171).</summary>
    public BagArtifacts GetBagArtifacts() => _bagArtifacts;

    /// <summary><c>HeroBase::AppendSpellToBook( const Spell &amp;, withoutWisdom = false )</c> (heroes_base.cpp:192-197).</summary>
    public void AppendSpellToBook(int spellId, bool withoutWisdom = false)
    {
        if (withoutWisdom || CanLearnSpell(spellId))
        {
            _spellBook.Add(spellId);
        }
    }

    /// <summary><c>HeroBase::CanLearnSpell( const Spell &amp; )</c> (heroes_base.cpp:636-642).</summary>
    public bool CanLearnSpell(int spellId)
    {
        int wisdom = GetLevelSkill(SecondarySkill.WISDOM);
        int level = Spell.Level(spellId);
        return (4 < level && Skill.Level.EXPERT == wisdom)
            || (4 == level && Skill.Level.ADVANCED <= wisdom)
            || (3 == level && Skill.Level.BASIC <= wisdom)
            || 3 > level;
    }

    /// <summary>Copies the spell book entries, the <c>_spellBook</c> part of <c>Battle::Only::copyHero</c> (battle_only.cpp:741-756).</summary>
    internal void CopySpellBookFrom(HeroBase source)
    {
        _spellBook.Clear();
        _spellBook.UnionWith(source._spellBook);
        _hasSpellBook = source._hasSpellBook;
    }

    /// <summary>
    /// <c>HeroBase::HaveSpell( const Spell &amp;, skipBag = false )</c> (heroes_base.cpp:187-190):
    /// <c>HaveSpellBook() &amp;&amp; ( _spellBook.isPresentSpell( spell ) || ( !skipBag &amp;&amp; _bagArtifacts.ContainSpell( spell.GetID() ) ) )</c>.
    /// The spell scroll artifacts belong to M5.1.
    /// </summary>
    public bool HaveSpell(int spellId) => HaveSpellBook() && _spellBook.Contains(spellId);

    public void AddSpell(int spellId) => _spellBook.Add(spellId);

    /// <summary><c>HeroBase::HaveSpellPoints( const Spell &amp; )</c> (heroes_base.cpp:151-154).</summary>
    public bool HaveSpellPoints(int spellId) => _spellPoints >= Spell.SpellPoints(spellId, this);

    /// <summary><c>HeroBase::haveMovePoints( const Spell &amp; )</c> (heroes_base.cpp:156-159).</summary>
    public bool HaveMovePoints(int spellId) => _movePoints >= Spell.MinMovePoints(spellId);

    public abstract PlayerColor GetColor();

    public abstract int GetLevelSkill(int skill);

    public abstract uint GetSecondarySkillValue(int skill);

    public abstract uint GetMaxSpellPoints();

    public abstract Kingdom GetKingdom();

    public abstract bool IsShipMaster();

    public abstract bool MayCastAdventureSpells();

    public abstract bool IsFriends(PlayerColor color);

    /// <summary><c>Control::isControlAI</c> (players.h:105-108).</summary>
    public bool IsControlAI() => (PlayerControl.AI & Players.GetPlayerControl(GetColor())) != 0;

    /// <summary>
    /// <c>HeroBase::CanCastSpell( const Spell &amp;, std::string * res = nullptr )</c>
    /// (heroes_base.cpp:379-596). The generic checks are ported; for the Town Gate / Town Portal
    /// spells used by <c>AIWorldPathfinder::reEvaluateIfNeeded( const Heroes &amp; )</c> the
    /// castle conditions are ported as well. The remaining adventure spell checks (SUMMONBOAT
    /// boat positions, IDENTIFYHERO, VISIONS, HAUNT / SET*GUARDIAN) belong to M5.1.
    /// </summary>
    public bool CanCastSpell(int spellId)
    {
        if (!HaveSpellBook())
        {
            return false;
        }

        if (!HaveSpellPoints(spellId))
        {
            return false;
        }

        if (!HaveSpell(spellId))
        {
            return false;
        }

        if (Spell.IsAdventure(spellId))
        {
            if (!MayCastAdventureSpells())
            {
                return false;
            }

            if ((spellId == Spell.SUMMONBOAT || spellId == Spell.TOWNGATE || spellId == Spell.TOWNPORTAL) && IsShipMaster())
            {
                return false;
            }

            if (!HaveMovePoints(spellId))
            {
                return false;
            }

            // heroes_base.cpp:448-590: the remaining spell specific checks are part of M5.1.
            if (spellId == Spell.TOWNGATE)
            {
                if (this is not Heroes hero)
                {
                    return false;
                }

                Castle? castle = SpellInfo.GetNearestCastleTownGate(hero);
                if (castle is null)
                {
                    return false;
                }

                if (castle.GetIndex() == GetIndex())
                {
                    return false;
                }

                if (castle.HasHero())
                {
                    return false;
                }
            }

            if (spellId == Spell.TOWNPORTAL)
            {
                bool hasFreeCastle = false;
                foreach (Castle castle in GetKingdom().GetCastles())
                {
                    if (!castle.HasHero())
                    {
                        hasFreeCastle = true;
                        break;
                    }
                }

                if (!hasFreeCastle)
                {
                    return false;
                }
            }
        }

        return true;
    }
}

/// <summary>
/// <c>Heroes</c> (fheroes2 <c>src/fheroes2/heroes/heroes.h:74-820</c>, <c>heroes.cpp</c>): the
/// minimal hero state needed by <c>AIWorldPathfinder</c> (position, colour, movement points,
/// secondary skill levels, spell book / spell points, army, patrol mode, dimension door uses).
/// The full hero model (primary skills, experience, artifacts, movement point calculation,
/// scout fog reveal, path, AI role) belongs to M5.1 (fheroes2sharp-3443e9.6.1).
/// </summary>
public sealed partial class Heroes : HeroBase
{
    /// <summary><c>Heroes::UNKNOWN</c> (heroes.h:90).</summary>
    public const int UNKNOWN = 0;

    // heroes.h:91-178: the hero ids (the enum order is fixed, it is stored in save files).
    public const int LORDKILBURN = 1;
    public const int SIRGALLANTH = 2;
    public const int ECTOR = 3;
    public const int GVENNETH = 4;
    public const int TYRO = 5;
    public const int AMBROSE = 6;
    public const int RUBY = 7;
    public const int MAXIMUS = 8;
    public const int DIMITRY = 9;
    public const int THUNDAX = 10;
    public const int FINEOUS = 11;
    public const int JOJOSH = 12;
    public const int CRAGHACK = 13;
    public const int JEZEBEL = 14;
    public const int JACLYN = 15;
    public const int ERGON = 16;
    public const int TSABU = 17;
    public const int ATLAS = 18;
    public const int ASTRA = 19;
    public const int NATASHA = 20;
    public const int TROYAN = 21;
    public const int VATAWNA = 22;
    public const int REBECCA = 23;
    public const int GEM = 24;
    public const int ARIEL = 25;
    public const int CARLAWN = 26;
    public const int LUNA = 27;
    public const int ARIE = 28;
    public const int ALAMAR = 29;
    public const int VESPER = 30;
    public const int CRODO = 31;
    public const int BAROK = 32;
    public const int KASTORE = 33;
    public const int AGAR = 34;
    public const int FALAGAR = 35;
    public const int WRATHMONT = 36;
    public const int MYRA = 37;
    public const int FLINT = 38;
    public const int DAWN = 39;
    public const int HALON = 40;
    public const int MYRINI = 41;
    public const int WILFREY = 42;
    public const int SARAKIN = 43;
    public const int KALINDRA = 44;
    public const int MANDIGAL = 45;
    public const int ZOM = 46;
    public const int DARLANA = 47;
    public const int ZAM = 48;
    public const int RANLOO = 49;
    public const int CHARITY = 50;
    public const int RIALDO = 51;
    public const int ROXANA = 52;
    public const int SANDRO = 53;
    public const int CELIA = 54;
    public const int ROLAND = 55;
    public const int CORLAGON = 56;
    public const int ELIZA = 57;
    public const int ARCHIBALD = 58;
    public const int HALTON = 59;
    public const int BRAX = 60;
    public const int SOLMYR = 61;
    public const int DAINWIN = 62;
    public const int MOG = 63;
    public const int UNCLEIVAN = 64;
    public const int JOSEPH = 65;
    public const int GALLAVANT = 66;
    public const int ELDERIAN = 67;
    public const int CEALLACH = 68;
    public const int DRAKONIA = 69;
    public const int MARTINE = 70;
    public const int JARKONAS = 71;
    public const int DEBUG_HERO = 72;

    /// <summary><c>Heroes::HEROES_COUNT</c> (heroes.h:185).</summary>
    public const int HEROES_COUNT = 73;

    // Heroes::* mode bits (heroes.h:190-225 BitModes).
    public const uint SHIPMASTER = 0x00000001;
    public const uint SPELLCASTED = 0x00000004;
    public const uint ENABLEMOVE = 0x00000008;
    public const uint RECRUIT = 0x00000040;
    public const uint JAIL = 0x00000080;
    public const uint ACTION = 0x00000100;
    public const uint SAVEMP = 0x00000200;
    public const uint SLEEPER = 0x00000400;
    public const uint CUSTOM = 0x00001000;
    public const uint NOTDISMISS = 0x00002000;
    public const uint VISIONS = 0x00004000;
    public const uint PATROL = 0x00008000;

    private int _id;
    private int _race;
    private PlayerColor _color = PlayerColor.NONE;
    private uint _modes;
    private Mp2ObjectType _objectTypeUnderHero = Mp2ObjectType.None;
    private readonly int[] _secondarySkillLevels = new int[SecondarySkill.ESTATES + 1];
    private readonly uint[] _secondarySkillValues = new uint[SecondarySkill.ESTATES + 1];
    private uint _maxMovePointsOnLand;
    private uint _maxMovePointsOnWater;
    private Point _patrolCenter = new(-1, -1);
    private uint _patrolDistance;
    private uint _dimensionDoorsUsed;
    private bool _isFullBagArtifacts;
    private int _knowledge;
    private string _name;

    public Heroes(int id, int race)
    {
        _id = id;
        _race = race;
        _portrait = id;
        _experience = GetStartingXp();
        _name = GetDefaultName(id);

        // heroes.cpp:254-274: the starting secondary skills (Skill::SecSkills(race)) and the
        // default army (Army::Reset(true)) depend on the faction table and the hero commander,
        // which arrive with M5.1.
    }

    /// <summary><c>Heroes::getDefaultName( const int heroId )</c> (heroes.cpp:236-241): <c>_( defaultHeroNames[heroId] )</c>.</summary>
    public static string GetDefaultName(int heroId, Assets.Localization.GameText? text = null)
    {
        text ??= Settings.Get().Text;
        if (heroId < UNKNOWN || heroId >= HEROES_COUNT)
        {
            return string.Empty;
        }

        return text.GetText(HeroNames.DefaultNames[heroId]);
    }

    /// <summary><c>Heroes::GetName()</c> (heroes.cpp:837-840): the hero name (default or custom).</summary>
    public string GetName() => _name;

    public void SetName(string name) => _name = name;

    /// <summary><c>Heroes::GetID</c> (heroes.h:330-333).</summary>
    public int GetID() => _id;

    /// <summary><c>Heroes::GetRace</c> (heroes.h:324).</summary>
    public int GetRace() => _race;

    /// <summary><c>Heroes::isValidId</c> (heroes.h:723-726): <c>heroId &gt; UNKNOWN &amp;&amp; heroId &lt; HEROES_COUNT</c>.</summary>
    public static bool IsValidId(int heroId) => heroId > UNKNOWN && heroId < HEROES_COUNT;

    /// <summary><c>Heroes::isValid</c> (heroes.cpp:1943-1946).</summary>
    public bool IsValid() => IsValidId(_id);

    /// <summary><c>Heroes::GetColor</c> (heroes.h:326).</summary>
    public override PlayerColor GetColor() => _color;

    /// <summary><c>ColorBase::SetColor</c> (color.h:158-161).</summary>
    public void SetColor(PlayerColor color) => _color = color;

    /// <summary>
    /// <c>Heroes::GetLevelSkill( skill )</c> (heroes.cpp:1880-1893): the skill level (0..3).
    /// The secondary skill table (<c>Skill::SecSkills</c>) is ported in M5.1; until then the
    /// levels / values are stored directly by <see cref="SetSecondarySkill"/>.
    /// </summary>
    public override int GetLevelSkill(int skill) => _secondarySkillLevels[skill];

    /// <summary><c>Heroes::GetSecondarySkillValue( skill )</c> (heroes.cpp:1895-1905).</summary>
    public override uint GetSecondarySkillValue(int skill) => _secondarySkillValues[skill];

    public void SetSecondarySkill(int skill, int level, uint value)
    {
        _secondarySkillLevels[skill] = level;
        _secondarySkillValues[skill] = value;
    }

    /// <summary><c>Heroes::GetMaxSpellPoints</c> (heroes.cpp:966-969): <c>10 * GetKnowledge()</c>.</summary>
    public override uint GetMaxSpellPoints() => 10u * (uint)GetKnowledge();

    public void SetKnowledge(int knowledge) => _knowledge = knowledge;

    /// <summary><c>ColorBase::GetKingdom</c> (color.cpp): <c>world.GetKingdom( _color )</c>.</summary>
    public override Kingdom GetKingdom() => World.Get().GetKingdom(GetColor());

    /// <summary>
    /// <c>Heroes::GetMaxMovePoints( const bool onWater )</c> (heroes.cpp:971-1030). The movement
    /// point calculation (slowest troop speed, Logistics / Navigation skill, artifact bonuses,
    /// lighthouses, Stables) belongs to M5.1; the pathfinder only compares the value.
    /// </summary>
    public uint GetMaxMovePoints(bool onWater) => onWater ? _maxMovePointsOnWater : _maxMovePointsOnLand;

    public void SetMaxMovePoints(uint onLand, uint onWater)
    {
        _maxMovePointsOnLand = onLand;
        _maxMovePointsOnWater = onWater;
    }

    /// <summary><c>Heroes::GetPatrolCenter</c> (heroes.h:415-418).</summary>
    public Point GetPatrolCenter() => _patrolCenter;

    /// <summary><c>Heroes::SetPatrolCenter</c> (heroes.h:420-423).</summary>
    public void SetPatrolCenter(Point pos) => _patrolCenter = pos;

    /// <summary><c>Heroes::GetPatrolDistance</c> (heroes.h:425-428).</summary>
    public uint GetPatrolDistance() => _patrolDistance;

    public void SetPatrolDistance(uint distance) => _patrolDistance = distance;

    /// <summary><c>Heroes::getDimensionDoorUses</c> (heroes.h:694-697).</summary>
    public uint GetDimensionDoorUses() => _dimensionDoorsUsed;

    /// <summary><c>Heroes::setDimensionDoorUsage</c> (heroes.h:689-692).</summary>
    public void SetDimensionDoorUses(uint uses) => _dimensionDoorsUsed = uses;

    /// <summary><c>Heroes::IsFullBagArtifacts</c> (heroes.h:482-485): <c>_bagArtifacts.isFull()</c> (M5.1).</summary>
    public bool IsFullBagArtifacts() => _isFullBagArtifacts;

    public void SetFullBagArtifacts(bool isFull) => _isFullBagArtifacts = isFull;

    /// <summary><c>BitModes::Modes</c> (bitmodes.h:49-52).</summary>
    public bool Modes(uint modes) => (_modes & modes) != 0;

    /// <summary><c>BitModes::SetModes</c> (bitmodes.h:38-41).</summary>
    public void SetModes(uint modes) => _modes |= modes;

    /// <summary><c>BitModes::ResetModes</c> (bitmodes.h:43-46).</summary>
    public void ResetModes(uint modes) => _modes &= ~modes;

    /// <summary><c>Heroes::getObjectTypeUnderHero</c> (heroes.h:404-407).</summary>
    public Mp2ObjectType GetObjectTypeUnderHero() => _objectTypeUnderHero;

    /// <summary><c>Heroes::setObjectTypeUnderHero</c> (heroes.h:409-412).</summary>
    public void SetObjectTypeUnderHero(Mp2ObjectType objectType) =>
        _objectTypeUnderHero = objectType != Mp2ObjectType.Hero ? objectType : Mp2ObjectType.None;

    /// <summary><c>Heroes::isShipMaster</c> (heroes.h:631-634).</summary>
    public override bool IsShipMaster() => Modes(SHIPMASTER);

    /// <summary><c>Heroes::MayCastAdventureSpells</c> (heroes.cpp:1938-1941).</summary>
    public override bool MayCastAdventureSpells() => IsValid() && GetColor() != PlayerColor.NONE;

    /// <summary>
    /// <c>Heroes::inCastle</c> (heroes.cpp:1245-1257): the castle at the hero's position when
    /// this hero is the castle guest.
    /// </summary>
    public Castle? InCastle()
    {
        if (GetColor() == PlayerColor.NONE)
        {
            return null;
        }

        Castle? castle = World.Get().GetCastleEntrance(GetCenter());
        return castle is not null && ReferenceEquals(castle.GetHeroObject(), this) ? castle : null;
    }

    /// <summary><c>ColorBase::isFriends</c> (color.cpp:105-108).</summary>
    public override bool IsFriends(PlayerColor color) =>
        (PlayerColors.All & (int)color) != 0 && (GetColor() == color || Players.IsFriends(GetColor(), (int)color));

    /// <summary>
    /// <c>Heroes::GetScoutingDistance</c> (heroes.cpp:1767-1772):
    /// <c>bag artifact AREA_REVEAL_DISTANCE + GameStatic::getFogDiscoveryDistance( HEROES ) + GetSecondarySkillValue( SCOUTING )</c>.
    /// The artifact bonus is zero until the artifact bag (M5.1) is ported.
    /// </summary>
    public int GetScoutingDistance() =>
        (int)GetSecondarySkillValue(SecondarySkill.SCOUTING) + GameStatic.GetFogDiscoveryDistance(GameStatic.FogDiscoveryType.HEROES);
}

/// <summary>
/// <c>AllHeroes</c> (fheroes2 <c>src/fheroes2/heroes/heroes.h:823-876</c>,
/// <c>heroes.cpp:2251-2430</c>): the heroes of the map by id / position. Only the lookup used
/// by <c>World::GetHeroes</c> / <c>Maps::Tile::getHero</c> is ported here; <c>Init</c> (creating
/// all 73 hero objects) is part of M5.1.
/// </summary>
public sealed class AllHeroes : IEnumerable<Heroes>
{
    private readonly Dictionary<int, Heroes> _heroes = [];
    private readonly List<Heroes> _list = [];

    /// <summary><c>getHeroIdRangeForRace</c> (heroes.cpp:122-142): the hero id range of a race.</summary>
    private static (int MinHeroId, int MaxHeroId) GetHeroIdRangeForRace(int race) => race switch
    {
        Race.KNGT => (Heroes.LORDKILBURN, Heroes.DIMITRY),
        Race.BARB => (Heroes.THUNDAX, Heroes.ATLAS),
        Race.SORC => (Heroes.ASTRA, Heroes.LUNA),
        Race.WRLK => (Heroes.ARIE, Heroes.WRATHMONT),
        Race.WZRD => (Heroes.MYRA, Heroes.MANDIGAL),
        Race.NECR => (Heroes.ZOM, Heroes.CELIA),
        _ => (Heroes.LORDKILBURN, Heroes.CELIA),
    };

    private void Add(Heroes hero)
    {
        _list.Add(hero);
        if (Heroes.IsValidId(hero.GetID()))
        {
            _heroes[hero.GetID()] = hero;
        }
    }

    /// <summary>
    /// <c>AllHeroes::Init</c> (heroes.cpp:2251-2306): creates the <c>Heroes::UNKNOWN</c> entry,
    /// the 54 race heroes, the six Succession Wars campaign heroes and the eleven Price of
    /// Loyalty campaign heroes (unknown placeholders when PoL is not the map version).
    /// </summary>
    public void Init()
    {
        Clear();

        Add(new Heroes(Heroes.UNKNOWN, Race.KNGT));

        int[] races = [Race.KNGT, Race.BARB, Race.SORC, Race.WRLK, Race.WZRD, Race.NECR];
        foreach (int race in races)
        {
            (int minHeroId, int maxHeroId) = GetHeroIdRangeForRace(race);
            System.Diagnostics.Debug.Assert(minHeroId <= maxHeroId);

            for (int hid = minHeroId; hid <= maxHeroId; ++hid)
            {
                Add(new Heroes(hid, race));
            }
        }

        // SW campaign (heroes.cpp:2268-2274).
        Add(new Heroes(Heroes.ROLAND, Race.WZRD, 5000));
        Add(new Heroes(Heroes.CORLAGON, Race.KNGT, 5000));
        Add(new Heroes(Heroes.ELIZA, Race.SORC, 5000));
        Add(new Heroes(Heroes.ARCHIBALD, Race.WRLK, 5000));
        Add(new Heroes(Heroes.HALTON, Race.KNGT, 5000));
        Add(new Heroes(Heroes.BRAX, Race.NECR, 5000));

        // PoL (heroes.cpp:2276-2299).
        GameVersion version = Settings.Get().GetCurrentMapInfo().Version;
        if (version == GameVersion.PRICE_OF_LOYALTY || version == GameVersion.RESURRECTION)
        {
            Add(new Heroes(Heroes.SOLMYR, Race.WZRD, 5000));
            Add(new Heroes(Heroes.DAINWIN, Race.WRLK, 5000));
            Add(new Heroes(Heroes.MOG, Race.NECR, 5000));
            Add(new Heroes(Heroes.UNCLEIVAN, Race.BARB, 5000));
            Add(new Heroes(Heroes.JOSEPH, Race.WZRD, 5000));
            Add(new Heroes(Heroes.GALLAVANT, Race.KNGT, 5000));
            Add(new Heroes(Heroes.ELDERIAN, Race.WRLK, 5000));
            Add(new Heroes(Heroes.CEALLACH, Race.KNGT, 5000));
            Add(new Heroes(Heroes.DRAKONIA, Race.WZRD, 5000));
            Add(new Heroes(Heroes.MARTINE, Race.SORC, 5000));
            Add(new Heroes(Heroes.JARKONAS, Race.BARB, 5000));
        }
        else
        {
            for (int i = Heroes.SOLMYR; i <= Heroes.JARKONAS; ++i)
            {
                Add(new Heroes(Heroes.UNKNOWN, Race.KNGT));
            }
        }

        // heroes.cpp:2301-2305: the debug hero only exists in development builds.
        Add(new Heroes(Heroes.UNKNOWN, Race.KNGT));

        System.Diagnostics.Debug.Assert(_list.Count == Heroes.HEROES_COUNT);
    }

    /// <summary><c>AllHeroes::Clear</c> (heroes.h:839-842).</summary>
    public void Clear()
    {
        _heroes.Clear();
        _list.Clear();
    }

    /// <summary>Stores a hero object (the M5.1 replacement of the <c>_heroes[heroId]</c> vector entry).</summary>
    public void Register(Heroes hero)
    {
        if (!_list.Contains(hero))
        {
            _list.Add(hero);
        }

        if (Heroes.IsValidId(hero.GetID()))
        {
            _heroes[hero.GetID()] = hero;
        }
    }

    /// <summary><c>AllHeroes::Get( heroId )</c> (heroes.cpp:2397-2406).</summary>
    public Heroes? Get(int heroId)
    {
        if (!Heroes.IsValidId(heroId))
        {
            return null;
        }

        System.Diagnostics.Debug.Assert(_heroes.ContainsKey(heroId));
        return _heroes.TryGetValue(heroId, out Heroes? hero) ? hero : null;
    }

    /// <summary><c>AllHeroes::Get( center )</c> (heroes.cpp:2408-2420).</summary>
    public Heroes? Get(Point center)
    {
        foreach (Heroes hero in _list)
        {
            if (hero.IsPosition(center))
            {
                return hero;
            }
        }

        return null;
    }

    /// <summary><c>AllHeroes::begin()/end()</c> (heroes.h:833-846): iterates all hero objects including the unknown placeholders.</summary>
    public IEnumerator<Heroes> GetEnumerator() => _list.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
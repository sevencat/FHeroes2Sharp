using FHeroes2.Game.Campaign;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Kingdom</c> (fheroes2 <c>src/fheroes2/kingdom/kingdom.h:60-287</c>,
/// <c>kingdom.cpp:103-903</c>): the state of one player colour. Only the parts needed by the
/// AI pathfinder / <c>AI::isValuableAdventureMapObject</c> are ported here: colour, funds,
/// the castle list, the visited objects and the visited traveller tents. The hero list,
/// recruits, puzzle maps, day / week updates and income come with M5.
/// </summary>
public sealed class Kingdom
{
    // kingdom.h:63-69 BitModes.
    public const int IDENTIFYHERO = 0x0002;
    public const int KINGDOM_OVERVIEW_CASTLE_SELECTION = 0x0008;

    // kingdom.h:71-79 income types.
    public const int INCOME_CAPTURED = 0x01;
    public const int INCOME_CASTLES = 0x02;
    public const int INCOME_ARTIFACTS = 0x04;
    public const int INCOME_HERO_SKILLS = 0x08;
    public const int INCOME_CAMPAIGN_BONUS = 0x10;
    public const int INCOME_ALL = 0xFF;

    private PlayerColor _color = PlayerColor.NONE;
    private Funds _resource;
    private uint _lostTownDays;
    private readonly List<Castle> _castles = [];
    private readonly List<Heroes> _heroes = [];
    private readonly List<(int Index, Mp2ObjectType ObjectType)> _visitObject = [];
    private int _visitedTentsColors;

    /// <summary><c>Kingdom::GetColor</c> (kingdom.h:128-131).</summary>
    public PlayerColor GetColor() => _color;

    /// <summary><c>Kingdom::GetFunds</c> (kingdom.h:135-138).</summary>
    public ref readonly Funds GetFunds() => ref _resource;

    /// <summary><c>Kingdom::GetLostTownDays</c> (kingdom.h:156-159).</summary>
    public uint GetLostTownDays() => _lostTownDays;

    /// <summary><c>Kingdom::GetCastles</c> (kingdom.h:182-194).</summary>
    public IReadOnlyList<Castle> GetCastles() => _castles;

    /// <summary><c>Kingdom::GetControl</c> (kingdom.cpp:141-144).</summary>
    public int GetControl() => Players.GetPlayerControl(_color);

    /// <summary><c>Control::isControlAI</c> (players.h:105-108): <c>( CONTROL_AI &amp; GetControl() ) != 0</c>.</summary>
    public bool IsControlAI() => (PlayerControl.AI & GetControl()) != 0;

    /// <summary><c>Control::isControlHuman</c> (players.h:110-113): <c>( CONTROL_HUMAN &amp; GetControl() ) != 0</c>.</summary>
    public bool IsControlHuman() => (PlayerControl.Human & GetControl()) != 0;

    /// <summary><c>Kingdom::GetRace</c> (kingdom.cpp:146-149).</summary>
    public int GetRace() => Players.GetPlayerRace(GetColor());

    /// <summary><c>Kingdom::isPlay</c> (kingdom.cpp:151-154).</summary>
    public bool IsPlay() => Players.GetPlayerInGame(_color);

    /// <summary><c>Kingdom::isLoss</c> (kingdom.h:98-101): <c>castles.empty() &amp;&amp; heroes.empty()</c>.</summary>
    public bool IsLoss() => _castles.Count == 0 && _heroes.Count == 0;

    /// <summary><c>Kingdom::isLosingGame</c> (kingdom.h:147-150).</summary>
    public bool IsLosingGame() => _castles.Count == 0;

    /// <summary><c>Kingdom::clear</c> (kingdom.cpp:124-139).</summary>
    public void Clear()
    {
        _color = PlayerColor.NONE;
        _visitedTentsColors = 0;
        _lostTownDays = Game.GetLostTownDays() + 1;
        _castles.Clear();
        _heroes.Clear();
        _visitObject.Clear();
        _resource.Reset();
        // recruits.Reset() and puzzle_maps.reset() belong to M5.
    }

    /// <summary><c>Kingdom::Init( const PlayerColor color )</c> (kingdom.cpp:103-122).</summary>
    public void Init(PlayerColor color)
    {
        Clear();

        _color = color;

        if ((PlayerColors.All & (int)_color) == 0)
        {
            return;
        }

        _resource = GetKingdomStartingResources(NewGameFlow.GetDifficulty(Settings.Get()));

        Player? player = Players.GetPlayer(_color);
        System.Diagnostics.Debug.Assert(player is not null);

        // Some human players can have handicap for resources.
        _resource = GetHandicapDependentIncome(_resource, player?.HandicapStatus ?? HandicapStatus.NONE);
    }

    /// <summary><c>getHandicapIncomePercentage</c> (kingdom.cpp:63-78).</summary>
    private static int GetHandicapIncomePercentage(HandicapStatus handicapStatus) => handicapStatus switch
    {
        HandicapStatus.NONE => 100,
        HandicapStatus.MILD => 85,
        HandicapStatus.SEVERE => 70,
        _ => 100,
    };

    /// <summary><c>getHandicapDependentIncome</c> (kingdom.cpp:80-95).</summary>
    private static Funds GetHandicapDependentIncome(Funds original, HandicapStatus handicapStatus)
    {
        int handicapPercentage = GetHandicapIncomePercentage(handicapStatus);

        Funds corrected = original;
        corrected.Wood = Math.Min(corrected.Wood, (corrected.Wood * handicapPercentage + 99) / 100);
        corrected.Mercury = Math.Min(corrected.Mercury, (corrected.Mercury * handicapPercentage + 99) / 100);
        corrected.Ore = Math.Min(corrected.Ore, (corrected.Ore * handicapPercentage + 99) / 100);
        corrected.Sulfur = Math.Min(corrected.Sulfur, (corrected.Sulfur * handicapPercentage + 99) / 100);
        corrected.Crystal = Math.Min(corrected.Crystal, (corrected.Crystal * handicapPercentage + 99) / 100);
        corrected.Gems = Math.Min(corrected.Gems, (corrected.Gems * handicapPercentage + 99) / 100);
        corrected.Gold = Math.Min(corrected.Gold, (corrected.Gold * handicapPercentage + 99) / 100);

        return corrected;
    }

    /// <summary><c>Kingdom::_getKingdomStartingResources</c> (kingdom.cpp:865-903).</summary>
    private Funds GetKingdomStartingResources(int difficulty)
    {
        if (IsControlAI())
        {
            switch (difficulty)
            {
                case (int)DifficultyLevel.EASY:
                case (int)DifficultyLevel.NORMAL:
                    return new Funds { Gold = 7500, Wood = 20, Ore = 5, Mercury = 20, Sulfur = 5, Crystal = 5, Gems = 5 };
                case (int)DifficultyLevel.HARD:
                case (int)DifficultyLevel.EXPERT:
                case (int)DifficultyLevel.IMPOSSIBLE:
                    return new Funds { Gold = 10000, Wood = 30, Ore = 10, Mercury = 30, Sulfur = 10, Crystal = 10, Gems = 10 };
                default:
                    System.Diagnostics.Debug.Assert(false);
                    break;
            }

            return new Funds { Gold = 10000, Wood = 30, Ore = 10, Mercury = 30, Sulfur = 10, Crystal = 10, Gems = 10 };
        }

        switch (difficulty)
        {
            case (int)DifficultyLevel.EASY:
                return new Funds { Gold = 10000, Wood = 30, Ore = 10, Mercury = 30, Sulfur = 10, Crystal = 10, Gems = 10 };
            case (int)DifficultyLevel.NORMAL:
                return new Funds { Gold = 7500, Wood = 20, Ore = 5, Mercury = 20, Sulfur = 5, Crystal = 5, Gems = 5 };
            case (int)DifficultyLevel.HARD:
                return new Funds { Gold = 5000, Wood = 10, Ore = 2, Mercury = 10, Sulfur = 2, Crystal = 2, Gems = 2 };
            case (int)DifficultyLevel.EXPERT:
                return new Funds { Gold = 2500, Wood = 5, Ore = 0, Mercury = 5, Sulfur = 0, Crystal = 0, Gems = 0 };
            case (int)DifficultyLevel.IMPOSSIBLE:
                return new Funds { Gold = 0, Wood = 0, Ore = 0, Mercury = 0, Sulfur = 0, Crystal = 0, Gems = 0 };
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return new Funds { Gold = 7500, Wood = 20, Ore = 5, Mercury = 20, Sulfur = 5, Crystal = 5, Gems = 5 };
    }

    /// <summary><c>Kingdom::AllowPayment</c> (kingdom.cpp:384-390).</summary>
    public bool AllowPayment(Funds funds) =>
        (_resource.Wood >= funds.Wood || funds.Wood == 0) && (_resource.Mercury >= funds.Mercury || funds.Mercury == 0)
        && (_resource.Ore >= funds.Ore || funds.Ore == 0) && (_resource.Sulfur >= funds.Sulfur || funds.Sulfur == 0)
        && (_resource.Crystal >= funds.Crystal || funds.Crystal == 0) && (_resource.Gems >= funds.Gems || funds.Gems == 0)
        && (_resource.Gold >= funds.Gold || funds.Gold == 0);

    /// <summary><c>Kingdom::AddFundsResource</c> (kingdom.cpp:443-447).</summary>
    public void AddFundsResource(Funds funds)
    {
        _resource += funds;
        _resource.Trim();
    }

    /// <summary><c>Kingdom::OddFundsResource</c> (kingdom.cpp:449-453): <c>resource = resource - funds; Trim</c>.</summary>
    public void OddFundsResource(Funds funds)
    {
        _resource.Wood -= funds.Wood;
        _resource.Mercury -= funds.Mercury;
        _resource.Ore -= funds.Ore;
        _resource.Sulfur -= funds.Sulfur;
        _resource.Crystal -= funds.Crystal;
        _resource.Gems -= funds.Gems;
        _resource.Gold -= funds.Gold;
        _resource.Trim();
    }

    /// <summary><c>Kingdom::GetHeroes</c> (kingdom.h:178-181, 187-190).</summary>
    public IReadOnlyList<Heroes> GetHeroes() => _heroes;

    /// <summary><c>Kingdom::hasHeroes</c> (kingdom.h:124-127).</summary>
    public bool HasHeroes() => _heroes.Count > 0;

    /// <summary><c>Kingdom::AddHero( Heroes * hero )</c> (kingdom.cpp:271-282).</summary>
    public void AddHero(Heroes hero)
    {
        if (hero is null)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        if (!_heroes.Contains(hero))
        {
            _heroes.Add(hero);
        }
    }

    /// <summary><c>Kingdom::RemoveHero( const Heroes * hero )</c> (kingdom.cpp:284-313).</summary>
    public void RemoveHero(Heroes hero)
    {
        if (hero is null)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        if (_heroes.Count > 0)
        {
            bool removed = _heroes.Remove(hero);
            System.Diagnostics.Debug.Assert(removed);
        }

        // kingdom.cpp:300-304: Players::Get( GetColor() )->GetFocus().Reset() belongs to the
        // player focus of M5.1.

        if (IsLoss())
        {
            // kingdom.cpp:306-308: LossPostActions() belongs to the game over flow (M9).
        }
    }

    /// <summary>
    /// <c>Kingdom::GetBestHero()</c> (kingdom.cpp:648-651): the hero whose army is the
    /// strongest, null when the kingdom has no heroes.
    /// </summary>
    public Heroes? GetBestHero()
    {
        if (_heroes.Count == 0)
        {
            return null;
        }

        Heroes best = _heroes[0];
        for (int i = 1; i < _heroes.Count; ++i)
        {
            // HeroesStrongestArmy (kingdom.cpp:97-100): h2->GetArmy().isStrongerThan( h1->GetArmy() ).
            if (_heroes[i].GetArmy().IsStrongerThan(best.GetArmy()))
            {
                best = _heroes[i];
            }
        }

        return best;
    }

    /// <summary><c>GameStatic::GetKingdomMaxHeroes()</c> (game_static.cpp:140-143).</summary>
    public const uint MaxHeroes = 8;

    /// <summary><c>Kingdom::GetMaxHeroes()</c> (kingdom.cpp:559-562).</summary>
    public static uint GetMaxHeroes() => MaxHeroes;

    /// <summary><c>Kingdom::canRecruitHeroes()</c> (kingdom.h:106-112).</summary>
    public bool CanRecruitHeroes()
    {
        foreach (Castle castle in _castles)
        {
            if (castle.IsCastle || !castle.IsBuildingDisabled(BuildingType.BUILD_CASTLE))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::AllowRecruitHero( const bool check_payment )</c> (kingdom.cpp:499-502).</summary>
    public bool AllowRecruitHero(bool checkPayment) =>
        _heroes.Count < MaxHeroes
        && (!checkPayment || AllowPayment(PaymentConditions.RecruitHero()));

    /// <summary><c>Kingdom::AddCastle</c> (kingdom.cpp:311-320).</summary>
    public void AddCastle(Castle castle)
    {
        if (castle is not null && !_castles.Contains(castle))
        {
            _castles.Add(castle);
        }

        _lostTownDays = Game.GetLostTownDays() + 1;
    }

    /// <summary><c>Kingdom::RemoveCastle</c> (kingdom.cpp:322-341): the player focus reset and loss actions belong to M5.</summary>
    public void RemoveCastle(Castle castle)
    {
        if (castle is null)
        {
            return;
        }

        if (_castles.Count > 0)
        {
            bool removed = _castles.Remove(castle);
            System.Diagnostics.Debug.Assert(removed);
        }

        _lostTownDays = Game.GetLostTownDays() + 1;
    }

    /// <summary><c>Kingdom::GetCountCastle()</c> (kingdom.cpp:344-347).</summary>
    public uint GetCountCastle()
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (Castle.PredicateIsCastle(castle))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountTown()</c> (kingdom.cpp:349-352).</summary>
    public uint GetCountTown()
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (Castle.PredicateIsTown(castle))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountMarketplace()</c> (kingdom.cpp:354-358).</summary>
    public uint GetCountMarketplace()
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (Castle.PredicateIsBuildBuilding(castle, BuildingType.BUILD_MARKETPLACE))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountNecromancyShrineBuild()</c> (kingdom.cpp:360-363).</summary>
    public uint GetCountNecromancyShrineBuild()
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (castle.IsNecromancyShrineBuild())
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountBuilding( uint32_t build )</c> (kingdom.cpp:365-368).</summary>
    public uint GetCountBuilding(uint build)
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (castle.IsBuild(build))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountThievesGuild()</c> (kingdom.cpp:370-374).</summary>
    public uint GetCountThievesGuild()
    {
        uint count = 0;
        foreach (Castle castle in _castles)
        {
            if (Castle.PredicateIsBuildBuilding(castle, BuildingType.BUILD_THIEVESGUILD))
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>Kingdom::GetCountArtifacts()</c> (kingdom.cpp:376-382).</summary>
    public uint GetCountArtifacts()
    {
        uint result = 0;
        foreach (Heroes hero in _heroes)
        {
            result += hero.GetCountArtifacts();
        }

        return result;
    }

    /// <summary><c>Kingdom::opponentsCanRecruitMoreHeroes()</c> (kingdom.cpp:420-427).</summary>
    public bool OpponentsCanRecruitMoreHeroes()
    {
        foreach (PlayerColor opponentColor in Players.GetInPlayOpponents(GetColor()))
        {
            if (World.Get().GetKingdom(opponentColor).CanRecruitHeroes())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::opponentsHaveHeroes()</c> (kingdom.cpp:429-436).</summary>
    public bool OpponentsHaveHeroes()
    {
        foreach (PlayerColor opponentColor in Players.GetInPlayOpponents(GetColor()))
        {
            if (World.Get().GetKingdom(opponentColor).HasHeroes())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::GetIncome( int type = INCOME_ALL )</c> (kingdom.cpp:564-646).</summary>
    public Funds GetIncome(int type = INCOME_ALL)
    {
        Funds totalIncome = new();

        if ((INCOME_CAPTURED & type) != 0)
        {
            // captured object
            int[] resources = [Resource.WOOD, Resource.ORE, Resource.MERCURY, Resource.SULFUR, Resource.CRYSTAL, Resource.GEMS, Resource.GOLD, Resource.UNKNOWN];

            for (int index = 0; resources[index] != Resource.UNKNOWN; ++index)
            {
                totalIncome += ProfitConditions.FromMine(resources[index]) * World.Get().CountCapturedMines(resources[index], GetColor());
            }
        }

        if ((INCOME_CASTLES & type) != 0)
        {
            // castles
            foreach (Castle castle in _castles)
            {
                // castle or town profit
                totalIncome += ProfitConditions.FromBuilding(castle.IsCastle ? BuildingType.BUILD_CASTLE : BuildingType.BUILD_TENT, 0);

                // statue
                if (castle.IsBuild(BuildingType.BUILD_STATUE))
                {
                    totalIncome += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, 0);
                }

                // dungeon for warlock
                if (castle.IsBuild(BuildingType.BUILD_SPEC) && Race.WRLK == castle.GetRace())
                {
                    totalIncome += ProfitConditions.FromBuilding(BuildingType.BUILD_SPEC, Race.WRLK);
                }
            }
        }

        if ((INCOME_ARTIFACTS & type) != 0)
        {
            foreach (Heroes hero in _heroes)
            {
                BagArtifacts bag = hero.GetBagArtifacts();
                foreach (Artifact artifact in bag)
                {
                    totalIncome += ProfitConditions.FromArtifact(artifact.GetID());
                }
            }
        }

        if ((INCOME_HERO_SKILLS & type) != 0)
        {
            // estates skill bonus
            foreach (Heroes hero in _heroes)
            {
                totalIncome.Gold += (int)hero.GetSecondarySkillValue(SecondarySkill.ESTATES);
            }
        }

        if (IsControlHuman() && ((type & INCOME_CAMPAIGN_BONUS) != 0) && Settings.Get().IsCampaignGameType())
        {
            List<CampaignAwardData> awards = CampaignSaveData.Get().GetObtainedCampaignAwards();
            foreach (CampaignAwardData award in awards)
            {
                if (award.Type != CampaignAwardData.TYPE_RESOURCE_BONUS)
                {
                    continue;
                }

                totalIncome += new Funds(award.SubType, (uint)award.Amount);
            }
        }

        if (IsControlAI())
        {
            Funds incomeBonus = Difficulty.GetResourceIncomeBonusForAI(NewGameFlow.GetDifficulty(Settings.Get()), this);
            if (incomeBonus.GetValidItemsCount() != 0)
            {
                totalIncome += incomeBonus;
            }

            int goldBonus = (int)(totalIncome.Gold * Difficulty.GetGoldIncomeBonusForAI(NewGameFlow.GetDifficulty(Settings.Get())));
            if (goldBonus != 0)
            {
                totalIncome.Gold += goldBonus;
            }
        }

        Player? player = Players.GetPlayer(_color);
        System.Diagnostics.Debug.Assert(player is not null);

        // Some human players can have handicap for resources.
        return GetHandicapDependentIncome(totalIncome, player?.HandicapStatus ?? HandicapStatus.NONE);
    }

    /// <summary><c>Kingdom::GetStrongestMonster()</c> (kingdom.cpp:653-669).</summary>
    public MonsterInstance GetStrongestMonster()
    {
        MonsterInstance monster = new(Monster.Unknown);
        foreach (Heroes hero in _heroes)
        {
            MonsterInstance currentMonster = hero.GetArmy().GetStrongestMonster();
            if (currentMonster.GetMonsterStrength() > monster.GetMonsterStrength())
            {
                monster = currentMonster;
            }
        }

        foreach (Castle castle in _castles)
        {
            MonsterInstance currentMonster = castle.GetArmy().GetStrongestMonster();
            if (currentMonster.GetMonsterStrength() > monster.GetMonsterStrength())
            {
                monster = currentMonster;
            }
        }

        return monster;
    }

    /// <summary><c>Kingdom::GetArmiesStrength()</c> (kingdom.cpp:671-686).</summary>
    public double GetArmiesStrength()
    {
        double res = 0;

        foreach (Heroes hero in _heroes)
        {
            res += hero.GetArmy().GetStrength();
        }

        foreach (Castle castle in _castles)
        {
            res += castle.GetArmy().GetStrength();
        }

        return res;
    }

    /// <summary><c>Kingdom::IsTileVisibleFromCrystalBall( const int32_t dest )</c> (kingdom.cpp:848-863).</summary>
    public bool IsTileVisibleFromCrystalBall(int dest)
    {
        foreach (Heroes hero in _heroes)
        {
            if (hero.GetBagArtifacts().IsArtifactBonusPresent(ArtifactBonusType.VIEW_MONSTER_INFORMATION))
            {
                uint crystalBallDistance = Heroes.GetVisionsDistance();

                if (MapIndex.GetStraightLineDistance(hero.GetIndex(), dest) <= crystalBallDistance)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::isVisited( const Maps::Tile &amp; tile )</c> (kingdom.cpp:392-395).</summary>
    public bool IsVisited(Tile tile) => IsVisited(tile.Index, tile.GetMainObjectType(false));

    /// <summary><c>Kingdom::isVisited( int32_t index, const MP2::MapObjectType objectType )</c> (kingdom.cpp:397-401).</summary>
    public bool IsVisited(int index, Mp2ObjectType objectType)
    {
        foreach ((int entryIndex, Mp2ObjectType entryType) in _visitObject)
        {
            if (entryIndex == index)
            {
                return entryType == objectType;
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::isVisited( const MP2::MapObjectType objectType )</c> (kingdom.cpp:403-406).</summary>
    public bool IsVisited(Mp2ObjectType objectType)
    {
        foreach ((int _, Mp2ObjectType entryType) in _visitObject)
        {
            if (entryType == objectType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>Kingdom::CountVisitedObjects</c> (kingdom.cpp:408-412).</summary>
    public uint CountVisitedObjects(Mp2ObjectType objectType)
    {
        uint result = 0;
        foreach ((int _, Mp2ObjectType entryType) in _visitObject)
        {
            if (entryType == objectType)
            {
                ++result;
            }
        }

        return result;
    }

    /// <summary><c>Kingdom::SetVisited</c> (kingdom.cpp:414-418): <c>visit_object.emplace_front( index, objectType )</c>.</summary>
    public void SetVisited(int index, Mp2ObjectType objectType)
    {
        if (!IsVisited(index, objectType) && objectType != Mp2ObjectType.None)
        {
            _visitObject.Insert(0, (index, objectType));
        }
    }

    /// <summary><c>Kingdom::markTravellerTentVisited</c> (kingdom.h:224-227).</summary>
    public void MarkTravellerTentVisited(int barrierColor) => _visitedTentsColors |= 1 << barrierColor;

    /// <summary><c>Kingdom::isTravellerTentVisited</c> (kingdom.h:229-232).</summary>
    public bool IsTravellerTentVisited(int barrierColor) => (_visitedTentsColors & (1 << barrierColor)) != 0;
}

/// <summary>
/// <c>Kingdoms</c> (fheroes2 <c>src/fheroes2/kingdom/kingdom.h:289-320</c>,
/// <c>kingdom.cpp:688-699, 710-752</c>): the seven kingdoms (six player colours + neutral).
/// </summary>
public sealed class Kingdoms
{
    /// <summary><c>_kingdoms</c> (kingdom.h:319): one per colour index, the neutral colour at index 6.</summary>
    private readonly Kingdom[] _kingdoms = new Kingdom[Maps.FileInfo.MaxNumOfPlayers + 1];

    public Kingdoms()
    {
        for (int i = 0; i < _kingdoms.Length; ++i)
        {
            _kingdoms[i] = new Kingdom();
        }
    }

    /// <summary><c>Kingdoms::GetKingdom</c> (kingdom.cpp:710-752): colour index, neutral for anything else.</summary>
    public Kingdom GetKingdom(PlayerColor color)
    {
        switch (color)
        {
            case PlayerColor.BLUE:
                return _kingdoms[0];
            case PlayerColor.GREEN:
                return _kingdoms[1];
            case PlayerColor.RED:
                return _kingdoms[2];
            case PlayerColor.YELLOW:
                return _kingdoms[3];
            case PlayerColor.ORANGE:
                return _kingdoms[4];
            case PlayerColor.PURPLE:
                return _kingdoms[5];
            default:
                break;
        }

        return _kingdoms[6];
    }

    /// <summary><c>Kingdoms::AddHeroes( const AllHeroes &amp; heroes )</c> (kingdom.cpp:788-800): heroes of a colour go to that kingdom, neutral heroes are skipped.</summary>
    public void AddHeroes(AllHeroes heroes)
    {
        foreach (Heroes hero in heroes)
        {
            System.Diagnostics.Debug.Assert(hero is not null);
            if (hero is not null && hero.GetColor() != PlayerColor.NONE)
            {
                GetKingdom(hero.GetColor()).AddHero(hero);
            }
        }
    }

    /// <summary><c>Kingdoms::Init</c> (kingdom.cpp:688-694).</summary>
    public void Init()
    {
        Clear();

        int colors = Settings.Get().GetPlayers().GetColors();
        foreach (PlayerColor color in PlayerColors.ToList(colors))
        {
            GetKingdom(color).Init(color);
        }
    }

    /// <summary><c>Kingdoms::clear</c> (kingdom.cpp:696-699).</summary>
    public void Clear()
    {
        foreach (Kingdom kingdom in _kingdoms)
        {
            kingdom.Clear();
        }
    }
}

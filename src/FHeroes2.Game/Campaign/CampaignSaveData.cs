using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Campaign;

/// <summary><c>Campaign::CampaignDifficulty</c> (campaign_savedata.h:38-43).</summary>
public static class CampaignDifficulty
{
    public const int Decreased = -1;
    public const int Default = 0;
    public const int Increased = 1;
}

/// <summary>
/// <c>Campaign::CampaignSaveData</c> (fheroes2 <c>src/fheroes2/campaign/campaign_savedata.h:45-166</c>,
/// <c>campaign_savedata.cpp</c>): the progress of the current campaign (finished maps, days,
/// bonuses, awards, carry-over troops, difficulty). Serialization (<c>operator&lt;&lt;/&gt;&gt;</c>,
/// campaign_savedata.cpp:166-255) belongs to the save file milestone.
/// </summary>
public sealed class CampaignSaveData
{
    private static readonly CampaignSaveData Instance = new();

    /// <summary><c>CampaignSaveData::Get()</c> (campaign_savedata.cpp:46-50): the singleton instance.</summary>
    public static CampaignSaveData Get() => Instance;

    private readonly List<ScenarioInfoId> _finishedMaps = [];
    private readonly List<uint> _daysPassed = [];
    private readonly List<int> _bonusesForFinishedMaps = [];
    private readonly List<int> _obtainedCampaignAwards = [];
    private readonly List<Troop> _carryOverTroops = [];

    private ScenarioInfoId _currentScenarioInfoId = new();
    private int _currentScenarioBonusId = -1;
    private int _difficulty = CampaignDifficulty.Default;
    private int _minDifficulty = CampaignDifficulty.Default;

    private CampaignSaveData()
    {
    }

    /// <summary><c>getFinishedMaps()</c> (campaign_savedata.h:49-52).</summary>
    public IReadOnlyList<ScenarioInfoId> GetFinishedMaps() => _finishedMaps;

    /// <summary><c>getCampaignID()</c> (campaign_savedata.h:54-57).</summary>
    public int GetCampaignID() => _currentScenarioInfoId.CampaignId;

    /// <summary><c>getCurrentScenarioID()</c> (campaign_savedata.h:59-62).</summary>
    public int GetCurrentScenarioID() => _currentScenarioInfoId.ScenarioId;

    /// <summary><c>getCurrentScenarioInfoId()</c> (campaign_savedata.h:64-67).</summary>
    public ScenarioInfoId GetCurrentScenarioInfoId() => _currentScenarioInfoId;

    /// <summary><c>getCurrentScenarioBonusId()</c> (campaign_savedata.h:69-72).</summary>
    public int GetCurrentScenarioBonusId() => _currentScenarioBonusId;

    /// <summary>
    /// <c>getLastCompletedScenarioInfoID()</c> (campaign_savedata.h:75-76,
    /// campaign_savedata.cpp:134-138): only valid when <see cref="IsStarting"/> is false.
    /// </summary>
    public ScenarioInfoId GetLastCompletedScenarioInfoId()
    {
        System.Diagnostics.Debug.Assert(_finishedMaps.Count != 0);
        return _finishedMaps[^1];
    }

    /// <summary><c>isStarting()</c> (campaign_savedata.h:80-83): no finished map yet.</summary>
    public bool IsStarting() => _finishedMaps.Count == 0;

    /// <summary><c>getDaysPassed()</c> (campaign_savedata.h:85-89): the sum of the days per finished map.</summary>
    public uint GetDaysPassed()
    {
        uint total = 0;
        foreach (uint days in _daysPassed)
        {
            total += days;
        }

        return total;
    }

    /// <summary><c>getDifficulty()</c> (campaign_savedata.h:91-94).</summary>
    public int GetDifficulty() => _difficulty;

    /// <summary><c>getMinDifficulty()</c> (campaign_savedata.h:96-99).</summary>
    public int GetMinDifficulty() => _minDifficulty;

    /// <summary><c>setDifficulty( difficulty, resetMinDifficulty )</c> (campaign_savedata.h:101-106).</summary>
    public void SetDifficulty(int difficulty, bool resetMinDifficulty)
    {
        _difficulty = difficulty;
        _minDifficulty = resetMinDifficulty ? difficulty : Math.Min(difficulty, _minDifficulty);
    }

    /// <summary><c>getCampaignDifficultyPercent()</c> (campaign_savedata.cpp:140-158): 125 / 100 / 75.</summary>
    public uint GetCampaignDifficultyPercent()
    {
        switch (_minDifficulty)
        {
            case CampaignDifficulty.Decreased:
                return 125;
            case CampaignDifficulty.Default:
                return 100;
            case CampaignDifficulty.Increased:
                return 75;
            default:
                System.Diagnostics.Debug.Assert(false);
                return 100;
        }
    }

    /// <summary><c>getCarryOverTroops()</c> (campaign_savedata.h:111-114).</summary>
    public IReadOnlyList<Troop> GetCarryOverTroops() => _carryOverTroops;

    /// <summary>
    /// <c>getObtainedCampaignAwards()</c> (campaign_savedata.cpp:160-181): the awards of the
    /// finished maps that are present in the obtained award list, followed by the present extra
    /// awards of the current campaign.
    /// </summary>
    public List<CampaignAwardData> GetObtainedCampaignAwards()
    {
        List<CampaignAwardData> obtainedAwards = [];

        for (int i = 0; i < _finishedMaps.Count; ++i)
        {
            List<CampaignAwardData> awards = CampaignAwardData.GetCampaignAwardData(_finishedMaps[i]);

            foreach (CampaignAwardData award in awards)
            {
                if (_obtainedCampaignAwards.Contains(award.Id))
                {
                    obtainedAwards.Add(award);
                }
            }
        }

        List<CampaignAwardData> extraAwards = CampaignAwardData.GetExtraCampaignAwardData(_currentScenarioInfoId.CampaignId);
        foreach (CampaignAwardData award in extraAwards)
        {
            if (_obtainedCampaignAwards.Contains(award.Id))
            {
                obtainedAwards.Add(award);
            }
        }

        return obtainedAwards;
    }

    /// <summary><c>setCurrentScenarioInfo( scenarioInfoId, bonusId = -1 )</c> (campaign_savedata.cpp:86-93).</summary>
    public void SetCurrentScenarioInfo(ScenarioInfoId scenarioInfoId, int bonusId = -1)
    {
        System.Diagnostics.Debug.Assert(scenarioInfoId.CampaignId >= 0 && scenarioInfoId.ScenarioId >= 0);

        _currentScenarioInfoId = scenarioInfoId;
        _currentScenarioBonusId = bonusId;
    }

    /// <summary><c>addCurrentMapToFinished()</c> (campaign_savedata.cpp:95-107): ignores a duplicate.</summary>
    public void AddCurrentMapToFinished()
    {
        if (_finishedMaps.Contains(_currentScenarioInfoId))
        {
            return;
        }

        _finishedMaps.Add(_currentScenarioInfoId);
        _bonusesForFinishedMaps.Add(_currentScenarioBonusId);

        System.Diagnostics.Debug.Assert(_finishedMaps.Count == _bonusesForFinishedMaps.Count);
    }

    /// <summary><c>addDaysPassed( days )</c> (campaign_savedata.cpp:109-113).</summary>
    public void AddDaysPassed(uint days)
    {
        _daysPassed.Add(days);
        System.Diagnostics.Debug.Assert(_daysPassed.Count == _finishedMaps.Count);
    }

    /// <summary><c>reset()</c> (campaign_savedata.cpp:115-128).</summary>
    public void Reset()
    {
        _finishedMaps.Clear();
        _daysPassed.Clear();
        _bonusesForFinishedMaps.Clear();
        _obtainedCampaignAwards.Clear();
        _carryOverTroops.Clear();
        _currentScenarioInfoId = new ScenarioInfoId();
        _currentScenarioBonusId = -1;
        _difficulty = CampaignDifficulty.Default;
        _minDifficulty = CampaignDifficulty.Default;
    }

    /// <summary><c>setCarryOverTroops( const Troops &amp; troops )</c> (campaign_savedata.cpp:130-132).</summary>
    public void SetCarryOverTroops(Army troops)
    {
        _carryOverTroops.Clear();

        for (int i = 0; i < troops.Size; ++i)
        {
            Troop troop = troops.GetTroop(i);
            _carryOverTroops.Add(new Troop(troop.GetId(), troop.GetCount()));
        }
    }

    /// <summary><c>addCampaignAward( awardID )</c> (campaign_savedata.cpp:52-55).</summary>
    public void AddCampaignAward(int awardID) => _obtainedCampaignAwards.Add(awardID);

    /// <summary><c>removeCampaignAward( awardID )</c> (campaign_savedata.cpp:57-60).</summary>
    public void RemoveCampaignAward(int awardID) => _obtainedCampaignAwards.RemoveAll(id => id == awardID);

    /// <summary><c>removeAllAwards()</c> (campaign_savedata.h:130-133).</summary>
    public void RemoveAllAwards() => _obtainedCampaignAwards.Clear();

    /// <summary>
    /// <c>setEnemyDefeatedAward( heroId )</c> (campaign_savedata.cpp:62-77): grants the first
    /// TYPE_DEFEAT_ENEMY_HERO award of the current scenario when its hero id matches.
    /// </summary>
    public void SetEnemyDefeatedAward(int heroId)
    {
        ScenarioInfoId currentScenarioInfo = GetCurrentScenarioInfoId();
        List<CampaignAwardData> obtainableAwards = CampaignAwardData.GetCampaignAwardData(currentScenarioInfo);

        foreach (CampaignAwardData obtainableAward in obtainableAwards)
        {
            if (obtainableAward.Type == CampaignAwardData.TYPE_DEFEAT_ENEMY_HERO)
            {
                if (obtainableAward.SubType == heroId)
                {
                    AddCampaignAward(obtainableAward.Id);
                }

                break;
            }
        }
    }
}

/// <summary>
/// The free functions of <c>campaign_savedata.cpp:257-315</c>: the victory / loss condition and
/// the adjusted difficulty of the current campaign scenario.
/// </summary>
public static class CampaignRules
{
    /// <summary><c>Campaign::getCurrentScenarioVictoryCondition()</c> (campaign_savedata.cpp:257-272).</summary>
    public static ScenarioVictoryCondition GetCurrentScenarioVictoryCondition()
    {
        CampaignSaveData campaignData = CampaignSaveData.Get();
        List<ScenarioData> scenarios = CampaignData.GetCampaignData(campaignData.GetCampaignID()).GetAllScenarios();
        int scenarioId = campaignData.GetCurrentScenarioID();
        System.Diagnostics.Debug.Assert(scenarioId >= 0 && scenarioId < scenarios.Count);

        if (scenarioId >= 0 && scenarioId < scenarios.Count)
        {
            return scenarios[scenarioId].VictoryCondition;
        }

        return ScenarioVictoryCondition.STANDARD;
    }

    /// <summary><c>Campaign::getCurrentScenarioLossCondition()</c> (campaign_savedata.cpp:274-289).</summary>
    public static ScenarioLossCondition GetCurrentScenarioLossCondition()
    {
        CampaignSaveData campaignData = CampaignSaveData.Get();
        List<ScenarioData> scenarios = CampaignData.GetCampaignData(campaignData.GetCampaignID()).GetAllScenarios();
        int scenarioId = campaignData.GetCurrentScenarioID();
        System.Diagnostics.Debug.Assert(scenarioId >= 0 && scenarioId < scenarios.Count);

        if (scenarioId >= 0 && scenarioId < scenarios.Count)
        {
            return scenarios[scenarioId].LossCondition;
        }

        return ScenarioLossCondition.STANDARD;
    }

    /// <summary>
    /// The <c>adjustedDifficultyLevels</c> map and <c>Campaign::getCurrentScenarioDifficultyLevel()</c>
    /// (campaign_savedata.cpp:291-315): the hard-coded difficulty of specific original scenarios.
    /// </summary>
    private static readonly Dictionary<(int CampaignId, int ScenarioId), int> AdjustedDifficultyLevels = new()
    {
        // Roland
        [(CampaignID.ROLAND_CAMPAIGN, 1)] = (int)DifficultyLevel.EASY,
        // Archibald
        [(CampaignID.ARCHIBALD_CAMPAIGN, 1)] = (int)DifficultyLevel.EASY,
        // Descendants
        [(CampaignID.DESCENDANTS_CAMPAIGN, 0)] = (int)DifficultyLevel.EASY,
        [(CampaignID.DESCENDANTS_CAMPAIGN, 5)] = (int)DifficultyLevel.HARD,
        // Wizard's Isle
        [(CampaignID.WIZARDS_ISLE_CAMPAIGN, 3)] = (int)DifficultyLevel.HARD,
        // Voyage Home
        [(CampaignID.VOYAGE_HOME_CAMPAIGN, 0)] = (int)DifficultyLevel.EASY,
        // Price of Loyalty
        [(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 0)] = (int)DifficultyLevel.EASY,
        [(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 5)] = (int)DifficultyLevel.HARD,
        [(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 6)] = (int)DifficultyLevel.HARD,
        [(CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 7)] = (int)DifficultyLevel.EXPERT,
    };

    /// <summary><c>Campaign::getCurrentScenarioDifficultyLevel()</c> (campaign_savedata.cpp:291-315).</summary>
    public static int? GetCurrentScenarioDifficultyLevel()
    {
        CampaignSaveData campaignData = CampaignSaveData.Get();

        if (AdjustedDifficultyLevels.TryGetValue((campaignData.GetCampaignID(), campaignData.GetCurrentScenarioID()), out int difficulty))
        {
            return difficulty;
        }

        return null;
    }
}

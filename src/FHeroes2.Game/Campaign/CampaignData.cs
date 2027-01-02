using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Campaign;

/// <summary>
/// <c>Campaign::CampaignAwardData</c> (fheroes2 <c>src/fheroes2/campaign/campaign_data.h:75-116</c>,
/// <c>campaign_data.cpp:749-970</c>): the reward of a campaign scenario.
/// </summary>
public sealed class CampaignAwardData
{
    // AwardType (campaign_data.h:78-88).
    public const int TYPE_CREATURE_CURSE = 0;
    public const int TYPE_CREATURE_ALLIANCE = 1;
    public const int TYPE_GET_ARTIFACT = 2;
    public const int TYPE_GET_SPELL = 3;
    public const int TYPE_CARRY_OVER_FORCES = 4;
    public const int TYPE_HIREABLE_HERO = 5;
    public const int TYPE_DEFEAT_ENEMY_HERO = 6;
    public const int TYPE_RESOURCE_BONUS = 7;

    public int Id;
    public int Type;
    public int SubType;
    public int Amount;
    public int StartScenarioID;
    public string CustomName;

    /// <summary><c>CampaignAwardData( id, type, subType )</c> (campaign_data.cpp:750-754).</summary>
    public CampaignAwardData(int id, int type, int subType)
        : this(id, type, subType, 1, 0, string.Empty)
    {
    }

    /// <summary><c>CampaignAwardData( id, type, subType, amount )</c> (campaign_data.cpp:756-760).</summary>
    public CampaignAwardData(int id, int type, int subType, int amount)
        : this(id, type, subType, amount, 0, string.Empty)
    {
    }

    /// <summary><c>CampaignAwardData( id, type, subType, customName )</c> (campaign_data.cpp:762-766).</summary>
    public CampaignAwardData(int id, int type, int subType, string customName)
        : this(id, type, subType, 1, 0, customName)
    {
    }

    /// <summary><c>CampaignAwardData( id, type, subType, amount, startScenarioID, customName )</c> (campaign_data.cpp:768-778).</summary>
    public CampaignAwardData(int id, int type, int subType, int amount, int startScenarioID, string? customName = null)
    {
        Id = id;
        Type = type;
        SubType = subType;
        Amount = amount;
        StartScenarioID = startScenarioID;
        CustomName = customName ?? string.Empty;
    }

    /// <summary><c>CampaignAwardData::getName()</c> (campaign_data.cpp:780-809).</summary>
    public string GetName(GameText? text = null)
    {
        text ??= Settings.Get().Text;

        if (CustomName.Length != 0)
        {
            return text.GetText(CustomName);
        }

        return Type switch
        {
            TYPE_CREATURE_CURSE => new MonsterInstance(SubType).GetName(text) + text.GetText(" bane"),
            TYPE_CREATURE_ALLIANCE => new MonsterInstance(SubType).GetName(text) + text.GetText(" alliance"),
            TYPE_GET_ARTIFACT => new Artifact(SubType).GetName(text),
            TYPE_CARRY_OVER_FORCES => text.GetText("Carry-over forces"),
            TYPE_RESOURCE_BONUS => Resource.String(SubType, text) + text.GetText(" bonus"),
            TYPE_GET_SPELL => Spell.GetName(SubType, text),
            TYPE_HIREABLE_HERO => Heroes.GetDefaultName(SubType, text),
            TYPE_DEFEAT_ENEMY_HERO => Heroes.GetDefaultName(SubType, text) + text.GetText(" defeated"),
            _ => string.Empty,
        };
    }

    /// <summary><c>CampaignAwardData::getDescription()</c> (campaign_data.cpp:811-878).</summary>
    public string GetDescription(GameText? text = null)
    {
        text ??= Settings.Get().Text;

        switch (Type)
        {
            case TYPE_CREATURE_CURSE:
                return GetCreatureListDescription(SubType, text) + text.GetText(" will always run away from your army.");
            case TYPE_CREATURE_ALLIANCE:
                return GetCreatureListDescription(SubType, text) + text.GetText(" will be willing to join your army.");
            case TYPE_GET_ARTIFACT:
                return text.GetText("\"%{artifact}\" artifact will be carried over in the campaign.")
                    .Replace("%{artifact}", new Artifact(SubType).GetName(text));
            case TYPE_CARRY_OVER_FORCES:
                return text.GetText("The army will be carried over in the campaign.");
            case TYPE_RESOURCE_BONUS:
            {
                string description = text.GetText("The kingdom will have +%{count} %{resource} each day.");
                description = description.Replace("%{count}", Amount.ToString());
                return description.Replace("%{resource}", Resource.String(SubType, text));
            }
            case TYPE_GET_SPELL:
                return text.GetText("The \"%{spell}\" spell will be carried over in the campaign.")
                    .Replace("%{spell}", Spell.GetName(SubType, text));
            case TYPE_HIREABLE_HERO:
                return text.GetText("%{hero} can be hired during scenarios.")
                    .Replace("%{hero}", Heroes.GetDefaultName(SubType, text));
            case TYPE_DEFEAT_ENEMY_HERO:
                return text.GetText("%{hero} has been defeated and will not appear in subsequent scenarios.")
                    .Replace("%{hero}", Heroes.GetDefaultName(SubType, text));
            default:
                return string.Empty;
        }
    }

    /// <summary>
    /// campaign_data.cpp:814-840: the monster name and the names of its upgrades separated by ", ",
    /// up to the last upgrade.
    /// </summary>
    private static string GetCreatureListDescription(int subType, GameText text)
    {
        MonsterInstance monster = new(subType);
        string description = monster.GetMultiName(text);

        while (monster.Id != monster.GetUpgrade().Id)
        {
            monster = monster.GetUpgrade();
            description += ", ";
            description += monster.GetMultiName(text);
        }

        return description;
    }

    /// <summary><c>CampaignAwardData::getCampaignAwardData</c> (campaign_data.cpp:880-905).</summary>
    public static List<CampaignAwardData> GetCampaignAwardData(ScenarioInfoId scenarioInfo)
    {
        return scenarioInfo.CampaignId switch
        {
            CampaignID.ROLAND_CAMPAIGN => GetRolandCampaignAwardData(scenarioInfo.ScenarioId),
            CampaignID.ARCHIBALD_CAMPAIGN => GetArchibaldCampaignAwardData(scenarioInfo.ScenarioId),
            CampaignID.PRICE_OF_LOYALTY_CAMPAIGN => GetPriceOfLoyaltyCampaignAwardData(scenarioInfo.ScenarioId),
            CampaignID.DESCENDANTS_CAMPAIGN => GetDescendantsCampaignAwardData(scenarioInfo.ScenarioId),
            CampaignID.WIZARDS_ISLE_CAMPAIGN => GetWizardsIsleCampaignAwardData(scenarioInfo.ScenarioId),
            CampaignID.VOYAGE_HOME_CAMPAIGN => [],
            _ => [],
        };
    }

    /// <summary><c>CampaignAwardData::getExtraCampaignAwardData</c> (campaign_data.cpp:574-597).</summary>
    public static List<CampaignAwardData> GetExtraCampaignAwardData(int campaignID)
    {
        if (campaignID == CampaignID.PRICE_OF_LOYALTY_CAMPAIGN)
        {
            return [new CampaignAwardData(10, TYPE_GET_ARTIFACT, Artifact.BATTLE_GARB)];
        }

        return [];
    }

    /// <summary><c>CampaignAwardData::getAllianceJoiningMessage</c> (campaign_data.cpp:907-930).</summary>
    public static string? GetAllianceJoiningMessage(int monsterId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        switch (monsterId)
        {
            case Monster.Dwarf:
            case Monster.BattleDwarf:
                return text.GetText("The dwarves recognize their allies and gladly join your forces.");
            case Monster.Ogre:
            case Monster.OgreLord:
                return text.GetText("The ogres recognize you as the Dwarfbane and lumber over to join you.");
            case Monster.GreenDragon:
            case Monster.RedDragon:
            case Monster.BlackDragon:
                return text.GetText("The dragons, snarling and growling, agree to join forces with you, their 'Ally'.");
            case Monster.Elf:
            case Monster.GrandElf:
                return text.GetText(
                    "As you approach the group of elves, their leader calls them all to attention. He shouts to them, \"Who of you is brave enough to join this fearless ally of ours?\" The group explodes with cheers as they run to join your ranks.");
            default:
                System.Diagnostics.Debug.Assert(false);
                return null;
        }
    }

    /// <summary><c>CampaignAwardData::getAllianceFleeingMessage</c> (campaign_data.cpp:932-956).</summary>
    public static string? GetAllianceFleeingMessage(int monsterId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        switch (monsterId)
        {
            case Monster.Dwarf:
            case Monster.BattleDwarf:
                return text.GetText("The dwarves hail you, \"Any friend of Roland is a friend of ours. You may pass.\"");
            case Monster.Ogre:
            case Monster.OgreLord:
                return text.GetText("The ogres give you a grunt of recognition, \"Archibald's allies may pass.\"");
            case Monster.GreenDragon:
            case Monster.RedDragon:
            case Monster.BlackDragon:
                return text.GetText(
                    "The dragons see you and call out. \"Our alliance with Archibald compels us to join you. Unfortunately you have no room. A pity!\" They quickly scatter.");
            case Monster.Elf:
            case Monster.GrandElf:
                return text.GetText(
                    "The elves stand at attention as you approach. Their leader calls to you and says, \"Let us not impede your progress, ally! Move on, and may victory be yours.\"");
            default:
                System.Diagnostics.Debug.Assert(false);
                return null;
        }
    }

    /// <summary><c>CampaignAwardData::getBaneFleeingMessage</c> (campaign_data.cpp:958-970).</summary>
    public static string? GetBaneFleeingMessage(int monsterId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        if (monsterId == Monster.Dwarf || monsterId == Monster.BattleDwarf)
        {
            return text.GetText("\"The Dwarfbane!!!!, run for your lives.\"");
        }

        System.Diagnostics.Debug.Assert(false);
        return null;
    }

    // campaign_data.cpp:44-69.
    private static List<CampaignAwardData> GetRolandCampaignAwardData(int scenarioID)
    {
        List<CampaignAwardData> obtainableAwards = [];

        switch (scenarioID)
        {
            case 2:
                obtainableAwards.Add(new CampaignAwardData(0, TYPE_CREATURE_ALLIANCE, Monster.Dwarf, "Dwarven Alliance"));
                break;
            case 5:
                obtainableAwards.Add(new CampaignAwardData(1, TYPE_HIREABLE_HERO, Heroes.ELIZA, 0, 0, "Sorceress Guild"));
                break;
            case 6:
                obtainableAwards.Add(new CampaignAwardData(2, TYPE_CARRY_OVER_FORCES, 0, 0, 9));
                break;
            case 7:
                obtainableAwards.Add(new CampaignAwardData(3, TYPE_GET_ARTIFACT, Artifact.ULTIMATE_CROWN, 1, 9));
                break;
            case 8:
                obtainableAwards.Add(new CampaignAwardData(4, TYPE_DEFEAT_ENEMY_HERO, Heroes.CORLAGON, 0, 9));
                break;
            default:
                break;
        }

        return obtainableAwards;
    }

    // campaign_data.cpp:71-97.
    private static List<CampaignAwardData> GetArchibaldCampaignAwardData(int scenarioID)
    {
        List<CampaignAwardData> obtainableAwards = [];

        switch (scenarioID)
        {
            case 2:
                obtainableAwards.Add(new CampaignAwardData(1, TYPE_HIREABLE_HERO, Heroes.BRAX, 0, 0, "Necromancer Guild"));
                break;
            case 3:
                obtainableAwards.Add(new CampaignAwardData(2, TYPE_CREATURE_ALLIANCE, Monster.Ogre, "Ogre Alliance"));
                obtainableAwards.Add(new CampaignAwardData(3, TYPE_CREATURE_CURSE, Monster.Dwarf, "Dwarfbane"));
                break;
            case 6:
                obtainableAwards.Add(new CampaignAwardData(4, TYPE_CREATURE_ALLIANCE, Monster.GreenDragon, "Dragon Alliance"));
                break;
            case 8:
                obtainableAwards.Add(new CampaignAwardData(5, TYPE_GET_ARTIFACT, Artifact.ULTIMATE_CROWN));
                break;
            case 9:
                obtainableAwards.Add(new CampaignAwardData(6, TYPE_CARRY_OVER_FORCES, 0));
                break;
            default:
                break;
        }

        return obtainableAwards;
    }

    // campaign_data.cpp:99-127.
    private static List<CampaignAwardData> GetPriceOfLoyaltyCampaignAwardData(int scenarioID)
    {
        List<CampaignAwardData> obtainableAwards = [];

        switch (scenarioID)
        {
            case 1:
                obtainableAwards.Add(new CampaignAwardData(0, TYPE_GET_ARTIFACT, Artifact.BREASTPLATE_ANDURAN));
                break;
            case 2:
                obtainableAwards.Add(new CampaignAwardData(1, TYPE_CREATURE_ALLIANCE, Monster.Elf, "Elven Alliance"));
                obtainableAwards.Add(new CampaignAwardData(2, TYPE_RESOURCE_BONUS, Resource.WOOD, 2));
                break;
            case 5:
                obtainableAwards.Add(new CampaignAwardData(3, TYPE_GET_ARTIFACT, Artifact.HELMET_ANDURAN));
                break;
            case 6:
                // campaign_data.cpp:114-121: the Battle Garb of Anduran is assembled from the
                // three Anduran artifacts; the individual awards are removed when it is obtained.
                obtainableAwards.Add(new CampaignAwardData(4, TYPE_GET_ARTIFACT, Artifact.SWORD_ANDURAN));
                obtainableAwards.Add(new CampaignAwardData(5, TYPE_DEFEAT_ENEMY_HERO, Heroes.DAINWIN, "Kraeger defeated"));
                break;
            default:
                break;
        }

        return obtainableAwards;
    }

    // campaign_data.cpp:129-145.
    private static List<CampaignAwardData> GetWizardsIsleCampaignAwardData(int scenarioID)
    {
        List<CampaignAwardData> obtainableAwards = [];

        switch (scenarioID)
        {
            case 1:
                obtainableAwards.Add(new CampaignAwardData(0, TYPE_GET_SPELL, Spell.SETEGUARDIAN));
                break;
            case 2:
                obtainableAwards.Add(new CampaignAwardData(1, TYPE_GET_ARTIFACT, Artifact.SPHERE_NEGATION));
                break;
            default:
                break;
        }

        return obtainableAwards;
    }

    // campaign_data.cpp:147-169.
    private static List<CampaignAwardData> GetDescendantsCampaignAwardData(int scenarioID)
    {
        List<CampaignAwardData> obtainableAwards = [];

        switch (scenarioID)
        {
            case 2:
                obtainableAwards.Add(new CampaignAwardData(0, TYPE_HIREABLE_HERO, Heroes.JOSEPH, 0, 0, "Wayward Son"));
                break;
            case 3:
                obtainableAwards.Add(new CampaignAwardData(1, TYPE_HIREABLE_HERO, Heroes.UNCLEIVAN, 0, 0, "Uncle Ivan"));
                break;
            case 5:
                obtainableAwards.Add(new CampaignAwardData(2, TYPE_GET_ARTIFACT, Artifact.LEGENDARY_SCEPTER));
                break;
            case 6:
                obtainableAwards.Add(new CampaignAwardData(3, TYPE_CREATURE_ALLIANCE, Monster.Elf, "Elven Alliance"));
                break;
            default:
                break;
        }

        return obtainableAwards;
    }
}

/// <summary>
/// <c>Campaign::CampaignData</c> (fheroes2 <c>src/fheroes2/campaign/campaign_data.h:36-73</c>,
/// <c>campaign_data.cpp:171-747</c>): the scenario list, bonuses, awards and gameplay conditions
/// of a campaign.
/// </summary>
public sealed class CampaignData
{
    private static readonly Dictionary<int, CampaignData> Cache = [];

    private CampaignData(int campaignID, List<ScenarioData> scenarios)
    {
        CampaignId = campaignID;
        Scenarios = scenarios;
    }

    /// <summary>The campaign identifier, <c>campaign_data.h:39-42</c> (named <see cref="CampaignId"/> to avoid clashing with the <see cref="FHeroes2.Game.Campaign.CampaignID"/> constants).</summary>
    public int CampaignId { get; }

    public List<ScenarioData> Scenarios { get; }

    /// <summary><c>CampaignData::getCampaignID()</c> (campaign_data.h:39-42).</summary>
    public int GetCampaignID() => CampaignId;

    /// <summary><c>CampaignData::getAllScenarios()</c> (campaign_data.h:44-47).</summary>
    public List<ScenarioData> GetAllScenarios() => Scenarios;

    /// <summary><c>CampaignData::getScenariosAfter</c> (campaign_data.cpp:599-606).</summary>
    public static List<ScenarioInfoId> GetScenariosAfter(ScenarioInfoId scenarioInfo)
    {
        CampaignData campaignData = GetCampaignData(scenarioInfo.CampaignId);
        List<ScenarioData> scenarios = campaignData.GetAllScenarios();
        System.Diagnostics.Debug.Assert(scenarioInfo.ScenarioId >= 0 && scenarioInfo.ScenarioId < scenarios.Count);
        return scenarios[scenarioInfo.ScenarioId].NextScenarios;
    }

    /// <summary><c>CampaignData::getStartingScenarios()</c> (campaign_data.cpp:608-619).</summary>
    public List<ScenarioInfoId> GetStartingScenarios()
    {
        List<ScenarioInfoId> startingScenarios = [];

        for (int i = 0; i < Scenarios.Count; ++i)
        {
            int scenarioID = Scenarios[i].GetScenarioID();
            if (IsStartingScenario(new ScenarioInfoId(CampaignId, scenarioID)))
            {
                startingScenarios.Add(new ScenarioInfoId(CampaignId, scenarioID));
            }
        }

        return startingScenarios;
    }

    /// <summary><c>CampaignData::isStartingScenario</c> (campaign_data.cpp:621-632).</summary>
    private bool IsStartingScenario(ScenarioInfoId scenarioInfo)
    {
        // campaign_data.cpp:623: a starting scenario is never listed as a next map.
        for (int i = 0; i < Scenarios.Count; ++i)
        {
            List<ScenarioInfoId> nextMaps = Scenarios[i].NextScenarios;
            if (nextMaps.Contains(scenarioInfo))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary><c>CampaignData::isAllCampaignMapsPresent</c> (campaign_data.cpp:634-642).</summary>
    public bool IsAllCampaignMapsPresent(Func<string, bool>? exists = null)
    {
        for (int i = 0; i < Scenarios.Count; ++i)
        {
            if (!Scenarios[i].IsMapFilePresent(exists))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary><c>CampaignData::isLastScenario</c> (campaign_data.cpp:644-654).</summary>
    public bool IsLastScenario(ScenarioInfoId scenarioInfoId)
    {
        System.Diagnostics.Debug.Assert(Scenarios.Count != 0);
        foreach (ScenarioData scenario in Scenarios)
        {
            if (scenario.GetScenarioInfoId() == scenarioInfoId && scenario.NextScenarios.Count == 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>CampaignData::getCampaignData</c> (campaign_data.cpp:661-695).</summary>
    public static CampaignData GetCampaignData(int campaignID)
    {
        if (Cache.TryGetValue(campaignID, out CampaignData? cached))
        {
            return cached;
        }

        CampaignData data = campaignID switch
        {
            CampaignID.ROLAND_CAMPAIGN => GetRolandCampaignData(),
            CampaignID.ARCHIBALD_CAMPAIGN => GetArchibaldCampaignData(),
            CampaignID.PRICE_OF_LOYALTY_CAMPAIGN => GetPriceOfLoyaltyCampaignData(),
            CampaignID.DESCENDANTS_CAMPAIGN => GetDescendantsCampaignData(),
            CampaignID.VOYAGE_HOME_CAMPAIGN => GetVoyageHomeCampaignData(),
            CampaignID.WIZARDS_ISLE_CAMPAIGN => GetWizardsIsleCampaignData(),
            _ => new CampaignData(0, []),
        };

        // Only the six real campaigns are cached (the reference keeps one static object each).
        if (campaignID >= CampaignID.ROLAND_CAMPAIGN && campaignID <= CampaignID.VOYAGE_HOME_CAMPAIGN)
        {
            Cache[campaignID] = data;
        }

        return data;
    }

    /// <summary><c>CampaignData::updateScenarioGameplayConditions</c> (campaign_data.cpp:697-747).</summary>
    public static void UpdateScenarioGameplayConditions(ScenarioInfoId scenarioInfoId, FileInfo mapInfo)
    {
        bool allAIPlayersInAlliance = false;

        switch (scenarioInfoId.CampaignId)
        {
            case CampaignID.ROLAND_CAMPAIGN:
                if (scenarioInfoId.ScenarioId == 9)
                {
                    allAIPlayersInAlliance = true;
                }

                break;
            case CampaignID.ARCHIBALD_CAMPAIGN:
                if (scenarioInfoId.ScenarioId == 5 || scenarioInfoId.ScenarioId == 10)
                {
                    allAIPlayersInAlliance = true;
                }

                break;
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
            case CampaignID.DESCENDANTS_CAMPAIGN:
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                return;
        }

        if (allAIPlayersInAlliance)
        {
            // campaign_data.cpp:724-730: there must be exactly one human player on the map.
            int humanColors = mapInfo.ColorsAvailableForHumans;
            if (PlayerColors.Count(humanColors) != 1)
            {
                System.Diagnostics.Debug.Assert(false);
                return;
            }

            int aiColors = mapInfo.KingdomColors & ~mapInfo.ColorsAvailableForHumans;
            if (aiColors == 0)
            {
                System.Diagnostics.Debug.Assert(false);
                return;
            }

            int humanColor = (int)PlayerColors.GetFirst(humanColors);

            for (int i = 0; i < mapInfo.Unions.Length; ++i)
            {
                if (mapInfo.Unions[i] != humanColor && (mapInfo.Unions[i] & aiColors) != 0)
                {
                    mapInfo.Unions[i] = aiColors;
                }
            }
        }
    }

    // ---------------------------------------------------------------------------------------
    // Campaign tables (campaign_data.cpp:171-568). The video sequences are data only; the
    // playback itself (Video::ShowVideo) belongs to the video milestone.
    // ---------------------------------------------------------------------------------------

    private static Video.VideoInfo V(string file, Video.VideoControl control) => new(file, control);

    private static Video.VideoInfo V(string file, Video.VideoControl control, int offsetX, int offsetY) => new(file, control, offsetX, offsetY);

    private static List<List<Video.VideoInfo>> Videos(params List<Video.VideoInfo>[] sequences) => [.. sequences];

    private static List<Video.VideoInfo> Seq(params Video.VideoInfo[] items) => [.. items];

    private static List<ScenarioInfoId> Next(params ScenarioInfoId[] items) => [.. items];

    // campaign_data.cpp:171-257.
    private static CampaignData GetRolandCampaignData()
    {
        const int campaignId = CampaignID.ROLAND_CAMPAIGN;
        const int scenarioCount = 11;

        string[] scenarioName =
        [
            "Force of Arms", "Annexation", "Save the Dwarves", "Carator Mines", "Turning Point", "scenarioName|Defender",
            "The Gauntlet", "The Crown", "Corlagon's Defense", "Final Justice", "Betrayal",
        ];
        string[] scenarioDescription =
        [
            "Roland needs you to defeat the lords near his castle to begin his war of rebellion against his brother. They are not allied with each other, so they will spend most of their time fighting with one another. Victory is yours when you have defeated all of their castles and heroes.",
            "The local lords refuse to swear allegiance to Roland, and must be subdued. They are wealthy and powerful, so be prepared for a tough fight. Capture all enemy castles to win.",
            "Your task is to defend the Dwarves against Archibald's forces. Capture all of the enemy towns and castles to win, and be sure not to lose all of the dwarf towns at once, or the enemy will have won.",
            "You will face four allied enemies in a straightforward fight for resources and treasure. Capture all of the enemy castles for victory.",
            "Your enemies are allied against you and start close by, so be ready to come out fighting. You will need to own all four castles in this small valley to win.",
            "The Sorceress' guild of Noraston has requested Roland's aid against an attack from Archibald's allies. Capture all of the enemy castles to win, and don't lose Noraston, or you'll lose the scenario. (Hint: There is an enemy castle on an island in the ocean.)",
            "Gather as large an army as possible and capture the enemy castle within 8 weeks. You are opposed by only one enemy, but must travel a long way to get to the enemy castle. Any troops you have in your army at the end of this scenario will be with you in the final battle.",
            "Find the Crown before Archibald's heroes find it. Roland will need the Crown for the final battle against Archibald.",
            "Three allied enemies stand before you and victory, including Lord Corlagon. Roland is in a castle to the northwest, and you will lose if he falls to the enemy. Remember that capturing Lord Corlagon will ensure that he will not fight against you in the final scenario.",
            "This is the final battle. Both you and your enemy are armed to the teeth, and all are allied against you. Capture Archibald to end the war!",
            "Switching sides leaves you with three castles against the enemy's one. This battle will be the easiest one you will face for the rest of the war...traitor.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMPG01.H2C", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("GOOD01.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD01V.SMK", Video.VideoControl.PLAY_CUTSCENE, 348, 420))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMPG02.H2C", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("GOOD02.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD02W.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("GOOD03.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD03QW.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(info[3]), "CAMPG03.H2C", scenarioName[2], scenarioDescription[2], [],
                Videos(Seq(V("GOOD04.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD04W.SMK", Video.VideoControl.PLAY_AUDIO))),
                ScenarioVictoryCondition.STANDARD, ScenarioLossCondition.LOSE_ALL_SORCERESS_VILLAGES),
            new ScenarioData(info[3], Next(info[4], info[10]), "CAMPG04.H2C", scenarioName[3], scenarioDescription[3], [],
                Videos(Seq(V("GOOD05.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD05V.SMK", Video.VideoControl.PLAY_CUTSCENE, 88, 345)))),
            new ScenarioData(info[4], Next(info[5]), "CAMPG05.H2C", scenarioName[4], scenarioDescription[4], [],
                Videos(Seq(V("GOOD06.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD06AV.SMK", Video.VideoControl.PLAY_CUTSCENE, 280, 186)))),
            new ScenarioData(info[5], Next(info[6], info[7]), "CAMPG06.H2C", scenarioName[5], scenarioDescription[5], [],
                Videos(Seq(V("GOOD07.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD07QW.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[6], Next(info[8]), "CAMPG07.H2C", scenarioName[6], scenarioDescription[6], [], []),
            new ScenarioData(info[7], Next(info[8]), "CAMPG08.H2C", scenarioName[7], scenarioDescription[7], [], [],
                ScenarioVictoryCondition.OBTAIN_ULTIMATE_CROWN),
            new ScenarioData(info[8], Next(info[9]), "CAMPG09.H2C", scenarioName[8], scenarioDescription[8],
                Videos(Seq(V("GOOD09.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD09W.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[9], Next(), "CAMPG10.H2C", scenarioName[9], scenarioDescription[9],
                Videos(Seq(V("GOOD10.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD10W.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("LIBRARY.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("LIBRARYW.SMK", Video.VideoControl.PLAY_AUDIO)))),
            // campaign_data.cpp:246-250: Betrayal leads into an Archibald scenario.
            new ScenarioData(info[10], Next(new ScenarioInfoId(CampaignID.ARCHIBALD_CAMPAIGN, 5)), "CAMPG05B.H2C", scenarioName[10],
                scenarioDescription[10], [],
                Videos(Seq(V("EVIL06.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL06BW.SMK", Video.VideoControl.PLAY_AUDIO)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }

    // campaign_data.cpp:259-356.
    private static CampaignData GetArchibaldCampaignData()
    {
        const int campaignId = CampaignID.ARCHIBALD_CAMPAIGN;
        const int scenarioCount = 12;

        string[] scenarioName =
        [
            "First Blood", "Barbarian Wars", "Necromancers", "Slay the Dwarves", "Turning Point", "Rebellion", "Dragon Master",
            "Country Lords", "The Crown", "Greater Glory", "Apocalypse", "Betrayal",
        ];
        string[] scenarioDescription =
        [
            "King Archibald requires you to defeat the three enemies in this region. They are not allied with one another, so they will spend most of their energy fighting amongst themselves. You will win when you own all of the enemy castles and there are no more heroes left to fight.",
            "You must unify the barbarian tribes of the north by conquering them. As in the previous mission, the enemy is not allied against you, but they have more resources at their disposal. You will win when you own all of the enemy castles and there are no more heroes left to fight.",
            "Do-gooder wizards have taken the Necromancers' castle. You must retake it to achieve victory. Remember that while you start with a powerful army, you have no castle and must take one within 7 days, or lose this battle. (Hint: The nearest castle is to the southeast.)",
            "The dwarves need conquering before they can interfere in King Archibald's plans. Roland's forces have more than one hero and many towns to start with, so be ready for attack from multiple directions. You must capture all of the enemy towns and castles to claim victory.",
            "Your enemies are allied against you and start close by, so be ready to come out fighting. You will need to own all four castles in this small valley to win.",
            "You must put down a peasant revolt led by Roland's forces. All are allied against you, but you have Lord Corlagon, an experienced hero, to help you. Capture all enemy castles to win.",
            "There are two enemies allied against you in this mission. Both are well armed and seek to evict you from their island. Avoid them and capture Dragon City to win.",
            "Your orders are to conquer the country lords that have sworn to serve Roland. All of the enemy castles are unified against you. Since you start without a castle, you must hurry to capture one before the end of the week. Capture all enemy castles for victory.",
            "Find the Crown before Roland's heroes find it. Archibald will need the Crown for the final battle against Roland.",
            "Gather as large an army as possible and capture the enemy castle within 8 weeks. You are opposed by only one enemy, but must travel a long way to get to the enemy castle. Any troops you have in your army at the end of this scenario will be with you in the final battle.",
            "This is the final battle. Both you and your enemy are armed to the teeth, and all are allied against you. Capture Roland to win the war, and be sure not to lose Archibald in the fight!",
            "Switching sides leaves you with three castles against the enemy's one. This battle will be the easiest one you will face for the rest of the war...traitor.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMPE01.H2C", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("EVIL01.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL01V.SMK", Video.VideoControl.PLAY_CUTSCENE, 366, 403))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMPE02.H2C", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("EVIL02.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL02W.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("EVIL03.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL03QW.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(info[4], info[11]), "CAMPE03.H2C", scenarioName[2], scenarioDescription[2], [],
                Videos(
                    Seq(V("EVIL05.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL05AV.SMK", Video.VideoControl.PLAY_CUTSCENE, 87, 345)),
                    Seq(V("EVIL05.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("RBETRAYV.SMK", Video.VideoControl.PLAY_CUTSCENE, 87, 345)))),
            new ScenarioData(info[3], Next(info[4], info[11]), "CAMPE04.H2C", scenarioName[3], scenarioDescription[3], [],
                Videos(
                    Seq(V("EVIL05.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL05BV.SMK", Video.VideoControl.PLAY_CUTSCENE, 87, 345)),
                    Seq(V("EVIL05.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("RBETRAYV.SMK", Video.VideoControl.PLAY_CUTSCENE, 87, 345)))),
            new ScenarioData(info[4], Next(info[5]), "CAMPE05.H2C", scenarioName[4], scenarioDescription[4], [],
                Videos(Seq(V("EVIL06.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL06AW.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[5], Next(info[6], info[7]), "CAMPE06.H2C", scenarioName[5], scenarioDescription[5], [],
                Videos(Seq(V("EVIL07.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL07W.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[6], Next(info[7]), "CAMPE07.H2C", scenarioName[6], scenarioDescription[6], [],
                Videos(Seq(V("EVIL08.SMK", Video.VideoControl.PLAY_CUTSCENE))),
                ScenarioVictoryCondition.CAPTURE_DRAGON_CITY),
            new ScenarioData(info[7], Next(info[8], info[9]), "CAMPE08.H2C", scenarioName[7], scenarioDescription[7], [],
                Videos(Seq(V("EVIL09.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL09W.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[8], Next(info[10]), "CAMPE09.H2C", scenarioName[8], scenarioDescription[8], [], [],
                ScenarioVictoryCondition.OBTAIN_ULTIMATE_CROWN),
            new ScenarioData(info[9], Next(info[10]), "CAMPE10.H2C", scenarioName[9], scenarioDescription[9], [], []),
            new ScenarioData(info[10], Next(), "CAMPE11.H2C", scenarioName[10], scenarioDescription[10],
                Videos(Seq(V("EVIL10.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("EVIL11W.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("PRISON.SMK", Video.VideoControl.PLAY_CUTSCENE)))),
            // campaign_data.cpp:345-349: Betrayal leads into a Roland scenario.
            new ScenarioData(info[11], Next(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 5)), "CAMPE05B.H2C", scenarioName[11],
                scenarioDescription[11], [],
                Videos(Seq(V("GOOD06.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("GOOD06BV.SMK", Video.VideoControl.PLAY_CUTSCENE)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }

    // campaign_data.cpp:358-420.
    private static CampaignData GetPriceOfLoyaltyCampaignData()
    {
        const int campaignId = CampaignID.PRICE_OF_LOYALTY_CAMPAIGN;
        const int scenarioCount = 8;

        string[] scenarioName =
        [
            "Uprising", "Island of Chaos", "Arrow's Flight", "The Abyss", "The Giant's Pass", "Aurora Borealis",
            "Betrayal's End", "Corruption's Heart",
        ];
        string[] scenarioDescription =
        [
            "Subdue the unruly local lords in order to provide the Empire with facilities to operate in this region.",
            "Eliminate all opposition in this area. Then the first piece of the artifact will be yours.",
            "The sorceresses to the northeast are rebelling! For the good of the empire you must quash their feeble uprising on your way to the mountains.",
            "Having prepared for your arrival, Kraeger has arranged for a force of necromancers to thwart your quest. You must capture the castle of Scabsdale before the first day of the third week, or the Necromancers will be too strong for you.",
            "The barbarian despot in this area is, as yet, ignorant of your presence. Quickly, build up your forces before you are discovered and attacked! Secure the region by subduing all enemy forces.",
            "The Empire is weak in this region. You will be unable to completely subdue all forces in this area, so take what you can before reprisal strikes. Remember, your true goal is to claim the Helmet of Anduran.",
            "For the good of the Empire, eliminate Kraeger.",
            "At last, you have the opportunity and the facilities to rid the Empire of the necromancer's evil. Eradicate them completely, and you will be sung as a hero for all time.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMP1_01.HXC", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("POL1.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL1.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMP1_02.HXC", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("POL2.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL2.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("POL3.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL3.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(info[4]), "CAMP1_03.HXC", scenarioName[2], scenarioDescription[2], [], []),
            new ScenarioData(info[3], Next(info[5]), "CAMP1_04.HXC", scenarioName[3], scenarioDescription[3], [], []),
            new ScenarioData(info[4], Next(info[5]), "CAMP1_05.HXC", scenarioName[4], scenarioDescription[4],
                Videos(Seq(V("POL4.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL4.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[5], Next(info[6], info[7]), "CAMP1_06.HXC", scenarioName[5], scenarioDescription[5],
                Videos(Seq(V("POL5.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL5.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("POL6.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL6.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[6], Next(info[7]), "CAMP1_07.HXC", scenarioName[6], scenarioDescription[6], [],
                Videos(Seq(V("POL7.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL7.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[7], Next(), "CAMP1_08.HXC", scenarioName[7], scenarioDescription[7], [],
                Videos(Seq(V("POL8.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXPOL8.SMK", Video.VideoControl.PLAY_AUDIO)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }

    // campaign_data.cpp:422-480.
    private static CampaignData GetDescendantsCampaignData()
    {
        const int campaignId = CampaignID.DESCENDANTS_CAMPAIGN;
        const int scenarioCount = 8;

        string[] scenarioName =
        [
            "Conquer and Unify", "Border Towns", "The Wayward Son", "Crazy Uncle Ivan", "The Southern War", "Ivory Gates",
            "The Elven Lands", "The Epic Battle",
        ];
        string[] scenarioDescription =
        [
            "Conquer and unite all the enemy tribes. Don't lose the hero Jarkonas, the forefather of all descendants.",
            "Your rival, the Kingdom of Harondale, is attacking weak towns on your border! Recover from their first strike and crush them completely!",
            "Find your wayward son Joseph who is rumored to be living in the desolate lands. Do it before the first day of the third month or it will be of no help to your family.",
            "Rescue your crazy uncle Ivan. Find him before the first day of the fourth month or it will be of no help to your kingdom.",
            "Destroy the barbarians who are attacking the southern border of your kingdom! Recover your fallen towns, and then invade the jungle kingdom. Leave no enemy standing.",
            "Retake the castle of Ivory Gates, which has fallen due to treachery.",
            "Gain the favor of the elves. They will not allow trees to be chopped down, so we will send you wood every 2 weeks. You must complete your mission before the first day of the seventh month, or the kingdom will surely fall.",
            "This is the final battle against your rival kingdom of Harondale. Eliminate everyone, and don't lose the hero Jarkonas VI.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMP2_01.HXC", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("DES9.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES9.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMP2_02.HXC", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("DES10.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES10.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("DES11.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES11.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(info[4]), "CAMP2_03.HXC", scenarioName[2], scenarioDescription[2], [], []),
            new ScenarioData(info[3], Next(info[4]), "CAMP2_04.HXC", scenarioName[3], scenarioDescription[3], [], []),
            new ScenarioData(info[4], Next(info[5], info[6]), "CAMP2_05.HXC", scenarioName[4], scenarioDescription[4],
                Videos(Seq(V("DES12.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES12.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("DES13.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES13.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[5], Next(info[7]), "CAMP2_06.HXC", scenarioName[5], scenarioDescription[5], [], []),
            new ScenarioData(info[6], Next(info[7]), "CAMP2_07.HXC", scenarioName[6], scenarioDescription[6], [], []),
            new ScenarioData(info[7], Next(), "CAMP2_08.HXC", scenarioName[7], scenarioDescription[7],
                Videos(Seq(V("DES14.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES14.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("DES15.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXDES15.SMK", Video.VideoControl.PLAY_AUDIO)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }

    // campaign_data.cpp:482-525.
    private static CampaignData GetWizardsIsleCampaignData()
    {
        const int campaignId = CampaignID.WIZARDS_ISLE_CAMPAIGN;
        const int scenarioCount = 4;

        string[] scenarioName = ["The Shrouded Isles", "The Eternal Scrolls", "Power's End", "Fount of Wizardry"];
        string[] scenarioDescription =
        [
            "Your mission is to vanquish the warring mages in the magical Shrouded Isles. The completion of this task will give you a fighting chance against your rivals.",
            "The location of the great library has been discovered! You must make your way to it, and reclaim the city of Chronos in which it lies.",
            "Find the Orb of negation, which is said to be buried in this land. There are clues inscribed on stone obelisks which will help lead you to your prize. Find the Orb before the first day of the sixth month, or your rivals will surely have gotten to the fount before you.",
            "You must take control of the castle of Magic, where the fount of wizardry lies. Do this and your victory will be supreme.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMP3_01.HXC", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("WIZ16.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXWIZ16.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMP3_02.HXC", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("WIZ17.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXWIZ17.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("WIZ18.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXWIZ18.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(info[3]), "CAMP3_03.HXC", scenarioName[2], scenarioDescription[2], [],
                Videos(Seq(V("WIZ19.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXWIZ19.SMK", Video.VideoControl.PLAY_AUDIO))),
                ScenarioVictoryCondition.OBTAIN_SPHERE_NEGATION),
            new ScenarioData(info[3], Next(), "CAMP3_04.HXC", scenarioName[3], scenarioDescription[3], [],
                Videos(Seq(V("WIZ20.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXWIZ20.SMK", Video.VideoControl.PLAY_AUDIO)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }

    // campaign_data.cpp:527-568.
    private static CampaignData GetVoyageHomeCampaignData()
    {
        const int campaignId = CampaignID.VOYAGE_HOME_CAMPAIGN;
        const int scenarioCount = 4;

        string[] scenarioName = ["Stranded", "Pirate Isles", "King and Country", "Blood is Thicker"];
        string[] scenarioDescription =
        [
            "Capture the town on the island off the southeast shore in order to construct a boat and travel back towards the mainland. Do not lose the hero Gallavant.",
            "Find and defeat Martine, the pirate leader, who resides in Pirates Cove. Do not lose Gallavant or your quest will be over.",
            "Eliminate all the other forces who oppose the rule of Lord Alberon. Gallavant must not die.",
            "Overthrow the entrenched monarchy of Lord Alberon, and claim all the land in your name. Gallavant must not die.",
        ];

        List<ScenarioInfoId> info = [];
        for (int i = 0; i < scenarioCount; ++i)
        {
            info.Add(new ScenarioInfoId(campaignId, i));
        }

        List<ScenarioData> scenarioDatas =
        [
            new ScenarioData(info[0], Next(info[1]), "CAMP4_01.HXC", scenarioName[0], scenarioDescription[0],
                Videos(Seq(V("VOY21.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXVOY21.SMK", Video.VideoControl.PLAY_AUDIO))), []),
            new ScenarioData(info[1], Next(info[2], info[3]), "CAMP4_02.HXC", scenarioName[1], scenarioDescription[1],
                Videos(Seq(V("VOY22.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXVOY22.SMK", Video.VideoControl.PLAY_AUDIO))),
                Videos(Seq(V("VOY23.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXVOY23.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[2], Next(), "CAMP4_03.HXC", scenarioName[2], scenarioDescription[2], [],
                Videos(Seq(V("VOY24.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXVOY24.SMK", Video.VideoControl.PLAY_AUDIO)))),
            new ScenarioData(info[3], Next(), "CAMP4_04.HXC", scenarioName[3], scenarioDescription[3], [],
                Videos(Seq(V("VOY25.SMK", Video.VideoControl.PLAY_VIDEO_LOOP), V("MIXVOY25.SMK", Video.VideoControl.PLAY_AUDIO)))),
        ];

        return new CampaignData(campaignId, scenarioDatas);
    }
}

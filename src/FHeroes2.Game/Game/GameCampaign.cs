using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Audio;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Audio;
using FHeroes2.Game.Campaign;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game;

/// <summary>
/// The game logic of <c>src/fheroes2/game/game_campaign.cpp</c>: scenario icon layout, scenario
/// bonuses, obtained campaign awards, <c>Game::CompleteCampaignScenario</c> and
/// <c>Game::startCampaignScenario</c>. The drawing / dialog parts of
/// <c>Game::SelectCampaignScenario</c> and <c>setCampaignDifficulty</c> live in
/// <see cref="FHeroes2.UI.Dialogs.CampaignScenarioDialog"/>.
/// </summary>
public static class GameCampaign
{
    /// <summary><c>ScenarioIcon</c> (game_campaign.cpp:99-104).</summary>
    public const int SCENARIO_ICON_CLEARED = 0;
    public const int SCENARIO_ICON_AVAILABLE = 1;
    public const int SCENARIO_ICON_UNAVAILABLE = 2;

    /// <summary><c>betrayalScenarioId</c> (game_campaign.cpp:106).</summary>
    public const int BetrayalScenarioId = 4;

    /// <summary><c>getCampaignIconOffsets</c> (game_campaign.cpp:108-138).</summary>
    public static List<Point> GetCampaignIconOffsets(int campaignId, bool archibaldLowerBetrayalBranch = false)
    {
        switch (campaignId)
        {
            case CampaignID.ROLAND_CAMPAIGN:
                return [new(0, 1), new(2, 1), new(3, 0), new(4, 1), new(6, 1), new(8, 1), new(10, 2), new(10, 0), new(12, 1), new(14, 1), new(6, 2)];
            case CampaignID.ARCHIBALD_CAMPAIGN:
                if (archibaldLowerBetrayalBranch)
                {
                    return [new(0, 1), new(2, 1), new(4, 0), new(4, 2), new(6, 1), new(8, 1), new(9, 0), new(10, 1), new(12, 0), new(12, 2), new(14, 1), new(6, 2)];
                }

                return [new(0, 1), new(2, 1), new(4, 0), new(4, 2), new(6, 1), new(8, 1), new(9, 0), new(10, 1), new(12, 0), new(12, 2), new(14, 1), new(6, 0)];
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
                return [new(0, 0), new(2, 0), new(4, 1), new(4, 0), new(6, 1), new(7, 0), new(9, 1), new(10, 0)];
            case CampaignID.DESCENDANTS_CAMPAIGN:
                return [new(0, 1), new(2, 1), new(4, 0), new(4, 2), new(6, 1), new(8, 2), new(8, 0), new(10, 1)];
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
                return [new(0, 0), new(2, 0), new(4, 1), new(6, 0)];
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
                return [new(0, 0), new(2, 0), new(4, 0), new(4, 1)];
            default:
                System.Diagnostics.Debug.Assert(false);
                return [];
        }
    }

    /// <summary>
    /// <c>isBetrayalScenario</c> (game_campaign.cpp:140-150): a betrayal scenario is a special
    /// scenario of switching between campaigns; the next scenarios after it have a different
    /// campaign id.
    /// </summary>
    public static bool IsBetrayalScenario(ScenarioInfoId scenarioInfoId)
    {
        foreach (ScenarioInfoId nextScenario in CampaignData.GetScenariosAfter(scenarioInfoId))
        {
            if (nextScenario.CampaignId != scenarioInfoId.CampaignId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <c>getScenarioIconId</c> (game_campaign.cpp:152-190): the icon resource, the status
    /// offset and the selected icon index of a scenario.
    /// </summary>
    public static void GetScenarioIconId(ScenarioInfoId scenarioInfoId, out string iconsId, out int iconStatusOffset, out int selectedIconIdx)
    {
        iconsId = IcnFiles.Unknown;
        iconStatusOffset = 0;
        selectedIconIdx = 0;

        switch (scenarioInfoId.CampaignId)
        {
            case CampaignID.ROLAND_CAMPAIGN:
                iconsId = IcnFiles.CampXtRg;
                iconStatusOffset = 10;
                selectedIconIdx = IsBetrayalScenario(scenarioInfoId) ? 17 : 14;
                return;
            case CampaignID.ARCHIBALD_CAMPAIGN:
                iconsId = IcnFiles.CampXtRe;
                iconStatusOffset = 10;
                selectedIconIdx = IsBetrayalScenario(scenarioInfoId) ? 14 : 17;
                return;
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
                iconsId = IcnFiles.XCmpExt;
                iconStatusOffset = 0;
                selectedIconIdx = 4;
                return;
            case CampaignID.DESCENDANTS_CAMPAIGN:
                iconsId = IcnFiles.XCmpExt;
                iconStatusOffset = 0;
                selectedIconIdx = 7;
                return;
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
                iconsId = IcnFiles.XCmpExt;
                iconStatusOffset = 0;
                selectedIconIdx = 10;
                return;
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
                iconsId = IcnFiles.XCmpExt;
                iconStatusOffset = 0;
                selectedIconIdx = 13;
                return;
            default:
                System.Diagnostics.Debug.Assert(false);
                return;
        }
    }

    /// <summary><c>DrawCampaignScenarioIcon</c> (game_campaign.cpp:192-197).</summary>
    public static void DrawCampaignScenarioIcon(IcnAssets assets, Sprite display, string icnId, int iconIdx, Point offset, int posX, int posY)
    {
        Sprite icon = assets.GetImage(icnId, iconIdx);
        ImageOps.Blit(icon, display, offset.X + posX, offset.Y + posY);
    }

    /// <summary>
    /// <c>getCampaignButtonId</c> (game_campaign.cpp:848-866): the campaign dialog button
    /// resource of a campaign.
    /// </summary>
    public static string GetCampaignButtonId(int campaignId)
    {
        switch (campaignId)
        {
            case CampaignID.ROLAND_CAMPAIGN:
                return IcnFiles.GoodCampaignButtons;
            case CampaignID.ARCHIBALD_CAMPAIGN:
                return IcnFiles.EvilCampaignButtons;
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
            case CampaignID.DESCENDANTS_CAMPAIGN:
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
                return IcnFiles.PolCampaignButtons;
            default:
                System.Diagnostics.Debug.Assert(false);
                return IcnFiles.Unknown;
        }
    }

    /// <summary>
    /// <c>getCampaignDifficultyText</c> (game_campaign.cpp:894-911): the localised campaign
    /// difficulty name.
    /// </summary>
    public static string GetCampaignDifficultyText(int difficulty, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        switch (difficulty)
        {
            case CampaignDifficulty.Decreased:
                return text.GetText("campaignDifficulty|Decreased");
            case CampaignDifficulty.Default:
                return text.GetText("campaignDifficulty|Default");
            case CampaignDifficulty.Increased:
                return text.GetText("campaignDifficulty|Increased");
            default:
                System.Diagnostics.Debug.Assert(false);
                return string.Empty;
        }
    }

    /// <summary><c>replaceArmy</c> (game_campaign.cpp:449-464).</summary>
    private static void ReplaceArmy(Army army, IReadOnlyList<Troop> troops)
    {
        army.Clean();

        int size = Math.Min(army.Size, troops.Count);

        for (int i = 0; i < size; ++i)
        {
            Troop troop = army.GetTroop(i);
            troop.Set(troops[i]);
        }

        System.Diagnostics.Debug.Assert(army.IsValid());
    }

    /// <summary><c>setHeroAndArmyBonus</c> (game_campaign.cpp:466-503): the Archibald scenario 6 bonus.</summary>
    public static void SetHeroAndArmyBonus(Heroes hero, ScenarioInfoId scenarioInfoId)
    {
        switch (scenarioInfoId.CampaignId)
        {
            case CampaignID.ARCHIBALD_CAMPAIGN:
            {
                if (scenarioInfoId.ScenarioId != 6)
                {
                    System.Diagnostics.Debug.Assert(false);
                    return;
                }

                switch (hero.GetRace())
                {
                    case Race.NECR:
                        ReplaceArmy(hero.GetArmy(), [new Troop(Monster.Skeleton, 50), new Troop(Monster.RoyalMummy, 18), new Troop(Monster.VampireLord, 8)]);
                        break;
                    case Race.WRLK:
                        ReplaceArmy(hero.GetArmy(), [new Troop(Monster.Centaur, 40), new Troop(Monster.Gargoyle, 24), new Troop(Monster.Griffin, 18)]);
                        break;
                    case Race.BARB:
                        ReplaceArmy(hero.GetArmy(), [new Troop(Monster.OrcChief, 12), new Troop(Monster.Ogre, 18), new Troop(Monster.Goblin, 40)]);
                        break;
                    default:
                        System.Diagnostics.Debug.Assert(false);
                        break;
                }

                uint exp = hero.GetExperience();
                if (exp < 5000)
                {
                    hero.IncreaseExperience(5000 - exp, true);
                }

                break;
            }
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }

    /// <summary>
    /// <c>getHeroToApplyBonusOrAwards</c> (game_campaign.cpp:505-568): the hero receiving a
    /// scenario bonus or campaign award.
    /// </summary>
    public static Heroes? GetHeroToApplyBonusOrAwards(ScenarioInfoId scenarioInfoId, Kingdom kingdom)
    {
        {
            // Final Justice / Apocalypse / Blood is Thicker: searched by portrait id.
            var targetHeroes = new Dictionary<(int CampaignId, int ScenarioId), int>
            {
                [(CampaignID.ROLAND_CAMPAIGN, 9)] = Heroes.ROLAND,
                [(CampaignID.ARCHIBALD_CAMPAIGN, 10)] = Heroes.ARCHIBALD,
                [(CampaignID.VOYAGE_HOME_CAMPAIGN, 3)] = Heroes.GALLAVANT,
            };

            if (targetHeroes.TryGetValue((scenarioInfoId.CampaignId, scenarioInfoId.ScenarioId), out int portraitId))
            {
                foreach (Heroes hero in kingdom.GetHeroes())
                {
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero.GetPortraitId() == portraitId)
                    {
                        return hero;
                    }
                }

                // game_campaign.cpp:531-534: DEBUG_LOG warning when the hero is missing.
            }
        }

        {
            // Defender / The Wayward Son / The Epic Battle: searched by race.
            var targetRaces = new Dictionary<(int CampaignId, int ScenarioId), int>
            {
                [(CampaignID.ROLAND_CAMPAIGN, 5)] = Race.SORC,
                [(CampaignID.DESCENDANTS_CAMPAIGN, 2)] = Race.SORC,
                [(CampaignID.DESCENDANTS_CAMPAIGN, 7)] = Race.SORC,
            };

            if (targetRaces.TryGetValue((scenarioInfoId.CampaignId, scenarioInfoId.ScenarioId), out int race))
            {
                foreach (Heroes hero in kingdom.GetHeroes())
                {
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero.GetRace() == race)
                    {
                        return hero;
                    }
                }

                // game_campaign.cpp:555-558: DEBUG_LOG warning when the hero is missing.
            }
        }

        // By default, bonuses and awards are applied to the best hero of the kingdom.
        return kingdom.GetBestHero();
    }

    /// <summary>
    /// <c>SetScenarioBonus</c> (game_campaign.cpp:570-667): applies a scenario bonus to every
    /// human-controlled player of the current game.
    /// </summary>
    public static void SetScenarioBonus(ScenarioInfoId scenarioInfoId, ScenarioBonusData scenarioBonus)
    {
        Players sortedPlayers = Settings.Get().GetPlayers();
        for (int index = 0; index < sortedPlayers.Count; ++index)
        {
            Player player = sortedPlayers[index];
            if (!player.IsControlHuman)
            {
                continue;
            }

            Kingdom kingdom = World.Get().GetKingdom(player.Color);

            switch (scenarioBonus.Type)
            {
                case ScenarioBonusData.RESOURCES:
                    // C++: Funds( scenarioBonus._subType, scenarioBonus._amount ) with the int32 amount
                    // converted to uint32_t and stored back into the int32 fields.
                    kingdom.AddFundsResource(new Funds(scenarioBonus.SubType, unchecked((uint)scenarioBonus.Amount)));
                    break;
                case ScenarioBonusData.ARTIFACT:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        Artifact artifact = new(scenarioBonus.SubType);

                        if (artifact.Id == Artifact.SPELL_SCROLL)
                        {
                            artifact.SetSpell(scenarioBonus.ArtifactSpellId);
                        }

                        hero.PickupArtifact(artifact);
                    }

                    break;
                }
                case ScenarioBonusData.TROOP:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        hero.GetArmy().JoinTroop(new Troop(scenarioBonus.SubType, unchecked((uint)scenarioBonus.Amount)));
                    }

                    break;
                }
                case ScenarioBonusData.SPELL:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        hero.AppendSpellToBook(scenarioBonus.SubType, true);
                    }

                    break;
                }
                case ScenarioBonusData.STARTING_RACE:
                    Players.SetPlayerRace(player.Color, scenarioBonus.SubType);
                    break;
                case ScenarioBonusData.STARTING_RACE_AND_ARMY:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        SetHeroAndArmyBonus(hero, scenarioInfoId);
                    }

                    break;
                }
                case ScenarioBonusData.SKILL_PRIMARY:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        for (int i = 0; i < scenarioBonus.Amount; ++i)
                        {
                            hero.IncreasePrimarySkill(scenarioBonus.SubType);
                        }
                    }

                    break;
                }
                case ScenarioBonusData.SKILL_SECONDARY:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(scenarioInfoId, kingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        hero.LearnSkill(scenarioBonus.SubType, scenarioBonus.Amount);
                    }

                    break;
                }
                default:
                    System.Diagnostics.Debug.Assert(false);
                    break;
            }
        }
    }

    /// <summary>
    /// <c>applyObtainedCampaignAwards</c> (game_campaign.cpp:669-767): applies only the awards
    /// that take effect at the start of a scenario (artifact, spell, carry-over troops).
    /// </summary>
    public static void ApplyObtainedCampaignAwards(ScenarioInfoId currentScenarioInfoId, IReadOnlyList<CampaignAwardData> awards)
    {
        int humanColor = Players.HumanColors();
        System.Diagnostics.Debug.Assert(PlayerColors.Count(humanColor) == 1);

        Players sortedPlayers = Settings.Get().GetPlayers();
        Kingdom humanKingdom = World.Get().GetKingdom((PlayerColor)humanColor);

        for (int i = 0; i < awards.Count; ++i)
        {
            if (currentScenarioInfoId.ScenarioId < awards[i].StartScenarioID)
            {
                continue;
            }

            switch (awards[i].Type)
            {
                case CampaignAwardData.TYPE_GET_ARTIFACT:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(currentScenarioInfoId, humanKingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        hero.PickupArtifact(new Artifact(awards[i].SubType));

                        // Some artifacts increase the Spell Power of the hero: the spell points are set to maximum.
                        hero.SetSpellPoints(Math.Max(hero.GetSpellPoints(), hero.GetMaxSpellPoints()));
                    }

                    break;
                }
                case CampaignAwardData.TYPE_GET_SPELL:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(currentScenarioInfoId, humanKingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        hero.AppendSpellToBook(awards[i].SubType, true);
                    }

                    break;
                }
                case CampaignAwardData.TYPE_DEFEAT_ENEMY_HERO:
                    for (int index = 0; index < sortedPlayers.Count; ++index)
                    {
                        Player player = sortedPlayers[index];
                        Kingdom kingdom = World.Get().GetKingdom(player.Color);
                        IReadOnlyList<Heroes> heroes = kingdom.GetHeroes();

                        for (int j = 0; j < heroes.Count; ++j)
                        {
                            System.Diagnostics.Debug.Assert(heroes[j] is not null);

                            if (heroes[j].GetID() == awards[i].SubType)
                            {
                                heroes[j].Dismiss(BattleConst.RESULT_LOSS);
                                break;
                            }
                        }
                    }

                    break;
                case CampaignAwardData.TYPE_CARRY_OVER_FORCES:
                {
                    Heroes? hero = GetHeroToApplyBonusOrAwards(currentScenarioInfoId, humanKingdom);
                    System.Diagnostics.Debug.Assert(hero is not null);

                    if (hero is not null)
                    {
                        Army heroArmy = hero.GetArmy();
                        IReadOnlyList<Troop> carryOverTroops = CampaignSaveData.Get().GetCarryOverTroops();

                        bool hasValidTroop = false;
                        foreach (Troop troop in carryOverTroops)
                        {
                            if (troop.IsValid())
                            {
                                hasValidTroop = true;
                                break;
                            }
                        }

                        if (hasValidTroop)
                        {
                            ReplaceArmy(heroArmy, carryOverTroops);
                        }
                        else
                        {
                            heroArmy.Reset();
                        }
                    }

                    break;
                }
                default:
                    break;
            }
        }
    }

    /// <summary><c>playPreviousScenarioVideo</c> (game_campaign.cpp:769-798).</summary>
    public static void PlayPreviousScenarioVideo()
    {
        CampaignSaveData saveData = CampaignSaveData.Get();
        if (saveData.IsStarting())
        {
            return;
        }

        ScenarioInfoId lastCompletedScenarioInfoId = saveData.GetLastCompletedScenarioInfoId();
        List<ScenarioData> scenarios = CampaignData.GetCampaignData(lastCompletedScenarioInfoId.CampaignId).GetAllScenarios();
        System.Diagnostics.Debug.Assert(lastCompletedScenarioInfoId.ScenarioId >= 0 && lastCompletedScenarioInfoId.ScenarioId < scenarios.Count);
        List<List<Video.VideoInfo>> videos = scenarios[lastCompletedScenarioInfoId.ScenarioId].EndScenarioVideoPlayback;

        if (videos.Count != 0)
        {
            AudioManager.ResetAudio();

            foreach (List<Video.VideoInfo> item in videos)
            {
                Video.ShowVideo(item);
            }

            AudioManager.ResetAudio();
        }
    }

    /// <summary><c>playCurrentScenarioVideo</c> (game_campaign.cpp:800-825).</summary>
    public static void PlayCurrentScenarioVideo()
    {
        CampaignSaveData saveData = CampaignSaveData.Get();
        ScenarioInfoId currentScenarioInfoId = saveData.GetCurrentScenarioInfoId();
        List<ScenarioData> scenarios = CampaignData.GetCampaignData(currentScenarioInfoId.CampaignId).GetAllScenarios();
        System.Diagnostics.Debug.Assert(currentScenarioInfoId.ScenarioId >= 0 && currentScenarioInfoId.ScenarioId < scenarios.Count);
        List<List<Video.VideoInfo>> videos = scenarios[currentScenarioInfoId.ScenarioId].StartScenarioVideoPlayback;

        if (videos.Count != 0)
        {
            AudioManager.ResetAudio();

            foreach (List<Video.VideoInfo> item in videos)
            {
                Video.ShowVideo(item);
            }

            AudioManager.ResetAudio();
        }
    }

    /// <summary>
    /// <c>Game::CompleteCampaignScenario( const bool isLoadingSaveFile )</c>
    /// (game_campaign.cpp:1159-1259): records the finished scenario, grants its awards, builds
    /// the carry-over army and returns the next game mode.
    /// </summary>
    public static GameMode CompleteCampaignScenario(bool isLoadingSaveFile)
    {
        CampaignSaveData saveData = CampaignSaveData.Get();
        CampaignData campaignData = CampaignData.GetCampaignData(saveData.GetCampaignID());

        if (!isLoadingSaveFile)
        {
            saveData.AddCurrentMapToFinished();
            saveData.AddDaysPassed(World.Get().CountDay());

            if (!campaignData.IsLastScenario(saveData.GetLastCompletedScenarioInfoId()))
            {
                // game_campaign.cpp:1174: Game::SaveCompletedCampaignScenario() belongs to the
                // save file flow (M9).
            }
        }

        ScenarioInfoId lastCompletedScenarioInfo = saveData.GetLastCompletedScenarioInfoId();
        List<CampaignAwardData> obtainableAwards = CampaignAwardData.GetCampaignAwardData(lastCompletedScenarioInfo);

        // game_campaign.cpp:1180: TODO in the reference as well: awards with 'freak' conditions.
        foreach (CampaignAwardData obtainableAward in obtainableAwards)
        {
            int awardType = obtainableAward.Type;

            if (awardType == CampaignAwardData.TYPE_DEFEAT_ENEMY_HERO)
            {
                // This award is granted only after defeating a hero in a battle.
                continue;
            }

            if (awardType == CampaignAwardData.TYPE_CARRY_OVER_FORCES)
            {
                int humanColor = Players.HumanColors();
                System.Diagnostics.Debug.Assert(PlayerColors.Count(humanColor) == 1);

                IReadOnlyList<Heroes> humanKingdomHeroes = World.Get().GetKingdom((PlayerColor)humanColor).GetHeroes();

                // The carry-over troops are taken from the hero hired least recently that is still alive.
                if (humanKingdomHeroes.Count > 0)
                {
                    Heroes hero = humanKingdomHeroes[0];
                    System.Diagnostics.Debug.Assert(hero is not null);

                    saveData.SetCarryOverTroops(hero.GetArmy());
                }
            }

            saveData.AddCampaignAward(obtainableAward.Id);

            // After adding an artifact award, check whether the artifacts can be assembled into something else.
            if (awardType == CampaignAwardData.TYPE_GET_ARTIFACT)
            {
                List<CampaignAwardData> obtainedAwards = saveData.GetObtainedCampaignAwards();
                Dictionary<int, int> artifactAwardIDs = [];
                BagArtifacts bagArtifacts = new();

                foreach (CampaignAwardData awardData in obtainedAwards)
                {
                    if (awardData.Type != CampaignAwardData.TYPE_GET_ARTIFACT)
                    {
                        continue;
                    }

                    artifactAwardIDs[awardData.SubType] = awardData.Id;
                    bagArtifacts.PushArtifact(new Artifact(awardData.SubType));
                    saveData.RemoveCampaignAward(awardData.Id);
                }

                // Add the assembled artifact's campaign award to the map.
                foreach (CampaignAwardData awardData in CampaignAwardData.GetExtraCampaignAwardData(saveData.GetCampaignID()))
                {
                    if (awardData.Type != CampaignAwardData.TYPE_GET_ARTIFACT)
                    {
                        continue;
                    }

                    artifactAwardIDs[awardData.SubType] = awardData.Id;
                }

                bagArtifacts.AssembleArtifactSetIfPossible();

                foreach (Artifact artifact in bagArtifacts)
                {
                    if (!artifact.IsValid)
                    {
                        continue;
                    }

                    if (artifactAwardIDs.TryGetValue(artifact.GetID(), out int awardId))
                    {
                        saveData.AddCampaignAward(awardId);
                    }
                }
            }
        }

        PlayPreviousScenarioVideo();

        if (campaignData.IsLastScenario(lastCompletedScenarioInfo))
        {
            // game_campaign.cpp:1270-1274: reset the audio and start the victory music before the
            // high score screen. Game::ShowCredits( false ), the rating text, the WIN.SMK
            // subtitle and the high scores screen belong to the credits / video / high scores
            // milestones (M9 / M10.2).
            AudioManager.ResetAudio();
            AudioManager.PlayMusicAsync(Mus.VICTORY, Music.PlaybackMode.RewindAndPlayInfinite);
            return GameMode.HighScoresCampaign;
        }

        ScenarioInfoId firstNextMap = CampaignData.GetScenariosAfter(lastCompletedScenarioInfo)[0];
        saveData.SetCurrentScenarioInfo(firstNextMap);
        return GameMode.SelectCampaignScenario;
    }

    /// <summary>
    /// <c>Game::startCampaignScenario( difficulty, allowToRestart, scenarioBonusId )</c>
    /// (game_campaign.cpp:1261-1371): loads the scenario map, applies the starting race, the
    /// selected bonus and the obtained campaign awards and returns the game mode for the game
    /// loop.
    /// </summary>
    public static GameMode StartCampaignScenario(int difficulty, bool allowToRestart, int? scenarioBonusId)
    {
        CampaignSaveData campaignSaveData = CampaignSaveData.Get();
        int chosenCampaignID = campaignSaveData.GetCampaignID();

        CampaignData campaignData = CampaignData.GetCampaignData(chosenCampaignID);
        ScenarioInfoId currentScenarioInfoId = campaignSaveData.GetCurrentScenarioInfoId();

        List<ScenarioData> scenarios = campaignData.GetAllScenarios();
        System.Diagnostics.Debug.Assert(scenarios.Count > currentScenarioInfoId.ScenarioId);

        ScenarioData scenario = scenarios[currentScenarioInfoId.ScenarioId];

        FileInfo mapInfo = scenario.LoadMap();

        // game_campaign.cpp:1278-1282: fixFrenchCharactersForMP2Map applies to the French
        // resources only (localization follow-up).

        CampaignData.UpdateScenarioGameplayConditions(currentScenarioInfoId, mapInfo);

        Settings conf = Settings.Get();
        conf.SetCurrentMapInfo(mapInfo);

        List<ScenarioBonusData> bonusChoices = scenario.Bonuses;
        System.Diagnostics.Debug.Assert(!scenarioBonusId.HasValue
            || (scenarioBonusId.Value >= 0 && scenarioBonusId.Value < bonusChoices.Count));

        ScenarioBonusData scenarioBonus;
        if (!scenarioBonusId.HasValue || scenarioBonusId.Value < 0 || scenarioBonusId.Value >= bonusChoices.Count)
        {
            scenarioBonus = new ScenarioBonusData();
        }
        else
        {
            scenarioBonus = bonusChoices[scenarioBonusId.Value];
        }

        // A scenario bonus related to the starting race has to be set before Players::SetStartGame().
        if (scenarioBonus.Type == ScenarioBonusData.STARTING_RACE || scenarioBonus.Type == ScenarioBonusData.STARTING_RACE_AND_ARMY)
        {
            SetScenarioBonus(currentScenarioInfoId, new ScenarioBonusData(ScenarioBonusData.STARTING_RACE, scenarioBonus.SubType, scenarioBonus.Amount));
        }

        // Betrayal scenario eliminates all obtained awards.
        if (IsBetrayalScenario(currentScenarioInfoId))
        {
            campaignSaveData.RemoveAllAwards();
        }

        // Scenario difficulty must be set before loading the map, because it is used during the map loading process.
        campaignSaveData.SetDifficulty(difficulty, campaignSaveData.IsStarting() && !allowToRestart);

        Players players = conf.GetPlayers();
        NewGameFlow.SetStartGame(players);

        conf.SetGameType(GameModes.Campaign);

        bool isSWCampaign = chosenCampaignID == CampaignID.ROLAND_CAMPAIGN || chosenCampaignID == CampaignID.ARCHIBALD_CAMPAIGN;

        if (!World.Get().LoadMapMP2(mapInfo.Filename, isSWCampaign))
        {
            // game_campaign.cpp:1348-1354: the reference shows the "Campaign Scenario loading
            // failure" / "Please make sure that campaign files are correct and present." dialog
            // (Dialog::OK) here. The dialog framework call belongs to the UI wiring.
            conf.SetCurrentMapInfo(new FileInfo());
            return GameMode.Cancel;
        }

        // The rest of the scenario bonuses are set after Players::SetStartGame().
        if (scenarioBonus.Type != ScenarioBonusData.STARTING_RACE)
        {
            SetScenarioBonus(currentScenarioInfoId, scenarioBonus);
        }

        ApplyObtainedCampaignAwards(currentScenarioInfoId, campaignSaveData.GetObtainedCampaignAwards());

        campaignSaveData.SetCurrentScenarioInfo(currentScenarioInfoId, scenarioBonusId ?? -1);

        return GameMode.StartGame;
    }

    /// <summary>
    /// <c>outputCampaignScenarioInfoInTextSupportMode( allowToRestart )</c> (game_campaign.cpp:1058-1108):
    /// the text support mode lines of the campaign dialog.
    /// </summary>
    public static List<string> OutputCampaignScenarioInfoInTextSupportMode(bool allowToRestart, GameText? text = null)
    {
        text ??= Settings.Get().Text;

        List<string> lines = [];

        CampaignSaveData campaignSaveData = CampaignSaveData.Get();
        int chosenCampaignID = campaignSaveData.GetCampaignID();
        CampaignData campaignData = CampaignData.GetCampaignData(chosenCampaignID);
        int scenarioId = campaignSaveData.GetCurrentScenarioID();
        List<ScenarioData> scenarios = campaignData.GetAllScenarios();
        ScenarioData scenario = scenarios[scenarioId];

        lines.Add("Scenario Information");
        lines.Add($"'{CampaignNames.GetCampaignName(chosenCampaignID, text)}' campaign, scenario {scenarioId + 1}: {scenario.GetScenarioName(text)}");
        lines.Add($"Description: {scenario.GetDescription(text)}");

        List<CampaignAwardData> obtainedAwards = campaignSaveData.GetObtainedCampaignAwards();
        if (obtainedAwards.Count == 0)
        {
            lines.Add("Awards: None");
        }
        else
        {
            lines.Add("Awards:");
            foreach (CampaignAwardData award in obtainedAwards)
            {
                lines.Add($"- {award.GetName(text)} : {award.GetDescription(text)}");
            }
        }

        lines.Add("Bonuses:");
        List<ScenarioBonusData> bonusChoices = scenario.Bonuses;
        foreach (ScenarioBonusData bonus in bonusChoices)
        {
            lines.Add($"- {bonus.GetName(text)} : {bonus.GetDescription(text)}");
        }

        if (bonusChoices.Count != 0)
        {
            lines.Add("-  Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_SELECT_FIRST_BONUS) + " to select the first bonus.");
        }

        if (bonusChoices.Count > 1)
        {
            lines.Add("-  Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_SELECT_SECOND_BONUS) + " to select the second bonus.");
        }

        if (bonusChoices.Count > 2)
        {
            lines.Add("-  Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_SELECT_THIRD_BONUS) + " to select the third bonus.");
        }

        if (allowToRestart)
        {
            lines.Add("Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_RESTART_SCENARIO) + " to Restart scenario.");
        }
        else
        {
            lines.Add("Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.DEFAULT_OKAY) + " to Start scenario.");
        }

        lines.Add("Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_VIEW_INTRO) + " to View Intro Video.");
        lines.Add("Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.CAMPAIGN_SELECT_DIFFICULTY) + " to Select / View Campaign Difficulty.");
        lines.Add("Press " + HotKeys.GetHotKeyNameByEventId(HotKeyEvent.DEFAULT_CANCEL) + " to Exit this dialog.");

        return lines;
    }
}

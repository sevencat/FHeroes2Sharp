using FHeroes2.Assets.Icn;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game;

/// <summary>
/// The New Game flow of <c>src/fheroes2/game/game_newgame.cpp</c>,
/// <c>src/fheroes2/game/game_scenarioinfo.cpp</c> and <c>src/fheroes2/game/game.cpp</c>
/// (<c>Game::NewStandard</c>, <c>Game::NewHotSeat</c>, <c>Game::GetRating</c>,
/// <c>Game::GetStep4Player</c>, <c>Game::SelectScenario</c>, <c>Players::SetStartGame</c>,
/// <c>Players::Init</c>, <c>Game::isSuccessionWarsCampaignPresent</c>).
/// </summary>
public static class NewGameFlow
{
    /// <summary><c>playerCountOptions</c> (game_newgame.cpp:70) and the player count modes (73-76).</summary>
    public const int PlayerCountOptions = 5;

    /// <summary>
    /// <c>GameMode</c> of the hot-seat option <paramref name="playerCountOptionIndex"/>:
    /// SELECT_SCENARIO_TWO_HUMAN_PLAYERS .. SELECT_SCENARIO_SIX_HUMAN_PLAYERS (game_newgame.cpp:73-76).
    /// </summary>
    public static GameMode GetHotSeatMode(int playerCountOptionIndex) =>
        (GameMode)((int)GameMode.SelectScenarioTwoHumanPlayers + playerCountOptionIndex);

    /// <summary>
    /// <c>Game::NewStandard</c> (game_newgame.cpp:149-157): clears the previous map info when
    /// the previous game type was a campaign and sets TYPE_STANDARD.
    /// </summary>
    public static GameMode NewStandard(Settings settings)
    {
        if (settings.IsCampaignGameType())
        {
            settings.SetCurrentMapInfo(new FileInfo());
        }

        settings.SetGameType(GameModes.Standard);
        return GameMode.SelectScenarioOneHumanPlayer;
    }

    /// <summary>
    /// <c>Game::NewBattleOnly</c> (game_newgame.cpp:159-166): sets TYPE_BATTLEONLY; the caller
    /// redraws the main menu screen (<c>drawMainMenuScreen()</c>) which belongs to the UI layer.
    /// </summary>
    public static GameMode NewBattleOnly(Settings settings)
    {
        settings.SetGameType(GameModes.BattleOnly);
        return GameMode.StartBattleOnlyMode;
    }

    /// <summary>
    /// <c>Game::NewSuccessionWarsCampaign</c> (game_newgame.cpp:179-280): resets the campaign
    /// save data and opens the campaign selection. The INTRO.SMK / CHOOSE.SMK video playback and
    /// the hot key selection (<c>CAMPAIGN_ROLAND</c> / <c>CAMPAIGN_ARCHIBALD</c>) belong to the
    /// video milestone; until then the missing-video fallback path of the reference is used
    /// (game_newgame.cpp:206-211): the Roland campaign scenario 0 is selected.
    /// </summary>
    public static GameMode NewSuccessionWarsCampaign(Settings settings)
    {
        settings.SetGameType(GameModes.Campaign);

        // TODO(video milestone): AudioManager::ResetAudio(), INTRO.SMK and the CHOOSE.SMK
        // campaign selection screen (game_newgame.cpp:188-276).

        Campaign.CampaignSaveData campaignSaveData = Campaign.CampaignSaveData.Get();
        campaignSaveData.Reset();
        campaignSaveData.SetCurrentScenarioInfo(new Campaign.ScenarioInfoId(Campaign.CampaignID.ROLAND_CAMPAIGN, 0));
        return GameMode.SelectCampaignScenario;
    }

    /// <summary>
    /// <c>Game::NewPriceOfLoyaltyCampaign</c> (game_newgame.cpp:282-...): resets the campaign save
    /// data. The IVYPOL/IVYVOY/IVYWIZ/IVYDES video selection screen belongs to the video
    /// milestone; the missing-video fallback of the reference (game_newgame.cpp:292-297) selects
    /// the Price of Loyalty campaign scenario 0.
    /// </summary>
    public static GameMode NewPriceOfLoyaltyCampaign(Settings settings)
    {
        settings.SetGameType(GameModes.Campaign);

        Campaign.CampaignSaveData campaignSaveData = Campaign.CampaignSaveData.Get();
        campaignSaveData.Reset();
        campaignSaveData.SetCurrentScenarioInfo(new Campaign.ScenarioInfoId(Campaign.CampaignID.PRICE_OF_LOYALTY_CAMPAIGN, 0));

        // TODO(video milestone): the X_IVY campaign choice screen and the intro videos.
        return GameMode.SelectCampaignScenario;
    }

    /// <summary><c>Game::NewHotSeat</c> (game_newgame.cpp:168-177).</summary>
    public static GameMode NewHotSeat(Settings settings, int playerCountOptionIndex)
    {
        if (playerCountOptionIndex < 0 || playerCountOptionIndex >= PlayerCountOptions)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCountOptionIndex));
        }

        if (settings.IsCampaignGameType())
        {
            settings.SetCurrentMapInfo(new FileInfo());
        }

        settings.SetGameType(GameModes.HotSeat);
        return GetHotSeatMode(playerCountOptionIndex);
    }

    /// <summary>
    /// <c>Game::getDifficulty</c> (game.cpp:75-83): the difficulty of non-campaign games is the
    /// settings value (campaign games use the campaign difficulty, same source here).
    /// </summary>
    public static int GetDifficulty(Settings settings) => settings.GameDifficulty();

    /// <summary><c>Game::saveDifficulty</c> (game.cpp:124-127).</summary>
    public static void SaveDifficulty(Settings settings, int difficulty) => settings.SetGameDifficulty(difficulty);

    /// <summary>
    /// <c>Game::GetRating</c> (game.cpp:358-395): 50 + the map difficulty bonus (normal +20,
    /// hard +40, expert/impossible +80) + the game difficulty bonus (normal +30, hard +50,
    /// expert +70, impossible +90).
    /// </summary>
    public static uint GetRating(Settings settings)
    {
        uint rating = 50;

        switch (settings.GetCurrentMapInfo().Difficulty)
        {
            case (int)DifficultyLevel.NORMAL:
                rating += 20;
                break;
            case (int)DifficultyLevel.HARD:
                rating += 40;
                break;
            case (int)DifficultyLevel.EXPERT:
            case (int)DifficultyLevel.IMPOSSIBLE:
                rating += 80;
                break;
            default:
                break;
        }

        switch (GetDifficulty(settings))
        {
            case (int)DifficultyLevel.NORMAL:
                rating += 30;
                break;
            case (int)DifficultyLevel.HARD:
                rating += 50;
                break;
            case (int)DifficultyLevel.EXPERT:
                rating += 70;
                break;
            case (int)DifficultyLevel.IMPOSSIBLE:
                rating += 90;
                break;
            default:
                break;
        }

        return rating;
    }

    /// <summary>
    /// <c>Game::GetStep4Player</c> (game_scenarioinfo.cpp:526-529):
    /// <c>currentId * width * maxNumOfPlayers / totalCount + ( width * ( maxNumOfPlayers - totalCount ) / ( 2 * totalCount ) )</c>.
    /// </summary>
    public static int GetStep4Player(int currentId, int width, int totalCount) =>
        (currentId * width * FileInfo.MaxNumOfPlayers / totalCount)
        + ((width * (FileInfo.MaxNumOfPlayers - totalCount)) / (2 * totalCount));

    /// <summary>
    /// <c>updatePlayers</c> (game_scenarioinfo.cpp:85-102): when more than one human player plays
    /// the first <paramref name="humanPlayerCount"/> human-capable players become pure humans.
    /// </summary>
    public static void UpdatePlayers(Players players, int humanPlayerCount)
    {
        if (humanPlayerCount < 2)
        {
            return;
        }

        int foundHumans = 0;
        for (int i = 0; i < players.Count; ++i)
        {
            Player player = players[i];
            if (player.IsControlHuman)
            {
                ++foundHumans;
                if (player.IsControlAI)
                {
                    player.Control = PlayerControl.Human;
                }
            }

            if (foundHumans == humanPlayerCount)
            {
                break;
            }
        }
    }

    /// <summary>
    /// <c>Players::SetStartGame</c> (players.cpp:471-490): every player is in game, already
    /// selected races are removed from the random race pool and remaining random races are
    /// fixed from the pool (the reference order: all non-random races removed first, then
    /// random ones replaced in player order).
    /// </summary>
    public static void SetStartGame(Players players, Func<int, int>? randomRace = null)
    {
        // players.cpp:471: the six castle races in the order they are given out.
        List<int> races = [Race.KNGT, Race.BARB, Race.SORC, Race.WRLK, Race.WZRD, Race.NECR];

        for (int i = 0; i < players.Count; ++i)
        {
            players[i].SetPlay(true);
        }

        for (int i = 0; i < players.Count; ++i)
        {
            int raceToRemove = players[i].Race;
            races.RemoveAll(race => race == raceToRemove);
        }

        randomRace ??= _ => 0;
        for (int i = 0; i < players.Count; ++i)
        {
            Player player = players[i];
            if (player.Race != Race.RAND)
            {
                continue;
            }

            if (races.Count == 0)
            {
                // players.cpp:85-88: Race::Rand() — a random race from the six (race.cpp:90-108).
                player.Race = Race.Rand();
                continue;
            }

            int raceIndex = randomRace(races.Count);
            player.Race = races[raceIndex];
            races.RemoveAt(raceIndex);
        }

        for (int i = 0; i < players.Count; ++i)
        {
            // fixMultiControl (players.cpp:66-79): CONTROL_HUMAN | CONTROL_AI becomes CONTROL_AI.
            Player player = players[i];
            if (player.Control == (PlayerControl.Human | PlayerControl.AI))
            {
                player.Control = PlayerControl.AI;
            }
        }
    }

    /// <summary>
    /// <c>Game::isSuccessionWarsCampaignPresent</c> (game_campaign.cpp:1140-1144): both original
    /// campaigns exist when their scenario map files are present (Camp1_xx.h2c / Camp2_xx.h2c).
    /// <paramref name="exists"/> answers <c>Maps::tryGetMatchingFile</c> for a file name.
    /// </summary>
    public static bool IsSuccessionWarsCampaignPresent(Func<string, bool> exists)
    {
        // Campaign::ScenarioData::isMapFilePresent (campaign_scenariodata.cpp:787-791) against
        // the Campaign 1 (Roland) and Campaign 2 (Archibald) scenario file lists
        // (campaign_scenariodata.cpp: the 8 scenarios of each original campaign).
        for (int campaign = 1; campaign <= 2; ++campaign)
        {
            for (int scenario = 1; scenario <= 8; ++scenario)
            {
                if (!exists($"Camp{campaign}_{scenario:00}.h2c"))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// <c>Game::isPriceOfLoyaltyCampaignPresent</c> (game_campaign.cpp:1146-1157): requires the
    /// X_LOADCM and X_IVY resources and the scenario map files of the four expansion campaigns.
    /// </summary>
    public static bool IsPriceOfLoyaltyCampaignPresent(IcnAssets assets, Func<string, bool> exists)
    {
        if (assets.GetImage(IcnFiles.XLoadCm, 0).Width == 0 || assets.GetImage(IcnFiles.XIvy, 0).Width == 0)
        {
            return false;
        }

        // The four expansion campaigns: Price of Loyalty, Voyage Home, Wizard's Isle, Descendants.
        for (int campaign = 3; campaign <= 6; ++campaign)
        {
            for (int scenario = 1; scenario <= 6; ++scenario)
            {
                if (!exists($"Camp{campaign}_{scenario:00}.h2c"))
                {
                    return false;
                }
            }
        }

        return true;
    }
}

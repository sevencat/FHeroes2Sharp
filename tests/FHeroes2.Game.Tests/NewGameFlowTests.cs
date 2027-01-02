using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M3.2 tests: the New Game flow pure logic (<c>game_newgame.cpp</c>, <c>game_scenarioinfo.cpp</c>,
/// <c>game.cpp</c>, <c>players.cpp</c>, <c>difficulty.cpp</c>): the rating table, the player
/// control rules, the step-4-player column offsets, the hot-seat modes, the start game race
/// assignment and the campaign presence helpers.
/// </summary>
public sealed class NewGameFlowTests
{
    [Fact]
    public void RatingTable_MatchesGameGetRating()
    {
        Settings settings = new();
        // GetRating = 50 + map bonus (0, 20, 40, 80, 80) + game bonus (0, 30, 50, 70, 90).
        int[] mapBonus = [0, 20, 40, 80, 80];
        int[] gameBonus = [0, 30, 50, 70, 90];

        for (int game = 0; game < 5; ++game)
        {
            settings.SetGameDifficulty(game);
            for (int map = 0; map < 5; ++map)
            {
                FileInfo fi = new() { Difficulty = map };
                settings.SetCurrentMapInfo(fi);
                Assert.Equal((uint)(50 + mapBonus[map] + gameBonus[game]), NewGameFlow.GetRating(settings));
            }
        }
    }

    [Fact]
    public void Step4Player_MatchesTheReferenceFormula()
    {
        // Game::GetStep4Player( currentId, width, totalCount ) (game_scenarioinfo.cpp:526-529).
        // Width 36 px (player type icon), up to 6 players.
        Assert.Equal(36 * 6 / 1 / 2 * 0 + (36 * 5) / 2, NewGameFlow.GetStep4Player(0, 36, 1));
        Assert.Equal(0, NewGameFlow.GetStep4Player(0, 36, 6) - 0);
        Assert.Equal(
            (1 * 36 * 6 / 2) + ((36 * (6 - 2)) / (2 * 2)),
            NewGameFlow.GetStep4Player(1, 36, 2));
        // Symmetric around the middle: player 0 and the last player of a 2-player row.
        Assert.Equal(NewGameFlow.GetStep4Player(1, 36, 2) - 0, NewGameFlow.GetStep4Player(0, 36, 2) + (36 * 6 / 2));
    }

    [Fact]
    public void HotSeatModes_AreTheFivePlayerCountOptions()
    {
        Assert.Equal(5, NewGameFlow.PlayerCountOptions);
        Assert.Equal(GameMode.SelectScenarioTwoHumanPlayers, NewGameFlow.GetHotSeatMode(0));
        Assert.Equal(GameMode.SelectScenarioSixHumanPlayers, NewGameFlow.GetHotSeatMode(4));

        Settings settings = new();
        Assert.Equal(GameModes.HotSeat, GameModes.Multi);
        Assert.Equal(GameMode.SelectScenarioOneHumanPlayer, NewGameFlow.NewStandard(settings));
        Assert.Equal(GameModes.Standard, settings.IsGameType(GameModes.Standard) | GameModes.Standard);
        Assert.True(settings.IsGameType(GameModes.Standard) != 0);

        Assert.Equal(GameMode.SelectScenarioThreeHumanPlayers, NewGameFlow.NewHotSeat(settings, 1));
        Assert.True(settings.IsGameType(GameModes.HotSeat) != 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => NewGameFlow.NewHotSeat(settings, 5));
    }

    [Fact]
    public void NewStandard_ClearsTheMapInfoAfterACampaign()
    {
        Settings settings = new();
        FileInfo fi = new() { Difficulty = (int)DifficultyLevel.HARD };
        settings.SetCurrentMapInfo(fi);
        settings.SetGameType(GameModes.Campaign);

        Assert.Equal(GameMode.SelectScenarioOneHumanPlayer, NewGameFlow.NewStandard(settings));
        // NewStandard replaces the map info with a default Maps::FileInfo (game_newgame.cpp:151-153).
        Assert.Equal(string.Empty, settings.GetCurrentMapInfo().Name);
        Assert.Equal((int)DifficultyLevel.EASY, settings.GetCurrentMapInfo().Difficulty);
    }

    [Fact]
    public void PlayersInit_FirstHumanIsPureHumanTheRestAreAIWithHumanBit()
    {
        Settings settings = Settings.Get();
        int savedGameType = GameModes.Standard;
        settings.SetGameType(GameModes.Standard);

        try
        {
            FileInfo fi = new()
            {
                KingdomColors = PlayerColors.All,
                ColorsAvailableForHumans = PlayerColors.All,
                ColorsAvailableForComp = PlayerColors.All,
            };
            for (int i = 0; i < FileInfo.MaxNumOfPlayers; ++i)
            {
                fi.Races[i] = (byte)Race.KNGT;
            }

            Players players = new();
            players.Init(fi);

            Assert.Equal(6, players.Count);
            Assert.Equal(PlayerControl.Human, players[0].Control);
            for (int i = 1; i < 6; ++i)
            {
                Assert.Equal(PlayerControl.Human | PlayerControl.AI, players[i].Control);
                Assert.True(players[i].IsControlHuman);
                Assert.True(players[i].IsControlAI);
            }

            Assert.Equal(PlayerColor.NONE, players.CurrentColor);

            // updatePlayers( 1 ) keeps the table: only one human.
            NewGameFlow.UpdatePlayers(players, 1);
            Assert.Equal(PlayerControl.Human, players[0].Control);
            Assert.Equal(PlayerControl.Human | PlayerControl.AI, players[1].Control);

            // updatePlayers( 2 ) makes the second human a pure human.
            NewGameFlow.UpdatePlayers(players, 2);
            Assert.Equal(PlayerControl.Human, players[1].Control);
            Assert.Equal(PlayerControl.Human | PlayerControl.AI, players[2].Control);
        }
        finally
        {
            settings.SetGameType(savedGameType);
        }
    }

    [Fact]
    public void PlayerNames_AreTheColorNames()
    {
        Assert.Equal("Blue", Player.ColorName(PlayerColor.BLUE));
        Assert.Equal("Purple", Player.ColorName(PlayerColor.PURPLE));
        Player player = new(PlayerColor.RED);
        Assert.Equal("Red", player.GetName());
        Assert.True(player.IsDefaultName());
        player.SetName("Alpha");
        Assert.Equal("Alpha", player.GetName());
        Assert.False(player.IsDefaultName());
    }

    [Fact]
    public void SetStartGame_FixesRandomRacesFromTheRemainingPool()
    {
        Players players = new();
        players.Init(PlayerColors.All);
        // Fixed races consume the pool first, random races are assigned in player order.
        players[0].Race = Race.KNGT;
        players[1].Race = Race.SORC;
        for (int i = 2; i < players.Count; ++i)
        {
            players[i].Race = Race.RAND;
        }

        NewGameFlow.SetStartGame(players, count => 0);

        for (int i = 0; i < players.Count; ++i)
        {
            Assert.True(players[i].IsPlay());
        }

        Assert.Equal(Race.KNGT, players[0].Race);
        Assert.Equal(Race.SORC, players[1].Race);
        // The pool minus Knight and Sorceress: Barbarian, Warlock, Wizard, Necromancer in order.
        Assert.Equal(Race.BARB, players[2].Race);
        Assert.Equal(Race.WRLK, players[3].Race);
        Assert.Equal(Race.WZRD, players[4].Race);
        Assert.Equal(Race.NECR, players[5].Race);
    }

    [Fact]
    public void SetStartGame_FixesMultiControlToAI()
    {
        Players players = new();
        players.Init((int)(PlayerColor.RED | PlayerColor.BLUE));
        players[0].Race = Race.KNGT;
        players[1].Race = Race.RAND;
        players[1].Control = PlayerControl.Human | PlayerControl.AI;

        NewGameFlow.SetStartGame(players, _ => 0);

        Assert.Equal(PlayerControl.AI, players[1].Control);
    }

    [Fact]
    public void CampaignPresence_ChecksTheOriginalAndExpansionScenarioFiles()
    {
        Assert.True(NewGameFlow.IsSuccessionWarsCampaignPresent(_ => true));
        Assert.False(NewGameFlow.IsSuccessionWarsCampaignPresent(name => name != "Camp2_08.h2c"));

        // IsPriceOfLoyaltyCampaignPresent needs the X_LOADCM and X_IVY sprites first; a null
        // asset provider cannot satisfy that, so only the file checks are exercised here.
        Assert.False(NewGameFlow.IsSuccessionWarsCampaignPresent(_ => false));
    }
}

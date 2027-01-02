using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game;

/// <summary><c>CONTROL_*</c> (players.h:50-55).</summary>
public static class PlayerControl
{
    public const int None = 0;
    public const int Human = 1;
    public const int AI = 4;
}

/// <summary><c>Player::HandicapStatus</c> (players.h:119-124).</summary>
public enum HandicapStatus
{
    NONE = 0,
    MILD,
    SEVERE,
}

/// <summary>
/// <c>Player</c> (fheroes2 <c>src/fheroes2/system/players.h:116-235</c>): the per-colour player
/// entry of the scenario selection dialog. Only the fields used by the New Game flow are
/// ported here (colour, race, control, friends, name, handicap, in-game flag, focus).
/// </summary>
public sealed class Player
{
    public Player(PlayerColor color)
    {
        Color = color;
        Friends = (int)color;
    }

    /// <summary><c>GetColor</c> (players.h:164-167).</summary>
    public PlayerColor Color { get; private set; }

    /// <summary><c>Player::SetColor</c> (color.h:158-161): used by the Battle-Only player setup (battle_only.cpp:274-280).</summary>
    public void SetColor(PlayerColor color) => Color = color;

    /// <summary><c>getHandicapStatus</c> / <c>setHandicapStatus</c> (players.h:197-202, players.cpp:167-177).</summary>
    public HandicapStatus HandicapStatus { get; set; } = HandicapStatus.NONE;

    /// <summary><c>GetRace</c> / <c>SetRace</c> (players.h:130-143).</summary>
    public int Race { get; set; } = Maps.Race.NONE;

    /// <summary><c>Player::SetRace</c> (players.h:139-142).</summary>
    public void SetRace(int race) => Race = race;

    /// <summary><c>GetControl</c> / <c>SetControl</c> (players.h:107-145).</summary>
    public int Control { get; set; } = PlayerControl.None;

    /// <summary><c>Player::SetControl</c> (players.h:120-123).</summary>
    public void SetControl(int control) => Control = control;

    /// <summary><c>GetFriends</c> / <c>SetFriends</c> (players.h:146-150).</summary>
    public int Friends { get; set; }

    /// <summary><c>isControlHuman</c> (players.h:110-113).</summary>
    public bool IsControlHuman => (PlayerControl.Human & GetControl()) != 0;

    /// <summary><c>isControlAI</c> (players.h:105-108).</summary>
    public bool IsControlAI => (PlayerControl.AI & GetControl()) != 0;

    /// <summary><c>SetPlay</c> (players.cpp:157-166): the ST_INGAME mode.</summary>
    public void SetPlay(bool isPlay) => _isPlay = isPlay;

    /// <summary><c>isPlay</c> (players.cpp:142-145).</summary>
    public bool IsPlay() => _isPlay;

    /// <summary><c>GetName</c> (players.cpp:101-108).</summary>
    public string GetName()
    {
        if (_name.Length != 0)
        {
            return _name;
        }

        return GetDefaultName();
    }

    /// <summary><c>GetDefaultName</c> (players.h:159-162): <c>Color::String( _color )</c>.</summary>
    public string GetDefaultName() => ColorName(Color);

    /// <summary><c>isDefaultName</c> (players.h:164-167).</summary>
    public bool IsDefaultName() => _name.Length == 0;

    /// <summary><c>SetName</c> (players.cpp:147-155).</summary>
    public void SetName(string newName)
    {
        if (newName == GetDefaultName())
        {
            _name = string.Empty;
        }
        else
        {
            _name = newName;
        }
    }

    /// <summary><c>Player::isAIAutoControlMode</c> (players.h:204-207).</summary>
    public bool IsAIAutoControlMode => _isAIAutoControlMode;

    /// <summary><c>Player::setAIAutoControlMode</c> (players.cpp:179-193).</summary>
    public void SetAIAutoControlMode(bool enable)
    {
        System.Diagnostics.Debug.Assert((Control & PlayerControl.Human) == PlayerControl.Human);

        if (enable)
        {
            _isAIAutoControlMode = enable;
        }
        else
        {
            System.Diagnostics.Debug.Assert(_isAIAutoControlMode);
        }

        _isAIAutoControlModePlanned = enable;
    }

    /// <summary><c>Player::commitAIAutoControlMode</c> (players.cpp:195-203).</summary>
    public void CommitAIAutoControlMode()
    {
        System.Diagnostics.Debug.Assert((Control & PlayerControl.Human) == PlayerControl.Human);
        System.Diagnostics.Debug.Assert(_isAIAutoControlMode);

        _isAIAutoControlMode = _isAIAutoControlModePlanned;
    }

    /// <summary><c>Player::GetControl</c> (players.cpp:127-134): <c>CONTROL_AI</c> while the AI auto control mode is active.</summary>
    public int GetControl() => _isAIAutoControlMode ? PlayerControl.AI : Control;

    private string _name = string.Empty;
    private bool _isPlay;
    private bool _isAIAutoControlMode;
    private bool _isAIAutoControlModePlanned;

    /// <summary><c>Color::String</c> (color.cpp): the default player name of a colour.</summary>
    public static string ColorName(PlayerColor color) => color switch
    {
        PlayerColor.BLUE => "Blue",
        PlayerColor.GREEN => "Green",
        PlayerColor.RED => "Red",
        PlayerColor.YELLOW => "Yellow",
        PlayerColor.ORANGE => "Orange",
        PlayerColor.PURPLE => "Purple",
        _ => "NONE",
    };
}

/// <summary>
/// <c>Players</c> (fheroes2 <c>src/fheroes2/system/players.h:237-297</c>,
/// <c>players.cpp:295-490</c>): the players of the current map.
/// </summary>
public sealed class Players
{
    /// <summary><c>playersArray</c> (players.cpp:48): the player per <c>Color::GetIndex</c> (6 = none).</summary>
    private static readonly Player?[] PlayersArray = new Player?[FileInfo.MaxNumOfPlayers + 1];

    /// <summary>The current players instance (<c>Settings::Get().GetPlayers()</c>).</summary>
    public static Players Current { get; } = new();

    private readonly List<Player> _list = [];

    /// <summary>Number of players, <c>Players::size()</c>.</summary>
    public int Count => _list.Count;

    /// <summary>The player at <paramref name="index"/>.</summary>
    public Player this[int index] => _list[index];

    /// <summary><c>Players::clear</c> (players.cpp:283-293).</summary>
    public void Clear()
    {
        _list.Clear();
        CurrentColor = PlayerColor.NONE;
        Array.Clear(PlayersArray);
    }

    /// <summary><c>Players::Get</c> (players.cpp:354-357): the player of a colour or null.</summary>
    public static Player? GetPlayer(PlayerColor color) => PlayersArray[PlayerColors.GetIndex(color)];

    /// <summary><c>Players::Set</c> (players.cpp:349-352).</summary>
    public static void Set(PlayerColor color, Player? player) => PlayersArray[PlayerColors.GetIndex(color)] = player;

    /// <summary><c>Players::isFriends</c> (players.cpp:359-363): <c>( player-&gt;GetFriends() &amp; colors ) != 0</c>.</summary>
    public static bool IsFriends(PlayerColor playerColor, int colors)
    {
        Player? player = GetPlayer(playerColor);
        return player is not null && (player.Friends & colors) != 0;
    }

    /// <summary><c>Players::GetPlayerFriends</c> (players.cpp:419-423).</summary>
    public static int GetPlayerFriends(PlayerColor color) => GetPlayer(color)?.Friends ?? 0;

    /// <summary><c>Players::GetPlayerControl</c> (players.cpp:425-429).</summary>
    public static int GetPlayerControl(PlayerColor color) => GetPlayer(color)?.GetControl() ?? PlayerControl.None;

    /// <summary><c>Players::GetPlayerRace</c> (players.cpp:431-435).</summary>
    public static int GetPlayerRace(PlayerColor color) => GetPlayer(color)?.Race ?? Maps.Race.NONE;

    /// <summary><c>Players::SetPlayerRace( const PlayerColor color, const int race )</c> (players.cpp:365-371).</summary>
    public static void SetPlayerRace(PlayerColor color, int race)
    {
        Player? player = GetPlayer(color);
        player?.SetRace(race);
    }

    /// <summary><c>Players::SetPlayerControl( const PlayerColor color, const int control )</c> (players.cpp:373-379).</summary>
    public static void SetPlayerControl(PlayerColor color, int control)
    {
        Player? player = GetPlayer(color);
        player?.SetControl(control);
    }

    /// <summary><c>Players::GetPlayerInGame</c> (players.cpp:437-441).</summary>
    public static bool GetPlayerInGame(PlayerColor color) => GetPlayer(color)?.IsPlay() ?? false;

    /// <summary><c>Players::SetPlayerInGame</c> (players.cpp:465-473).</summary>
    public static void SetPlayerInGame(PlayerColor color, bool isPlay)
    {
        Player? player = GetPlayer(color);
        player?.SetPlay(isPlay);
    }

    /// <summary><c>Players::Init( const PlayerColorsSet colors )</c> (players.cpp:295-307).</summary>
    public void Init(int colors)
    {
        Clear();
        foreach (PlayerColor color in PlayerColors.ToList(colors))
        {
            Player player = new(color);
            _list.Add(player);
            PlayersArray[PlayerColors.GetIndex(color)] = player;
        }
    }

    /// <summary>
    /// <c>Players::Init( const Maps::FileInfo &amp; fi )</c> (players.cpp:309-347): one player per
    /// kingdom colour; the race comes from the map, the control starts as AI and gets the human
    /// bit when the colour is available for humans (or is a human-only colour in a multi-player
    /// game). The first human player becomes a pure human.
    /// </summary>
    public void Init(FileInfo fi)
    {
        if (fi.KingdomColors == 0)
        {
            return;
        }

        Clear();

        bool firstFound = false;
        foreach (PlayerColor color in PlayerColors.ToList(fi.KingdomColors))
        {
            Player player = new(color)
            {
                Race = fi.KingdomRace(color),
                Control = PlayerControl.AI,
                Friends = fi.Unions[PlayerColors.GetIndex(color)] | (int)color,
            };

            if ((fi.HumanOnlyColors() & (int)color) != 0 && Settings.Get().IsGameType(GameModes.Multi) != 0)
            {
                player.Control = PlayerControl.Human;
            }
            else if ((fi.ColorsAvailableForHumans & (int)color) != 0)
            {
                player.Control |= PlayerControl.Human;
            }

            if (!firstFound && (player.Control & PlayerControl.Human) != 0)
            {
                firstFound = true;
                player.Control = PlayerControl.Human;
            }

            _list.Add(player);
            PlayersArray[PlayerColors.GetIndex(color)] = player;
        }
    }

    /// <summary><c>Players::getCurrentColor</c> (players.h:284-287).</summary>
    public PlayerColor CurrentColor { get; private set; } = PlayerColor.NONE;

    /// <summary><c>Players::setCurrentColor</c> (players.cpp:510-516): one player colour or NONE.</summary>
    public void SetCurrentColor(PlayerColor color)
    {
        System.Diagnostics.Debug.Assert(PlayerColors.Count((int)color) == 1 || color == PlayerColor.NONE);
        CurrentColor = color;
    }

    /// <summary><c>Players::GetColors( control, strong )</c> (players.cpp:383-394).</summary>
    public int GetColors(int control = 0xFF, bool strong = false)
    {
        int result = 0;
        foreach (Player player in _list)
        {
            if (control == 0xFF || (strong && player.Control == control) || (!strong && (player.Control & control) != 0))
            {
                result |= (int)player.Color;
            }
        }

        return result;
    }

    /// <summary><c>Players::GetActualColors</c> (players.cpp:409-417): the colours of players in play.</summary>
    public int GetActualColors()
    {
        int result = 0;
        foreach (Player player in _list)
        {
            if (player.IsPlay())
            {
                result |= (int)player.Color;
            }
        }

        return result;
    }

    /// <summary><c>Players::getInPlayOpponents</c> (players.cpp:443-463): players in play that are not friends of <paramref name="color"/>.</summary>
    public static List<PlayerColor> GetInPlayOpponents(PlayerColor color)
    {
        List<PlayerColor> opponentColors = [];

        Player? playerOfColor = GetPlayer(color);
        System.Diagnostics.Debug.Assert(playerOfColor is not null);
        int friends = playerOfColor?.Friends ?? 0;

        foreach (Player player in Current._list)
        {
            PlayerColor currentColor = player.Color;
            if (player.IsPlay() && (friends & (int)currentColor) == 0)
            {
                opponentColors.Add(currentColor);
            }
        }

        return opponentColors;
    }

    /// <summary><c>Players::GetCurrent</c> (players.h:268-269): the player of the current colour.</summary>
    public Player? GetCurrent() => CurrentColor == PlayerColor.NONE ? null : GetPlayer(CurrentColor);

    /// <summary><c>Players::HumanColors</c> (players.cpp:491-498): the pure human players.</summary>
    public static int HumanColors() => Current.GetColors(PlayerControl.Human, true);

    /// <summary><c>Players::FriendColors</c> (players.cpp:500-508): the friends of the current player.</summary>
    public static int FriendColors()
    {
        Player? player = Current.GetCurrent();
        return player is not null ? player.Friends : 0;
    }
}

/// <summary><c>Game::TYPE_*</c> (game.h:42-54): the game type settings.</summary>
public static class GameModes
{
    public const int Standard = 0x01;
    public const int Campaign = 0x02;
    public const int HotSeat = 0x04;
    public const int BattleOnly = 0x10;
    public const int Multi = HotSeat;
}

/// <summary>
/// <c>fheroes2::GameMode</c> (game_mode.h:25-59): the result of the game flow functions.
/// </summary>
public enum GameMode
{
    Cancel = 0,
    QuitGame,
    MainMenu,
    NewGame,
    LoadGame,
    HighScoresStandard,
    HighScoresCampaign,
    Credits,
    NewStandard,
    NewSuccessionWarsCampaign,
    NewPriceOfLoyaltyCampaign,
    NewBattleOnly,
    LoadStandard,
    LoadCampaign,
    LoadHotSeat,
    SelectScenarioOneHumanPlayer,
    SelectScenarioTwoHumanPlayers,
    SelectScenarioThreeHumanPlayers,
    SelectScenarioFourHumanPlayers,
    SelectScenarioFiveHumanPlayers,
    SelectScenarioSixHumanPlayers,
    StartGame,
    StartBattleOnlyMode,
    SaveGame,
    EndTurn,
    SelectCampaignScenario,
    CompleteCampaignScenario,
    CompleteCampaignScenarioFromLoadFile,
    EditorMainMenu,
    EditorNewMap,
    EditorLoadMap,
}

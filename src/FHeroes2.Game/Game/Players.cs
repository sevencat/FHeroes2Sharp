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
    public PlayerColor Color { get; }

    /// <summary><c>GetRace</c> / <c>SetRace</c> (players.h:130-143).</summary>
    public int Race { get; set; } = Maps.Race.NONE;

    /// <summary><c>GetControl</c> / <c>SetControl</c> (players.h:107-145).</summary>
    public int Control { get; set; } = PlayerControl.None;

    /// <summary><c>GetFriends</c> / <c>SetFriends</c> (players.h:146-150).</summary>
    public int Friends { get; set; }

    /// <summary><c>isControlHuman</c> (players.h:110-113).</summary>
    public bool IsControlHuman => (Control & PlayerControl.Human) != 0;

    /// <summary><c>isControlAI</c> (players.h:105-108).</summary>
    public bool IsControlAI => (Control & PlayerControl.AI) != 0;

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

    private string _name = string.Empty;
    private bool _isPlay;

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
    }

    /// <summary><c>Players::Init( const PlayerColorsSet colors )</c> (players.cpp:295-307).</summary>
    public void Init(int colors)
    {
        Clear();
        foreach (PlayerColor color in PlayerColors.ToList(colors))
        {
            _list.Add(new Player(color));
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
        }
    }

    /// <summary><c>Players::getCurrentColor</c> (players.h:284-287).</summary>
    public PlayerColor CurrentColor { get; private set; } = PlayerColor.NONE;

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

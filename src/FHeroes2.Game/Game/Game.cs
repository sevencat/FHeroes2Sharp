namespace FHeroes2.Game;

/// <summary>
/// <c>GameOver::*</c> condition bit flags (fheroes2 <c>src/fheroes2/game/game_over.h:42-68</c>).
/// Only the masks needed by <c>FileInfo::ConditionWins/ConditionLoss</c> and
/// <c>World::GetHeroesCondWins</c> are ported here; the game-over dialogs come with M9.
/// </summary>
public static class GameOverConst
{
    public const uint COND_NONE = 0x00000000;

    public const uint WINS_ALL = 0x00000001;
    public const uint WINS_TOWN = 0x00000002;
    public const uint WINS_HERO = 0x00000004;
    public const uint WINS_ARTIFACT = 0x00000008;
    public const uint WINS_SIDE = 0x00000010;
    public const uint WINS_GOLD = 0x00000020;
    public const uint WINS = WINS_ALL | WINS_TOWN | WINS_HERO | WINS_ARTIFACT | WINS_SIDE | WINS_GOLD;

    public const uint LOSS_ALL = 0x00000100;
    public const uint LOSS_TOWN = 0x00000200;
    public const uint LOSS_HERO = 0x00000400;
    public const uint LOSS_TIME = 0x00000800;
    public const uint LOSS_ENEMY_WINS_TOWN = 0x00010000;
    public const uint LOSS_ENEMY_WINS_ARTIFACT = 0x00020000;
    public const uint LOSS_ENEMY_WINS_GOLD = 0x00040000;
    public const uint LOSS = LOSS_ALL | LOSS_TOWN | LOSS_HERO | LOSS_TIME | LOSS_ENEMY_WINS_TOWN | LOSS_ENEMY_WINS_ARTIFACT | LOSS_ENEMY_WINS_GOLD;
    public const uint LOSS_ENEMY_WINS = LOSS_ENEMY_WINS_TOWN | LOSS_ENEMY_WINS_ARTIFACT | LOSS_ENEMY_WINS_GOLD;
}

/// <summary>
/// The <c>Game::</c> namespace (fheroes2 <c>src/fheroes2/game/game.h:105</c>,
/// <c>game.cpp:441-454</c>) as needed by <c>Kingdom</c> and <c>World</c>. The New Game flow
/// helpers live in <see cref="NewGameFlow"/>.
/// </summary>
public static class Game
{
    /// <summary><c>Game::GetLostTownDays</c> (game.cpp:441-444, <c>GameStatic::GetGameOverLostDays</c> game_static.cpp:130-133): 7.</summary>
    public static uint GetLostTownDays() => 7;

    /// <summary><c>Game::GetKingdomColors</c> (game.cpp:451-454): <c>Settings::Get().GetPlayers().GetColors()</c>.</summary>
    public static int GetKingdomColors() => Settings.Get().GetPlayers().GetColors();

    /// <summary><c>Game::maps_animation_frame</c> (game.cpp:67).</summary>
    private static uint _mapsAnimationFrame;

    /// <summary><c>Game::getAdventureMapAnimationIndex</c> (game.cpp:184-187).</summary>
    public static uint GetAdventureMapAnimationIndex() => _mapsAnimationFrame;

    /// <summary><c>Game::updateAdventureMapAnimationIndex</c> (game.cpp:189-192).</summary>
    public static void UpdateAdventureMapAnimationIndex() => ++_mapsAnimationFrame;
}

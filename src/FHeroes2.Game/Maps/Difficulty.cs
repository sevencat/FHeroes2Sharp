using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Difficulty::DifficultyLevel</c> (<c>src/fheroes2/game/difficulty.h:31-40</c>). The values match
/// the map format.
/// </summary>
public enum DifficultyLevel
{
    EASY = 0,
    NORMAL = 1,
    HARD = 2,
    EXPERT = 3,
    IMPOSSIBLE = 4,
}

/// <summary><c>Difficulty::</c> text helpers (<c>src/fheroes2/game/difficulty.cpp:39-57</c>).</summary>
public static class Difficulty
{
    /// <summary>
    /// <c>Difficulty::String( difficulty )</c> (difficulty.cpp:39-57). <paramref name="text"/> is the
    /// catalog of the <c>_()</c> calls (the reference uses the global translation state, which is
    /// <see cref="Settings.Text"/> in the port).
    /// </summary>
    public static string String(int difficulty, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return difficulty switch
        {
            (int)DifficultyLevel.EASY => text.GetText("difficulty|Easy"),
            (int)DifficultyLevel.NORMAL => text.GetText("difficulty|Normal"),
            (int)DifficultyLevel.HARD => text.GetText("difficulty|Hard"),
            (int)DifficultyLevel.EXPERT => text.GetText("difficulty|Expert"),
            (int)DifficultyLevel.IMPOSSIBLE => text.GetText("difficulty|Impossible"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Difficulty::GetDimensionDoorLimitForAI</c> (difficulty.cpp:204-219).</summary>
    public static uint GetDimensionDoorLimitForAI(int difficulty) => difficulty switch
    {
        (int)DifficultyLevel.EASY => 1,
        (int)DifficultyLevel.NORMAL => 2,
        (int)DifficultyLevel.HARD => 3,
        _ => uint.MaxValue,
    };
}

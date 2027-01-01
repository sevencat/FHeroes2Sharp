namespace FHeroes2.Game;

/// <summary>
/// Entry point of the game layer: owns world state, turn processing, AI and save games.
/// </summary>
/// <remarks>
/// C#-only layer marker; the reference has no such type (the layer corresponds to
/// <c>src/fheroes2/world/*</c>, <c>heroes/*</c>, <c>kingdom/*</c>, <c>army/*</c>, <c>castle/*</c>,
/// <c>maps/*</c> and <c>ai/*</c>).
/// </remarks>
public static class GameLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Game";
}

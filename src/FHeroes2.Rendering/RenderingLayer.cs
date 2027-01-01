namespace FHeroes2.Rendering;

/// <summary>
/// Marks the boundary of the rendering abstraction: back-end independent screen presentation and
/// text measurement. Concrete back-ends (SDL2) live in <c>FHeroes2.App</c>.
/// </summary>
/// <remarks>
/// C#-only layer marker; the reference has no such type (the layer corresponds to
/// <c>src/engine/screen.h</c> and the text helpers of <c>src/fheroes2/gui/ui_font.*</c>).
/// </remarks>
public static class RenderingLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Rendering";
}

namespace FHeroes2.Rendering;

/// <summary>
/// Marks the boundary of the rendering abstraction: back-end independent screen presentation and
/// text measurement. Concrete back-ends (SDL2) live in <c>FHeroes2.App</c>.
/// </summary>
public static class RenderingLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Rendering";
}

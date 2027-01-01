namespace FHeroes2.Core;

/// <summary>
/// Marks the boundary of the engine core: geometry, random numbers, binary IO, indexed images and
/// palettes, sprites and transform layers, PNG/BMP export, cursor themes, logging and timing.
/// This assembly has no SDL dependency so that decoding and algorithms can be tested headless.
/// </summary>
public static class CoreLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Core";
}

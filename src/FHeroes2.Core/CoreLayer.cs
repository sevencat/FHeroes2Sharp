namespace FHeroes2.Core;

/// <summary>
/// Marks the boundary of the engine core: geometry, random numbers, binary IO, indexed images and
/// palettes, sprites and transform layers, PNG/BMP export, cursor themes, logging and timing.
/// This assembly has no SDL dependency so that decoding and algorithms can be tested headless.
/// </summary>
/// <remarks>
/// C#-only layer marker; the reference has no such type (the layer corresponds to
/// <c>src/engine/image.*</c>, <c>image_palette.*</c>, <c>pal.*</c>, <c>math_base.h</c>,
/// <c>rand.*</c>, <c>serialize.*</c>, <c>screen.*</c>, <c>logging.*</c> and
/// <c>translations.cpp</c> MO catalog parsing).
/// </remarks>
public static class CoreLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Core";
}

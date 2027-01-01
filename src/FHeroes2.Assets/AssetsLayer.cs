namespace FHeroes2.Assets;

/// <summary>
/// Marks the boundary of the asset layer: AGG and H2D archives, ICN sprites and animations, TIL
/// tiles, mono cursors, bitmap fonts and localisation catalogues.
/// </summary>
/// <remarks>
/// C#-only layer marker; the reference has no such type (the layer corresponds to
/// <c>src/engine/agg_file.*</c>, <c>h2d_file.*</c>, <c>image_tool.*</c> and <c>src/fheroes2/agg/*</c>).
/// </remarks>
public static class AssetsLayer
{
    /// <summary>Name of the layer, used by the diagnostics overlay and the docs.</summary>
    public const string Name = "FHeroes2.Assets";
}

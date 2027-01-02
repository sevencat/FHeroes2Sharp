using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// The <c>Assets::</c> accessors of fheroes2 <c>src/fheroes2/game/game_assets.cpp:5922-5970</c>:
/// <c>getImage( icnId, index )</c> and <c>getTileImage( tilId, index, shapeId )</c>.
/// </summary>
/// <remarks>
/// The reference keeps one global asset store; the managed port owns the decoded assets in
/// <see cref="IcnAssets"/> and exposes the active instance here so the map rendering code can be
/// ported with the same free function signatures. The application host installs the instance
/// created from the opened <c>AssetBundle</c>.
/// </remarks>
public static class GameAssets
{
    /// <summary>The active asset store used by the map renderer; <see langword="null"/> before initialization.</summary>
    public static IcnAssets? Current { get; set; }

    private static IcnAssets Require() =>
        Current ?? throw new InvalidOperationException("The game assets are not initialized; set GameAssets.Current first.");

    /// <summary><c>Assets::getImage( icnId, index )</c> (game_assets.cpp:5922-5939).</summary>
    public static Sprite GetImage(string icnFileName, int index) => Require().GetImage(icnFileName, index);

    /// <summary>
    /// Convenience overload for the object ICN types: maps the type through
    /// <c>MP2::getIcnIdFromObjectIcnType</c> (mp2.cpp:74-184).
    /// </summary>
    public static Sprite GetImage(Mp2ObjectIcnType objectIcnType, int index) =>
        Require().GetImage(Mp2.GetIcnFileName(objectIcnType), index);

    /// <summary><c>Assets::getTileImage( tilId, index, shapeId )</c> (game_assets.cpp:5950-5970).</summary>
    public static Sprite GetTileImage(string tilFileName, int index, int shapeId = 0) =>
        Require().GetTileImage(tilFileName, index, shapeId);
}

using FHeroes2.Assets.Agg;

namespace FHeroes2.Assets;

/// <summary>
/// The loaded game archives: the base <c>heroes2.agg</c> and, optionally, the expansion
/// <c>heroes2x.agg</c> that belongs to the Price of Loyalty expansion. It is the counterpart of
/// <c>AGG::AGGInitializer</c> and <c>AGG::getDataFromAggFile</c> in fheroes2
/// <c>src/fheroes2/agg/agg.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>AGG::AGGInitializer::init</c> (agg.cpp:62-112), <c>AGG::getDataFromAggFile</c>
/// (agg.cpp:40-52), <c>AGG::isPoLResourceFilePresent</c> (agg.cpp:120-123) and the file globals
/// <c>heroes2_agg</c> / <c>heroes2x_agg</c> (agg.cpp:36-37).
/// </para>
/// <para>
/// Both archives are searched in the directories of <see cref="AssetLocator"/>. The base archive
/// must be found and valid; a missing or corrupt expansion archive only turns the Price of
/// Loyalty support off (<c>EnablePriceOfLoyaltySupport</c>), it does not fail the load.
/// </para>
/// </remarks>
public sealed class AssetBundle : IDisposable
{
    private readonly AssetArchive _base;
    private readonly AssetArchive? _expansion;
    private bool _disposed;

    private AssetBundle(AssetArchive baseArchive, AssetArchive? expansionArchive)
    {
        _base = baseArchive;
        _expansion = expansionArchive;
    }

    /// <summary>Path of the loaded <c>heroes2.agg</c>, <c>getOriginalAGGFilePath()</c> (agg.h:55-58).</summary>
    public string BaseArchivePath => _base.Path;

    /// <summary>Path of the loaded <c>heroes2x.agg</c> or <see langword="null"/>, <c>getExpansionAGGFilePath()</c>.</summary>
    public string? ExpansionArchivePath => _expansion?.Path;

    /// <summary>True when the expansion archive is loaded, <c>AGG::isPoLResourceFilePresent</c> (agg.cpp:120).</summary>
    public bool HasExpansion => _expansion is not null;

    /// <summary>Number of entries of the base archive.</summary>
    public int BaseEntryCount => _base.Count;

    /// <summary>Number of entries of the expansion archive, zero when it is missing.</summary>
    public int ExpansionEntryCount => _expansion?.Count ?? 0;

    /// <summary>
    /// Finds and opens the archives in the directories of <see cref="AssetLocator"/>, the body of
    /// <c>AGG::AGGInitializer::init</c> (agg.cpp:62-112). Returns <see langword="null"/> when no
    /// valid <c>heroes2.agg</c> was found.
    /// </summary>
    /// <param name="executablePath">Optional path whose directory is searched next to the root
    /// directories; defaults to <see cref="Environment.ProcessPath"/>.</param>
    /// <summary>
    /// Opens an explicit <c>heroes2.agg</c> path (the archive the tool or test was pointed at by
    /// the command line); the expansion <c>heroes2x.agg</c> next to it is loaded the same way as
    /// <c>AGG::isGood</c> does (agg.cpp:94-111).
    /// </summary>
    public static AssetBundle? OpenFromArchive(string baseArchivePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseArchivePath);

        AssetArchive? baseArchive = AssetArchive.Open(baseArchivePath);
        if (baseArchive is null)
        {
            return null;
        }

        string? expansionPath = ReplaceStringEnding(baseArchivePath, ".agg", "x.agg");
        AssetArchive? expansionArchive = expansionPath is not null && File.Exists(expansionPath)
            ? AssetArchive.Open(expansionPath)
            : null;

        return new AssetBundle(baseArchive, expansionArchive);
    }

    public static AssetBundle? Open(string? executablePath = null)
    {
        // agg.cpp:71-73: FindFiles( "data", ".agg", false ); return false when nothing was found.
        List<string> aggFiles = AssetLocator.FindFiles("data", ".agg", executablePath);
        if (aggFiles.Count == 0)
        {
            return null;
        }

        // agg.cpp:75-87: find the file whose name ends with "heroes2.agg" (case-insensitive).
        const string baseName = AssetLocator.BaseArchiveName;
        string? baseFilePath = null;
        string? baseLowerPath = null;

        foreach (string path in aggFiles)
        {
            if (path.Length < baseName.Length)
            {
                continue;
            }

            string lower = path.ToLowerInvariant();
            if (lower.EndsWith(baseName, StringComparison.Ordinal))
            {
                baseFilePath = path;
                baseLowerPath = lower;
                break;
            }
        }

        if (baseFilePath is null || baseLowerPath is null)
        {
            // agg.cpp:88-92: the main game resource file was not found.
            return null;
        }

        // agg.cpp:94-97: heroes2_agg.open( heroes2AggFilePath )
        AssetArchive? baseArchive = AssetArchive.Open(baseFilePath);
        if (baseArchive is null)
        {
            return null;
        }

        // agg.cpp:101-102: replace the trailing ".agg" with "x.agg" to build "heroes2x.agg".
        string expansionLowerPath = ReplaceStringEnding(baseLowerPath, ".agg", "x.agg");
        string? expansionFilePath = null;

        // agg.cpp:104-110: find the file whose lower-cased path equals that name.
        foreach (string path in aggFiles)
        {
            if (path.ToLowerInvariant() == expansionLowerPath)
            {
                expansionFilePath = path;
                break;
            }
        }

        AssetArchive? expansionArchive = null;
        if (expansionFilePath is not null)
        {
            // agg.cpp:108-111: only a successfully parsed expansion archive is kept.
            expansionArchive = AssetArchive.Open(expansionFilePath);
        }

        // agg.cpp:112: Settings::Get().EnablePriceOfLoyaltySupport( heroes2x_agg.isGood() ).
        return new AssetBundle(baseArchive, expansionArchive);
    }

    /// <summary>
    /// Returns the payload of <paramref name="key"/>, the body of <c>AGG::getDataFromAggFile</c>
    /// (agg.cpp:40-52): the expansion archive is tried first and the base archive is the fallback.
    /// </summary>
    /// <param name="ignoreExpansion">True skips the expansion archive and reads the base archive
    /// directly, the <c>ignoreExpansion</c> flag of agg.cpp:45.</param>
    public byte[] GetDataFromAggFile(string key, bool ignoreExpansion = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        // agg.cpp:45-50: !ignoreExpansion && heroes2x_agg.isGood() -> read the expansion entry.
        if (!ignoreExpansion && _expansion is not null)
        {
            byte[] expansionData = _expansion.Read(key);
            if (expansionData.Length != 0)
            {
                return expansionData;
            }
        }

        // agg.cpp:51: return heroes2_agg.read( key );
        return _base.Read(key);
    }

    /// <summary>True when the expansion archive is loaded, <c>AGG::isPoLResourceFilePresent</c> (agg.cpp:120).</summary>
    public bool IsPoLResourceFilePresent() => _expansion is not null;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _expansion?.Dispose();
        _base.Dispose();
    }

    /// <summary>
    /// <c>fheroes2::replaceStringEnding</c> (tools.cpp:136-153): replaces the trailing
    /// <paramref name="originalEnding"/> with <paramref name="correctedEnding"/> when present.
    /// </summary>
    private static string ReplaceStringEnding(string output, string originalEnding, string correctedEnding)
    {
        if (output.Length < originalEnding.Length)
        {
            return output;
        }

        if (!output.EndsWith(originalEnding, StringComparison.Ordinal))
        {
            return output;
        }

        return output[..^originalEnding.Length] + correctedEnding;
    }
}

using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.H2D;

/// <summary>
/// The H2D image store of the game, the equivalent of <c>fheroes2::h2d::H2DInitializer</c> and
/// <c>fheroes2::h2d::readImage</c> (fheroes2 <c>src/fheroes2/h2d/h2d.cpp:282-314</c>). The
/// <c>files/data/resurrection.h2d</c> file holds the newer artwork that is not part of the
/// original data, including the settings option icons (<c>hotkeys_option_icon.image</c>,
/// <c>graphics_option_icon.image</c>, <c>monocle.image</c>, <c>resolution_option_icon.image</c>).
/// </summary>
public static class H2DImages
{
    private static readonly object Sync = new();
    private static H2DReader? _reader;
    private static bool _triedOpen;

    /// <summary>Path of the H2D file found in the root directories (h2d.cpp:263-279: <c>files/data/resurrection.h2d</c>).</summary>
    public static string? FindFilePath() => AssetLocator.FindFileInDir(AssetLocator.ConcatPath("files", "data"), "resurrection.h2d", out string path) ? path : null;

    /// <summary>
    /// <c>fheroes2::h2d::readImage</c> (h2d.cpp:310-313): reads an image from the H2D file.
    /// Returns false when the H2D file is not present or the image is missing.
    /// </summary>
    public static bool ReadImage(string name, out Sprite image)
    {
        image = new Sprite(0, 0);
        H2DReader? reader = GetReader();
        return reader is not null && reader.ReadImage(name, out image);
    }

    /// <summary>True when the H2D file was found and opened (the reference throws otherwise).</summary>
    public static bool IsAvailable
    {
        get
        {
            _ = GetReader();
            return _reader is not null;
        }
    }

    /// <summary>For tests: opens an explicit H2D file (overrides the root-directory search).</summary>
    public static void OpenFile(string path)
    {
        lock (Sync)
        {
            H2DReader reader = new();
            _reader = reader.Open(path) ? reader : null;
            _triedOpen = true;
        }
    }

    /// <summary>For tests: forgets the opened file so the next call resolves it again.</summary>
    public static void Reset()
    {
        lock (Sync)
        {
            _reader = null;
            _triedOpen = false;
        }
    }

    private static H2DReader? GetReader()
    {
        lock (Sync)
        {
            if (!_triedOpen)
            {
                _triedOpen = true;
                string? path = FindFilePath();
                if (path is not null)
                {
                    H2DReader reader = new();
                    if (reader.Open(path))
                    {
                        _reader = reader;
                    }
                }
            }

            return _reader;
        }
    }
}

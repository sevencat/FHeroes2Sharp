using FHeroes2.Assets;
using FHeroes2.Assets.Agg;
using FHeroes2.Assets.Cursor;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Til;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Io;

namespace FHeroes2.AssetProbe;

/// <summary>Parsed command line of the asset probe subcommands (M0.4).</summary>
internal sealed class ProbeArguments
{
    private ProbeArguments(string command)
    {
        Command = command;
    }

    public string Command { get; }

    public List<string> Positional { get; } = [];

    public string? DataDirectory { get; private set; }

    public string? ArchivePath { get; private set; }

    public int? Limit { get; private set; }

    public string PaletteName { get; private set; } = "KB.PAL";

    /// <summary>File format of the exported images: <c>png</c> (default) or <c>bmp</c>.</summary>
    public string Format { get; private set; } = "png";

    /// <summary>
    /// Palette index used as the background of the exported sprites when the BMP format is chosen.
    /// The reference engine recommends 23; the default leaves the raw image layer visible.
    /// </summary>
    public byte? Background { get; private set; }

    public string? DiffDirectory { get; private set; }

    /// <summary>Rectangles (<c>--ignore x,y,w,h</c>) excluded from the pixel comparison.</summary>
    public List<(int X, int Y, int Width, int Height)> IgnoreRegions { get; } = [];

    public static ProbeArguments Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        ProbeArguments parsed = new(args[0].ToLowerInvariant());

        for (int i = 1; i < args.Length; ++i)
        {
            switch (args[i])
            {
                case "--data":
                    parsed.DataDirectory = NextValue(args, ref i, "--data");
                    break;

                case "--agg":
                    parsed.ArchivePath = NextValue(args, ref i, "--agg");
                    break;

                case "--limit":
                    string raw = NextValue(args, ref i, "--limit");
                    if (!int.TryParse(raw, out int limit) || limit <= 0)
                    {
                        throw new ArgumentException($"'--limit' expects a positive integer, got '{raw}'.");
                    }

                    parsed.Limit = limit;
                    break;

                case "--palette":
                    parsed.PaletteName = NextValue(args, ref i, "--palette");
                    break;

                case "--format":
                    string format = NextValue(args, ref i, "--format").ToLowerInvariant();
                    if (format is not ("png" or "bmp"))
                    {
                        throw new ArgumentException($"'--format' expects 'png' or 'bmp', got '{format}'.");
                    }

                    parsed.Format = format;
                    break;

                case "--background":
                    string rawBackground = NextValue(args, ref i, "--background");
                    if (!byte.TryParse(rawBackground, out byte background))
                    {
                        throw new ArgumentException(
                            $"'--background' expects a palette index between 0 and 255, got '{rawBackground}'.");
                    }

                    parsed.Background = background;
                    break;

                case "--diff":
                    parsed.DiffDirectory = NextValue(args, ref i, "--diff");
                    break;

                case "--ignore":
                    parsed.IgnoreRegions.Add(ParseRegion(NextValue(args, ref i, "--ignore")));
                    break;

                default:
                    parsed.Positional.Add(args[i]);
                    break;
            }
        }

        return parsed;
    }

    private static (int X, int Y, int Width, int Height) ParseRegion(string value)
    {
        string[] parts = value.Split(',');
        if (parts.Length != 4
            || !int.TryParse(parts[0], out int x)
            || !int.TryParse(parts[1], out int y)
            || !int.TryParse(parts[2], out int width)
            || !int.TryParse(parts[3], out int height)
            || width <= 0
            || height <= 0)
        {
            throw new ArgumentException($"'--ignore' expects x,y,width,height with positive size, got '{value}'.");
        }

        return (x, y, width, height);
    }

    private static string NextValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"'{option}' requires a value.");
        }

        return args[++index];
    }
}

/// <summary>
/// The asset inspection subcommands of the probe (M0.4): list, info, extract, sprites, tiles,
/// cursor and compare. They exercise the <c>FHeroes2.Assets</c> decoders (the ports of
/// <c>engine/agg_file.cpp</c>, <c>engine/image_tool.cpp</c>, <c>engine/til.cpp</c> and
/// <c>fheroes2/game/game_assets.cpp</c>) against the original <c>Heroes2.agg</c> archive.
/// </summary>
internal static class AssetProbeCommands
{
    private static readonly string[] Commands = ["list", "info", "extract", "sprites", "tiles", "cursor", "compare"];

    /// <summary>True when <paramref name="args"/> starts with one of the asset probe subcommands.</summary>
    public static bool Handles(string[] args) =>
        args.Length > 0 && Array.IndexOf(Commands, args[0].ToLowerInvariant()) >= 0;

    public static int Run(string[] args)
    {
        try
        {
            ProbeArguments arguments = ProbeArguments.Parse(args);
            return arguments.Command switch
            {
                "list" => List(arguments),
                "info" => Info(arguments),
                "extract" => Extract(arguments),
                "sprites" => ExportSprites(arguments),
                "tiles" => ExportTiles(arguments),
                "cursor" => ExportCursor(arguments),
                "compare" => Compare(arguments),
                _ => 2,
            };
        }
        catch (Exception exception) when (
            exception is ArgumentException or IOException or BinaryFormatException
                or DirectoryNotFoundException or FileNotFoundException or UnauthorizedAccessException
                or InvalidDataException)
        {
            Console.Error.WriteLine($"error: {exception.Message}");
            return 1;
        }
    }

    private static int List(ProbeArguments arguments)
    {
        using AssetArchive archive = OpenArchive(arguments);
        Console.WriteLine($"# {archive.Path}: {archive.Count} entries");

        IEnumerable<AssetEntry> entries = arguments.Limit is int limit
            ? archive.Entries.Take(limit)
            : archive.Entries;

        foreach (AssetEntry entry in entries)
        {
            Console.WriteLine($"{entry.Name}\t{entry.Offset}\t{entry.Size}");
        }

        return 0;
    }

    private static int Info(ProbeArguments arguments)
    {
        using AssetArchive archive = OpenArchive(arguments);

        ulong totalBytes = 0;
        Dictionary<string, int> byExtension = new(StringComparer.OrdinalIgnoreCase);
        foreach (AssetEntry entry in archive.Entries)
        {
            totalBytes += entry.Size;

            string extension = Path.GetExtension(entry.Name).TrimStart('.');
            byExtension[extension] = byExtension.GetValueOrDefault(extension) + 1;
        }

        Console.WriteLine($"Archive: {archive.Path}");
        Console.WriteLine($"Entries: {archive.Count}");
        Console.WriteLine($"Payload: {totalBytes} bytes");
        Console.WriteLine("Extensions:");
        foreach ((string extension, int count) in byExtension.OrderByDescending(pair => pair.Value))
        {
            Console.WriteLine($"  .{extension,-6} {count}");
        }

        return 0;
    }

    private static int Extract(ProbeArguments arguments)
    {
        if (arguments.Positional.Count != 2)
        {
            throw new ArgumentException("extract expects exactly two arguments: <NAME> <output>.");
        }

        string name = arguments.Positional[0];
        string output = arguments.Positional[1];

        using AssetArchive archive = OpenArchive(arguments);
        byte[]? data = archive.TryRead(name);
        if (data is null)
        {
            Console.Error.WriteLine($"error: '{name}' was not found in '{archive.Path}'.");
            return 3;
        }

        File.WriteAllBytes(output, data);
        Console.WriteLine($"Wrote {data.Length} bytes of '{name}' to '{Path.GetFullPath(output)}'.");
        return 0;
    }

    /// <summary>
    /// Decodes every sprite of an ICN entry, one file per sprite. PNG is the default and keeps
    /// "skip" transform entries transparent; BMP writes the 8 bit indexed raster, composed over
    /// <c>--background</c> because an indexed bitmap has no alpha channel.
    /// </summary>
    private static int ExportSprites(ProbeArguments arguments)
    {
        (string name, string outputDirectory) = ParseExportArguments(arguments, "sprites", "<NAME.ICN>");

        using AssetArchive archive = OpenArchive(arguments);
        byte[]? data = archive.TryRead(name);
        if (data is null)
        {
            Console.Error.WriteLine($"error: '{name}' was not found in '{archive.Path}'.");
            return 3;
        }

        IcnSpriteFile? icn = IcnSpriteFile.TryParse(data);
        if (icn is null)
        {
            Console.Error.WriteLine($"error: '{name}' is not a valid ICN entry.");
            return 3;
        }

        Palette palette = LoadPalette(archive, arguments.PaletteName);
        Directory.CreateDirectory(outputDirectory);

        string stem = Path.GetFileNameWithoutExtension(name);
        Console.WriteLine($"# {name}: {icn.Count} sprites, palette '{arguments.PaletteName}'");

        string extension = ExportExtension(arguments);
        for (int index = 0; index < icn.Count; ++index)
        {
            IcnHeader header = icn.Headers[index];
            Sprite sprite = icn.Sprites[index];
            string file = Path.Combine(outputDirectory, $"{stem}_{index:D3}{extension}");

            WriteSprite(file, sprite, palette, arguments);

            Console.WriteLine(string.Join(
                '\t',
                index.ToString(),
                $"{sprite.Width}x{sprite.Height}",
                $"{header.OffsetX},{header.OffsetY}",
                header.IsMonochromatic ? "mono" : "color",
                sprite.HasTransformLayer ? "transform" : "single",
                Path.GetFileName(file)));
        }

        Console.WriteLine(
            $"Wrote {icn.Count} {arguments.Format.ToUpperInvariant()} files to '{Path.GetFullPath(outputDirectory)}'.");
        return 0;
    }

    /// <summary>Decodes every tile of a TIL entry and writes it as one image per tile.</summary>
    private static int ExportTiles(ProbeArguments arguments)
    {
        (string name, string outputDirectory) = ParseExportArguments(arguments, "tiles", "<NAME.TIL>");

        using AssetArchive archive = OpenArchive(arguments);
        byte[]? data = archive.TryRead(name);
        if (data is null)
        {
            Console.Error.WriteLine($"error: '{name}' was not found in '{archive.Path}'.");
            return 3;
        }

        TilFile? til = TilFile.TryParse(data);
        if (til is null)
        {
            Console.Error.WriteLine($"error: '{name}' is not a valid TIL entry.");
            return 3;
        }

        Palette palette = LoadPalette(archive, arguments.PaletteName);
        Directory.CreateDirectory(outputDirectory);

        string stem = Path.GetFileNameWithoutExtension(name);
        Console.WriteLine($"# {name}: {til.Count} tiles of {til.Width}x{til.Height}, palette '{arguments.PaletteName}'");

        string extension = ExportExtension(arguments);
        for (int index = 0; index < til.Count; ++index)
        {
            string file = Path.Combine(outputDirectory, $"{stem}_{index:D3}{extension}");

            WriteImage(file, til.Images[index], palette, arguments);

            Console.WriteLine($"{index}\t{til.Width}x{til.Height}\t{Path.GetFileName(file)}");
        }

        Console.WriteLine(
            $"Wrote {til.Count} {arguments.Format.ToUpperInvariant()} files to '{Path.GetFullPath(outputDirectory)}'.");
        return 0;
    }

    /// <summary>
    /// Decodes a monochrome cursor entry (<c>ADVMBWnn.BMP</c>, <c>CMSEBWnn.BMP</c>,
    /// <c>SPELBWnn.BMP</c>) and writes it as one image. These archive entries are cursor bitmaps in
    /// the engine's own format, not Windows bitmaps (image_tool.cpp:438-477).
    /// </summary>
    private static int ExportCursor(ProbeArguments arguments)
    {
        (string name, string outputDirectory) = ParseExportArguments(arguments, "cursor", "<NAME.BMP>");

        using AssetArchive archive = OpenArchive(arguments);
        byte[]? data = archive.TryRead(name);
        if (data is null)
        {
            Console.Error.WriteLine($"error: '{name}' was not found in '{archive.Path}'.");
            return 3;
        }

        Sprite? cursor = MonoCursorFile.TryDecode(data);
        if (cursor is null)
        {
            Console.Error.WriteLine($"error: '{name}' is not a valid monochrome cursor entry.");
            return 3;
        }

        Palette palette = LoadPalette(archive, arguments.PaletteName);
        Directory.CreateDirectory(outputDirectory);

        int total = cursor.Width * cursor.Height;
        int opaque = cursor.Transform is null ? total : cursor.Transform.Count(entry => entry != 1);
        string stem = Path.GetFileNameWithoutExtension(name);
        string file = Path.Combine(outputDirectory, $"{stem}{ExportExtension(arguments)}");

        WriteSprite(file, cursor, palette, arguments);

        Console.WriteLine(
            $"# {name}: {cursor.Width}x{cursor.Height} monochrome cursor, palette '{arguments.PaletteName}'");
        Console.WriteLine($"{stem}\t{opaque}/{total} opaque\t{Path.GetFileName(file)}");
        Console.WriteLine(
            $"Wrote 1 {arguments.Format.ToUpperInvariant()} file to '{Path.GetFullPath(outputDirectory)}'.");
        return 0;
    }

    /// <summary>File extension of the exported images, derived from <c>--format</c>.</summary>
    private static string ExportExtension(ProbeArguments arguments) =>
        arguments.Format == "bmp" ? ".bmp" : ".png";

    /// <summary>
    /// Writes an indexed image. PNG keeps the palette colours with full alpha, BMP keeps the
    /// palette itself and the raw image layer.
    /// </summary>
    private static void WriteImage(string path, Sprite image, Palette palette, ProbeArguments arguments)
    {
        File.WriteAllBytes(
            path,
            arguments.Format == "bmp"
                ? BmpWriter.EncodeIndexed(image.Image, palette)
                : PngWriter.EncodeRgba(image.Image, palette));
    }

    /// <summary>
    /// Writes a sprite. PNG exports the transform layer as transparency, while BMP - like
    /// <c>fheroes2::Save()</c> (image_tool.cpp:140-151) - composes the sprite over
    /// <c>--background</c> (palette index 0 by default), because an indexed bitmap has no alpha.
    /// </summary>
    private static void WriteSprite(string path, Sprite sprite, Palette palette, ProbeArguments arguments)
    {
        if (arguments.Format == "bmp")
        {
            File.WriteAllBytes(path, BmpWriter.EncodeSprite(sprite, palette, arguments.Background ?? 0));
            return;
        }

        byte[] transform = sprite.Transform ?? [];
        File.WriteAllBytes(path, PngWriter.EncodeRgba(sprite.Image, palette, transform));
    }

    /// <summary>
    /// Compares two PNG files, or two directories of PNG files with matching names, pixel by
    /// pixel. Returns 0 when everything matches and 3 when a size or a pixel differs, so the tool
    /// can gate a script that checks the decoder against the reference engine output.
    /// </summary>
    private static int Compare(ProbeArguments arguments)
    {
        if (arguments.Positional.Count != 2)
        {
            throw new ArgumentException("compare expects two paths: <left> <right> [--diff <dir>] [--ignore x,y,w,h].");
        }

        string left = arguments.Positional[0];
        string right = arguments.Positional[1];
        string? diffDirectory = arguments.DiffDirectory;

        if (diffDirectory is not null)
        {
            Directory.CreateDirectory(diffDirectory);
        }

        if (Directory.Exists(left) && Directory.Exists(right))
        {
            return CompareDirectories(left, right, diffDirectory, arguments.IgnoreRegions);
        }

        if (!File.Exists(left))
        {
            throw new FileNotFoundException($"'{left}' does not exist.");
        }

        if (!File.Exists(right))
        {
            throw new FileNotFoundException($"'{right}' does not exist.");
        }

        return CompareFiles(left, right, diffDirectory, arguments.IgnoreRegions) ? 0 : 3;
    }

    private static int CompareDirectories(
        string left,
        string right,
        string? diffDirectory,
        IReadOnlyList<(int X, int Y, int Width, int Height)> ignoreRegions)
    {
        Dictionary<string, string> counterparts = new(StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.EnumerateFiles(right, "*.png", SearchOption.TopDirectoryOnly))
        {
            counterparts[Path.GetFileName(file)] = file;
        }

        string[] files = Directory
            .EnumerateFiles(left, "*.png", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length == 0)
        {
            throw new FileNotFoundException($"'{left}' contains no PNG files.");
        }

        int identical = 0;
        int different = 0;

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);

            if (!counterparts.Remove(name, out string? counterpart))
            {
                Console.WriteLine($"{name}\tmissing\tnot found in '{right}'");
                ++different;
            }
            else if (CompareFiles(file, counterpart, diffDirectory, ignoreRegions))
            {
                ++identical;
            }
            else
            {
                ++different;
            }
        }

        foreach (string name in counterparts.Keys.Order(StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($"{name}\tmissing\tnot found in '{left}'");
            ++different;
        }

        Console.WriteLine($"# {identical} identical, {different} different");
        return different == 0 ? 0 : 3;
    }

    private static bool CompareFiles(
        string leftPath,
        string rightPath,
        string? diffDirectory,
        IReadOnlyList<(int X, int Y, int Width, int Height)> ignoreRegions)
    {
        PngImage left = ReadPng(leftPath);
        PngImage right = ReadPng(rightPath);
        string name = Path.GetFileName(leftPath);

        if (left.Width != right.Width || left.Height != right.Height)
        {
            Console.WriteLine($"{name}\tsize mismatch\t{left.Width}x{left.Height} vs {right.Width}x{right.Height}");
            return false;
        }

        int differing = 0;
        int ignored = 0;
        int maxDelta = 0;
        int firstX = -1;
        int firstY = -1;
        byte[] diff = new byte[left.Rgba.Length];

        for (int y = 0; y < left.Height; ++y)
        {
            for (int x = 0; x < left.Width; ++x)
            {
                RgbaColor expected = left[x, y];
                int target = ((y * left.Width) + x) * 4;

                if (IsIgnored(ignoreRegions, x, y))
                {
                    ++ignored;
                    diff[target] = expected.R;
                    diff[target + 1] = expected.G;
                    diff[target + 2] = expected.B;
                    diff[target + 3] = expected.A;
                    continue;
                }

                RgbaColor actual = right[x, y];
                int delta = Math.Max(
                    Math.Max(Math.Abs(expected.R - actual.R), Math.Abs(expected.G - actual.G)),
                    Math.Max(Math.Abs(expected.B - actual.B), Math.Abs(expected.A - actual.A)));

                if (delta == 0)
                {
                    diff[target] = expected.R;
                    diff[target + 1] = expected.G;
                    diff[target + 2] = expected.B;
                    diff[target + 3] = expected.A;
                    continue;
                }

                ++differing;
                maxDelta = Math.Max(maxDelta, delta);

                if (firstX < 0)
                {
                    firstX = x;
                    firstY = y;
                }

                // Mark the mismatch in magenta so it stands out in an image viewer.
                diff[target] = 255;
                diff[target + 2] = 255;
                diff[target + 3] = 255;
            }
        }

        if (differing == 0)
        {
            Console.WriteLine(
                $"{name}\tidentical\t{left.Width}x{left.Height}" + (ignored > 0 ? $"\tignored {ignored} pixels" : string.Empty));
            return true;
        }

        Console.WriteLine(
            $"{name}\t{differing} of {left.Width * left.Height} pixels differ\tmax channel delta {maxDelta}\tfirst at {firstX},{firstY}"
            + (ignored > 0 ? $"\tignored {ignored} pixels" : string.Empty));

        if (diffDirectory is not null)
        {
            string file = Path.Combine(diffDirectory, $"diff_{name}");
            File.WriteAllBytes(file, PngWriter.Encode(new PngImage(left.Width, left.Height, diff)));
            Console.WriteLine($"{name}\tdiff\t{Path.GetFileName(file)}");
        }

        return false;
    }

    private static bool IsIgnored(
        IReadOnlyList<(int X, int Y, int Width, int Height)> regions,
        int x,
        int y)
    {
        foreach ((int regionX, int regionY, int width, int height) in regions)
        {
            if (x >= regionX && x < regionX + width && y >= regionY && y < regionY + height)
            {
                return true;
            }
        }

        return false;
    }

    private static PngImage ReadPng(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return PngReader.Decode(stream);
    }

    private static (string Name, string OutputDirectory) ParseExportArguments(
        ProbeArguments arguments,
        string command,
        string namePlaceholder)
    {
        if (arguments.Positional.Count != 2)
        {
            throw new ArgumentException($"{command} expects exactly two arguments: {namePlaceholder} <output-dir>.");
        }

        return (arguments.Positional[0], arguments.Positional[1]);
    }

    /// <summary>Loads the palette entry, falling back to the grayscale ramp when it is missing.</summary>
    private static Palette LoadPalette(AssetArchive archive, string paletteName)
    {
        byte[]? raw = archive.TryRead(paletteName);
        if (raw is null || raw.Length != 768)
        {
            Console.Error.WriteLine($"warning: palette '{paletteName}' was not found, falling back to grayscale.");
            return new Palette();
        }

        return Palette.FromGamePalette(raw);
    }

    private static AssetArchive OpenArchive(ProbeArguments arguments)
    {
        string? path = arguments.ArchivePath;
        if (path is null && arguments.DataDirectory is not null)
        {
            path = FindArchiveInDirectory(arguments.DataDirectory);
        }

        if (path is null)
        {
            foreach (string candidate in AssetLocator.FindFiles("data", ".agg"))
            {
                if (candidate.EndsWith(AssetLocator.BaseArchiveName, StringComparison.OrdinalIgnoreCase))
                {
                    path = candidate;
                    break;
                }
            }
        }

        if (path is null)
        {
            throw new FileNotFoundException(
                $"Unable to find '{AssetLocator.BaseArchiveName}'. Use --agg <path>, --data <dir> or set " +
                $"{AssetLocator.DataDirectoryEnvironmentVariable}.");
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Archive '{path}' does not exist.");
        }

        return AssetArchive.Open(path)
            ?? throw new InvalidDataException($"Archive '{path}' could not be opened.");
    }

    private static string? FindArchiveInDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Data directory '{directory}' does not exist.");
        }

        string[] searchDirectories = [directory, Path.Combine(directory, "Data"), Path.Combine(directory, "data")];
        foreach (string search in searchDirectories)
        {
            if (!Directory.Exists(search))
            {
                continue;
            }

            foreach (string file in Directory.EnumerateFiles(search))
            {
                if (string.Equals(Path.GetFileName(file), AssetLocator.BaseArchiveName, StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }
        }

        return null;
    }
}

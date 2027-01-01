using FHeroes2.Core.Geometry;

namespace FHeroes2.App;

/// <summary>Screen the client starts with.</summary>
public enum SceneKind
{
    Diagnostics,

    /// <summary>The main menu (<c>Game::MainMenu</c>, game_mainmenu.cpp:247).</summary>
    MainMenu,
}

/// <summary>Parsed command line of the desktop client.</summary>
/// <remarks>
/// C#-only. The reference implementation reads its settings through <c>Settings</c>
/// (<c>src/fheroes2/system/settings.cpp</c>) and has no command line of its own.
/// </remarks>
public sealed class CommandLineOptions
{
    public const int MinimumScale = 1;
    public const int MaximumScale = 4;

    private CommandLineOptions()
    {
    }

    /// <summary>Explicit game data directory passed with <c>--data</c>.</summary>
    public string? DataDirectory { get; private set; }

    /// <summary>Screen the client starts with (<c>--scene</c>).</summary>
    public SceneKind Scene { get; private set; } = SceneKind.Diagnostics;

    /// <summary>Window scale factor in logical pixels (<c>--scale</c>), 1 to 4.</summary>
    public int WindowScale { get; private set; } = 2;

    /// <summary>Start the window fullscreen (<c>--fullscreen</c>).</summary>
    public bool Fullscreen { get; private set; }

    /// <summary>Exit after rendering this many frames (<c>--smoke-frames</c>).</summary>
    public int? SmokeFrames { get; private set; }

    /// <summary>Save the logical framebuffer to this PNG file (<c>--screenshot</c>).</summary>
    public string? ScreenshotPath { get; private set; }

    /// <summary>Frame at which the screenshot is taken (<c>--screenshot-frame</c>).</summary>
    public int ScreenshotFrame { get; private set; } = 1;

    /// <summary>Synthetic cursor position in logical pixels (<c>--cursor</c>).</summary>
    public Point? Cursor { get; private set; }

    /// <summary>Initial game language (<c>--language</c>); <c>null</c> or empty selects English.</summary>
    public string? Language { get; private set; }

    public static CommandLineOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        CommandLineOptions options = new();

        for (int i = 0; i < args.Length; ++i)
        {
            switch (args[i])
            {
                case "--data":
                    options.DataDirectory = NextValue(args, ref i, "--data");
                    break;

                case "--scene":
                    string scene = NextValue(args, ref i, "--scene");
                    options.Scene = scene switch
                    {
                        "diagnostics" => SceneKind.Diagnostics,
                        "mainmenu" => SceneKind.MainMenu,
                        _ => throw new ArgumentException($"'--scene' expects 'diagnostics' or 'mainmenu', got '{scene}'."),
                    };
                    break;

                case "--scale":
                    string rawScale = NextValue(args, ref i, "--scale");
                    if (!int.TryParse(rawScale, out int scale) || scale < MinimumScale || scale > MaximumScale)
                    {
                        throw new ArgumentException(
                            $"'--scale' expects an integer between {MinimumScale} and {MaximumScale}, got '{rawScale}'.");
                    }

                    options.WindowScale = scale;
                    break;

                case "--fullscreen":
                    options.Fullscreen = true;
                    break;

                case "--smoke-frames":
                    string rawFrames = NextValue(args, ref i, "--smoke-frames");
                    if (!int.TryParse(rawFrames, out int frames) || frames <= 0)
                    {
                        throw new ArgumentException($"'--smoke-frames' expects a positive integer, got '{rawFrames}'.");
                    }

                    options.SmokeFrames = frames;
                    break;

                case "--screenshot":
                    options.ScreenshotPath = NextValue(args, ref i, "--screenshot");
                    break;

                case "--screenshot-frame":
                    string rawFrame = NextValue(args, ref i, "--screenshot-frame");
                    if (!int.TryParse(rawFrame, out int screenshotFrame) || screenshotFrame <= 0)
                    {
                        throw new ArgumentException(
                            $"'--screenshot-frame' expects a positive integer, got '{rawFrame}'.");
                    }

                    options.ScreenshotFrame = screenshotFrame;
                    break;

                case "--language":
                    options.Language = NextValue(args, ref i, "--language");
                    break;

                case "--cursor":
                    string rawCursor = NextValue(args, ref i, "--cursor");
                    string[] parts = rawCursor.Split(',');
                    if (parts.Length != 2 || !int.TryParse(parts[0], out int cx) || !int.TryParse(parts[1], out int cy))
                    {
                        throw new ArgumentException($"'--cursor' expects 'x,y', got '{rawCursor}'.");
                    }

                    options.Cursor = new Point(cx, cy);
                    break;

                default:
                    throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        return options;
    }

    private static string NextValue(string[] args, ref int index, string flag)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"'{flag}' expects a value.");
        }

        return args[++index];
    }
}

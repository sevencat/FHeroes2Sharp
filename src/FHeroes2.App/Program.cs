using System.Diagnostics;

namespace FHeroes2.App;

/// <summary>
/// Application entry point. The process parses the command line, creates the SDL2 host and runs
/// it until the window is closed or the smoke frame budget is spent.
/// </summary>
/// <remarks>
/// Counterpart of <c>main</c> in fheroes2 <c>src/fheroes2/game/fheroes2.cpp:56</c>; the reference
/// creates the hardware core, display, data and audio components and then enters
/// <c>Game::runMainGameLoop</c> (game_mainmenu.cpp:123).
/// </remarks>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] is "--help" or "-h" or "/?")
        {
            PrintUsage();
            return 0;
        }

        try
        {
            CommandLineOptions options = CommandLineOptions.Parse(args);
            using GameHost host = new(options);
            host.Run();
            return host.ExitCode;
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine($"error: {exception.Message}");
            Console.Error.WriteLine("Run 'FHeroes2Sharp --help' for the list of options.");
            return 2;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"error: {exception.Message}");
            return 1;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine(
            "FHeroes2Sharp - C# / .NET 10 port of fheroes2\n" +
            "\n" +
            "usage:\n" +
            "  FHeroes2Sharp [--scene diagnostics|mainmenu] [--scale <1..4>] [--fullscreen]\n" +
            "                [--smoke-frames <n>] [--screenshot <png>] [--screenshot-frame <n>]\n" +
            "                [--cursor <x,y>] [--language <xx>] [--data <dir>]\n" +
            "  F2 toggles the game text between the selected language and English.\n");
    }
}

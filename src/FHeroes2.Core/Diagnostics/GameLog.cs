namespace FHeroes2.Core.Diagnostics;

/// <summary>Severity of a <see cref="GameLog"/> message.</summary>
public enum GameLogLevel
{
    Debug = 0,
    Info = 1,
    Warning = 2,
    Error = 3,
    None = 4,
}

/// <summary>
/// Tiny dependency free logger. The reference implementation (fheroes2 <c>src/engine/logging.cpp</c>)
/// writes its diagnostics to <c>fheroes2.log</c>; the C# port keeps the same level idea.
/// </summary>
/// <remarks>
/// Counterpart of the <c>DEBUG_LOG</c>/<c>ERROR_LOG</c> macros in <c>src/engine/logging.h</c>
/// (line 128 and line 159); the file sink is <c>Logging::InitLog</c> (logging.cpp:117), which
/// opens <c>fheroes2.log</c> in the config directory (logging.cpp:130).
/// </remarks>
public static class GameLog
{
    private static readonly object SyncRoot = new();

    private static GameLogLevel _minimumLevel = GameLogLevel.Info;

    /// <summary>Minimum level that is written to the console.</summary>
    public static GameLogLevel MinimumLevel
    {
        get => _minimumLevel;
        set => _minimumLevel = value;
    }

    public static void Debug(string message) => Write(GameLogLevel.Debug, message);

    public static void Info(string message) => Write(GameLogLevel.Info, message);

    public static void Warn(string message) => Write(GameLogLevel.Warning, message);

    public static void Error(string message) => Write(GameLogLevel.Error, message);

    public static void Error(string message, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Write(GameLogLevel.Error, $"{message} :: {exception.GetType().Name}: {exception.Message}");
    }

    public static bool IsEnabled(GameLogLevel level) => level >= _minimumLevel && level != GameLogLevel.None;

    private static void Write(GameLogLevel level, string message)
    {
        if (!IsEnabled(level))
        {
            return;
        }

        lock (SyncRoot)
        {
            Console.WriteLine($"[{level.ToString().ToUpperInvariant(),-7}] {message}");
            if (level >= GameLogLevel.Warning)
            {
                Console.Out.Flush();
            }
        }
    }
}

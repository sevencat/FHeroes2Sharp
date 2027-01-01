using System.Diagnostics;

namespace FHeroes2.Core.Timing;

/// <summary>
/// Millisecond delay gate, the equivalent of <c>fheroes2::TimeDelay</c> in fheroes2
/// <c>src/engine/timing.h:62-110</c>.
/// </summary>
/// <remarks>
/// <c>isPassed()</c> compares <see cref="System.Diagnostics.Stopwatch.GetTimestamp"/> wall time with
/// the configured delay (timing.h:88-93: <c>passedMs &gt;= delayMs</c>). <c>reset()</c> starts the
/// count from now (timing.h:96-99) and <c>pass()</c> moves the previous time back by
/// <c>2 * _delayMs</c> so the first <c>isPassed()</c> returns true (timing.h:102-105).
/// </remarks>
public sealed class TimeDelay
{
    private long _prevTimestamp;
    private long _delayMs;

    /// <summary><c>explicit TimeDelay( const uint64_t delayMs )</c> (timing.h:67-71).</summary>
    public TimeDelay(long delayMs)
    {
        _delayMs = delayMs;
        Reset();
    }

    /// <summary><c>setDelay( const uint64_t delayMs )</c> (timing.h:73-76).</summary>
    public void SetDelay(long delayMs) => _delayMs = delayMs;

    /// <summary><c>getDelay()</c> (timing.h:78-81).</summary>
    public long Delay => _delayMs;

    /// <summary><c>isPassed()</c> (timing.h:83-86).</summary>
    public bool IsPassed() => IsPassed(_delayMs);

    /// <summary><c>isPassed( const uint64_t delayMs )</c> (timing.h:88-93).</summary>
    public bool IsPassed(long delayMs)
    {
        long elapsedMs = (long)((Stopwatch.GetTimestamp() - _prevTimestamp) * 1000.0 / Stopwatch.Frequency);
        return elapsedMs >= delayMs;
    }

    /// <summary><c>reset()</c> (timing.h:96-99): start the count from the current time.</summary>
    public void Reset() => _prevTimestamp = Stopwatch.GetTimestamp();

    /// <summary>
    /// <c>pass()</c> (timing.h:102-105): <c>_prevTime = now - 2 * _delayMs</c>, so the next
    /// <c>isPassed()</c> returns true.
    /// </summary>
    public void Pass() => _prevTimestamp = Stopwatch.GetTimestamp() - (long)(2.0 * _delayMs * Stopwatch.Frequency / 1000.0);

    /// <summary>
    /// Convenience for <c>Game::validateAnimationDelay</c> (game_delays.cpp:150-160): returns true
    /// and resets the delay when it has passed.
    /// </summary>
    public bool Validate()
    {
        if (!IsPassed())
        {
            return false;
        }

        Reset();
        return true;
    }
}

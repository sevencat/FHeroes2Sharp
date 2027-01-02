namespace FHeroes2.Core.Random;

/// <summary>
/// Portable PCG32 generator mirroring <c>Rand::PCG32</c> from <c>src/engine/rand.h</c>.
/// The exact same state transitions are used so map generation and combat rolls stay
/// reproducible with the reference implementation when seeded identically.
/// </summary>
public sealed class Pcg32
{
    /// <summary>Default seed used by the reference implementation.</summary>
    public const ulong DefaultSeed = 42;

    /// <summary>Default stream used by the reference implementation.</summary>
    public const ulong DefaultStream = 54;

    private const ulong Multiplier = 6364136223846793005UL;

    private ulong _state;
    private ulong _increment;

    public Pcg32()
        : this(DefaultSeed, DefaultStream)
    {
    }

    public Pcg32(ulong seed, ulong stream = DefaultStream)
    {
        _increment = stream;
        _state = 0;

        AdvanceState();
        _state = unchecked(_state + seed);
        AdvanceState();
    }

    public ulong Stream => _increment;

    public void SetStream(ulong stream) => _increment = stream;

    /// <summary>Produces the next raw 32-bit value in the full range.</summary>
    public uint NextUInt32()
    {
        ulong previousState = _state;
        AdvanceState();

        uint xorShifted = (uint)(((previousState >> 18) ^ previousState) >> 27);
        int rotations = (int)(previousState >> 59);

        return RotateRight(xorShifted, rotations);
    }

    /// <summary>Inclusive random value in the <c>[from, to]</c> interval.</summary>
    public uint NextInclusive(uint from, uint to)
    {
        if (from > to)
        {
            (from, to) = (to, from);
        }

        if (from == to)
        {
            return from;
        }

        uint rangeExclusive = to - from;
        if (rangeExclusive == uint.MaxValue)
        {
            return NextUInt32();
        }

        return from + UniformInInterval(rangeExclusive + 1);
    }

    /// <summary>Inclusive random value in the <c>[from, to]</c> interval.</summary>
    public int NextInclusive(int from, int to) => (int)NextInclusive((uint)from, (uint)to);

    /// <summary>Returns <see langword="true"/> with the given probability in percent (0..100).</summary>
    public bool Chance(uint percent) => percent != 0 && NextInclusive(0, 99) < percent;

    /// <summary>Fisher-Yates shuffle identically to <c>Rand::shuffle</c>.</summary>
    public void Shuffle<T>(IList<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        int last = values.Count - 1;
        if (last <= 0)
        {
            return;
        }

        for (uint remainingSwaps = (uint)last; remainingSwaps > 0; --remainingSwaps)
        {
            uint index = NextInclusive(0, remainingSwaps);
            (values[last], values[(int)index]) = (values[(int)index], values[last]);
            --last;
        }
    }

    private void AdvanceState() => _state = unchecked((_state * Multiplier) + (_increment | 1UL));

    // Reference: "Fast Random Integer Generation in an Interval" (Lemire), same rejection step as rand.cpp.
    private uint UniformInInterval(uint range)
    {
        if (range == 0)
        {
            return 0;
        }

        uint generated = NextUInt32();
        ulong mult = (ulong)generated * range;
        uint lowerPart = (uint)mult;

        if (lowerPart >= range)
        {
            return (uint)(mult >> 32);
        }

        uint discardBound = (uint)(~(range - 1)) % range;

        while (lowerPart < discardBound)
        {
            generated = NextUInt32();
            mult = (ulong)generated * range;
            lowerPart = (uint)mult;
        }

        return (uint)(mult >> 32);
    }

    private static uint RotateRight(uint value, int rotations) =>
        (value >> rotations) | (value << ((~(rotations - 1)) & 31));
}

/// <summary>
/// <c>Rand</c> (fheroes2 <c>src/engine/rand.h:160-183</c>, <c>rand.cpp:85-119</c>): the global random
/// helpers backed by the thread local <c>CurrentThreadRandomDevice()</c>. The C# port keeps one
/// <see cref="Pcg32"/> instance per thread, created from a time based seed (the reference seeds
/// its generator from std::random_device, so runs are not reproducible either).
/// </summary>
public static class Rand
{
    [ThreadStatic]
    private static Pcg32? _device;

    private static Pcg32 Device => _device ??= new Pcg32((ulong)Environment.TickCount64 ^ (ulong)Environment.CurrentManagedThreadId, (ulong)Environment.CurrentManagedThreadId + 1);

    /// <summary><c>Rand::Get( uint32_t from, uint32_t to = 0 )</c> (rand.cpp:93-100): inclusive.</summary>
    public static uint Get(uint from, uint to = 0) => Device.NextInclusive(from, to);

    /// <summary><c>Rand::Get( int from, int to )</c> template (rand.h:170).</summary>
    public static int Get(int from, int to) => Device.NextInclusive(from, to);

    /// <summary><c>Rand::GetWithSeed</c> (rand.cpp:102-110).</summary>
    public static uint GetWithSeed(uint from, uint to, uint seed)
    {
        Pcg32 gen = new(seed);
        return gen.NextInclusive(from, to);
    }

    /// <summary><c>Rand::Get( std::vector&lt;T&gt; )</c> (rand.h:137): a random element of a non-empty vector.</summary>
    public static T Get<T>(IReadOnlyList<T> values) => values[(int)Device.NextInclusive(0u, (uint)(values.Count - 1))];

    /// <summary>
    /// <c>Rand::combineSeedWithValueHash( Seed &amp; seed, const Value &amp; v )</c>
    /// (rand.h:260-265): boost-style hash combine. <c>std::hash</c> for integral values is the
    /// identity function on MSVC.
    /// </summary>
    public static void CombineSeedWithValueHash(ref uint seed, uint value)
    {
        unchecked
        {
            seed ^= value + 0x9e3779b9u + (seed << 6) + (seed >> 2);
        }
    }

    /// <summary>
    /// <c>Rand::Shuffle( std::vector&lt;T&gt; &amp; vec )</c> (rand.h:184-187) /
    /// <c>Rand::shuffle( first, last, CurrentThreadRandomDevice() )</c> (rand.h:135-158):
    /// Fisher-Yates shuffle with the thread local random device.
    /// </summary>
    public static void Shuffle<T>(IList<T> values) => Device.Shuffle(values);
}

/// <summary>
/// <c>Rand::Queue</c> (fheroes2 <c>src/engine/rand.h:224-268</c>, <c>rand.cpp:121-144</c>):
/// a weighted random picker.
/// </summary>
public sealed class RandQueue
{
    private readonly List<(int Value, uint Weight)> _items = [];

    public RandQueue(uint size = 0)
    {
        _items.Capacity = (int)size;
    }

    /// <summary><c>Rand::Queue::Push</c> (rand.h:232-239): zero weight values are ignored.</summary>
    public void Push(int value, uint weight)
    {
        if (weight == 0)
        {
            return;
        }

        _items.Add((value, weight));
    }

    /// <summary><c>Rand::Queue::Get</c> (rand.h:246-249, rand.cpp:121-144).</summary>
    public int Get() => GetInternal((uint max) => Rand.Get(0u, max));

    /// <summary><c>Rand::Queue::GetWithSeed( seed )</c> (rand.h:251-254): deterministic weighted pick.</summary>
    public int GetWithSeed(uint seed) => GetInternal((uint max) => Rand.GetWithSeed(0u, max, seed));

    /// <summary><c>Rand::Queue::Size()</c> (rand.h:241-244).</summary>
    public int Size => _items.Count;

    private int GetInternal(Func<uint, uint> randomFunc)
    {
        if (_items.Count == 0)
        {
            return 0;
        }

        uint sum = 0;
        foreach ((int _, uint weight) in _items)
        {
            sum += weight;
        }

        System.Diagnostics.Debug.Assert(sum > 0);

        uint rand = randomFunc(sum - 1);
        foreach ((int value, uint weight) in _items)
        {
            if (rand < weight)
            {
                return value;
            }

            rand -= weight;
        }

        System.Diagnostics.Debug.Assert(false);
        return 0;
    }
}

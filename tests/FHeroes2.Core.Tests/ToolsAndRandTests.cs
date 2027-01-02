using FHeroes2.Core.Random;

namespace FHeroes2.Core.Tests;

/// <summary>
/// Tests for the engine helpers added with M5.1a: <c>Rand::Queue::GetWithSeed</c>
/// (rand.h:251-254, rand.cpp:121-144) and <c>fheroes2::appendModifierToString</c>
/// (tools.cpp:168-179).
/// </summary>
public sealed class ToolsAndRandTests
{
    [Fact]
    public void RandQueue_GetWithSeed_IsDeterministicAndFollowsTheWeights()
    {
        RandQueue queue = new();
        queue.Push(10, 1);
        queue.Push(20, 2);
        queue.Push(30, 1);
        Assert.Equal(3, queue.Size);

        for (uint seed = 0; seed < 32; ++seed)
        {
            int actual = queue.GetWithSeed(seed);
            uint rand = Rand.GetWithSeed(0u, 3u, seed);
            int expected = rand < 1 ? 10 : rand < 3 ? 20 : 30;

            Assert.Equal(expected, actual);
            Assert.Equal(actual, queue.GetWithSeed(seed));
        }

        // Zero weight entries are ignored and an empty queue returns 0.
        RandQueue empty = new();
        Assert.Equal(0, empty.GetWithSeed(0));
        Assert.Equal(0, empty.Size);
    }

    [Fact]
    public void AppendModifierToString_AppendsTheSignedValue()
    {
        string? text = null;
        Tools.AppendModifierToString(ref text, 3);
        Assert.Equal(" +3", text);

        Tools.AppendModifierToString(ref text, -2);
        Assert.Equal(" +3 -2", text);

        string? zero = "x";
        Tools.AppendModifierToString(ref zero, 0);
        Assert.Equal("x0", zero);
    }
}

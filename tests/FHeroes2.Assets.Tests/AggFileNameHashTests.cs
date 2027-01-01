using FHeroes2.Assets.Agg;

namespace FHeroes2.Assets.Tests;

public sealed class AggFileNameHashTests
{
    [Fact]
    public void Compute_MatchesTheHashesStoredInTheReferenceArchive()
    {
        // These values are the 32 bit hashes stored in the name records of ref/fh2/Data/Heroes2.agg.
        Assert.Equal(0x3d7b97c7u, AggFileNameHash.Compute("KB.PAL"));
        Assert.Equal(0xfbdc2239u, AggFileNameHash.Compute("HEROES.ICN"));
        Assert.Equal(0x33adbb96u, AggFileNameHash.Compute("GROUND32.TIL"));
        Assert.Equal(0x73540d45u, AggFileNameHash.Compute("ADVMBW01.BMP"));
    }

    [Fact]
    public void Compute_IsCaseInsensitive()
    {
        Assert.Equal(AggFileNameHash.Compute("KB.PAL"), AggFileNameHash.Compute("kb.pal"));
        Assert.Equal(AggFileNameHash.Compute("Heroes.Icn"), AggFileNameHash.Compute("HEROES.ICN"));
    }

    [Fact]
    public void Compute_OfEmptyNameIsZero()
    {
        Assert.Equal(0u, AggFileNameHash.Compute(string.Empty));
        Assert.Equal(0u, AggFileNameHash.Compute(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void Compute_SingleCharacter()
    {
        // 'A' (0x41): hash = (0 << 5) + (0 >> 25) = 0; sum = 0x41; hash = 0 + 0x41 + 0x41 = 0x82.
        Assert.Equal(0x82u, AggFileNameHash.Compute("A"));
        Assert.Equal(0x82u, AggFileNameHash.Compute("a"));
    }

    [Fact]
    public void Compute_ByteOverloadMatchesTheCharOverload()
    {
        const string name = "ADVMBW01.BMP";

        Assert.Equal(
            AggFileNameHash.Compute(name),
            AggFileNameHash.Compute(System.Text.Encoding.ASCII.GetBytes(name)));
    }
}

namespace FHeroes2.Assets.Tests;

public class PlaceholderTests
{
    [Fact]
    public void Assets_layer_is_named()
    {
        Assert.Equal("FHeroes2.Assets", AssetsLayer.Name);
    }
}

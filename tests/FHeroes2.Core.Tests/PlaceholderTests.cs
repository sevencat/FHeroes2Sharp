namespace FHeroes2.Core.Tests;

public class PlaceholderTests
{
    [Fact]
    public void Core_layer_is_named()
    {
        Assert.Equal("FHeroes2.Core", CoreLayer.Name);
    }
}

namespace FHeroes2.UI.Tests;

public class PlaceholderTests
{
    [Fact]
    public void Ui_layer_is_named()
    {
        Assert.Equal("FHeroes2.UI", UiLayer.Name);
    }
}

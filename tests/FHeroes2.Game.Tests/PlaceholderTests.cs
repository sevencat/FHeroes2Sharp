namespace FHeroes2.Game.Tests;

public class PlaceholderTests
{
    [Fact]
    public void Game_layer_is_named()
    {
        Assert.Equal("FHeroes2.Game", GameLayer.Name);
    }
}

using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Unit tests for <see cref="Scrollbar"/> (fheroes2 <c>src/fheroes2/gui/ui_scrollbar.h/cpp</c>):
/// the range/index state machine, the vertical and horizontal slider positioning, the
/// move-to-position mapping and <c>generateScrollbarSlider</c>.
/// </summary>
public sealed class ScrollbarTests
{
    private static Scrollbar VerticalBar(int height = 100, int sliderHeight = 10)
    {
        Scrollbar bar = new();
        bar.SetImage(new Sprite(8, sliderHeight));
        bar.SetArea(new Rect(100, 50, 8, height));
        return bar;
    }

    [Fact]
    public void IsVertical_DependsOnTheAreaShape()
    {
        Scrollbar bar = VerticalBar();
        Assert.True(bar.IsVertical);

        bar.SetArea(new Rect(100, 50, 100, 8));
        Assert.False(bar.IsVertical);
    }

    [Fact]
    public void SetRange_SingleIndex_CentersTheSlider()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(5, 5);

        Assert.Equal(5, bar.MinIndex);
        Assert.Equal(5, bar.MaxIndex);
        Assert.Equal(5, bar.CurrentIndex);
        Assert.Equal(100 + (8 - 8) / 2, bar.X);
        Assert.Equal(50 + (100 - 10) / 2, bar.Y);
    }

    [Fact]
    public void SetRange_MultiIndex_PutsTheSliderAtTheTopLeft()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(0, 4);

        Assert.Equal(0, bar.CurrentIndex);
        Assert.Equal(100, bar.X);
        Assert.Equal(50, bar.Y);
    }

    [Fact]
    public void ForwardAndBackward_ClampToTheRange()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(0, 2);

        bar.Backward();
        Assert.Equal(0, bar.CurrentIndex);

        bar.Forward();
        Assert.Equal(1, bar.CurrentIndex);
        Assert.Equal(95, bar.Y); // 50 + 1 * 90 / 2

        bar.Forward();
        Assert.Equal(2, bar.CurrentIndex);
        Assert.Equal(140, bar.Y);

        bar.Forward();
        Assert.Equal(2, bar.CurrentIndex);
    }

    [Fact]
    public void MoveToIndex_ReturnsTrueOnlyWhenThePositionChanges()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(0, 4);

        Assert.True(bar.MoveToIndex(2));
        Assert.Equal(2, bar.CurrentIndex);
        Assert.False(bar.MoveToIndex(2));

        Assert.True(bar.MoveToIndex(99));
        Assert.Equal(4, bar.CurrentIndex);
        Assert.True(bar.MoveToIndex(-5));
        Assert.Equal(0, bar.CurrentIndex);
    }

    [Fact]
    public void MoveToIndex_SingleIndexRange_ReturnsFalseAndCenters()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(3, 3);

        Assert.False(bar.MoveToIndex(3));
        Assert.Equal(50 + 45, bar.Y);
    }

    [Fact]
    public void HorizontalBar_MovesAlongX()
    {
        Scrollbar bar = new();
        bar.SetImage(new Sprite(10, 8));
        bar.SetArea(new Rect(20, 30, 110, 8));
        bar.SetRange(0, 2);

        Assert.False(bar.IsVertical);
        Assert.True(bar.MoveToIndex(1));
        Assert.Equal(20 + 100 / 2, bar.X);
        Assert.Equal(30, bar.Y);
    }

    [Fact]
    public void MoveToPos_MapsTheCursorPositionToTheNearestIndex()
    {
        Scrollbar bar = VerticalBar();
        bar.SetRange(0, 4);

        // The slider center follows the cursor: pos = cursor - Height/2 - area.Y.
        bar.MoveToPos(new Point(104, 54)); // pos 0 -> index 0
        Assert.Equal(0, bar.CurrentIndex);

        bar.MoveToPos(new Point(104, 50 + 45)); // pos 40 -> round(4 * 40 / 90) = 2
        Assert.Equal(2, bar.CurrentIndex);

        bar.MoveToPos(new Point(104, 500)); // clamped to the length -> index 4
        Assert.Equal(4, bar.CurrentIndex);
    }

    [Fact]
    public void GenerateScrollbarSlider_AreaTooShortReturnsTheOriginal()
    {
        Sprite original = new(12, 40);
        Sprite result = Scrollbar.GenerateScrollbarSlider(original, false, 20, 4, 10, new Rect(0, 0, 12, 8), new Rect(0, 7, 12, 8));
        Assert.Same(original, result);
    }

    [Fact]
    public void GenerateScrollbarSlider_NoScrollingNeededReturnsTheOriginal()
    {
        // sliderAreaLength * elementCountPerView == sliderLength * totalElementCount: 100 * 4 == 40 * 10.
        Sprite original = new(12, 40);
        Sprite result = Scrollbar.GenerateScrollbarSlider(original, false, 100, 4, 10, new Rect(0, 0, 12, 8), new Rect(0, 7, 12, 8));
        Assert.Same(original, result);
    }
}

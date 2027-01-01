using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI;

/// <summary>
/// The scrollbar slider together with its index range, the equivalent of <c>fheroes2::Scrollbar</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_scrollbar.h:35-98</c>, <c>ui_scrollbar.cpp:29-115</c>). It is a
/// movable sprite that <see cref="ListBox{T}"/> and the dialogs draw on the display.
/// </summary>
public sealed class Scrollbar
{
    private Sprite _slider = new(0, 0);
    private Rect _area;
    private int _minIndex;
    private int _maxIndex;
    private int _currentIndex;

    /// <summary><c>Scrollbar::setImage</c> (ui_scrollbar.h:53-61): replaces the slider image.</summary>
    public void SetImage(Sprite image)
    {
        // ui_scrollbar.h:53-61: Image::operator=( std::move( image ) ) replaces the whole sprite.
        _slider = image;
    }

    /// <summary><c>Scrollbar::setArea</c> (ui_scrollbar.h:63-66).</summary>
    public void SetArea(Rect area) => _area = area;

    /// <summary><c>Scrollbar::getArea</c> (ui_scrollbar.h:90-93).</summary>
    public Rect Area => _area;

    /// <summary><c>Scrollbar::isVertical</c> (ui_scrollbar.h:95-98).</summary>
    public bool IsVertical => _area.Width < _area.Height;

    /// <summary><c>Scrollbar::currentIndex</c> (ui_scrollbar.h:79-82).</summary>
    public int CurrentIndex => _currentIndex;

    /// <summary><c>Scrollbar::minIndex</c> (ui_scrollbar.h:84-87).</summary>
    public int MinIndex => _minIndex;

    /// <summary><c>Scrollbar::maxIndex</c> (ui_scrollbar.h:89-92).</summary>
    public int MaxIndex => _maxIndex;

    public int Width => _slider.Width;

    public int Height => _slider.Height;

    public int X => _slider.OffsetX;

    public int Y => _slider.OffsetY;

    /// <summary><c>MovableSprite::setPosition</c> (ui_scrollbar.cpp uses it on the slider).</summary>
    public void SetPosition(int x, int y) => _slider.SetPosition(x, y);

    /// <summary>The slider sprite, drawn by the list (<c>_scrollbar.redraw()</c>).</summary>
    public Sprite Sprite => _slider;

    /// <summary><c>Scrollbar::setRange</c> (ui_scrollbar.cpp:29-49).</summary>
    public void SetRange(int minIndex, int maxIndex)
    {
        _minIndex = minIndex;
        _maxIndex = maxIndex;
        _currentIndex = _minIndex;

        if (_maxIndex == _minIndex)
        {
            _slider.SetPosition(_area.X + (_area.Width - Width) / 2, _area.Y + (_area.Height - Height) / 2);
        }
        else if (IsVertical)
        {
            _slider.SetPosition(_area.X + (_area.Width - Width) / 2, _area.Y);
        }
        else
        {
            _slider.SetPosition(_area.X, _area.Y + (_area.Height - Height) / 2);
        }
    }

    /// <summary><c>Scrollbar::forward</c> (ui_scrollbar.cpp:51-57).</summary>
    public void Forward()
    {
        if (_currentIndex < _maxIndex)
        {
            MoveToIndex(_currentIndex + 1);
        }
    }

    /// <summary><c>Scrollbar::backward</c> (ui_scrollbar.cpp:59-64).</summary>
    public void Backward()
    {
        if (_currentIndex > _minIndex)
        {
            MoveToIndex(_currentIndex - 1);
        }
    }

    /// <summary><c>Scrollbar::moveToIndex</c> (ui_scrollbar.cpp:66-101): returns true when the position changed.</summary>
    public bool MoveToIndex(int indexId)
    {
        int roiWidth = _area.Width - Width;
        int roiHeight = _area.Height - Height;

        if (_maxIndex == _minIndex)
        {
            // There are less elements than the list height. We set scrollbar slider to the center of scrollbar.
            _slider.SetPosition(_area.X + roiWidth / 2, _area.Y + roiHeight / 2);
            return false;
        }

        _currentIndex = Math.Clamp(indexId, _minIndex, _maxIndex);

        Point newPosition;
        if (IsVertical)
        {
            newPosition = new Point(_area.X + roiWidth / 2, _area.Y + (_currentIndex - _minIndex) * roiHeight / (_maxIndex - _minIndex));
        }
        else
        {
            newPosition = new Point(_area.X + (_currentIndex - _minIndex) * roiWidth / (_maxIndex - _minIndex), _area.Y + roiHeight / 2);
        }

        if (newPosition.X != X || newPosition.Y != Y)
        {
            // Update only on the change.
            _slider.SetPosition(newPosition.X, newPosition.Y);
            return true;
        }

        return false;
    }

    /// <summary><c>Scrollbar::moveToPos</c> (ui_scrollbar.cpp:103-118).</summary>
    public void MoveToPos(Point position)
    {
        if (_maxIndex == _minIndex)
        {
            return;
        }

        int length = IsVertical ? _area.Height - Height : _area.Width - Width;
        int pos = IsVertical
            ? Math.Clamp(position.Y - Height / 2 - _area.Y, 0, length)
            : Math.Clamp(position.X - Width / 2 - _area.X, 0, length);
        int newIndex = ((_maxIndex - _minIndex) * pos + length / 2) / length + _minIndex;

        if (newIndex != _currentIndex)
        {
            MoveToIndex(newIndex);
        }
    }

    /// <summary><c>Scrollbar::updatePosition</c> (ui_scrollbar.h:74-77).</summary>
    public bool UpdatePosition() => MoveToIndex(_currentIndex);

    /// <summary><c>Scrollbar::redraw</c> is a MovableSprite blit: draw the slider on <paramref name="output"/>.</summary>
    public void Redraw(Sprite output) => ImageOps.Blit(_slider, output, _slider.OffsetX, _slider.OffsetY);

    /// <summary>
    /// <c>fheroes2::generateScrollbarSlider</c> (ui_scrollbar.cpp:120-232): builds the slider image
    /// with a length proportional to the visible items. <c>originalSlider</c> is the unscaled
    /// slider (usually <c>SCROLL.ICN</c> frame 4).
    /// </summary>
    public static Sprite GenerateScrollbarSlider(Sprite originalSlider, bool horizontalSlider, int sliderAreaLength, int elementCountPerView,
        int totalElementCount, Rect startSliderArea, Rect middleSliderArea)
    {
        const int minimumSliderLength = 15;

        if (originalSlider.Width == 0 || originalSlider.Height == 0)
        {
            return originalSlider;
        }

        if (horizontalSlider)
        {
            if (middleSliderArea.Width < 1 || sliderAreaLength < originalSlider.Width)
            {
                return originalSlider;
            }
        }
        else
        {
            if (middleSliderArea.Height < 1 || sliderAreaLength < originalSlider.Height)
            {
                return originalSlider;
            }
        }

        int currentSliderLength = horizontalSlider ? originalSlider.Width : originalSlider.Height;

        if (sliderAreaLength * elementCountPerView == currentSliderLength * totalElementCount)
        {
            // There is no need change the slider image.
            return originalSlider;
        }

        int step = horizontalSlider ? middleSliderArea.Width : middleSliderArea.Height;
        int middleLength = (sliderAreaLength * elementCountPerView / Math.Max(elementCountPerView, totalElementCount)) - currentSliderLength;

        int width = originalSlider.Width;
        int height = originalSlider.Height;

        if (horizontalSlider)
        {
            width = Math.Max(minimumSliderLength, Math.Max(width + middleLength, startSliderArea.Width * 2));
        }
        else
        {
            height = Math.Max(minimumSliderLength, Math.Max(height + middleLength, startSliderArea.Height * 2));
        }

        Sprite output = new(0, 0);
        if (originalSlider.IsSingleLayer)
        {
            output.DisableTransformLayer();
        }

        output.Resize(width, height);
        output.Reset();

        // Copy the start slider part.
        ImageOps.Copy(originalSlider, startSliderArea.X, startSliderArea.Y, output, startSliderArea.X, startSliderArea.Y, startSliderArea.Width, startSliderArea.Height);

        if (middleLength < 0)
        {
            // The slider is shortened. Copy the rest slider part from the end.
            if (horizontalSlider)
            {
                int copyWidth = width - startSliderArea.Width;
                ImageOps.Copy(originalSlider, startSliderArea.X + originalSlider.Width - copyWidth, startSliderArea.Y, output, startSliderArea.Width, startSliderArea.Y,
                    copyWidth, startSliderArea.Height);
            }
            else
            {
                int copyHeight = height - startSliderArea.Height;
                ImageOps.Copy(originalSlider, startSliderArea.X, startSliderArea.Y + originalSlider.Height - copyHeight, output, startSliderArea.X, startSliderArea.Height,
                    startSliderArea.Width, copyHeight);
            }

            return output;
        }

        // The slider should be extended.
        int offset = horizontalSlider
            ? startSliderArea.X + startSliderArea.Width
            : startSliderArea.Y + startSliderArea.Height;

        // Draw the middle slider part.
        int middleChunkCount = middleLength / step;
        for (int i = 0; i < middleChunkCount; ++i)
        {
            if (horizontalSlider)
            {
                ImageOps.Copy(originalSlider, middleSliderArea.X, middleSliderArea.Y, output, offset, startSliderArea.Y, middleSliderArea.Width, middleSliderArea.Height);
                offset += middleSliderArea.Width;
            }
            else
            {
                ImageOps.Copy(originalSlider, middleSliderArea.X, middleSliderArea.Y, output, startSliderArea.X, offset, middleSliderArea.Width, middleSliderArea.Height);
                offset += middleSliderArea.Height;
            }
        }

        // Draw leftovers of the middle part.
        int leftover = middleLength - middleChunkCount * step;
        if (leftover > 0)
        {
            if (horizontalSlider)
            {
                ImageOps.Copy(originalSlider, middleSliderArea.X, middleSliderArea.Y, output, offset, startSliderArea.Y, leftover, middleSliderArea.Height);
                offset += leftover;
            }
            else
            {
                ImageOps.Copy(originalSlider, middleSliderArea.X, middleSliderArea.Y, output, startSliderArea.X, offset, middleSliderArea.Width, leftover);
                offset += leftover;
            }
        }

        // Copy the end part.
        if (horizontalSlider)
        {
            ImageOps.Copy(originalSlider, startSliderArea.X + startSliderArea.Width, startSliderArea.Y, output, offset, startSliderArea.Y,
                originalSlider.Width - startSliderArea.Width, startSliderArea.Height);
        }
        else
        {
            ImageOps.Copy(originalSlider, startSliderArea.X, startSliderArea.Y + startSliderArea.Height, output, startSliderArea.X, offset, startSliderArea.Width,
                originalSlider.Height - startSliderArea.Height);
        }

        return output;
    }
}

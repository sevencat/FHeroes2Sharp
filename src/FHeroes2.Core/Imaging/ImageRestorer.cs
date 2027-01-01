using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// Saves a region of an image and restores it on <see cref="Restore"/> or dispose, the equivalent
/// of <c>fheroes2::ImageRestorer</c> in fheroes2 <c>src/engine/image.h:184-236</c> and
/// <c>src/engine/image.cpp:665-760</c>.
/// </summary>
/// <remarks>
/// The copy keeps the layer kind of the restored image: when the image is single layer the backup
/// is single layer too (image.cpp:672-675 / 691-694), otherwise both layers are copied.
/// </remarks>
public sealed class ImageRestorer : IDisposable
{
    private readonly Sprite _image;
    private Sprite _copy;
    private bool _isRestored;

    /// <summary><c>ImageRestorer( Image &amp; image )</c> (image.cpp:665-680): restores the whole image.</summary>
    public ImageRestorer(Sprite image)
        : this(image, 0, 0, 0, 0, wholeImage: true)
    {
    }

    /// <summary>
    /// <c>ImageRestorer( Image &amp; image, x, y, width, height )</c> (image.cpp:682-699): restores
    /// the given region. The rectangle is clipped once (image.cpp:720-760 <c>_updateRoi</c>).
    /// </summary>
    public ImageRestorer(Sprite image, int x, int y, int width, int height)
        : this(image, x, y, width, height, wholeImage: false)
    {
    }

    private ImageRestorer(Sprite image, int x, int y, int width, int height, bool wholeImage)
    {
        ArgumentNullException.ThrowIfNull(image);

        _image = image;

        if (wholeImage)
        {
            _X = 0;
            _Y = 0;
            _Width = image.Width;
            _Height = image.Height;
        }
        else
        {
            _X = x;
            _Y = y;
            _Width = width;
            _Height = height;
        }

        UpdateRoi();

        _copy = new Sprite(0, 0);
        if (image.IsSingleLayer)
        {
            // image.cpp:672-675 / 691-694: the backup of a single layer image is single layer too.
            _copy.DisableTransformLayer();
        }

        _copy.Resize(_Width, _Height);
        ImageOps.Copy(image, _X, _Y, _copy, 0, 0, _Width, _Height);
    }

    /// <summary>X of the restored rectangle (<c>_x</c>, image.h:207-210).</summary>
    public int X => _X;

    /// <summary>Y of the restored rectangle (<c>_y</c>, image.h:212-215).</summary>
    public int Y => _Y;

    /// <summary>Width of the restored rectangle (<c>_width</c>, image.h:217-220).</summary>
    public int Width => _Width;

    /// <summary>Height of the restored rectangle (<c>_height</c>, image.h:222-225).</summary>
    public int Height => _Height;

    /// <summary><c>rect()</c> (image.h:227-230).</summary>
    public Rect Rect => new(_X, _Y, _Width, _Height);

    /// <summary>
    /// <c>update( x, y, width, height )</c> (image.cpp:701-712): re-captures the region from the
    /// image.
    /// </summary>
    public void Update(int x, int y, int width, int height)
    {
        _isRestored = false;
        _X = x;
        _Y = y;
        _Width = width;
        _Height = height;
        UpdateRoi();

        _copy.Resize(_Width, _Height);
        ImageOps.Copy(_image, _X, _Y, _copy, 0, 0, _Width, _Height);
    }

    /// <summary><c>restore()</c> (image.cpp:714-718): copies the backup back into the image.</summary>
    public void Restore()
    {
        _isRestored = true;
        ImageOps.Copy(_copy, 0, 0, _image, _X, _Y, _Width, _Height);
    }

    /// <summary><c>reset()</c> (image.h:232-235): marks the region as restored without copying.</summary>
    public void Reset() => _isRestored = true;

    /// <summary>The destructor of image.h:192-198 restores a region that was not restored yet.</summary>
    public void Dispose()
    {
        if (!_isRestored)
        {
            Restore();
        }
    }

    /// <summary><c>_updateRoi</c> (image.cpp:720-760): clamps the rectangle to the non-negative area.</summary>
    private void UpdateRoi()
    {
        if (_Width < 0)
        {
            _Width = 0;
        }

        if (_Height < 0)
        {
            _Height = 0;
        }

        if (_X < 0)
        {
            int offset = -_X;
            _X = 0;
            _Width = _Width < offset ? 0 : _Width - offset;
        }

        if (_Y < 0)
        {
            int offset = -_Y;
            _Y = 0;
            _Height = _Height < offset ? 0 : _Height - offset;
        }

        if (_X >= _image.Width || _Y >= _image.Height)
        {
            _X = 0;
            _Y = 0;
            _Width = 0;
            _Height = 0;
            return;
        }

        if (_X + _Width > _image.Width)
        {
            int offsetX = _X + _Width - _image.Width;
            if (offsetX >= _Width)
            {
                _X = 0;
                _Y = 0;
                _Width = 0;
                _Height = 0;
                return;
            }

            _Width -= offsetX;
        }

        if (_Y + _Height > _image.Height)
        {
            int offsetY = _Y + _Height - _image.Height;
            if (offsetY >= _Height)
            {
                _X = 0;
                _Y = 0;
                _Width = 0;
                _Height = 0;
                return;
            }

            _Height -= offsetY;
        }
    }

    private int _X;
    private int _Y;
    private int _Width;
    private int _Height;
}

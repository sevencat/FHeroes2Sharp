namespace FHeroes2.Core.Imaging;

/// <summary>
/// An image with a screen position and an optional second byte layer, the equivalent of
/// <c>fheroes2::Sprite</c> (fheroes2 <c>src/engine/image.h:128</c>).
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>fheroes2::Image</c> (<c>src/engine/image.h:36</c>), its <c>image</c> layer
/// (image.h:71), its <c>transform</c> layer (image.h:75), <c>singleLayer()</c> (image.h:105),
/// <c>_disableTransformLayer()</c> (image.h:112) and <c>Sprite</c> (image.h:128, with the offset
/// accessors <c>x()</c>/<c>y()</c> at image.h:166-174).
/// </para>
/// <para>
/// The transform values are decoded straight from the ICN data (see
/// <c>FHeroes2.Assets.Icn.IcnSpriteDecoder</c>): <c>0</c> copies <see cref="Image"/>,
/// <c>1</c> leaves the destination untouched and every other value is an index into
/// <see cref="PaletteTransformTable"/>. A sprite whose transform layer is unused stores
/// <see langword="null"/> in <see cref="Transform"/>, mirroring
/// <c>fheroes2::Image::_disableTransformLayer()</c>.
/// </para>
/// </remarks>
public sealed class Sprite
{
    /// <summary>
    /// Creates an empty sprite of <paramref name="width"/> x <paramref name="height"/> with the
    /// screen offset (<paramref name="offsetX"/>, <paramref name="offsetY"/>), the constructor
    /// <c>Sprite( width, height, x, y )</c> at image.h:132.
    /// </summary>
    public Sprite(int width, int height, int offsetX = 0, int offsetY = 0)
        : this(new PixelBuffer(width, height), offsetX, offsetY, new byte[checked(width * height)])
    {
    }

    /// <summary>Wraps an existing image and transform layer, the copy constructor at image.h:143.</summary>
    public Sprite(PixelBuffer image, int offsetX = 0, int offsetY = 0, byte[]? transform = null)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (transform is not null && transform.Length != image.Width * image.Height)
        {
            throw new ArgumentException(
                $"A transform layer needs {image.Width * image.Height} bytes but {transform.Length} were provided.",
                nameof(transform));
        }

        Image = image;
        OffsetX = offsetX;
        OffsetY = offsetY;
        Transform = transform;
    }

    /// <summary>The indexed image layer, <c>Image::image()</c> (image.h:71).</summary>
    public PixelBuffer Image { get; private set; }

    /// <summary>
    /// The transform layer, or <see langword="null"/> when every pixel is copied verbatim
    /// (the original engine calls this a "single layer" image, image.h:105-115).
    /// </summary>
    public byte[]? Transform { get; private set; }

    /// <summary>Horizontal offset of the sprite anchor, as stored in the ICN header, <c>Sprite::_x</c> (image.h:179).</summary>
    public int OffsetX { get; private set; }

    /// <summary>Vertical offset of the sprite anchor, as stored in the ICN header, <c>Sprite::_y</c> (image.h:180).</summary>
    public int OffsetY { get; private set; }

    /// <summary>
    /// <c>Sprite::setPosition( x, y )</c> (image.h:176, image.cpp:659-663): moves the sprite anchor.
    /// </summary>
    public void SetPosition(int x, int y)
    {
        OffsetX = x;
        OffsetY = y;
    }

    public int Width => Image.Width;

    public int Height => Image.Height;

    /// <summary>True when the transform layer was dropped, <c>fheroes2::Image::singleLayer()</c> (image.h:105).</summary>
    public bool IsSingleLayer => Transform is null;

    /// <summary>True when a transform layer is present, the inverse of <see cref="IsSingleLayer"/>.</summary>
    public bool HasTransformLayer => Transform is not null;

    /// <summary>
    /// Makes the sprite fully transparent: the image layer is zeroed and the transform layer is
    /// set to <c>1</c> (skip), exactly like <c>fheroes2::Image::reset()</c> (image.cpp:574-587).
    /// </summary>
    public void Reset()
    {
        Image.Fill(0);

        if (Transform is not null)
        {
            Array.Fill(Transform, (byte)1);
        }
    }

    /// <summary>
    /// Drops the transform layer, the counterpart of <c>fheroes2::Image::_disableTransformLayer()</c>
    /// (image.h:112-115). The decoder calls it when the ICN stream never needed the transform layer.
    /// </summary>
    public void DisableTransformLayer()
    {
        Transform = null;
    }

    /// <summary>
    /// Adds an all-zero transform layer to a single layer sprite, the <c>Copy( out, temp )</c>
    /// that <c>copyTransformLayer</c> performs (image.cpp:1443-1446). Does nothing when the
    /// transform layer already exists.
    /// </summary>
    public void EnableTransformLayer()
    {
        if (Transform is null && Width > 0 && Height > 0)
        {
            Transform = new byte[Width * Height];
        }
    }

    /// <summary>
    /// Reallocates the sprite to <paramref name="width"/> x <paramref name="height"/>, the
    /// <c>fheroes2::Image::resize</c> (image.cpp:549-572). An empty size clears the image.
    /// The same size leaves the image unchanged.
    /// </summary>
    public void Resize(int width, int height)
    {
        if (width == Width && height == Height)
        {
            return;
        }

        if (width <= 0 || height <= 0)
        {
            Image = new PixelBuffer(0, 0);
            Transform = null;
            return;
        }

        Image = new PixelBuffer(width, height);
        if (!IsSingleLayer)
        {
            Transform = new byte[width * height];
        }
    }

    public Sprite Clone() => new(Image.Clone(), OffsetX, OffsetY, Transform is null ? null : (byte[])Transform.Clone());
}

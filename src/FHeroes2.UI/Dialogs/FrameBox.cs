using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// Resizable text dialog frame assembled from the <c>BUYBUILD</c> artwork, the equivalent of
/// <c>Dialog::ResizableFrameBox</c> (fheroes2 <c>src/fheroes2/dialog/dialog.h:138-161</c>,
/// <c>src/fheroes2/dialog/dialog_box.cpp:22-186</c>).
/// </summary>
/// <remarks>
/// <para>
/// The frame is made of a top piece (frame 0 on the right, frame 4 on the left), repeated middle
/// slices (frames 1 and 5, 10 pixels down into the sprite) and a bottom piece (frames 2 and 6).
/// The text area is the 244 pixel wide column between the active area rows of 35 pixels
/// (<c>dialog_box.cpp:30-36</c>).
/// </para>
/// <para>
/// <c>FrameBox</c> is the fixed-width dialog box (<c>dialog.h:163-172</c>); it passes
/// <c>boxAreaWidthPx</c> (244) to the resizable base with the initial Y position <c>-1</c>, which
/// centres it vertically.
/// </para>
/// </remarks>
public class FrameBox
{
    /// <summary><c>offsetFromBorder</c> (dialog_box.cpp:30): horizontal gap from the frame edge to the text column.</summary>
    public const int OffsetFromBorder = 6;

    /// <summary><c>buttonHeight</c> (dialog_box.cpp:32).</summary>
    public const int ButtonHeight = 40;

    /// <summary><c>activeAreaHeight</c> (dialog_box.cpp:33): height of the top and bottom text rows.</summary>
    public const int ActiveAreaHeight = 35;

    /// <summary><c>boxAreaWidthPx</c> (dialog_box.cpp:31): the text column width.</summary>
    public const int AreaWidth = StandardWindow.BoxAreaWidthPx;

    /// <summary><c>windowWidth</c> (dialog_box.cpp:31): 244 + (16 + 6) * 2 = 288.</summary>
    public const int WindowWidth = AreaWidth + ((StandardWindow.BorderWidthPx + OffsetFromBorder) * 2);

    private readonly IcnAssets _assets;
    private readonly Sprite _output;
    private readonly bool _isEvilInterface;
    private readonly ImageRestorer _restorer;
    private readonly int _buttonHeight;
    private readonly int _middleFragmentCount;
    private readonly int _middleFragmentHeight;
    private Point _position;

    /// <summary>
    /// <c>ResizableFrameBox( width, height, startYPos, showButtons )</c> (dialog_box.cpp:99-138).
    /// A width other than <see cref="AreaWidth"/> is widened to it, like the reference
    /// (<c>width = boxAreaWidthPx</c>).
    /// </summary>
    public FrameBox(IcnAssets assets, int height, bool buttons, Sprite output)
        : this(assets, height, buttons, -1, AreaWidth, output)
    {
    }

    public FrameBox(IcnAssets assets, int height, bool buttons, int startYPos, int width, Sprite output)
        : this(assets, height, startYPos, buttons, width, output, false)
    {
    }

    /// <summary>
    /// The reference reads the interface style from <c>Settings</c>; the port passes it
    /// explicitly (<c>Settings::Get().isEvilInterfaceEnabled()</c>, dialog_box.cpp:112).
    /// </summary>
    public FrameBox(IcnAssets assets, int height, bool buttons, Sprite output, bool isEvilInterface)
        : this(assets, height, -1, buttons, AreaWidth, output, isEvilInterface)
    {
    }

    /// <summary>
    /// Creates the box over an explicit output sprite (the reference writes to
    /// <c>Display::instance()</c>). Used by tests and by callers that own the framebuffer.
    /// </summary>
    private FrameBox(IcnAssets assets, int height, int startYPos, bool buttons, int width, Sprite? output, bool isEvilInterface)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(output);

        _assets = assets;
        _output = output;
        _isEvilInterface = isEvilInterface;

        if (buttons)
        {
            height += ButtonHeight;
        }

        // dialog_box.cpp:106-110: the window is never narrower than the original game.
        if (width != AreaWidth)
        {
            width = AreaWidth;
        }

        _buttonHeight = buttons ? ButtonHeight : 0;
        _middleFragmentCount = height <= 2 * ActiveAreaHeight ? 0 : 1 + ((height - (2 * ActiveAreaHeight)) / ActiveAreaHeight);
        _middleFragmentHeight = height <= 2 * ActiveAreaHeight ? 0 : height - (2 * ActiveAreaHeight);

        int heightTopBottom = TopHeight + BottomHeight;

        Area = new Rect(0, 0, width, ActiveAreaHeight + ActiveAreaHeight + _middleFragmentHeight);

        // dialog_box.cpp:118-131: horizontal placement and the centred vertical position when startYPos < 0.
        int leftSideOffset = LeftOffset;
        _position = new Point((output.Width - WindowWidth) / 2 - leftSideOffset, startYPos);
        if (startYPos < 0)
        {
            _position = new Point(_position.X, ((output.Height - _middleFragmentHeight) / 2) - TopHeight);
        }

        _restorer = new ImageRestorer(output, _position.X, _position.Y, OverallWidth, heightTopBottom + _middleFragmentHeight);

        Area = new Rect(
            _position.X + ((WindowWidth - Area.Width) / 2) + leftSideOffset,
            _position.Y + TopHeight - ActiveAreaHeight,
            Area.Width,
            Area.Height);

        Redraw();
    }

    /// <summary><c>Dialog::ResizableFrameBox::GetArea()</c> (dialog.h:145-148): the text column.</summary>
    public Rect Area { get; private set; }

    /// <summary><c>getButtonAreaHeight</c> (dialog_box.cpp:183-186).</summary>
    public static int GetButtonAreaHeight() => ButtonHeight;

    /// <summary>
    /// <c>ResizableFrameBox::redraw()</c> (dialog_box.cpp:140-177): blits the top, the middle
    /// slices and the bottom of the <c>BUYBUILD</c> artwork around the text column.
    /// </summary>
    public void Redraw()
    {
        string buyBuild = _isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild;
        int overallLeftWidth = LeftWidth;

        Sprite rightTop = _assets.GetImage(buyBuild, 0);
        Sprite leftTop = _assets.GetImage(buyBuild, 4);

        // dialog_box.cpp:152-155: the top pieces are positioned relative to the window's left edge.
        int positionX = _position.X;
        int positionY = _position.Y;
        ImageOps.Blit(leftTop, _output, positionX + overallLeftWidth - leftTop.Width, positionY);
        ImageOps.Blit(rightTop, _output, positionX + overallLeftWidth, positionY);

        positionY += leftTop.Height;

        int posBeforeMiddle = positionY;
        int middleLeftHeight = _middleFragmentHeight;
        for (int i = 0; i < _middleFragmentCount; ++i)
        {
            int chunkHeight = middleLeftHeight >= ActiveAreaHeight ? ActiveAreaHeight : middleLeftHeight;

            Sprite leftMiddle = _assets.GetImage(buyBuild, 5);
            ImageOps.Blit(leftMiddle, 0, 10, _output, positionX + overallLeftWidth - leftMiddle.Width, positionY, leftMiddle.Width, chunkHeight);

            Sprite rightMiddle = _assets.GetImage(buyBuild, 1);
            ImageOps.Blit(rightMiddle, 0, 10, _output, positionX + overallLeftWidth, positionY, rightMiddle.Width, chunkHeight);

            middleLeftHeight -= chunkHeight;
            positionY += chunkHeight;
        }

        positionY = posBeforeMiddle + _middleFragmentHeight;

        Sprite rightBottom = _assets.GetImage(buyBuild, 2);
        Sprite leftBottom = _assets.GetImage(buyBuild, 6);
        ImageOps.Blit(leftBottom, _output, positionX + overallLeftWidth - leftBottom.Width, positionY);
        ImageOps.Blit(rightBottom, _output, positionX + overallLeftWidth, positionY);
    }

    /// <summary>Restores the background captured when the box was created (<c>~ResizableFrameBox</c>, dialog_box.cpp:179-186).</summary>
    public void Close() => _restorer.Restore();

    /// <summary><c>topHeight</c> (dialog_box.cpp:36-40): the height of BUYBUILD frame 0.</summary>
    private int TopHeight => _assets.GetImage(_isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild, 0).Height;

    /// <summary><c>bottomHeight</c> (dialog_box.cpp:42-46): the height of BUYBUILD frame 2.</summary>
    private int BottomHeight => _assets.GetImage(_isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild, 2).Height;

    /// <summary><c>leftWidth</c> (dialog_box.cpp:48-61): max width of BUYBUILD frames 4, 5 and 6.</summary>
    private int LeftWidth
    {
        get
        {
            string icn = _isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild;
            int width = _assets.GetImage(icn, 4).Width;
            width = Math.Max(width, _assets.GetImage(icn, 5).Width);
            width = Math.Max(width, _assets.GetImage(icn, 6).Width);
            return width;
        }
    }

    /// <summary><c>rightWidth</c> (dialog_box.cpp:63-76): max width of BUYBUILD frames 0, 1 and 2.</summary>
    private int RightWidth
    {
        get
        {
            string icn = _isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild;
            int width = _assets.GetImage(icn, 0).Width;
            width = Math.Max(width, _assets.GetImage(icn, 1).Width);
            width = Math.Max(width, _assets.GetImage(icn, 2).Width);
            return width;
        }
    }

    /// <summary><c>overallWidth</c> (dialog_box.cpp:78-81).</summary>
    private int OverallWidth => LeftWidth + RightWidth;

    /// <summary><c>leftOffset</c> (dialog_box.cpp:83-86).</summary>
    private int LeftOffset => LeftWidth - (WindowWidth / 2);
}

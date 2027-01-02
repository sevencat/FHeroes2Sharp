using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// Standard dialog window with its shadow, the equivalent of <c>fheroes2::StandardWindow</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_window.h:36-120</c>).
/// </summary>
/// <remarks>
/// <para>
/// The window is assembled from three sprites: the horizontal border <c>SURDRBKG</c> (or
/// <c>SURDRBKE</c>), the vertical border <c>WINLOSE</c> (or <c>WINLOSEE</c>) and the stone
/// interior <c>STONEBAK</c> (or <c>STONEBAK_EVIL</c>). The corner size is 22 pixels when the
/// interior is tiled and 16 otherwise, the border edge offset is 43, the dithered seam between the
/// border and the interior is 10 pixels and the shadow is 16 pixels
/// (<c>ui_window.cpp:26-36</c>, constants reproduced as
/// <see cref="BorderWidthPx"/>, <see cref="BorderEdgeOffset"/>, <see cref="TransitionSize"/>,
/// <see cref="BackgroundOffset"/>).
/// </para>
/// <para>
/// The layout arithmetic of <see cref="Render"/> is the body of
/// <c>StandardWindow::render()</c> (<c>ui_window.cpp:146-343</c>); the other members follow
/// <c>ui_window.cpp:345-644</c>.
/// </para>
/// </remarks>
public sealed class StandardWindow
{
    /// <summary><c>borderWidthPx</c> (ui_constants.h:26), also the shadow width.</summary>
    public const int BorderWidthPx = 16;

    /// <summary><c>shadowWidthPx</c> (ui_constants.h:32).</summary>
    public const int ShadowWidthPx = 16;

    /// <summary><c>boxAreaWidthPx</c> (ui_constants.h:35): the dialog text column width.</summary>
    public const int BoxAreaWidthPx = 244;

    /// <summary><c>borderEdgeOffset</c> (ui_window.cpp:28): size of the evil interface corners (43 px).</summary>
    public const int BorderEdgeOffset = 43;

    /// <summary><c>transitionSize</c> (ui_window.cpp:31): width of the dithered seam.</summary>
    public const int TransitionSize = 10;

    /// <summary><c>backgroundOffset</c> (ui_window.cpp:34): offset from the window edge to the interior.</summary>
    public const int BackgroundOffset = 22;

    /// <summary>Spacing between buttons in symmetric button groups (<c>ui_window.cpp:37</c>).</summary>
    public const int ButtonsHorizontalGap = 37;

    /// <summary>Vertical spacing between buttons in symmetric button groups (<c>ui_window.cpp:38</c>).</summary>
    public const int ButtonsVerticalGap = 10;

    private readonly Sprite _output;
    private readonly ImageRestorer _restorer;
    private readonly IcnAssets _assets;
    private readonly bool _hasBackground;

    /// <summary>
    /// <c>Settings::Get().isEvilInterfaceEnabled()</c> (ui_window.cpp:146-343 selects
    /// SURDRBKE/WINLOSEE/STONEBAK_EVIL for the evil interface). The port reads the same setting;
    /// tests can pin it with <see cref="IsEvilInterfaceOverride"/>.
    /// </summary>
    private static bool? _isEvilInterfaceOverride;

    /// <summary>Test hook: forces the interface style used by the window rendering.</summary>
    public static bool? IsEvilInterfaceOverride
    {
        get => _isEvilInterfaceOverride;
        set => _isEvilInterfaceOverride = value;
    }

    private bool _isEvilInterface => _isEvilInterfaceOverride ?? FHeroes2.Game.Settings.Get().IsEvilInterfaceEnabled();

    /// <summary>
    /// <c>StandardWindow( width, height, renderBackground, output )</c> (ui_window.cpp:107-120): a
    /// window centred on the output.
    /// </summary>
    public StandardWindow(IcnAssets assets, int width, int height, bool renderBackground, Sprite output)
        : this(assets, (output.Width - width) / 2, (output.Height - height) / 2, width, height, renderBackground, output)
    {
    }

    /// <summary>
    /// <c>StandardWindow( x, y, width, height, renderBackground, output )</c>
    /// (ui_window.cpp:122-135).
    /// </summary>
    public StandardWindow(IcnAssets assets, int x, int y, int width, int height, bool renderBackground, Sprite output)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(output);

        _assets = assets;
        _output = output;
        _hasBackground = renderBackground;

        _activeArea = new Rect(x, y, width, height);
        _windowArea = new Rect(_activeArea.X - BorderWidthPx, _activeArea.Y - BorderWidthPx, _activeArea.Width + (2 * BorderWidthPx), _activeArea.Height + (2 * BorderWidthPx));
        _totalArea = new Rect(_windowArea.X - BorderWidthPx, _windowArea.Y, _windowArea.Width + BorderWidthPx, _windowArea.Height + BorderWidthPx);
        _restorer = new ImageRestorer(output, _windowArea.X - BorderWidthPx, _windowArea.Y, _windowArea.Width + BorderWidthPx, _windowArea.Height + BorderWidthPx);

        Render();
    }

    /// <summary>
    /// <c>StandardWindow( ButtonGroup &amp; buttons, isSingleColumn, extraHeight, output )</c>
    /// (ui_window.cpp:129-143): a window whose size fits a symmetric button group.
    /// </summary>
    public StandardWindow(IcnAssets assets, Buttons.ButtonGroup buttons, bool isSingleColumn, int extraHeight, Sprite output)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(buttons);
        ArgumentNullException.ThrowIfNull(output);

        _assets = assets;
        _output = output;
        _hasBackground = true;

        _activeArea = GetSymmetricDialogActiveArea(assets, buttons, isSingleColumn, extraHeight, output);
        _windowArea = new Rect(_activeArea.X - BorderWidthPx, _activeArea.Y - BorderWidthPx, _activeArea.Width + (2 * BorderWidthPx), _activeArea.Height + (2 * BorderWidthPx));
        _totalArea = new Rect(_windowArea.X - BorderWidthPx, _windowArea.Y, _windowArea.Width + BorderWidthPx, _windowArea.Height + BorderWidthPx);
        _restorer = new ImageRestorer(output, _windowArea.X - BorderWidthPx, _windowArea.Y, _windowArea.Width + BorderWidthPx, _windowArea.Height + BorderWidthPx);

        if (buttons.ButtonsCount == 0)
        {
            return;
        }

        Render();
    }

    /// <summary><c>getSymmetricDialogActiveArea</c> (ui_window.cpp:50-102).</summary>
    private static Rect GetSymmetricDialogActiveArea(IcnAssets assets, Buttons.ButtonGroup buttons, bool isSingleColumn, int extraHeight, Sprite output)
    {
        if (buttons.ButtonsCount == 0)
        {
            return Rect.Empty;
        }

        Rect buttonArea = buttons.Button(0).Area;
        int buttonCount = buttons.ButtonsCount;

        int widthPadding = isSingleColumn ? 52 : 60;
        int dialogWidth = widthPadding;

        int heightPadding = isSingleColumn ? 43 : 26;
        // The cancel button height for multiple columns is 25 px: single line of text.
        int cancelButtonAreaHeight = isSingleColumn ? 0 : 25 + ButtonsVerticalGap + 10 + 1;
        int dialogHeight = cancelButtonAreaHeight + heightPadding + extraHeight;

        if (isSingleColumn || (buttonCount % 2 != 0 && buttonCount <= 6))
        {
            dialogWidth += buttonArea.Width;
            dialogHeight += (buttonArea.Height * buttonCount) + ((buttonCount - 1) * ButtonsVerticalGap);
        }
        else if (buttonCount == 2)
        {
            dialogWidth += (buttonArea.Width * 2) + ButtonsHorizontalGap;
            dialogHeight += buttonArea.Height;
        }
        else if (buttonCount > 6)
        {
            int buttonGaps = 2 * ButtonsVerticalGap;
            dialogWidth += (3 * buttonArea.Width) + ((((buttonCount + 2) / 3) - 1) * buttonGaps);
            dialogHeight += (buttonArea.Height * 3) + (2 * buttonGaps);
        }
        else
        {
            int buttonGaps = 2 * ButtonsVerticalGap;
            dialogWidth += ((buttonCount / 2) * buttonArea.Width) + (((buttonCount / 2) - 1) * buttonGaps);
            dialogHeight += (buttonArea.Height * 2) + buttonGaps;
        }

        Point placement;
        if (isSingleColumn)
        {
            Sprite mainMenuBackground = assets.GetImage(IcnFiles.Heroes, 0);
            int panelXPos = output.Width - mainMenuBackground.OffsetX - (dialogWidth + BorderWidthPx) - 8;
            int panelYPos = mainMenuBackground.OffsetY + BorderWidthPx + 8;
            placement = new Point(panelXPos, panelYPos);
        }
        else
        {
            placement = new Point((output.Width - dialogWidth) / 2, (output.Height - dialogHeight) / 2);
        }

        return new Rect(placement.X, placement.Y, dialogWidth, dialogHeight);
    }

    /// <summary>The window interior: <c>activeArea()</c> (ui_window.h:76-79).</summary>
    public Rect ActiveArea => _activeArea;

    /// <summary>The interior plus borders: <c>windowArea()</c> (ui_window.h:81-84).</summary>
    public Rect WindowArea => _windowArea;

    /// <summary>The interior plus borders plus shadow: <c>totalArea()</c> (ui_window.h:86-89).</summary>
    public Rect TotalArea => _totalArea;

    /// <summary><c>hideWindow()</c> (ui_window.h:106-109): restores the saved background.</summary>
    public void HideWindow() => _restorer.Restore();

    /// <summary>
    /// Draws the window: <c>StandardWindow::render()</c> (ui_window.cpp:146-343). The interface is
    /// the good one; the evil variants use <c>SURDRBKE</c>/<c>WINLOSEE</c>/<c>STONEBAK_EVIL</c>.
    /// </summary>
    public void Render()
    {
        bool isEvilInterface = _isEvilInterface;

        Sprite horizontalSprite = _assets.GetImage(isEvilInterface ? IcnFiles.Surdrbke : IcnFiles.Surdrbkg, 0);
        Sprite verticalSprite = _assets.GetImage(isEvilInterface ? IcnFiles.Winlosee : IcnFiles.Winlose, 0);

        int cornerSize = _hasBackground ? BackgroundOffset : BorderWidthPx;

        int horizontalSpriteWidth = horizontalSprite.Width - BorderWidthPx;
        int horizontalSpriteHeight = horizontalSprite.Height - BorderWidthPx;
        int verticalSpriteHeight = verticalSprite.Height;
        int verticalSpriteWidth = verticalSprite.Width;

        // Render window corners. The corners are the same in used original images, so we use only 'verticalSprite'.
        int rightCornerOffsetX = _windowArea.X + _windowArea.Width - cornerSize;
        int bottomCornerOffsetY = _windowArea.Y + _windowArea.Height - cornerSize;
        int rightCornerSpriteOffsetX = verticalSpriteWidth - cornerSize;
        int bottomCornerSpriteOffsetY = verticalSpriteHeight - cornerSize;

        ImageOps.Blit(verticalSprite, 0, 0, _output, _windowArea.X, _windowArea.Y, cornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, 0, _output, rightCornerOffsetX, _windowArea.Y, cornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, 0, bottomCornerSpriteOffsetY, _output, _windowArea.X, bottomCornerOffsetY, cornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, bottomCornerSpriteOffsetY, _output, rightCornerOffsetX, bottomCornerOffsetY, cornerSize, cornerSize);

        // Render additional part of border corners. This part will not be repeated to fill the border length.
        int extraCornerSize = BorderEdgeOffset - cornerSize;
        Point cornerOffset = new(_windowArea.X + cornerSize, _windowArea.Y + cornerSize);
        int rightBorderEdgeOffset = verticalSpriteWidth - BorderEdgeOffset;
        int bottomBorderEdgeOffset = verticalSpriteHeight - BorderEdgeOffset;

        ImageOps.Blit(verticalSprite, cornerSize, 0, _output, cornerOffset.X, _windowArea.Y, extraCornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, 0, cornerSize, _output, _windowArea.X, cornerOffset.Y, cornerSize, extraCornerSize);

        ImageOps.Blit(verticalSprite, rightBorderEdgeOffset, 0, _output, rightCornerOffsetX - extraCornerSize, _windowArea.Y, extraCornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, cornerSize, _output, rightCornerOffsetX, cornerOffset.Y, cornerSize, extraCornerSize);

        ImageOps.Blit(verticalSprite, cornerSize, bottomCornerSpriteOffsetY, _output, cornerOffset.X, bottomCornerOffsetY, extraCornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, 0, bottomBorderEdgeOffset, _output, _windowArea.X, bottomCornerOffsetY - extraCornerSize, cornerSize, extraCornerSize);

        ImageOps.Blit(verticalSprite, rightBorderEdgeOffset, bottomCornerSpriteOffsetY, _output, rightCornerOffsetX - extraCornerSize, bottomCornerOffsetY, extraCornerSize, cornerSize);
        ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, bottomBorderEdgeOffset, _output, rightCornerOffsetX, bottomCornerOffsetY - extraCornerSize, cornerSize, extraCornerSize);

        if (_hasBackground)
        {
            // Render the background image.
            RenderBackgroundImage(_output, _assets, _windowArea, BackgroundOffset, isEvilInterface);

            // Make a transition from borders to the background in the corners.
            ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, cornerSize, _output, cornerOffset.X, cornerOffset.Y, extraCornerSize, TransitionSize, false, true);
            ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, cornerSize, _output, cornerOffset.X, cornerOffset.Y, TransitionSize, extraCornerSize, true, true);

            ImageOps.CreateDitheringTransition(verticalSprite, rightBorderEdgeOffset, cornerSize, _output, rightCornerOffsetX - extraCornerSize, cornerOffset.Y, extraCornerSize, TransitionSize, false, true);
            ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX - TransitionSize, cornerSize, _output, rightCornerOffsetX - TransitionSize, cornerOffset.Y, TransitionSize, extraCornerSize, true, false);

            ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, bottomCornerSpriteOffsetY - TransitionSize, _output, cornerOffset.X, bottomCornerOffsetY - TransitionSize, extraCornerSize, TransitionSize, false, false);
            ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, bottomBorderEdgeOffset, _output, cornerOffset.X, bottomCornerOffsetY - extraCornerSize, TransitionSize, extraCornerSize, true, true);

            ImageOps.CreateDitheringTransition(verticalSprite, rightBorderEdgeOffset, bottomCornerSpriteOffsetY - TransitionSize, _output, rightCornerOffsetX - extraCornerSize, bottomCornerOffsetY - TransitionSize, extraCornerSize, TransitionSize, false, false);
            ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX - TransitionSize, bottomBorderEdgeOffset, _output, rightCornerOffsetX - TransitionSize, bottomCornerOffsetY - extraCornerSize, TransitionSize, extraCornerSize, true, false);
        }

        // Render vertical borders.
        int doubleBorderEdgeOffset = BorderEdgeOffset * 2;
        int verticalSpriteCopyHeight = Math.Min(_windowArea.Height, verticalSpriteHeight) - doubleBorderEdgeOffset;
        int verticalSpriteCopies = (_windowArea.Height - doubleBorderEdgeOffset - 1 - TransitionSize) / (bottomBorderEdgeOffset - BorderEdgeOffset - TransitionSize);
        int topBorderEdgeOffset = _windowArea.Y + BorderEdgeOffset;

        ImageOps.Blit(verticalSprite, 0, BorderEdgeOffset, _output, _windowArea.X, topBorderEdgeOffset, cornerSize, verticalSpriteCopyHeight);
        ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, BorderEdgeOffset, _output, rightCornerOffsetX, topBorderEdgeOffset, cornerSize, verticalSpriteCopyHeight);

        // Render a transition to the background.
        if (_hasBackground)
        {
            ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, BorderEdgeOffset, _output, cornerOffset.X, topBorderEdgeOffset, TransitionSize, verticalSpriteCopyHeight, true, true);
            ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX - TransitionSize, BorderEdgeOffset, _output, rightCornerOffsetX - TransitionSize, topBorderEdgeOffset, TransitionSize, verticalSpriteCopyHeight, true, false);
        }

        // If we need more copies to fill vertical borders we make a transition and copy the central part of the border.
        if (verticalSpriteCopies > 0)
        {
            int toOffsetY = BorderEdgeOffset + verticalSpriteCopyHeight;
            int outputY = _windowArea.Y + toOffsetY - TransitionSize;
            ImageOps.CreateDitheringTransition(verticalSprite, 0, BorderEdgeOffset, _output, _windowArea.X, outputY, cornerSize, TransitionSize, false, false);
            ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX, BorderEdgeOffset, _output, rightCornerOffsetX, outputY, cornerSize, TransitionSize, false, false);

            int stepY = verticalSpriteCopyHeight - TransitionSize;
            int fromOffsetY = BorderEdgeOffset + TransitionSize;

            for (int i = 0; i < verticalSpriteCopies; ++i)
            {
                int copyHeight = Math.Min(verticalSpriteCopyHeight, _windowArea.Height - BorderEdgeOffset - toOffsetY);
                int toY = _windowArea.Y + toOffsetY;

                ImageOps.Blit(verticalSprite, 0, fromOffsetY, _output, _windowArea.X, toY, cornerSize, copyHeight);
                ImageOps.Blit(verticalSprite, rightCornerSpriteOffsetX, fromOffsetY, _output, rightCornerOffsetX, toY, cornerSize, copyHeight);

                // Render a transition to the background.
                if (_hasBackground)
                {
                    ImageOps.CreateDitheringTransition(verticalSprite, cornerSize, fromOffsetY, _output, cornerOffset.X, toY, TransitionSize, copyHeight, true, true);
                    ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX - TransitionSize, fromOffsetY, _output, rightCornerOffsetX - TransitionSize, toY, TransitionSize, copyHeight, true, false);
                }

                toOffsetY += stepY;
            }
        }

        // Make a transition to the bottom corners.
        int verticalSpriteBottomCornerEdgeY = bottomBorderEdgeOffset - TransitionSize;
        int optputBottomCornerEdgeY = _windowArea.Y + _windowArea.Height - BorderEdgeOffset - TransitionSize;
        ImageOps.CreateDitheringTransition(verticalSprite, 0, verticalSpriteBottomCornerEdgeY, _output, _windowArea.X, optputBottomCornerEdgeY, cornerSize, TransitionSize, false, false);
        ImageOps.CreateDitheringTransition(verticalSprite, rightCornerSpriteOffsetX, verticalSpriteBottomCornerEdgeY, _output, rightCornerOffsetX, optputBottomCornerEdgeY, cornerSize, TransitionSize, false, false);

        // Render horizontal borders. We have to remember that 'verticalSprite' has 16 (equals to borderWidthPx) pixels of shadow at the left and bottom sides.
        int horizontalSpriteCopyWidth = Math.Min(_windowArea.Width, horizontalSpriteWidth) - doubleBorderEdgeOffset;
        int horizontalSpriteCopies = (_windowArea.Width - doubleBorderEdgeOffset - 1 - TransitionSize) / (horizontalSpriteWidth - doubleBorderEdgeOffset - TransitionSize);
        int bottomBorderSpriteOffsetY = horizontalSpriteHeight - cornerSize;
        int horizontalSpriteCopyStartX = BorderEdgeOffset + BorderWidthPx;
        int leftBorderEdgeOffset = _windowArea.X + BorderEdgeOffset;

        ImageOps.Blit(horizontalSprite, horizontalSpriteCopyStartX, 0, _output, leftBorderEdgeOffset, _windowArea.Y, horizontalSpriteCopyWidth, cornerSize);
        ImageOps.Blit(horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY, _output, leftBorderEdgeOffset, bottomCornerOffsetY, horizontalSpriteCopyWidth, cornerSize);

        // Render a transition to the background.
        if (_hasBackground)
        {
            ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteCopyStartX, cornerSize, _output, leftBorderEdgeOffset, cornerOffset.Y, horizontalSpriteCopyWidth, TransitionSize, false, true);
            ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY - TransitionSize, _output, leftBorderEdgeOffset, bottomCornerOffsetY - TransitionSize, horizontalSpriteCopyWidth, TransitionSize, false, false);
        }

        // If we need more copies to fill horizontal borders we make a transition and copy the central part of the border.
        if (horizontalSpriteCopies > 0)
        {
            int toOffsetX = BorderEdgeOffset + horizontalSpriteCopyWidth;
            int outputX = _windowArea.X + toOffsetX - TransitionSize;
            ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteCopyStartX, 0, _output, outputX, _windowArea.Y, TransitionSize, cornerSize, true, false);
            ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY, _output, outputX, bottomCornerOffsetY, TransitionSize, cornerSize, true, false);

            int stepX = horizontalSpriteCopyWidth - TransitionSize;
            int fromOffsetX = horizontalSpriteCopyStartX + TransitionSize;

            for (int i = 0; i < horizontalSpriteCopies; ++i)
            {
                int copyWidth = Math.Min(horizontalSpriteCopyWidth, _windowArea.Width - BorderEdgeOffset - toOffsetX);
                int toX = _windowArea.X + toOffsetX;

                ImageOps.Blit(horizontalSprite, fromOffsetX, 0, _output, toX, _windowArea.Y, copyWidth, cornerSize);
                ImageOps.Blit(horizontalSprite, fromOffsetX, bottomBorderSpriteOffsetY, _output, toX, bottomCornerOffsetY, copyWidth, cornerSize);

                // Render a transition to the background.
                if (_hasBackground)
                {
                    ImageOps.CreateDitheringTransition(horizontalSprite, fromOffsetX, cornerSize, _output, toX, cornerOffset.Y, copyWidth, TransitionSize, false, true);
                    ImageOps.CreateDitheringTransition(horizontalSprite, fromOffsetX, bottomBorderSpriteOffsetY - TransitionSize, _output, toX, bottomCornerOffsetY - TransitionSize, copyWidth, TransitionSize, false, false);
                }

                toOffsetX += stepX;
            }
        }

        // Make a transition to the right corners.
        int horizontalSpriteRightCornerEdgeX = horizontalSprite.Width - BorderEdgeOffset - TransitionSize;
        int optputRightCornerEdgeX = _windowArea.X + _windowArea.Width - BorderEdgeOffset - TransitionSize;
        ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteRightCornerEdgeX, 0, _output, optputRightCornerEdgeX, _windowArea.Y, TransitionSize, cornerSize, true, false);
        ImageOps.CreateDitheringTransition(horizontalSprite, horizontalSpriteRightCornerEdgeX, bottomBorderSpriteOffsetY, _output, optputRightCornerEdgeX, bottomCornerOffsetY, TransitionSize, cornerSize, true, false);

        ImageOps.AddGradientShadowForArea(_output, new Point(_windowArea.X, _windowArea.Y), _windowArea.Width, _windowArea.Height, BorderWidthPx);
    }

    private readonly Rect _activeArea;
    private readonly Rect _windowArea;
    private readonly Rect _totalArea;

    /// <summary>
    /// <c>StandardWindow::Padding</c> (ui_window.h:39-50): the anchor inside the active area for
    /// items placed by <see cref="GetRenderPos"/>.
    /// </summary>
    public enum Padding : byte
    {
        TopLeft,
        TopCenter,
        TopRight,
        CenterLeft,
        CenterCenter,
        CenterRight,
        BottomLeft,
        BottomCenter,
        BottomRight,
    }

    /// <summary><c>StandardWindow::renderScrollbarBackground</c> (ui_window.cpp:400-431).</summary>
    public void RenderScrollbarBackground(Rect roi, bool isEvilInterface)
    {
        Sprite scrollBar = _assets.GetImage(isEvilInterface ? IcnFiles.AdvBorde : IcnFiles.AdvBord, 0);

        const int topPartHeight = 19;
        const int scrollBarWidth = 16;
        const int middlePartHeight = 88;
        const int icnOffsetX = 536;
        int middleAndBottomPartsHeight = roi.Height - topPartHeight;

        // Top part of scrollbar background.
        ImageOps.Copy(scrollBar, icnOffsetX, 176, _output, roi.X, roi.Y, scrollBarWidth, topPartHeight);

        // Middle part of scrollbar background.
        int middlePartCount = ((roi.Height - (2 * topPartHeight) + middlePartHeight - 1) / middlePartHeight);
        int offsetY = topPartHeight;

        for (int i = 0; i < middlePartCount; ++i)
        {
            ImageOps.Copy(scrollBar, icnOffsetX, 196, _output, roi.X, roi.Y + offsetY, scrollBarWidth, Math.Min(middlePartHeight, middleAndBottomPartsHeight - offsetY));
            offsetY += middlePartHeight;
        }

        // Bottom part of scrollbar background.
        ImageOps.Copy(scrollBar, icnOffsetX, 285, _output, roi.X, roi.Y + middleAndBottomPartsHeight, scrollBarWidth, topPartHeight);

        // Make scrollbar shadow.
        for (byte i = 0; i < 4; ++i)
        {
            byte transformId = (byte)(i + 1);
            ImageOps.ApplyTransform(_output, roi.X - transformId, roi.Y + transformId, 1, roi.Height - transformId, transformId);
            ImageOps.ApplyTransform(_output, roi.X - transformId, roi.Y + roi.Height + i, scrollBarWidth, 1, transformId);
        }
    }

    /// <summary><c>StandardWindow::renderButton</c> (ui_window.cpp:433-444).</summary>
    public void RenderButton(Buttons.Button button, string icnFileName, int releasedIndex, int pressedIndex, Point offset, Padding padding)
    {
        Sprite buttonSprite = _assets.GetImage(icnFileName, 0);
        Point pos = GetRenderPos(offset, new Size(buttonSprite.Width, buttonSprite.Height), padding);

        button.SetIcnInfo(icnFileName, releasedIndex, pressedIndex);
        button.SetPosition(pos.X, pos.Y);
        ImageOps.AddGradientShadow(buttonSprite, _output, button.Area.Position, new Point(-5, 5));
        button.Draw(_output);
    }

    /// <summary><c>StandardWindow::renderOkayCancelButtons</c> (ui_window.cpp:446-457).</summary>
    public void RenderOkayCancelButtons(Buttons.Button buttonOk, Buttons.Button buttonCancel, bool isEvilInterface = false)
    {
        Point gapsFromEdges = new(20, 7);
        string buttonOkIcn = isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood;
        RenderButton(buttonOk, buttonOkIcn, 0, 1, gapsFromEdges, Padding.BottomLeft);

        string buttonCancelIcn = isEvilInterface ? IcnFiles.ButtonSmallCancelEvil : IcnFiles.ButtonSmallCancelGood;
        RenderButton(buttonCancel, buttonCancelIcn, 0, 1, gapsFromEdges, Padding.BottomRight);
    }

    /// <summary><c>StandardWindow::renderTextAdaptedButtonSprite</c> (ui_window.cpp:459-474).</summary>
    public void RenderTextAdaptedButtonSprite(Buttons.ButtonSprite button, string buttonText, Point offset, Padding padding, bool isEvilInterface = false)
    {
        ButtonSpriteFactory.GetTextAdaptedSprite(
            _assets,
            out Sprite released,
            out Sprite pressed,
            buttonText,
            isEvilInterface ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton,
            isEvilInterface ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak);

        Point pos = GetRenderPos(offset, new Size(released.Width, released.Height), padding);
        button.SetSprite(released, pressed);
        button.SetPosition(pos.X, pos.Y);
        ImageOps.AddGradientShadow(released, _output, button.Area.Position, new Point(-5, 5));
        button.Draw(_output);
    }

    /// <summary><c>StandardWindow::renderSymmetricButtons</c> (ui_window.cpp:476-538).</summary>
    public void RenderSymmetricButtons(Buttons.ButtonGroup buttons, int offsetY, bool isSingleColumn)
    {
        int buttonsWidth = buttons.Button(0).Area.Width;
        int buttonsHeight = buttons.Button(0).Area.Height;

        int rows = 0;
        int columns = 0;
        Point buttonsOffset;

        int buttonCount = buttons.ButtonsCount;
        int horizontalGapBetweenButtons = ButtonsHorizontalGap;

        // An odd number of buttons will be arranged on a single column.
        if (isSingleColumn || (buttonCount % 2 != 0 && buttonCount <= 6))
        {
            rows = buttonCount;
            columns = 1;
            buttonsOffset = new Point(25, 22);
        }
        else if (buttonCount == 2)
        {
            rows = 1;
            columns = 2;
            buttonsOffset = new Point(30, 15);
        }
        else if (buttonCount > 6)
        {
            columns = 3;
            rows = (buttonCount + 2) / 3;
            buttonsOffset = new Point(30, 15);
            // We apply equal gaps between buttons vertically and horizontally.
            horizontalGapBetweenButtons = 2 * ButtonsVerticalGap;
        }
        else
        {
            rows = 2;
            columns = buttonCount / 2;
            buttonsOffset = new Point(30, 15);
            // We apply equal gaps between buttons vertically and horizontally.
            horizontalGapBetweenButtons = 2 * ButtonsVerticalGap;
        }

        // This assumes that the extra height always gets added above the buttons.
        buttonsOffset = buttonsOffset with { Y = buttonsOffset.Y + offsetY };

        int verticalGapOffset = isSingleColumn ? ButtonsVerticalGap : 2 * ButtonsVerticalGap;

        int lastRowHorizontalOffset = 0;

        if (columns > 1 && rows > 1)
        {
            // We could have a case when the last row has less elements than the rest.
            int missingButtonCountInLastRow = (columns * rows) - buttonCount;
            lastRowHorizontalOffset = (missingButtonCountInLastRow * (buttonsWidth + horizontalGapBetweenButtons)) / 2;
        }

        for (int buttonId = 0; buttonId < buttons.ButtonsCount; ++buttonId)
        {
            int row = buttonId / columns;
            int column = buttonId % columns;

            int offsetX = row == rows - 1 ? lastRowHorizontalOffset : 0;

            buttons.Button(buttonId).SetPosition(
                offsetX + _activeArea.X + (column * buttonsWidth) + buttonsOffset.X + (column * horizontalGapBetweenButtons),
                _activeArea.Y + (row * (buttonsHeight + verticalGapOffset)) + buttonsOffset.Y);
        }

        buttons.DrawShadows(_output);
        buttons.Draw(_output);
    }

    /// <summary><c>StandardWindow::_getRenderPos</c> (ui_window.cpp:540-591).</summary>
    private Point GetRenderPos(Point offset, Size itemSize, Padding padding)
    {
        Point pos = new(_activeArea.X, _activeArea.Y);

        switch (padding)
        {
            case Padding.TopLeft:
            case Padding.CenterLeft:
            case Padding.BottomLeft:
                pos = pos with { X = pos.X + offset.X };
                break;
            case Padding.TopCenter:
            case Padding.CenterCenter:
            case Padding.BottomCenter:
                pos = pos with { X = pos.X + ((_activeArea.Width - itemSize.Width) / 2) + offset.X };
                break;
            case Padding.TopRight:
            case Padding.CenterRight:
            case Padding.BottomRight:
                pos = pos with { X = pos.X + _activeArea.Width - itemSize.Width - offset.X };
                break;
        }

        switch (padding)
        {
            case Padding.TopLeft:
            case Padding.TopCenter:
            case Padding.TopRight:
                pos = pos with { Y = pos.Y + offset.Y };
                break;
            case Padding.CenterLeft:
            case Padding.CenterCenter:
            case Padding.CenterRight:
                pos = pos with { Y = pos.Y + ((_activeArea.Height - itemSize.Height) / 2) + offset.Y };
                break;
            case Padding.BottomLeft:
            case Padding.BottomCenter:
            case Padding.BottomRight:
                pos = pos with { Y = pos.Y + _activeArea.Height - itemSize.Height - offset.Y };
                break;
        }

        return pos;
    }

    /// <summary><c>StandardWindow::applyTextBackgroundShading( roi )</c> (ui_window.cpp:357-364: 5-10-16-19).</summary>
    public void ApplyTextBackgroundShading(Rect roi)
    {
        Rect shadingRoi = roi.Intersect(_activeArea);
        ApplyTextBackgroundShading(_output, shadingRoi);
    }

    /// <summary><c>StandardWindow::applyTextBackgroundShading( output, roi )</c> (ui_window.cpp:345-355).</summary>
    public static void ApplyTextBackgroundShading(Sprite output, Rect roi)
    {
        // The text background is darker than the original background. The shadow strength 2 is
        // too much so we do two shading transforms: 3 and 5.
        ImageOps.ApplyTransform(output, roi.X + 2, roi.Y + 2, roi.Width - 4, roi.Height - 4, 3);
        ImageOps.ApplyTransform(output, roi.X + 2, roi.Y + 2, roi.Width - 4, roi.Height - 4, 5);

        // Make text background borders: rectangles with different transform shading.
        void ApplyRectTransform(int offset, int size, byte transformId)
        {
            // Top horizontal line.
            ImageOps.ApplyTransform(output, roi.X + offset, roi.Y + offset, roi.Width - (2 * offset), size, transformId);
            // Left vertical line without pixels that are parts of horizontal lines.
            ImageOps.ApplyTransform(output, roi.X + offset, roi.Y + offset + size, size, roi.Height - (2 * (offset + size)), transformId);
            // Bottom horizontal line.
            ImageOps.ApplyTransform(output, roi.X + offset, roi.Y + roi.Height - offset - size, roi.Width - (2 * offset), size, transformId);
            // Right vertical line without pixels that are parts of horizontal lines.
            ImageOps.ApplyTransform(output, roi.X + roi.Width - offset - size, roi.Y + offset + size, size, roi.Height - (2 * (offset + size)), transformId);
        }

        // Outer rectangle is slightly bright.
        ApplyRectTransform(0, 1, 9);
        // Next shaded rectangles have these shadow strengths: 4, 3, 2, 2, 2, 3, 4, 5.
        ApplyRectTransform(1, 1, 4);
        ApplyRectTransform(2, 1, 3);
        ApplyRectTransform(3, 3, 2);
        ApplyRectTransform(6, 1, 3);
        ApplyRectTransform(7, 1, 4);
        ApplyRectTransform(8, 1, 5);
    }

    /// <summary><c>StandardWindow::applyGemDecoratedCorners</c> (ui_window.cpp:366-398).</summary>
    public void ApplyGemDecoratedCorners(bool isEvilInterface = false)
    {
        const int gemSideLength = 9;
        Sprite gem = new(gemSideLength, gemSideLength);
        gem.Reset();

        if (!isEvilInterface)
        {
            Sprite gemDialog = _assets.GetImage(IcnFiles.RedBack, 0);
            ImageOps.Copy(gemDialog, 20, 2, gem, 0, 0, gemSideLength, gemSideLength);
        }
        else
        {
            Sprite corners = _assets.GetImage(IcnFiles.EvilDialogPlainCorners, 0);
            const int cornerSideLength = 43;
            ImageOps.Copy(corners, 0, 0, _output, _windowArea.X, _windowArea.Y, cornerSideLength, cornerSideLength);
            ImageOps.Copy(corners, cornerSideLength, 0, _output, _windowArea.X + _windowArea.Width - cornerSideLength, _windowArea.Y, cornerSideLength, cornerSideLength);
            ImageOps.Copy(corners, 0, cornerSideLength, _output, _windowArea.X, _windowArea.Y + _windowArea.Height - cornerSideLength, cornerSideLength, cornerSideLength);
            ImageOps.Copy(corners, cornerSideLength, cornerSideLength, _output, _windowArea.X + _windowArea.Width - cornerSideLength,
                _windowArea.Y + _windowArea.Height - cornerSideLength, cornerSideLength, cornerSideLength);

            Sprite gemDialog = _assets.GetImage(IcnFiles.Winlosee, 0);
            ImageOps.Copy(gemDialog, 32, 2, gem, 0, 0, gemSideLength, gemSideLength);
            ImageOps.FillTransform(gem, 0, 0, 1, 1, 1);
            ImageOps.FillTransform(gem, gemSideLength - 1, 0, 1, 1, 1);
            ImageOps.FillTransform(gem, 0, gemSideLength - 1, 1, 1, 1);
            ImageOps.FillTransform(gem, gemSideLength - 1, gemSideLength - 1, 1, 1, 1);
        }

        ImageOps.Blit(gem, 0, 0, _output, _windowArea.X + 4, _windowArea.Y + 2, gemSideLength, gemSideLength);
        ImageOps.Blit(gem, 0, 0, _output, _windowArea.X + _windowArea.Width - 2 - gemSideLength, _windowArea.Y + 2, gemSideLength, gemSideLength);
        ImageOps.Blit(gem, 0, 0, _output, _windowArea.X + 4, _windowArea.Y + _windowArea.Height - gemSideLength - 4, gemSideLength, gemSideLength);
        ImageOps.Blit(gem, 0, 0, _output, _windowArea.X + _windowArea.Width - 2 - gemSideLength, _windowArea.Y + _windowArea.Height - gemSideLength - 4, gemSideLength, gemSideLength);
    }

    /// <summary>
    /// <c>StandardWindow::renderBackgroundImage</c> (ui_window.cpp:593-644): tiles the stone
    /// interior inside <paramref name="roi"/> with dithered seams.
    /// </summary>
    public static void RenderBackgroundImage(Sprite output, IcnAssets assets, Rect roi, int borderOffset, bool isEvilInterface)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(assets);

        Sprite backgroundSprite = assets.GetImage(isEvilInterface ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak, 0);
        int backgroundSpriteWidth = backgroundSprite.Width;
        int backgroundSpriteHeight = backgroundSprite.Height;

        int backgroundWidth = roi.Width - (borderOffset * 2);
        int backgroundHeight = roi.Height - (borderOffset * 2);
        int backgroundHorizontalCopies = (backgroundWidth - 1 - TransitionSize) / (backgroundSpriteWidth - TransitionSize);
        int backgroundVerticalCopies = (backgroundHeight - 1 - TransitionSize) / (backgroundSpriteHeight - TransitionSize);

        int backgroundCopyWidth = Math.Min(backgroundSpriteWidth, backgroundWidth);
        int backgroundCopyHeight = Math.Min(backgroundSpriteHeight, backgroundHeight);
        int backgroundOffsetX = roi.X + borderOffset;
        int backgroundOffsetY = roi.Y + borderOffset;

        // We do a copy as the background image does not have transparent pixels.
        ImageOps.Copy(backgroundSprite, 0, 0, output, backgroundOffsetX, backgroundOffsetY, backgroundCopyWidth, backgroundCopyHeight);

        // If we need more copies to fill background horizontally we make a transition and copy existing image.
        if (backgroundHorizontalCopies > 0)
        {
            int toOffsetX = borderOffset + backgroundSpriteWidth;
            ImageOps.CreateDitheringTransition(backgroundSprite, 0, 0, output, roi.X + toOffsetX - TransitionSize, backgroundOffsetY, TransitionSize, backgroundCopyHeight, true, false);

            int stepX = backgroundSpriteWidth - TransitionSize;
            int fromOffsetX = borderOffset + TransitionSize;

            for (int i = 0; i < backgroundHorizontalCopies; ++i)
            {
                ImageOps.Copy(output, roi.X + fromOffsetX, backgroundOffsetY, output, roi.X + toOffsetX, backgroundOffsetY, Math.Min(backgroundSpriteWidth, roi.Width - borderOffset - toOffsetX), backgroundCopyHeight);
                toOffsetX += stepX;
            }
        }

        // If we need more copies to fill background vertically we make a transition and copy existing image in full background width.
        if (backgroundVerticalCopies > 0)
        {
            int toOffsetY = borderOffset + backgroundSpriteHeight;
            ImageOps.CreateDitheringTransition(output, backgroundOffsetX, backgroundOffsetY, output, backgroundOffsetX, roi.Y + toOffsetY - TransitionSize, backgroundWidth, TransitionSize, false, false);

            int stepY = backgroundSpriteHeight - TransitionSize;
            int fromOffsetY = borderOffset + TransitionSize;

            for (int i = 0; i < backgroundVerticalCopies; ++i)
            {
                ImageOps.Copy(output, backgroundOffsetX, roi.Y + fromOffsetY, output, backgroundOffsetX, roi.Y + toOffsetY, backgroundWidth, Math.Min(backgroundSpriteHeight, roi.Height - borderOffset - toOffsetY));
                toOffsetY += stepY;
            }
        }
    }
}

using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Fonts;

/// <summary>
/// Button sprite helpers of <c>src/fheroes2/gui/ui_button.cpp</c> (lines 38-372 and 718-976):
/// resizing the empty button, shine pixels, transparent borders, text layout on buttons.
/// </summary>
public static class ButtonSpriteFactory
{
    /// <summary>
    /// <c>resizeButton</c> (ui_button.cpp:38-207): stretches an empty button to
    /// <paramref name="buttonSize"/> by repeating the middle third (width) and fifth (height).
    /// </summary>
    public static Sprite ResizeButton(Sprite original, Size buttonSize)
    {
        int originalWidth = original.Width;
        int originalHeight = original.Height;
        if (originalHeight == buttonSize.Height && originalWidth == buttonSize.Width)
        {
            // The reference returns fheroes2::Image by value, i.e. a copy: the caller draws the
            // text into the result, so the cached template must not be shared.
            return original.Clone();
        }

        Sprite output = new(buttonSize.Width, buttonSize.Height);
        output.Reset();

        // Buttons that only are wider.
        if (buttonSize.Width > originalWidth && buttonSize.Height == originalHeight)
        {
            int middleWidth = originalWidth / 3;
            int overallMiddleWidth = buttonSize.Width - (middleWidth * 2);
            int middleWidthCount = overallMiddleWidth / middleWidth;
            int middleWidthLeftOver = overallMiddleWidth - (middleWidthCount * middleWidth);

            ImageOps.Copy(original, 0, 0, output, 0, 0, middleWidth, originalHeight);

            int offsetX = middleWidth;
            for (int i = 0; i < middleWidthCount; ++i)
            {
                ImageOps.Copy(original, middleWidth, 0, output, offsetX, 0, middleWidth, originalHeight);
                offsetX += middleWidth;
            }

            if (middleWidthLeftOver > 0)
            {
                ImageOps.Copy(original, middleWidth, 0, output, offsetX, 0, middleWidthLeftOver, originalHeight);
                offsetX += middleWidthLeftOver;
            }

            ImageOps.Copy(original, originalWidth - middleWidth, 0, output, offsetX, 0, middleWidth, originalHeight);
        }
        // Buttons that only are taller.
        else if (buttonSize.Height > originalHeight && buttonSize.Width == originalWidth)
        {
            int middleHeight = originalHeight / 5;
            int overallMiddleHeight = buttonSize.Height - (middleHeight * 2);
            int middleHeightCount = overallMiddleHeight / middleHeight;
            int middleHeightLeftOver = overallMiddleHeight - (middleHeightCount * middleHeight);

            ImageOps.Copy(original, 0, 0, output, 0, 0, originalWidth, middleHeight);

            int offsetY = middleHeight;
            for (int i = 0; i < middleHeightCount; ++i)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, originalWidth, middleHeight);
                offsetY += middleHeight;
            }

            if (middleHeightLeftOver > 0)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, originalWidth, middleHeightLeftOver);
                offsetY += middleHeightLeftOver;
            }

            ImageOps.Copy(original, 0, originalHeight - middleHeight, output, 0, offsetY, originalWidth, middleHeight);
        }
        // Buttons that have shrunk in any direction.
        else if (buttonSize.Height <= originalHeight && buttonSize.Width <= originalWidth)
        {
            ImageOps.Copy(original, 0, 0, output, 0, 0, buttonSize.Width / 2, buttonSize.Height / 2);

            int secondHalfHeight = buttonSize.Height - (buttonSize.Height / 2);
            int secondHalfWidth = buttonSize.Width - (buttonSize.Width / 2);

            ImageOps.Copy(original, 0, originalHeight - secondHalfHeight, output, 0, buttonSize.Height - secondHalfHeight, secondHalfWidth, secondHalfHeight);
            ImageOps.Copy(original, originalWidth - secondHalfWidth, 0, output, buttonSize.Width - secondHalfWidth, 0, secondHalfWidth, secondHalfHeight);
            ImageOps.Copy(original, originalWidth - secondHalfWidth, originalHeight - secondHalfHeight, output, buttonSize.Width - secondHalfWidth,
                buttonSize.Height - secondHalfHeight, secondHalfWidth, secondHalfHeight);
        }
        // Buttons that are taller but less wide.
        else if (buttonSize.Height > originalHeight && buttonSize.Width < originalWidth)
        {
            int middleHeight = originalHeight / 5;
            int overallMiddleHeight = buttonSize.Height - (middleHeight * 2);
            int middleHeightCount = overallMiddleHeight / middleHeight;
            int middleHeightLeftOver = overallMiddleHeight - (middleHeightCount * middleHeight);
            int middleWidth = originalWidth / 3;

            int rightSideWidth = buttonSize.Width - middleWidth;

            ImageOps.Copy(original, 0, 0, output, 0, 0, middleWidth, middleHeight);
            ImageOps.Copy(original, originalWidth - rightSideWidth, 0, output, middleWidth, 0, rightSideWidth, middleHeight);

            int offsetY = middleHeight;
            for (int i = 0; i < middleHeightCount; ++i)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, middleWidth, middleHeight);
                ImageOps.Copy(original, originalWidth - rightSideWidth, middleHeight, output, middleWidth, offsetY, rightSideWidth, middleHeight);
                offsetY += middleHeight;
            }

            if (middleHeightLeftOver > 0)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, middleWidth, middleHeightLeftOver);
                ImageOps.Copy(original, originalWidth - rightSideWidth, middleHeight, output, middleWidth, offsetY, rightSideWidth, middleHeightLeftOver);
                offsetY += middleHeightLeftOver;
            }

            ImageOps.Copy(original, 0, originalHeight - middleHeight, output, 0, offsetY, middleWidth, middleHeight);
            ImageOps.Copy(original, originalWidth - rightSideWidth, originalHeight - middleHeight, output, middleWidth, offsetY, rightSideWidth, middleHeight);
        }
        // Buttons that have increased width and height.
        else if (buttonSize.Height > originalHeight && buttonSize.Width > originalWidth)
        {
            int middleWidth = originalWidth / 3;
            int overallMiddleWidth = buttonSize.Width - (middleWidth * 2);
            int middleWidthCount = overallMiddleWidth / middleWidth;
            int middleWidthLeftOver = overallMiddleWidth - (middleWidthCount * middleWidth);

            int middleHeight = originalHeight / 5;
            int overallMiddleHeight = buttonSize.Height - (middleHeight * 2);
            int middleHeightCount = overallMiddleHeight / middleHeight;
            int middleHeightLeftOver = overallMiddleHeight - (middleHeightCount * middleHeight);

            ImageOps.Copy(original, 0, 0, output, 0, 0, middleWidth, middleHeight);
            int rightPartWidth = originalWidth - (middleWidth * 2);
            ImageOps.Copy(original, originalWidth - rightPartWidth, 0, output, buttonSize.Width - rightPartWidth, 0, middleWidth, middleHeight);

            int offsetY = middleHeight;
            for (int i = 0; i < middleHeightCount; ++i)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, middleWidth, middleHeight);
                ImageOps.Copy(original, originalWidth - rightPartWidth, middleHeight, output, buttonSize.Width - rightPartWidth, offsetY, middleWidth, middleHeight);
                offsetY += middleHeight;
            }

            if (middleHeightLeftOver > 0)
            {
                ImageOps.Copy(original, 0, middleHeight, output, 0, offsetY, middleWidth, middleHeightLeftOver);
                ImageOps.Copy(original, originalWidth - rightPartWidth, middleHeight, output, buttonSize.Width - rightPartWidth, offsetY, middleWidth, middleHeightLeftOver);
                offsetY += middleHeightLeftOver;
            }

            int bottomPartHeight = originalHeight - (middleHeight * 4);

            ImageOps.Copy(original, 0, originalHeight - bottomPartHeight, output, 0, offsetY, middleWidth, bottomPartHeight);
            ImageOps.Copy(original, originalWidth - rightPartWidth, originalHeight - bottomPartHeight, output, buttonSize.Width - rightPartWidth, offsetY, middleWidth, bottomPartHeight);

            int offsetX = middleWidth;
            for (int i = 0; i < middleWidthCount; ++i)
            {
                ImageOps.Copy(original, middleWidth, 0, output, offsetX, 0, middleWidth, middleHeight);
                ImageOps.Copy(original, middleWidth, originalHeight - bottomPartHeight, output, offsetX, offsetY, middleWidth, middleHeight);
                offsetX += middleWidth;
            }

            if (middleWidthLeftOver > 0)
            {
                ImageOps.Copy(original, middleWidth, 0, output, offsetX, 0, middleWidthLeftOver, middleHeight);
                ImageOps.Copy(original, middleWidth, originalHeight - bottomPartHeight, output, offsetX, offsetY, middleWidthLeftOver, middleHeight);
                offsetX += middleWidthLeftOver;
            }

            // Find the background color using the central pixel of the button background.
            int centralPosition = ((originalWidth * originalHeight) / 2) - 1 - ((originalWidth >= originalHeight ? originalHeight : originalWidth) / 2);
            ImageOps.Fill(output, middleWidth, middleHeight, offsetX - middleWidth, offsetY - middleHeight, original.Image.Pixels[centralPosition]);
        }

        return output;
    }

    /// <summary><c>addButtonShine</c> (ui_button.cpp:209-282).</summary>
    public static void AddButtonShine(Sprite buttonImage, string emptyButtonIcnFileName)
    {
        bool isGoodButton = emptyButtonIcnFileName == IcnFiles.EmptyGoodButton;
        if (!isGoodButton && emptyButtonIcnFileName != IcnFiles.EmptyEvilButton)
        {
            return;
        }

        const byte firstColor = 10;
        byte secondColor = isGoodButton ? (byte)37 : (byte)15;
        byte lastColor = isGoodButton ? (byte)39 : (byte)16;

        // Left-side shine
        ImageOps.SetPixel(buttonImage, 11, 4, firstColor);
        ImageOps.SetPixel(buttonImage, 13, 4, firstColor);
        ImageOps.SetPixel(buttonImage, 9, 6, firstColor);
        ImageOps.SetPixel(buttonImage, 10, 5, secondColor);
        ImageOps.SetPixel(buttonImage, 12, 5, secondColor);
        ImageOps.SetPixel(buttonImage, 8, 7, lastColor);
        ImageOps.SetPixel(buttonImage, 15, 4, lastColor);

        // Right-side shine
        int buttonWidth = buttonImage.Width;
        ImageOps.SetPixel(buttonImage, buttonWidth - 9, 4, firstColor);
        ImageOps.SetPixel(buttonImage, buttonWidth - 7, 4, firstColor);
        ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 10, 5), new Point(buttonWidth - 11, 6), secondColor);
        ImageOps.SetPixel(buttonImage, buttonWidth - 8, 5, secondColor);

        int buttonHeight = buttonImage.Height;
        if (buttonWidth > 50)
        {
            // Longer left-side shine
            ImageOps.DrawLine(buttonImage, new Point(11, 4), new Point(9, 6), firstColor);
            ImageOps.SetPixel(buttonImage, 8, 7, lastColor);
            ImageOps.SetPixel(buttonImage, 13, 4, secondColor);
            ImageOps.DrawLine(buttonImage, new Point(12, 5), new Point(9, 8), lastColor);
            ImageOps.DrawLine(buttonImage, new Point(8, 9), new Point(7, 10), firstColor);
            ImageOps.SetPixel(buttonImage, 6, 11, lastColor);
            ImageOps.DrawLine(buttonImage, new Point(15, 4), new Point(13, 6), firstColor);
            ImageOps.SetPixel(buttonImage, 12, 7, lastColor);

            // Longer right-side shine
            ImageOps.SetPixel(buttonImage, buttonWidth - 10, 2, firstColor);
            ImageOps.SetPixel(buttonImage, buttonWidth - 8, 3, secondColor);
            ImageOps.SetPixel(buttonImage, buttonWidth - 11, 3, secondColor);
            ImageOps.SetPixel(buttonImage, buttonWidth - 12, 4, firstColor);
            ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 13, 5), new Point(buttonWidth - 14, 6), lastColor);
            ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 10, 5), new Point(buttonWidth - 12, 7), firstColor);
            ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 13, 8), new Point(buttonWidth - 14, 9), secondColor);
            ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 8, 5), new Point(buttonWidth - 10, 7), firstColor);
            ImageOps.SetPixel(buttonImage, buttonWidth - 11, 8, lastColor);

            // Bottom left-side shine
            ImageOps.SetPixel(buttonImage, 11, buttonHeight - 6, lastColor);
            ImageOps.DrawLine(buttonImage, new Point(12, buttonHeight - 7), new Point(13, buttonHeight - 8), firstColor);
            ImageOps.SetPixel(buttonImage, 14, buttonHeight - 9, lastColor);

            // This is mainly to decorate the space bar button
            if (buttonWidth > 96 || buttonHeight > 25)
            {
                // Longer bottom left shine
                ImageOps.SetPixel(buttonImage, 10, buttonHeight - 5, lastColor);
                // Center part shine
                ImageOps.SetPixel(buttonImage, 30, buttonHeight - 5, secondColor);
                ImageOps.SetPixel(buttonImage, 31, buttonHeight - 6, lastColor);
                ImageOps.DrawLine(buttonImage, new Point(32, buttonHeight - 5), new Point(34, buttonHeight - 7), firstColor);
                ImageOps.SetPixel(buttonImage, 35, buttonHeight - 8, secondColor);
                ImageOps.SetPixel(buttonImage, 36, buttonHeight - 9, lastColor);
                ImageOps.SetPixel(buttonImage, 34, buttonHeight - 5, secondColor);
                ImageOps.SetPixel(buttonImage, 35, buttonHeight - 6, lastColor);
            }

            if (buttonHeight > 25)
            {
                // Bottom right-side shine
                ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 20, buttonHeight - 5), new Point(buttonWidth - 16, buttonHeight - 9), secondColor);
                ImageOps.SetPixel(buttonImage, buttonWidth - 15, buttonHeight - 10, lastColor);
                ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 18, buttonHeight - 5), new Point(buttonWidth - 14, buttonHeight - 9), firstColor);
                ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 13, buttonHeight - 10), new Point(buttonWidth - 12, buttonHeight - 11), secondColor);
                ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 11, buttonHeight - 12), new Point(buttonWidth - 10, buttonHeight - 13), lastColor);
                ImageOps.DrawLine(buttonImage, new Point(buttonWidth - 16, buttonHeight - 5), new Point(buttonWidth - 12, buttonHeight - 9), secondColor);
                ImageOps.SetPixel(buttonImage, buttonWidth - 11, buttonHeight - 10, lastColor);
            }
        }
    }

    /// <summary><c>getButtonSpecificValues</c> (ui_button.cpp:284-371).</summary>
    private static ButtonSpecificValues GetButtonSpecificValues(string emptyButtonIcnFileName)
    {
        if (emptyButtonIcnFileName == IcnFiles.EmptyGoodButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.White,
                TextAreaBorders = new Point(8, 2),
                MinimumTextArea = new Size(86, 0),
                MaximumTextArea = new Size(0, 50),
                BackgroundBorders = new Size(10, 8),
                ReleasedOffset = new Point(6, 4),
                PressedOffset = new Point(5, 5),
            };
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyEvilButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.Gray,
                TextAreaBorders = new Point(8, 2),
                MinimumTextArea = new Size(86, 0),
                MaximumTextArea = new Size(0, 50),
                BackgroundBorders = new Size(10, 8),
                ReleasedOffset = new Point(6, 4),
                PressedOffset = new Point(5, 5),
            };
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyPolButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.Gray,
                TextAreaBorders = new Point(8, 3),
                MinimumTextArea = new Size(87, 18),
                MaximumTextArea = new Size(0, 18),
                BackgroundBorders = new Size(7, 6),
                ReleasedOffset = new Point(4, 4),
                PressedOffset = new Point(3, 5),
            };
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyGuildwellButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.White,
                TextAreaBorders = new Point(4, 0),
                MinimumTextArea = new Size(53, 13),
                MaximumTextArea = new Size(0, 14),
                BackgroundBorders = new Size(8, 5),
                ReleasedOffset = new Point(4, 2),
                PressedOffset = new Point(3, 3),
            };
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyVerticalGoodButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.White,
                TextAreaBorders = new Point(0, 4),
                MinimumTextArea = new Size(19, 110),
                MaximumTextArea = new Size(19, 0),
                BackgroundBorders = new Size(9, 10),
                ReleasedOffset = new Point(5, 5),
                PressedOffset = new Point(4, 6),
            };
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyMapSelectButton)
        {
            return new ButtonSpecificValues
            {
                Font = FontColor.White,
                TextAreaBorders = new Point(4, 1),
                MinimumTextArea = new Size(60, 13),
                MaximumTextArea = new Size(0, 14),
                BackgroundBorders = new Size(9, 5),
                ReleasedOffset = new Point(6, 3),
                PressedOffset = new Point(5, 4),
            };
        }

        return default;
    }

    private struct ButtonSpecificValues
    {
        public FontColor Font;
        public Point TextAreaBorders;
        public Size MinimumTextArea;
        public Size MaximumTextArea;
        public Size BackgroundBorders;
        public Point ReleasedOffset;
        public Point PressedOffset;
    }

    /// <summary><c>makeTransparentBackground</c> (ui_button.cpp:718-737).</summary>
    public static void MakeTransparentBackground(Sprite released, Sprite pressed, IcnAssets assets, string backgroundIcnFileName)
    {
        // Copy the background into the pressed button only where it does not overlay the released image.
        Sprite background = assets.GetImage(backgroundIcnFileName, 0);
        byte[] releasedTransform = released.Transform!;
        byte[] pressedTransform = pressed.Transform!;
        byte[] pressedImage = pressed.Image.Pixels;
        int backgroundOffset = ((background.Width - pressed.Width) / 2) + (((background.Height - pressed.Height) / 2) * background.Width);
        int pressedArea = pressed.Width * pressed.Height;

        for (int x = 0; x < pressedArea; ++x)
        {
            if (pressedTransform[x] == 1 && releasedTransform[x] == 0)
            {
                pressedImage[x] = background.Image.Pixels[backgroundOffset + (x % pressed.Width) + ((x / pressed.Width) * background.Width)];
                pressedTransform[x] = 0;
            }
        }
    }

    /// <summary><c>getCustomNormalButton</c> (ui_button.cpp:806-838).</summary>
    public static void GetCustomNormalButton(
        out Sprite released, out Sprite pressed, IcnAssets assets, bool isEvilInterface, Size buttonSize, out Point releasedOffset, out Point pressedOffset, string? backgroundIcnFileName)
    {
        releasedOffset = new Point(7, 5);
        pressedOffset = new Point(6, 6);

        // The actual button sprite is 10 pixels wider.
        int width = Math.Clamp(buttonSize.Width + 10, 16, 200);
        int height = Math.Clamp(buttonSize.Height, 25, 200);
        buttonSize = new Size(width, height);

        string icn = isEvilInterface ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton;
        Sprite originalReleased = assets.GetImage(icn, 0);
        Sprite originalPressed = assets.GetImage(icn, 1);

        released = ResizeButton(originalReleased, buttonSize);
        pressed = ResizeButton(originalPressed, buttonSize);

        AddButtonShine(released, icn);

        if (backgroundIcnFileName is not null)
        {
            MakeTransparentBackground(released, pressed, assets, backgroundIcnFileName);
        }
    }

    /// <summary><c>getTextAdaptedSprite</c> (ui_button.cpp:840-895).</summary>
    public static void GetTextAdaptedSprite(IcnAssets assets, out Sprite released, out Sprite pressed, string text, string emptyButtonIcnFileName, string? buttonBackgroundIcnFileName)
    {
        ButtonSpecificValues specific = GetButtonSpecificValues(emptyButtonIcnFileName);

        var releasedText = new DialogText(assets, text, new FontType(FontSize.ButtonReleased, specific.Font));
        var pressedText = new DialogText(assets, text, new FontType(FontSize.ButtonPressed, specific.Font));

        int textWidth = releasedText.Width(specific.MaximumTextArea.Width);
        int borderedTextWidth = textWidth + specific.TextAreaBorders.X;

        int textAreaWidth = Math.Clamp(borderedTextWidth, specific.MinimumTextArea.Width, specific.MaximumTextArea.Width > 0 ? specific.MaximumTextArea.Width : int.MaxValue);
        int textHeight = releasedText.Height(textAreaWidth);

        // Add extra y-margin for multi-lined texts on normal buttons.
        Point textAreaMargins = specific.TextAreaBorders;
        if ((emptyButtonIcnFileName == IcnFiles.EmptyEvilButton || emptyButtonIcnFileName == IcnFiles.EmptyGoodButton) && textHeight > 17)
        {
            textAreaMargins = textAreaMargins with { Y = textAreaMargins.Y + 16 };
        }

        int borderedTextHeight = textHeight + textAreaMargins.Y;
        int textAreaHeight = Math.Clamp(borderedTextHeight, specific.MinimumTextArea.Height, specific.MaximumTextArea.Height > 0 ? specific.MaximumTextArea.Height : int.MaxValue);

        Size buttonSize = new(textAreaWidth + specific.BackgroundBorders.Width, textAreaHeight + specific.BackgroundBorders.Height);

        released = ResizeButton(assets.GetImage(emptyButtonIcnFileName, 0), buttonSize);
        pressed = ResizeButton(assets.GetImage(emptyButtonIcnFileName, 1), buttonSize);

        if (buttonBackgroundIcnFileName is not null)
        {
            MakeTransparentBackground(released, pressed, assets, buttonBackgroundIcnFileName);
        }

        if (emptyButtonIcnFileName == IcnFiles.EmptyEvilButton || emptyButtonIcnFileName == IcnFiles.EmptyGoodButton)
        {
            AddButtonShine(released, emptyButtonIcnFileName);
        }

        // The button font letters are all shifted 1 pixel to the left due to shadows, so we have to add 1 to the x position when drawing
        // to properly center-align.
        releasedText.Draw(specific.ReleasedOffset.X + 1, specific.ReleasedOffset.Y + ((textAreaHeight - textHeight) / 2), textAreaWidth, released);
        pressedText.Draw(specific.PressedOffset.X + 1, specific.PressedOffset.Y + ((textAreaHeight - textHeight) / 2), textAreaWidth, pressed);
    }

    /// <summary><c>makeButtonSprites</c> (ui_button.cpp:897-905).</summary>
    public static void MakeButtonSprites(IcnAssets assets, out Sprite released, out Sprite pressed, string text, Size buttonSize, bool isEvilInterface, string? backgroundIcnFileName)
    {
        GetCustomNormalButton(out released, out pressed, assets, isEvilInterface, buttonSize, out Point releasedOffset, out Point pressedOffset, backgroundIcnFileName);

        FontColor buttonFontColor = isEvilInterface ? FontColor.Gray : FontColor.White;
        RenderTextOnButton(assets, released, pressed, text, releasedOffset, pressedOffset, buttonSize, buttonFontColor);
    }

    /// <summary><c>makeSymmetricBackgroundSprites</c> (ui_button.cpp:907-957).</summary>
    public static List<Sprite> MakeSymmetricBackgroundSprites(IcnAssets assets, IReadOnlyList<string> texts, bool isEvilInterface, int minWidth)
    {
        List<Sprite> backgroundSprites = [];
        if (texts.Count < 2)
        {
            return backgroundSprites;
        }

        FontType buttonFontType = new(FontSize.ButtonReleased, isEvilInterface ? FontColor.Gray : FontColor.White);

        int maxAllowedWidth = 200;
        int maxWidth = 0;
        List<DialogText> buttonTexts = [];
        foreach (string text in texts)
        {
            var dialogText = new DialogText(assets, text, buttonFontType);
            buttonTexts.Add(dialogText);
            maxWidth = Math.Max(maxWidth, dialogText.Width(maxAllowedWidth));
        }

        int finalWidth = Math.Clamp(maxWidth + 6, minWidth, maxAllowedWidth);

        int maxHeight = 0;
        foreach (DialogText dialogText in buttonTexts)
        {
            maxHeight = Math.Max(maxHeight, dialogText.Height(finalWidth));
        }

        if (maxHeight > DialogText.GetFontHeight(buttonFontType.Size))
        {
            maxHeight = Math.Clamp(maxHeight, 56, 200);
        }
        else
        {
            maxHeight += 10;
        }

        string backgroundIcn = isEvilInterface ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak;

        foreach (DialogText dialogText in buttonTexts)
        {
            MakeButtonSprites(assets, out Sprite released, out Sprite pressed, dialogText.Text, new Size(finalWidth, maxHeight), isEvilInterface, backgroundIcn);
            backgroundSprites.Add(released);
            backgroundSprites.Add(pressed);
        }

        return backgroundSprites;
    }

    /// <summary><c>getSupportedText</c> (ui_button.cpp:959-963): falls back to the original when the font lacks a character.</summary>
    public static string GetSupportedText(IcnAssets assets, string translatedText, FontType font)
    {
        var dialogFont = new DialogFont(assets, font);
        foreach (char c in translatedText)
        {
            if (!dialogFont.IsAvailable(c))
            {
                return translatedText; // caller passes the already translated-or-not text
            }
        }

        return translatedText;
    }

    /// <summary><c>renderTextOnButton</c> (ui_button.cpp:965-976).</summary>
    public static void RenderTextOnButton(IcnAssets assets, Sprite releasedState, Sprite pressedState, string text, Point releasedTextOffset, Point pressedTextOffset, Size buttonSize, FontColor fontColor)
    {
        FontType releasedFont = new(FontSize.ButtonReleased, fontColor);
        FontType pressedFont = new(FontSize.ButtonPressed, fontColor);

        var releasedText = new DialogText(assets, text, releasedFont);
        var pressedText = new DialogText(assets, text, pressedFont);

        releasedText.Draw(releasedTextOffset.X, (buttonSize.Height - releasedText.Height(buttonSize.Width)) / 2, buttonSize.Width, releasedState);
        pressedText.Draw(pressedTextOffset.X, ((buttonSize.Height - pressedText.Height(buttonSize.Width)) / 2) + 1, buttonSize.Width, pressedState);
    }
}

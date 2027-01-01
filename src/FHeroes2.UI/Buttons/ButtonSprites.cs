using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Buttons;

/// <summary>
/// The button sprite factories that return <see cref="ButtonSprite"/> widgets
/// (<c>makeButtonWithBackground</c>, <c>makeButtonWithShadow</c>, ui_button.cpp:739-804).
/// </summary>
public static class ButtonSprites
{
    /// <summary><c>makeButtonWithBackground</c> (ui_button.cpp:739-768).</summary>
    public static ButtonSprite MakeButtonWithBackground(int offsetX, int offsetY, Sprite released, Sprite pressed, Sprite background)
    {
        Sprite croppedBackground = ImageOps.Crop(background, offsetX, offsetY, released.Width, released.Height);

        Sprite releasedWithBackground = new(0, 0);
        Sprite pressedWithBackground = new(0, 0);
        Sprite disabledWithBackground = new(0, 0);

        if (croppedBackground.IsSingleLayer)
        {
            releasedWithBackground.DisableTransformLayer();
            pressedWithBackground.DisableTransformLayer();
            disabledWithBackground.DisableTransformLayer();
        }

        ImageOps.Copy(croppedBackground, releasedWithBackground);
        ImageOps.Blit(released, releasedWithBackground, released.OffsetX, released.OffsetY);

        ImageOps.Copy(croppedBackground, pressedWithBackground);
        ImageOps.Blit(pressed, pressedWithBackground, pressed.OffsetX, pressed.OffsetY);

        Sprite disabled = released.Clone();
        ImageOps.ApplyPalette(disabled, PaletteId.Darkening);

        disabledWithBackground = croppedBackground;
        disabledWithBackground.SetPosition(0, 0);
        ImageOps.Blit(disabled, disabledWithBackground, disabled.OffsetX, disabled.OffsetY);

        return new ButtonSprite(offsetX, offsetY, releasedWithBackground, pressedWithBackground, disabledWithBackground);
    }

    /// <summary><c>makeButtonWithShadow</c> (ui_button.cpp:770-804).</summary>
    public static ButtonSprite MakeButtonWithShadow(int offsetX, int offsetY, Sprite released, Sprite pressed, Sprite background, Point shadowOffset)
    {
        Sprite shadow = ImageOps.MakeShadow(released, shadowOffset, 3);

        Sprite croppedBackground = ImageOps.Crop(background, offsetX + shadow.OffsetX, offsetY + shadow.OffsetY, shadow.Width, shadow.Height);
        ImageOps.Blit(shadow, croppedBackground);

        Sprite releasedWithBackground = new(0, 0);
        Sprite pressedWithBackground = new(0, 0);
        Sprite disabledWithBackground = new(0, 0);

        if (croppedBackground.IsSingleLayer)
        {
            releasedWithBackground.DisableTransformLayer();
            pressedWithBackground.DisableTransformLayer();
            disabledWithBackground.DisableTransformLayer();
        }

        ImageOps.Copy(croppedBackground, releasedWithBackground);
        ImageOps.Blit(released, releasedWithBackground, released.OffsetX - shadow.OffsetX, released.OffsetY - shadow.OffsetY);

        ImageOps.Copy(croppedBackground, pressedWithBackground);
        ImageOps.Blit(pressed, pressedWithBackground, pressed.OffsetX - shadow.OffsetX, pressed.OffsetY - shadow.OffsetY);

        Sprite disabled = released.Clone();
        ImageOps.ApplyPalette(disabled, PaletteId.Darkening);

        disabledWithBackground = croppedBackground;
        disabledWithBackground.SetPosition(0, 0);
        ImageOps.Blit(disabled, disabledWithBackground, disabled.OffsetX - shadow.OffsetX, disabled.OffsetY - shadow.OffsetY);

        return new ButtonSprite(offsetX + shadow.OffsetX, offsetY + shadow.OffsetY, releasedWithBackground, pressedWithBackground, disabledWithBackground);
    }

}

using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Menu;

/// <summary>
/// Draws the main menu frame the way <c>fheroes2::drawMainMenuScreen</c> does
/// (fheroes2 <c>src/fheroes2/game/game_mainmenu_ui.cpp:31-106</c>) plus the lantern sprites of
/// <c>Game::MainMenu</c> (<c>game_mainmenu.cpp:307-310</c>).
/// </summary>
/// <remarks>
/// C#-only helper shared by the client (<c>MainMenuScene</c>) and the comparison probe so the
/// baseline BMP produced by the probe is drawn by exactly the same code the game runs.
/// </remarks>
public static class MainMenuRenderer
{
    /// <summary>Draws the initial main menu screen into <paramref name="frame"/>.</summary>
    public static void DrawMainMenuScreen(ScreenBuffer frame, IcnAssets assets)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(assets);

        Sprite canvas = new(frame.Pixels);
        canvas.DisableTransformLayer();

        Sprite background = assets.GetImage(IcnFiles.Heroes, 0);
        ImageOps.Copy(background, 0, 0, canvas, background.OffsetX, background.OffsetY, background.Width, background.Height);

        DrawSprite(canvas, assets, IcnFiles.BtnShngl, MainMenuLayout.NewGameDefaultFrame);
        DrawSprite(canvas, assets, IcnFiles.BtnShngl, MainMenuLayout.LoadGameDefaultFrame);
        DrawSprite(canvas, assets, IcnFiles.BtnShngl, MainMenuLayout.HighScoresDefaultFrame);
        DrawSprite(canvas, assets, IcnFiles.BtnShngl, MainMenuLayout.CreditsDefaultFrame);
        DrawSprite(canvas, assets, IcnFiles.BtnShngl, MainMenuLayout.QuitDefaultFrame);

        FillScreenBorders(canvas, assets, new Rect(background.OffsetX, background.OffsetY, background.Width, background.Height));

        // game_mainmenu.cpp:307-310: lantern10 = SHNGANIM[0], lantern11 = getAnimatedIcnIndex( SHNGANIM, 0, 0 ).
        Sprite lantern10 = assets.GetImage(IcnFiles.ShngAnim, 0);
        ImageOps.Blit(lantern10, canvas, lantern10.OffsetX, lantern10.OffsetY);
        Sprite lantern11 = assets.GetImage(IcnFiles.ShngAnim, MainMenuLayout.AnimatedLanternIndex(0));
        ImageOps.Blit(lantern11, canvas, lantern11.OffsetX, lantern11.OffsetY);
    }

    /// <summary><c>drawSprite</c> (game_mainmenu_ui.cpp:31-36).</summary>
    public static void DrawSprite(Sprite output, IcnAssets assets, string icnFileName, int index)
    {
        Sprite sprite = assets.GetImage(icnFileName, index);
        ImageOps.Blit(sprite, 0, 0, output, sprite.OffsetX, sprite.OffsetY, sprite.Width, sprite.Height);
    }

    /// <summary>
    /// <c>renderWindowBackground</c> (game_mainmenu_ui.cpp:38-73): tiles the stone background
    /// over <paramref name="roi"/>.
    /// </summary>
    public static void RenderWindowBackground(Sprite output, IcnAssets assets, Rect roi)
    {
        if (roi.Width == 0 || roi.Height == 0)
        {
            return;
        }

        Sprite background = assets.GetImage(IcnFiles.StoneBak, 0);
        int stepX = (roi.Width + background.Width) / background.Width;
        int stepY = (roi.Height + background.Height) / background.Height;

        Point offset = new(roi.X, roi.Y);
        for (int y = 0; y < stepY; ++y)
        {
            offset = offset with { X = roi.X };
            int height = Math.Min(background.Height, roi.Height - (y * background.Height));

            for (int x = 0; x < stepX; ++x)
            {
                ImageOps.Copy(
                    background,
                    0,
                    0,
                    output,
                    offset.X,
                    offset.Y,
                    Math.Min(background.Width, roi.Width - (x * background.Width)),
                    height);
                offset = offset with { X = offset.X + background.Width };
            }

            offset = offset with { Y = offset.Y + background.Height };
        }
    }

    /// <summary>
    /// <c>fillScreenBorders</c> (game_mainmenu_ui.cpp:75-89): fills the area around the main
    /// image with the tiled stone background.
    /// </summary>
    public static void FillScreenBorders(Sprite output, IcnAssets assets, Rect backgroundRoi)
    {
        if (backgroundRoi.Y == 0)
        {
            RenderWindowBackground(output, assets, new Rect(0, 0, backgroundRoi.X, output.Height));
            RenderWindowBackground(output, assets, new Rect(backgroundRoi.X + backgroundRoi.Width, 0, output.Width - backgroundRoi.X - backgroundRoi.Width, output.Height));
        }
        else
        {
            RenderWindowBackground(output, assets, new Rect(0, 0, output.Width, backgroundRoi.Y));
            RenderWindowBackground(output, assets, new Rect(0, backgroundRoi.Y + backgroundRoi.Height, output.Width, output.Height - backgroundRoi.Y - backgroundRoi.Height));
        }
    }
}

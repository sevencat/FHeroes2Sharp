using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using SDL2;

namespace FHeroes2.App.Graphics;

/// <summary>
/// The SDL2 implementation of <see cref="IVideoHost"/>, the display / input side of
/// <c>Video::ShowVideo</c> (fheroes2 <c>src/fheroes2/game/game_video.cpp:104-344</c>).
/// </summary>
/// <remarks>
/// Reference counterparts: <c>fheroes2::Display::instance()</c> (screen.cpp), the
/// <c>ScreenPaletteRestorer</c> / <c>ApplicationClosureRestorer</c> / <c>CursorRestorer</c>
/// classes of ui_tool.cpp and <c>LocalEvent::HandleEvents</c> (localevent.cpp).
/// </remarks>
internal sealed class SdlVideoHost : IVideoHost
{
    private readonly ScreenBuffer _frame;
    private readonly SdlPresenter _presenter;
    private readonly IReadOnlyList<string>? _rootDirectories;
    private readonly Sprite _frameSprite;
    private Palette _savedPalette;

    public SdlVideoHost(ScreenBuffer frame, SdlPresenter presenter, IReadOnlyList<string>? rootDirectories = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(presenter);

        _frame = frame;
        _presenter = presenter;
        _rootDirectories = rootDirectories;
        _frameSprite = new Sprite(frame.Pixels);
        _frameSprite.DisableTransformLayer();
        _savedPalette = presenter.CurrentPalette;
    }

    /// <summary>game_video.cpp:166-167: <c>Display::width()/height()</c>.</summary>
    public Size DisplaySize => _frame.Size;

    /// <summary>Explicit data roots for the C# <c>--data</c> option; null uses the standard roots.</summary>
    public IReadOnlyList<string>? GetRootDirectories() => _rootDirectories;

    /// <summary>game_video.cpp:111-115 and 179-180: save the current palette and hide the cursor.</summary>
    public void BeginVideo()
    {
        _savedPalette = _presenter.CurrentPalette;
    }

    /// <summary>game_video.cpp:228 / 271 / 311: apply the video palette and <c>display.render( videoRoi )</c>.</summary>
    public void PresentFrame(Sprite display, byte[] palette, Rect dirtyRoi)
    {
        _ = dirtyRoi;

        ImageOps.Copy(display, 0, 0, _frameSprite, 0, 0, Math.Min(display.Width, _frameSprite.Width), Math.Min(display.Height, _frameSprite.Height));
        _frame.InvalidateAll();
        _presenter.SetPalette(new Palette(palette));
        _presenter.Present(_frame);
    }

    /// <summary>
    /// game_video.cpp:263-267: <c>LocalEvent::HandleEvents</c> plus the
    /// <c>isAnyKeyPressed() || MouseClickLeft() || MouseClickMiddle() || MouseClickRight()</c>
    /// skip detection. The reference <c>ApplicationClosureRestorer</c> ignores SDL_QUIT while a
    /// video is shown; the port consumes the event and treats it as a skip request.
    /// </summary>
    public bool HandleEvents(out bool skipRequested, out bool quitRequested)
    {
        skipRequested = false;
        quitRequested = false;

        while (SDL.SDL_PollEvent(out SDL.SDL_Event evt) != 0)
        {
            switch (evt.type)
            {
                case SDL.SDL_EventType.SDL_QUIT:
                    skipRequested = true;
                    break;
                case SDL.SDL_EventType.SDL_KEYDOWN:
                    skipRequested = true;
                    break;
                case SDL.SDL_EventType.SDL_MOUSEBUTTONDOWN:
                    if (evt.button.button == SDL.SDL_BUTTON_LEFT || evt.button.button == SDL.SDL_BUTTON_MIDDLE || evt.button.button == SDL.SDL_BUTTON_RIGHT)
                    {
                        skipRequested = true;
                    }

                    break;
                default:
                    break;
            }
        }

        return true;
    }

    /// <summary>Wait between event polls (the wait of <c>LocalEvent::HandleEvents(delay)</c>).</summary>
    public void Sleep(int milliseconds)
    {
        if (milliseconds > 0)
        {
            SDL.SDL_Delay((uint)milliseconds);
        }
    }

    /// <summary>Restore the palette saved by <see cref="BeginVideo"/> (restorer destructors).</summary>
    public void EndVideo()
    {
        _presenter.SetPalette(_savedPalette);
        _frame.InvalidateAll();
    }
}

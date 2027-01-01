using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.App.Scenes;

/// <summary>
/// The engine diagnostics screen: a palette strip, a moving marker and a frame counter bar.
/// It is the fallback scene of the client and the one the smoke test renders until the game data
/// and the menu scene exist (M2).
/// </summary>
/// <remarks>
/// C#-only placeholder drawn into the indexed frame buffer; the reference implementation has no
/// diagnostics screen (the closest is <c>fheroes2::showTeamInfo</c>, game_mainmenu.cpp:123).
/// </remarks>
public sealed class DiagnosticsScene
{
    private const int PaletteLeft = 10;
    private const int PaletteTop = 8;
    private const int PaletteBlockHeight = 18;
    private const int MarkerWidth = 28;
    private const int MarkerTop = 240;

    private readonly ScreenBuffer _frame;
    private readonly byte _backgroundIndex;
    private readonly byte _highlightIndex;
    private readonly Point? _cursor;

    private double _elapsedSeconds;

    public DiagnosticsScene(ScreenBuffer frame, Point? cursor = null)
    {
        ArgumentNullException.ThrowIfNull(frame);

        _frame = frame;
        _backgroundIndex = frame.Palette.FindDarkestIndex();
        _highlightIndex = frame.Palette.FindBrightestIndex();
        _cursor = cursor;
    }

    public void Update(double elapsedSeconds)
    {
        if (elapsedSeconds > 0)
        {
            _elapsedSeconds += elapsedSeconds;
        }
    }

    public void Draw()
    {
        // The frame is repainted from scratch, so the whole screen is dirty.
        _frame.InvalidateAll();

        PixelBuffer pixels = _frame.Pixels;
        pixels.Fill(_backgroundIndex);

        // 256 palette blocks in two rows of 128.
        int blockWidth = (ScreenBuffer.DefaultWidth - (PaletteLeft * 2)) / 128;
        for (int index = 0; index < Palette.ColorCount; ++index)
        {
            int row = index / 128;
            int column = index % 128;
            int x = PaletteLeft + (column * blockWidth);
            int y = PaletteTop + (row * PaletteBlockHeight);
            FillRect(pixels, new Rect(x, y, blockWidth, PaletteBlockHeight - 1), (byte)index);
        }

        // A marker that travels across the screen, so an animation can be checked by comparing
        // two screenshots taken at different frames.
        int travel = ScreenBuffer.DefaultWidth - (MarkerWidth * 2);
        int markerX = MarkerWidth + (int)(((_elapsedSeconds * 120.0) % travel + travel) % travel);
        FillRect(pixels, new Rect(markerX, MarkerTop, MarkerWidth, 6), _highlightIndex);

        if (_cursor is Point cursor)
        {
            // Synthetic cursor position used by scripted screenshots to show a hover state.
            FillRect(pixels, new Rect(cursor.X - 1, cursor.Y - 1, 3, 3), _highlightIndex);
        }
    }

    private static void FillRect(PixelBuffer pixels, in Rect rect, byte value)
    {
        Rect clipped = rect.Intersect(pixels.Bounds);
        if (clipped.IsEmpty)
        {
            return;
        }

        for (int y = clipped.Y; y < clipped.Bottom; ++y)
        {
            pixels.Row(y).Slice(clipped.X, clipped.Width).Fill(value);
        }
    }
}

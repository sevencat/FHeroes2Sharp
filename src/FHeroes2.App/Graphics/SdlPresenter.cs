using System.Runtime.InteropServices;
using FHeroes2.Core.Diagnostics;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using SDL2;

namespace FHeroes2.App.Graphics;

/// <summary>
/// SDL2 implementation of the screen presenter. It mirrors the rendering path of
/// <c>fheroes2</c> <c>src/engine/screen.cpp</c> one to one:
/// <list type="bullet">
/// <item>an 8 bit indexed <c>SDL_Surface</c> of the logical 640x480 size holds the palette;</item>
/// <item>when a render driver advertises <c>SDL_PIXELFORMAT_INDEX8</c> the texture is created from
/// that surface, otherwise the frame is converted to 32 bit pixels;</item>
/// <item>only the dirty rectangle is uploaded with <c>SDL_UpdateTexture</c>;</item>
/// <item><c>SDL_RenderSetLogicalSize</c> lets SDL do the integer scaling and the letterboxing.</item>
/// </list>
/// <para>
/// Pointers into fheroes2 <c>src/engine/screen.cpp</c> (SDL2 backend, <c>RenderEngine</c>):
/// <c>allocate</c> (1181), <c>copyImageToSurface</c> (275), <c>render</c> (1134),
/// <c>updatePalette</c> (1339), <c>_createPalette</c> (1358).
/// </para>
/// </summary>
internal sealed class SdlPresenter : IDisposable
{
    private readonly IntPtr _window;
    private readonly IntPtr _renderer;
    private readonly IntPtr _texture;
    private readonly IntPtr _surface;
    private readonly bool _paletteMode;
    private readonly uint[] _conversionBuffer;
    private readonly uint[] _lookup;

    private Palette _palette;
    private bool _disposed;

    /// <summary>
    /// Creates the window, the renderer, the indexed surface and the texture.
    /// Source: <c>RenderEngine::allocate</c> (screen.cpp:1181-1337); the window is created at
    /// line 716, the renderer at 1287, the surface at 1273, the logical size at 1313 and the
    /// texture at 1320.
    /// </summary>
    public SdlPresenter(Size logicalSize, int windowScale, bool fullscreen, Palette palette)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(logicalSize.Width, nameof(logicalSize));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(logicalSize.Height, nameof(logicalSize));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(windowScale, nameof(logicalSize));
        ArgumentNullException.ThrowIfNull(palette);

        LogicalSize = logicalSize;
        _palette = palette;

        // screen.cpp:716: window of the game resolution, SDL_WINDOW_RESIZABLE makes the window
        // follow SDL_RenderSetLogicalSize.
        Size windowSize = logicalSize * windowScale;
        _window = SDL.SDL_CreateWindow(
            BuildInfo.DisplayName,
            SDL.SDL_WINDOWPOS_CENTERED,
            SDL.SDL_WINDOWPOS_CENTERED,
            windowSize.Width,
            windowSize.Height,
            SDL.SDL_WindowFlags.SDL_WINDOW_SHOWN | SDL.SDL_WindowFlags.SDL_WINDOW_RESIZABLE);

        if (_window == IntPtr.Zero)
        {
            throw new InvalidOperationException($"SDL_CreateWindow failed: {SDL.SDL_GetError()}");
        }

        // screen.cpp:1287: SDL_CreateRenderer( _window, _driverIndex, SDL_RENDERER_ACCELERATED )
        _renderer = SDL.SDL_CreateRenderer(
            _window,
            -1,
            SDL.SDL_RendererFlags.SDL_RENDERER_ACCELERATED);

        if (_renderer == IntPtr.Zero)
        {
            Dispose();
            throw new InvalidOperationException($"SDL_CreateRenderer failed: {SDL.SDL_GetError()}");
        }

        // screen.cpp:1302: SDL_SetHint( SDL_HINT_RENDER_SCALE_QUALITY, "nearest" )
        SDL.SDL_SetHint(SDL.SDL_HINT_RENDER_SCALE_QUALITY, "nearest");

        // screen.cpp:1313: SDL_RenderSetLogicalSize( _renderer, gameWidth, gameHeight )
        if (SDL.SDL_RenderSetLogicalSize(_renderer, logicalSize.Width, logicalSize.Height) < 0)
        {
            Dispose();
            throw new InvalidOperationException($"SDL_RenderSetLogicalSize failed: {SDL.SDL_GetError()}");
        }

        // fheroes2 prefers an 8 bit palette texture when the driver supports it.
        _paletteMode = SupportsPaletteMode();

        // screen.cpp:1273: SDL_CreateRGBSurface( 0, gameWidth, gameHeight, isPaletteModeSupported ? 8 : 32, ... )
        _surface = SDL.SDL_CreateRGBSurface(0, logicalSize.Width, logicalSize.Height, _paletteMode ? 8 : 32, 0, 0, 0, 0);
        if (_surface == IntPtr.Zero)
        {
            Dispose();
            throw new InvalidOperationException($"SDL_CreateRGBSurface failed: {SDL.SDL_GetError()}");
        }

        ApplyPalette();

        // screen.cpp:1320: SDL_CreateTextureFromSurface( _renderer, _surface )
        _texture = SDL.SDL_CreateTextureFromSurface(_renderer, _surface);
        if (_texture == IntPtr.Zero)
        {
            Dispose();
            throw new InvalidOperationException($"SDL_CreateTextureFromSurface failed: {SDL.SDL_GetError()}");
        }

        _conversionBuffer = new uint[logicalSize.Area];
        _lookup = IndexedFrameConverter.BuildLookup(palette);

        if (fullscreen && SDL.SDL_SetWindowFullscreen(_window, (uint)SDL.SDL_WindowFlags.SDL_WINDOW_FULLSCREEN_DESKTOP) < 0)
        {
            GameLog.Warn($"Fullscreen could not be enabled: {SDL.SDL_GetError()}");
        }
    }

    public Size LogicalSize { get; }

    /// <summary>The palette currently applied to the surface (<c>_palette</c>).</summary>
    public Palette CurrentPalette => _palette;

    public bool IsPaletteMode => _paletteMode;

    public bool IsFullscreen =>
        (SDL.SDL_GetWindowFlags(_window) & (uint)SDL.SDL_WindowFlags.SDL_WINDOW_FULLSCREEN) != 0;

    /// <summary>Replaces the palette of the texture and of the lookup table.</summary>
    /// <remarks>
    /// Counterpart of <c>RenderEngine::updatePalette</c> (screen.cpp:1339-1355) and its
    /// <c>SDL_SetPaletteColors</c> call at line 1346.
    /// </remarks>
    public void SetPalette(Palette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        _palette = palette;
        Array.Copy(IndexedFrameConverter.BuildLookup(palette), _lookup, _lookup.Length);
        ApplyPalette();
    }

    /// <summary>Uploads the dirty region of the frame and blits the texture to the window.</summary>
    /// <remarks>
    /// Counterpart of <c>RenderEngine::render</c> (screen.cpp:1134-1180): upload (1146/1158),
    /// <c>SDL_RenderClear</c> (1166), <c>SDL_RenderCopy</c> (1172) and
    /// <c>SDL_RenderPresent</c> (1178).
    /// </remarks>
    public void Present(ScreenBuffer frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (frame.Size != LogicalSize)
        {
            throw new ArgumentException($"The frame is {frame.Size} but the presenter expects {LogicalSize}.", nameof(frame));
        }

        Upload(frame);

        // screen.cpp:1166: SDL_RenderClear( _renderer )
        if (SDL.SDL_RenderClear(_renderer) < 0)
        {
            throw new InvalidOperationException($"SDL_RenderClear failed: {SDL.SDL_GetError()}");
        }

        // screen.cpp:1172: SDL_RenderCopy( _renderer, _texture, nullptr, nullptr )
        SDL.SDL_Rect full = new() { x = 0, y = 0, w = LogicalSize.Width, h = LogicalSize.Height };
        if (SDL.SDL_RenderCopy(_renderer, _texture, ref full, ref full) < 0)
        {
            throw new InvalidOperationException($"SDL_RenderCopy failed: {SDL.SDL_GetError()}");
        }

        // screen.cpp:1178: SDL_RenderPresent( _renderer )
        SDL.SDL_RenderPresent(_renderer);
    }

    /// <summary>Writes the logical framebuffer to a PNG file, for screenshot gates.</summary>
    /// <remarks>C#-only tooling; the reference engine has no screenshot command in M0/M1.</remarks>
    public void SaveFrame(string path, ScreenBuffer frame)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(frame);

        using FileStream stream = File.Create(path);
        PngWriter.WriteRgba(stream, frame.Pixels, _palette);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_texture != IntPtr.Zero)
        {
            SDL.SDL_DestroyTexture(_texture);
        }

        if (_surface != IntPtr.Zero)
        {
            SDL.SDL_FreeSurface(_surface);
        }

        if (_renderer != IntPtr.Zero)
        {
            SDL.SDL_DestroyRenderer(_renderer);
        }

        if (_window != IntPtr.Zero)
        {
            SDL.SDL_DestroyWindow(_window);
        }
    }

    /// <summary>
    /// Checks whether a render driver advertises <c>SDL_PIXELFORMAT_INDEX8</c>.
    /// Source: screen.cpp:1232-1265 (the <c>isPaletteModeSupported</c> scan inside
    /// <c>allocate</c>, the format check at line 1252).
    /// </summary>
    private unsafe bool SupportsPaletteMode()
    {
        int driverCount = SDL.SDL_GetNumRenderDrivers();
        for (int driverId = 0; driverId < driverCount; ++driverId)
        {
            if (SDL.SDL_GetRenderDriverInfo(driverId, out SDL.SDL_RendererInfo info) != 0)
            {
                continue;
            }

            if ((info.flags & (uint)SDL.SDL_RendererFlags.SDL_RENDERER_ACCELERATED) == 0)
            {
                continue;
            }

            for (uint i = 0; i < info.num_texture_formats; ++i)
            {
                if (info.texture_formats[i] == SDL.SDL_PIXELFORMAT_INDEX8)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void ApplyPalette()
    {
        if (!_paletteMode)
        {
            return;
        }

        SDL.SDL_Color[] colors = new SDL.SDL_Color[Palette.ColorCount];
        for (int i = 0; i < Palette.ColorCount; ++i)
        {
            RgbaColor color = _palette[i];
            colors[i] = new SDL.SDL_Color { r = color.R, g = color.G, b = color.B, a = 255 };
        }

        // screen.cpp:1346: SDL_SetPaletteColors( _surface->format->palette, _palette8Bit.data(), 0, 256 )
        SDL.SDL_Surface surface = Marshal.PtrToStructure<SDL.SDL_Surface>(_surface);
        if (SDL.SDL_SetPaletteColors(surface.format, colors, 0, Palette.ColorCount) < 0)
        {
            GameLog.Warn($"SDL_SetPaletteColors failed: {SDL.SDL_GetError()}");
        }
    }

    private void Upload(ScreenBuffer frame)
    {
        Rect dirty = frame.TakeDirtyRegion();
        if (dirty.IsEmpty)
        {
            return;
        }

        if (_paletteMode)
        {
            // 8 bit texture: upload the indexed pixels of the dirty rectangle row by row.
            PixelBuffer pixels = frame.Pixels;
            byte[] region = new byte[dirty.Area];
            for (int y = 0; y < dirty.Height; ++y)
            {
                Buffer.BlockCopy(pixels.Pixels, ((dirty.Y + y) * pixels.Stride) + dirty.X, region, y * dirty.Width, dirty.Width);
            }

            SDL.SDL_Rect area = new() { x = dirty.X, y = dirty.Y, w = dirty.Width, h = dirty.Height };
            GCHandle pinned = GCHandle.Alloc(region, GCHandleType.Pinned);
            try
            {
                // screen.cpp:1158: SDL_UpdateTexture( _texture, &area, _surface->pixels, _surface->pitch )
                int result = SDL.SDL_UpdateTexture(_texture, ref area, pinned.AddrOfPinnedObject(), dirty.Width);
                if (result < 0)
                {
                    throw new InvalidOperationException($"SDL_UpdateTexture failed: {SDL.SDL_GetError()}");
                }
            }
            finally
            {
                pinned.Free();
            }

            return;
        }

        Rect converted = IndexedFrameConverter.ConvertRegion(frame, dirty, _lookup, _conversionBuffer);
        SDL.SDL_Rect convertedArea = new() { x = converted.X, y = converted.Y, w = converted.Width, h = converted.Height };
        GCHandle handle = GCHandle.Alloc(_conversionBuffer, GCHandleType.Pinned);
        try
        {
            // screen.cpp:1146/1158 (32 bit path): SDL_UpdateTexture( _texture, ..., pitch = w * 4 )
            int result = SDL.SDL_UpdateTexture(_texture, ref convertedArea, handle.AddrOfPinnedObject(), converted.Width * IndexedFrameConverter.BytesPerPixel);
            if (result < 0)
            {
                throw new InvalidOperationException($"SDL_UpdateTexture failed: {SDL.SDL_GetError()}");
            }
        }
        finally
        {
            handle.Free();
        }
    }
}

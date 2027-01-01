using FHeroes2.App.Graphics;
using FHeroes2.App.Scenes;
using FHeroes2.Assets;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Diagnostics;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Timing;
using System.Diagnostics;
using SDL2;

namespace FHeroes2.App;

/// <summary>
/// Composition root and SDL2 host of the desktop client: owns the SDL lifetime, the window and
/// renderer (through <see cref="SdlPresenter"/>), the frame loop and the active scene.
/// </summary>
/// <remarks>
/// Counterpart of the startup in fheroes2 <c>src/fheroes2/game/fheroes2.cpp:56</c> (<c>main</c>:
/// logging, data directory, display, translations, event handler and the main loop) and of
/// <c>Game::runMainGameLoop</c> (game_mainmenu.cpp:123). The reference drives its input through
/// <c>LocalEvent</c> (<c>src/engine/localevent.cpp</c>); the port polls SDL directly with
/// <c>SDL_PollEvent</c> until the scene stack of M2 replaces the diagnostics scene.
/// </remarks>
public sealed class GameHost : IDisposable
{
    private readonly CommandLineOptions _options;
    private readonly FrameTimer _timer = new();
    private readonly ScreenBuffer _frame;
    private readonly DiagnosticsScene _diagnostics;
    private readonly GameText _text = new();
    private readonly string? _dataDirectory;
    private string _selectedLanguage = string.Empty;

    private SdlPresenter? _presenter;
    private Palette _palette = new();
    private bool _sdlInitialised;
    private int _smokeFramesRendered;
    private bool _screenshotTaken;
    private bool _screenshotRequested;
    private bool _disposed;

    public GameHost(CommandLineOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _dataDirectory = options.DataDirectory ?? Environment.GetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable);
        _screenshotRequested = options.ScreenshotPath is not null;

        if (options.ScreenshotPath is not null)
        {
            // The screenshot cannot happen before the first frame has been drawn.
            _screenshotRequested = true;
        }

        _frame = new ScreenBuffer(ScreenBuffer.DefaultSize, _palette);
        _diagnostics = new DiagnosticsScene(_frame, options.Cursor);
        ApplyLanguage(options.Language ?? string.Empty);
    }

    /// <summary>Process exit code; non zero when SDL or the window could not be created.</summary>
    public int ExitCode { get; private set; }

    /// <summary>Runs the client until the window is closed or the smoke frame budget is spent.</summary>
    public void Run()
    {
        if (SDL.SDL_Init(SDL.SDL_INIT_VIDEO) < 0)
        {
            GameLog.Error($"SDL_Init failed: {SDL.SDL_GetError()}");
            ExitCode = 1;
            return;
        }

        _sdlInitialised = true;

        try
        {
            _presenter = new SdlPresenter(ScreenBuffer.DefaultSize, _options.WindowScale, _options.Fullscreen, _palette);

            GameLog.Info(
                $"Presentation ready: logical {ScreenBuffer.DefaultWidth}x{ScreenBuffer.DefaultHeight}, " +
                $"x{_options.WindowScale} scale, palette mode {(_presenter.IsPaletteMode ? "yes" : "no")}.");

            if (_options.SmokeFrames is int frames)
            {
                GameLog.Info($"Smoke mode: the client will exit after {frames} rendered frames.");
            }

            Loop();
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            GameLog.Error("The client stopped because of an SDL error", exception);
            ExitCode = 1;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _presenter?.Dispose();
        _presenter = null;

        if (_sdlInitialised)
        {
            SDL.SDL_Quit();
            _sdlInitialised = false;
        }
    }

    private void Loop()
    {
        bool running = true;
        long previousTicks = Stopwatch.GetTimestamp();

        while (running)
        {
            running = PumpEvents();

            long nowTicks = Stopwatch.GetTimestamp();
            double elapsedSeconds = (nowTicks - previousTicks) / (double)Stopwatch.Frequency;
            previousTicks = nowTicks;

            _timer.Tick(elapsedSeconds);
            _diagnostics.Update(elapsedSeconds);
            _diagnostics.Draw();

            _presenter!.Present(_frame);

            _smokeFramesRendered++;
            TryCaptureScreenshot();

            if (_options.SmokeFrames is int frames && _smokeFramesRendered >= frames)
            {
                running = false;
            }

            // Yield so that the message pump stays responsive on platforms whose window messages
            // are not fully driven by SDL_PollEvent.
            SDL.SDL_Delay(1);
        }
    }

    private bool PumpEvents()
    {
        bool running = true;

        while (SDL.SDL_PollEvent(out SDL.SDL_Event evt) != 0)
        {
            if (evt.type == SDL.SDL_EventType.SDL_QUIT)
            {
                running = false;
            }
            else if (evt.type == SDL.SDL_EventType.SDL_KEYDOWN && evt.key.keysym.sym == SDL.SDL_Keycode.SDLK_ESCAPE)
            {
                running = false;
            }
            else if (evt.type == SDL.SDL_EventType.SDL_KEYDOWN && evt.key.keysym.sym == SDL.SDL_Keycode.SDLK_F2)
            {
                ToggleLanguage();
            }
        }

        return running;
    }

    /// <summary>
    /// Selects a language the way <c>Settings::setGameLanguage</c> does (settings.cpp:591-621):
    /// an empty name resets to English, otherwise the catalog <c>&lt;name&gt;.mo</c> is looked up
    /// below the asset roots (<c>translations/</c>, <c>files/lang/</c>).
    /// </summary>
    private void ApplyLanguage(string language)
    {
        _selectedLanguage = language;
        _text.SetLanguage(language, _dataDirectory);
    }

    /// <summary>F2 switches between the configured language and the built-in English text.</summary>
    private void ToggleLanguage()
    {
        ApplyLanguage(_text.HasTranslation ? string.Empty : _selectedLanguage);
        GameLog.Info($"Language: '{(_text.HasTranslation ? _text.CurrentLanguage : "en")}' ({_text.EntryCount} entries).");
    }

    private void TryCaptureScreenshot()
    {
        if (!_screenshotRequested || _screenshotTaken || _options.ScreenshotPath is null)
        {
            return;
        }

        int captureFrame = _options.ScreenshotFrame;
        if (_options.SmokeFrames is int smokeFrames && smokeFrames < captureFrame)
        {
            captureFrame = smokeFrames;
        }

        if (_smokeFramesRendered < Math.Max(1, captureFrame))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_options.ScreenshotPath))!);
        _presenter!.SaveFrame(_options.ScreenshotPath, _frame);
        _screenshotTaken = true;
        GameLog.Info($"Screenshot written to '{Path.GetFullPath(_options.ScreenshotPath)}'.");
    }
}

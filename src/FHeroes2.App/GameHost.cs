using FHeroes2.App.Graphics;
using FHeroes2.App.Scenes;
using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Diagnostics;
using FHeroes2.Core.Geometry;
using FHeroes2.Game;
using FHeroes2.Game.Audio;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Timing;
using System.Diagnostics;
using SDL2;
using CoreAudio = FHeroes2.Core.Audio.Audio;
using MusicPlayer = FHeroes2.Core.Audio.Music;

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
    private MainMenuScene? _mainMenu;
    private AssetBundle? _bundle;
    private AudioManager.AudioInitializer? _audioInitializer;
    private SdlVideoHost? _videoHost;
    private Point _mouse = Point.Zero;
    private bool _leftDown;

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

        if (options.Cursor is Point cursor)
        {
            _mouse = cursor;
        }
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
            // fheroes2.cpp: CoreInitializer initializes SDL's audio and video subsystems and
            // Audio::Init (core.cpp:115-140). A missing audio device must not prevent the window
            // from opening, so the audio subsystem failure is only logged.
            try
            {
                if (SDL.SDL_InitSubSystem(SDL.SDL_INIT_AUDIO) == 0)
                {
                    CoreAudio.Init();
                }
                else
                {
                    GameLog.Warn($"SDL audio subsystem initialization failed: {SDL.SDL_GetError()}");
                }
            }
            catch (DllNotFoundException exception)
            {
                GameLog.Warn($"The SDL2_mixer library is not available: {exception.Message}");
            }

            _presenter = new SdlPresenter(ScreenBuffer.DefaultSize, _options.WindowScale, _options.Fullscreen, _palette);

            GameLog.Info(
                $"Presentation ready: logical {ScreenBuffer.DefaultWidth}x{ScreenBuffer.DefaultHeight}, " +
                $"x{_options.WindowScale} scale, palette mode {(_presenter.IsPaletteMode ? "yes" : "no")}.");

            if (_options.Scene == SceneKind.MainMenu)
            {
                StartMainMenu();
            }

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

        Video.Host = null;
        _videoHost = null;

        _presenter?.Dispose();
        _presenter = null;

        _audioInitializer?.Dispose();
        _audioInitializer = null;

        if (_sdlInitialised)
        {
            CoreAudio.Quit();
            SDL.SDL_Quit();
            _sdlInitialised = false;
        }

        _bundle?.Dispose();
        _bundle = null;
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

            if (_mainMenu is not null)
            {
                if (_options.Cursor is null)
                {
                    // The reference polls the mouse position every frame (LocalEvent::HandleEvents).
                    ReadMousePosition();
                }

                _mainMenu.UpdateMouse(_mouse, _leftDown);
                _mainMenu.UpdateAnimation(_mouse);
            }
            else
            {
                _diagnostics.Update(elapsedSeconds);
                _diagnostics.Draw();
            }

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
            else if (_mainMenu is not null)
            {
                running = HandleMainMenuEvent(evt, running);
            }
        }

        return running;
    }

    private void StartMainMenu()
    {
        AssetBundle? bundle = TryOpenAssetBundle();
        if (bundle is null)
        {
            GameLog.Error("The game data (heroes2.agg) was not found; the diagnostics scene stays active.");
            return;
        }

        _bundle = bundle;
        InitializeAudio(bundle);

        // game_mainmenu.cpp:124-129: the intro logos play before the main menu loop.
        if (_presenter is not null)
        {
            _videoHost = new SdlVideoHost(_frame, _presenter, BuildRootDirectories());
            Video.Host = _videoHost;
            PlayIntroVideos();
        }

        _mainMenu = new MainMenuScene(_frame, new IcnAssets(bundle), _text);
        _mainMenu.DrawMainMenuScreen();
        // game_mainmenu.cpp:252.
        AudioManager.PlayMusicAsync(Mus.MAINMENU, MusicPlayer.PlaybackMode.ResumeAndPlayInfinite);
        GameLog.Info("Main menu ready.");
    }

    /// <summary><c>Game::runMainGameLoop</c> intro logos (game_mainmenu.cpp:124-129).</summary>
    private void PlayIntroVideos()
    {
        foreach (string logo in new[] { "NWCLOGO.SMK", "CYLOGO.SMK", "H2XINTRO.SMK" })
        {
            Video.ShowVideo([new Video.VideoInfo(logo, Video.VideoControl.PLAY_CUTSCENE)]);
        }
    }

    /// <summary>The data roots used for <c>files/soundfonts</c>, <c>files/timidity</c> and videos.</summary>
    private List<string> BuildRootDirectories()
    {
        List<string> roots = [];
        if (!string.IsNullOrEmpty(_dataDirectory) && !roots.Contains(_dataDirectory))
        {
            roots.Add(_dataDirectory);
        }

        foreach (string root in AssetLocator.GetRootDirectories())
        {
            if (!roots.Contains(root))
            {
                roots.Add(root);
            }
        }

        return roots;
    }

    /// <summary>
    /// <c>createAudioComponent</c> (game_init.cpp:283-321): finds the MIDI soundfonts below
    /// <c>files/soundfonts</c> and <c>files/timidity/timidity.cfg</c>, then creates the
    /// <c>AudioManager::AudioInitializer</c>.
    /// </summary>
    private void InitializeAudio(AssetBundle bundle)
    {
        List<string> roots = BuildRootDirectories();

        List<string> midiSoundFonts = [];
        foreach (string root in roots)
        {
            string soundFontsDir = Path.Combine(root, "files", "soundfonts");
            if (Directory.Exists(soundFontsDir))
            {
                midiSoundFonts.AddRange(AssetLocator.ReadDir(soundFontsDir, ".sf2"));
                midiSoundFonts.AddRange(AssetLocator.ReadDir(soundFontsDir, ".sf3"));
            }
        }

        string timidityCfgPath = string.Empty;
        foreach (string root in roots)
        {
            string candidate = Path.Combine(root, "files", "timidity", "timidity.cfg");
            if (File.Exists(candidate))
            {
                timidityCfgPath = candidate;
                break;
            }
        }

        _audioInitializer = new AudioManager.AudioInitializer(
            bundle.BaseArchivePath,
            bundle.ExpansionArchivePath ?? string.Empty,
            midiSoundFonts,
            timidityCfgPath);
    }

    private AssetBundle? TryOpenAssetBundle()
    {
        if (_dataDirectory is not null)
        {
            string candidate = Path.Combine(_dataDirectory, "Data", "Heroes2.agg");
            string file = File.Exists(candidate) ? candidate : Path.Combine(_dataDirectory, "Heroes2.agg");
            if (File.Exists(file))
            {
                // agg.cpp:62-112 (AGG::AGGInitializer::init): the archive found in the --data
                // directory is opened directly; expansion heroes2x.agg is resolved as a sibling.
                return AssetBundle.OpenFromArchive(file);
            }
        }

        return AssetBundle.Open();
    }

    private void ReadMousePosition()
    {
        // SDL_GetMouseState reports window coordinates; the logical size is set with
        // SDL_RenderSetLogicalSize so the values are already in logical pixels.
        SDL.SDL_GetMouseState(out int x, out int y);
        _mouse = new Point(x, y);
    }

    private bool HandleMainMenuEvent(SDL.SDL_Event evt, bool running)
    {
        if (evt.type == SDL.SDL_EventType.SDL_MOUSEMOTION)
        {
            if (_options.Cursor is null)
            {
                _mouse = new Point(evt.motion.x, evt.motion.y);
            }
        }
        else if (evt.type == SDL.SDL_EventType.SDL_MOUSEBUTTONDOWN)
        {
            if (_options.Cursor is null)
            {
                _mouse = new Point(evt.button.x, evt.button.y);
            }

            if (evt.button.button == SDL.SDL_BUTTON_LEFT)
            {
                _leftDown = true;
            }
            else if (evt.button.button == SDL.SDL_BUTTON_RIGHT)
            {
                _mainMenu!.Click(_mouse, rightButton: true);
                if (_mainMenu.HoverHelp is { } help)
                {
                    GameLog.Info($"[{help.Header}] {help.Body}");
                }
            }
        }
        else if (evt.type == SDL.SDL_EventType.SDL_MOUSEBUTTONUP)
        {
            if (evt.button.button == SDL.SDL_BUTTON_LEFT)
            {
                _leftDown = false;
                if (_mainMenu!.Click(_mouse, rightButton: false) is var action && action != MenuAction.None)
                {
                    return HandleMenuAction(action);
                }
            }
        }
        else if (evt.type == SDL.SDL_EventType.SDL_KEYDOWN && evt.key.keysym.sym == SDL.SDL_Keycode.SDLK_ESCAPE)
        {
            // Escape is the DEFAULT_CANCEL hot key: it asks to quit (game_mainmenu.cpp:397).
            running = false;
        }
        else if (evt.type == SDL.SDL_EventType.SDL_KEYDOWN)
        {
            MenuAction action = _mainMenu!.HotKey(KeyName(evt.key.keysym.sym));
            if (action != MenuAction.None)
            {
                return HandleMenuAction(action);
            }
        }

        return running;
    }

    private bool HandleMenuAction(MenuAction action)
    {
        GameLog.Info($"Main menu action: {action}");
        return action != MenuAction.Quit;
    }

    private static string KeyName(SDL.SDL_Keycode key) => key switch
    {
        SDL.SDL_Keycode.SDLK_n => "N",
        SDL.SDL_Keycode.SDLK_l => "L",
        SDL.SDL_Keycode.SDLK_h => "H",
        SDL.SDL_Keycode.SDLK_c => "C",
        SDL.SDL_Keycode.SDLK_t => "T",
        SDL.SDL_Keycode.SDLK_q => "Q",
        SDL.SDL_Keycode.SDLK_ESCAPE => "Escape",
        _ => string.Empty,
    };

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

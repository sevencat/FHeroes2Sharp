using System.Globalization;
using System.Text;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary><c>AdventureMapScrollSpeed</c> (fheroes2 <c>src/fheroes2/system/settings.h:45-52</c>).</summary>
public enum AdventureMapScrollSpeed
{
    None = 0,
    Slow = 1,
    Normal = 2,
    Fast = 3,
    VeryFast = 4,
}

/// <summary><c>MusicSource</c> (settings.h:54-59).</summary>
public enum MusicSource
{
    MidiOriginal,
    MidiExpansion,
    External,
}

/// <summary><c>ZoomLevel</c> (settings.h:61-67).</summary>
public enum ZoomLevel : byte
{
    Level0 = 0,
    Level1 = 1,
    Level2 = 2,
    Level3 = 3,
}

/// <summary><c>InterfaceType</c> (settings.h:69-74).</summary>
public enum InterfaceType : byte
{
    Good = 0,
    Evil = 1,
    Dynamic = 2,
}

/// <summary><c>SaveFileSortingMethod</c> (settings.h:76-80).</summary>
public enum SaveFileSortingMethod : byte
{
    Filename,
    Timestamp,
}

/// <summary><c>BattleTurnOrderState</c> (settings.h:82-87).</summary>
public enum BattleTurnOrderState : byte
{
    Off = 0,
    Top = 1,
    Bottom = 2,
}

/// <summary>
/// Game options, the equivalent of the <c>Settings</c> singleton
/// (fheroes2 <c>src/fheroes2/system/settings.h:89-481</c>, <c>src/fheroes2/system/settings.cpp</c>).
/// </summary>
/// <remarks>
/// The port covers the option model and the configuration-file handling (<c>Read</c>, <c>Save</c>,
/// <c>getOptionsString</c>, all getters/setters). Parts that the reference delegates to engine
/// subsystems which are not ported yet are limited to their option bits: <c>setFullScreen</c>,
/// <c>setVSync</c>, <c>setScreenScalingTypeNearest</c> (engine window), <c>setMonochromeCursor</c>
/// (Cursor), <c>setTextSupportMode</c> (Logging), <c>updateAlphabet</c> (font resources), the
/// <c>Maps::FileInfo</c>/<c>Players</c> fields and the save-game serialization.
/// </remarks>
public sealed class Settings
{
    /// <summary><c>Settings::configFileName</c> (settings.h:92).</summary>
    public const string ConfigFileName = "fheroes2.cfg";

    /// <summary><c>defaultBattleSpeed</c> (settings.h:43).</summary>
    public const int DefaultBattleSpeed = 4;

    /// <summary><c>defaultSpeedDelay</c> (settings.cpp:91).</summary>
    private const int DefaultSpeedDelay = 5;

    // GameOptions (settings.cpp:53-82).
    private const uint GameFirstRun = 0x00000001;
    private const uint GamePriceLoyalty = 0x00000004;
    private const uint GameRenderVSync = 0x00000008;
    private const uint GameTextSupportMode = 0x00000010;
    private const uint GameMonochromeCursor = 0x00000020;
    private const uint GameShowControlPanel = 0x00000040;
    private const uint GameShowRadar = 0x00000080;
    private const uint GameShowIcons = 0x00000100;
    private const uint GameShowButtons = 0x00000200;
    private const uint GameShowStatus = 0x00000400;
    private const uint GameFullscreen = 0x00008000;
    private const uint Game3DAudio = 0x00010000;
    private const uint GameSystemInfo = 0x00020000;
    private const uint GameCursorSoftEmulation = 0x00040000;
    private const uint GameBattleHighlightMovementArea = 0x00080000;
    private const uint GameHideInterface = 0x00100000;
    private const uint GameBattleShowDamage = 0x00200000;
    private const uint GameBattleShowHitPointsBar = 0x00400000;
    private const uint GameBattleShowGrid = 0x00800000;
    private const uint GameBattleShowMouseShadow = 0x01000000;
    private const uint GameBattleShowMoveShadow = 0x02000000;
    private const uint GameBattleAutoResolve = 0x04000000;
    private const uint GameBattleAutoSpellcast = 0x08000000;
    private const uint GameAutoSaveAtBeginningOfTurn = 0x10000000;
    private const uint GameScreenScalingTypeNearest = 0x20000000;
    private const uint GameNumericArmyEstimationView = 0x40000000;

    // EditorOptions (settings.cpp:84-89).
    private const uint EditorAnimation = 0x00000002;

    // Game::TYPE_* (src/fheroes2/game/game.h:42-54).
    private const int TypeCampaign = 0x02;

    private static readonly Lazy<Settings> Instance = new(() => new Settings());

    // Game related options.
    private uint _gameOptions;

    // Editor related options.
    private uint _editorOptions;

    private ResolutionInfo _resolutionInfo;
    private Point _windowPos;
    private int _gameDifficulty;
    private string _gameLanguage = string.Empty;
    private string _loadedFileLanguage = string.Empty;
    private SaveFileSortingMethod _saveFileSortType;
    private int _soundVolume;
    private int _musicVolume;
    private MusicSource _musicType;
    private int _controllerPointerSpeed;
    private int _heroesSpeed;
    private int _aiSpeed;
    private int _scrollSpeed;
    private int _battleSpeed;
    private int _gameType;
    private ZoomLevel _viewWorldZoomLevel = ZoomLevel.Level1;
    private InterfaceType _interfaceType = InterfaceType.Good;
    private BattleTurnOrderState _battleTurnOrderState = BattleTurnOrderState.Off;
    private bool _isMapSmoothScrollingEnabled;
    private Point _posRadar = new(-1, -1);
    private Point _posButtons = new(-1, -1);
    private Point _posIcons = new(-1, -1);
    private Point _posStatus = new(-1, -1);
    private Maps.FileInfo _currentMapInfo = new();

    /// <summary>Translation facade used by <see cref="SetGameLanguage"/> (the reference uses the global Translation).</summary>
    public GameText Text { get; }

    /// <summary>Debug level written to the configuration file (<c>Logging::getDebugLevel()</c>, settings.cpp:448).</summary>
    public int DebugLevel { get; set; }

    /// <summary>
    /// <c>fheroes2::Display::width()/height()</c> seen by <see cref="GetOptionsString"/>
    /// (settings.cpp:430). It is 0 until the render engine resizes the display
    /// (<c>Display::resize</c>, screen.cpp:1464).
    /// </summary>
    public (int Width, int Height) DisplaySize { get; set; }

    /// <summary>
    /// <c>fheroes2::Display::screenSize()</c> seen by <see cref="GetOptionsString"/>
    /// (settings.cpp:430): the on-screen size of the current resolution
    /// (<c>Display::setResolution</c>, screen.cpp:1495).
    /// </summary>
    public (int Width, int Height) DisplayScreenSize { get; set; }

    /// <summary><c>Settings::Get()</c> (settings.cpp:138-143): the process-wide instance.</summary>
    public static Settings Get() => Instance.Value;

    /// <summary>
    /// <c>Settings::Settings()</c> (settings.cpp:94-136). <paramref name="text"/> is the translation
    /// facade used by <see cref="SetGameLanguage"/>; <paramref name="isHandheldDevice"/> feeds
    /// <c>System::isHandheldDevice()</c>.
    /// </summary>
    public Settings(GameText? text = null, bool isHandheldDevice = false)
    {
        Text = text ?? new GameText();

        _resolutionInfo = new ResolutionInfo(640, 480);
        _windowPos = new Point(-1, -1);
        _gameDifficulty = 1; // Difficulty::NORMAL
        _saveFileSortType = SaveFileSortingMethod.Filename;
        _soundVolume = 6;
        _musicVolume = 6;
        _musicType = MusicSource.External;
        _controllerPointerSpeed = 10;
        _heroesSpeed = DefaultSpeedDelay;
        _aiSpeed = DefaultSpeedDelay;
        _scrollSpeed = (int)AdventureMapScrollSpeed.Normal;
        _battleSpeed = DefaultBattleSpeed;
        _gameType = 0;

        _gameOptions |= GameFirstRun;

        _gameOptions |= GameShowRadar;
        _gameOptions |= GameShowIcons;
        _gameOptions |= GameShowButtons;
        _gameOptions |= GameShowStatus;

        _gameOptions |= GameBattleShowGrid;
        _gameOptions |= GameBattleShowMouseShadow;
        _gameOptions |= GameBattleShowMoveShadow;
        _gameOptions |= GameBattleAutoResolve;

        _editorOptions |= EditorAnimation;

        if (isHandheldDevice)
        {
            _gameOptions |= GameFullscreen;
            _scrollSpeed = (int)AdventureMapScrollSpeed.None;
            _isMapSmoothScrollingEnabled = true;
        }

        // The Price of Loyalty is not supported by default.
        EnablePriceOfLoyaltySupport(false);
    }

    /// <summary><c>Settings::Read</c> (settings.cpp:145-386). Returns false when the file cannot be opened.</summary>
    public bool Read(string filePath)
    {
        TinyConfig? config = TinyConfig.TryLoad(filePath, '=', '#');
        if (config is null)
        {
            return false;
        }

        // debug: the reference calls setDebug (Logging::setDebugLevel).
        if (config.Exists("debug"))
        {
            DebugLevel = config.IntParams("debug");
        }

        // game language
        string sval = config.StrParams("lang");
        if (sval.Length != 0)
        {
            _gameLanguage = sval;
        }

        // music source
        _musicType = MusicSource.External;
        sval = config.StrParams("music");
        if (sval.Length != 0)
        {
            if (sval == "original")
            {
                _musicType = MusicSource.MidiOriginal;
            }
            else if (sval == "expansion")
            {
                _musicType = MusicSource.MidiExpansion;
            }
            else if (sval == "external")
            {
                _musicType = MusicSource.External;
            }
        }

        if (config.Exists("sound volume"))
        {
            SetSoundVolume(config.IntParams("sound volume"));
        }

        if (config.Exists("music volume"))
        {
            SetMusicVolume(config.IntParams("music volume"));
        }

        if (config.Exists("ai speed"))
        {
            SetAIMoveSpeed(config.IntParams("ai speed"));
        }

        if (config.Exists("heroes speed"))
        {
            SetHeroesMoveSpeed(config.IntParams("heroes speed"));
        }

        // scroll speed
        SetScrollSpeed(config.IntParams("scroll speed"));

        if (config.Exists("map smooth scrolling"))
        {
            SetMapSmoothScrolling(config.StrParams("map smooth scrolling") != "off");
        }

        if (config.Exists("battle speed"))
        {
            SetBattleSpeed(config.IntParams("battle speed"));
        }

        if (config.Exists("battle grid"))
        {
            SetBattleGrid(config.StrParams("battle grid") == "on");
        }

        if (config.Exists("battle shadow movement"))
        {
            SetBattleMovementShaded(config.StrParams("battle shadow movement") == "on");
        }

        if (config.Exists("battle shadow cursor"))
        {
            SetBattleMouseShaded(config.StrParams("battle shadow cursor") == "on");
        }

        if (config.Exists("highlight movement area"))
        {
            SetHighlightBattleMovementArea(config.StrParams("highlight movement area") == "on");
        }

        if (config.Exists("battle show damage"))
        {
            SetBattleDamageInfo(config.StrParams("battle show damage") == "on");
        }

        if (config.Exists("battle show hit points bar"))
        {
            SetBattleHitPointsBar(config.StrParams("battle show hit points bar") == "on");
        }

        if (config.Exists("auto resolve battles"))
        {
            SetBattleAutoResolve(config.StrParams("auto resolve battles") == "on");
        }

        if (config.Exists("auto spell casting"))
        {
            SetBattleAutoSpellcast(config.StrParams("auto spell casting") == "on");
        }

        if (config.Exists("battle turn order"))
        {
            string state = config.StrParams("battle turn order");
            if (state is "on" or "top")
            {
                // "on" value is a legacy value and we fallback to top for it.
                SetBattleTurnOrderState(BattleTurnOrderState.Top);
            }
            else if (state == "bottom")
            {
                SetBattleTurnOrderState(BattleTurnOrderState.Bottom);
            }
            else
            {
                SetBattleTurnOrderState(BattleTurnOrderState.Off);
            }
        }

        // This code handles a configuration file's parameter made by older versions of the engine.
        // The original "use evil interface" parameter is no longer being set.
        if (config.Exists("use evil interface"))
        {
            bool isEvil = config.StrParams("use evil interface") == "on";
            SetInterfaceType(isEvil ? InterfaceType.Evil : InterfaceType.Good);
        }
        else if (config.Exists("interface type"))
        {
            string interfaceType = config.StrParams("interface type");
            if (interfaceType == "good")
            {
                SetInterfaceType(InterfaceType.Good);
            }
            else if (interfaceType == "evil")
            {
                SetInterfaceType(InterfaceType.Evil);
            }
            else
            {
                SetInterfaceType(InterfaceType.Dynamic);
            }
        }

        if (config.Exists("army estimation view type"))
        {
            SetNumericArmyEstimationView(config.StrParams("army estimation view type") == "numeric");
        }

        if (config.Exists("hide interface"))
        {
            SetHideInterface(config.StrParams("hide interface") == "on");
        }

        if (config.Exists("radar window position"))
        {
            _posRadar = config.PointParams("radar window position", new Point(-1, -1));
        }

        if (config.Exists("buttons window position"))
        {
            _posButtons = config.PointParams("buttons window position", new Point(-1, -1));
        }

        if (config.Exists("icons window position"))
        {
            _posIcons = config.PointParams("icons window position", new Point(-1, -1));
        }

        if (config.Exists("status window position"))
        {
            _posStatus = config.PointParams("status window position", new Point(-1, -1));
        }

        if (config.Exists("videomode"))
        {
            _resolutionInfo = config.ResolutionParams("videomode", new ResolutionInfo(640, 480));
        }

        if (config.Exists("game window position"))
        {
            _windowPos = config.PointParams("game window position", new Point(-1, -1));
        }

        if (config.Exists("fullscreen"))
        {
            SetFullScreen(config.StrParams("fullscreen") == "on");
        }

        if (config.Exists("controller pointer speed"))
        {
            _controllerPointerSpeed = Math.Clamp(config.IntParams("controller pointer speed"), 0, 100);
        }

        if (config.Exists("first time game run") && config.StrParams("first time game run") == "off")
        {
            ResetFirstGameRun();
        }

        if (config.Exists("v-sync"))
        {
            SetVSync(config.StrParams("v-sync") == "on");
        }

        if (config.Exists("text support mode"))
        {
            SetTextSupportMode(config.StrParams("text support mode") == "on");
        }

        // We cannot set cursor before initializing the system since we read a configuration file before initialization.
        if (config.Exists("monochrome cursor"))
        {
            if (config.StrParams("monochrome cursor") == "on")
            {
                _gameOptions |= GameMonochromeCursor;
            }
            else
            {
                _gameOptions &= ~GameMonochromeCursor;
            }
        }

        if (config.Exists("3d audio"))
        {
            Set3DAudio(config.StrParams("3d audio") == "on");
        }

        if (config.Exists("system info"))
        {
            SetSystemInfo(config.StrParams("system info") == "on");
        }

        if (config.Exists("auto save at the beginning of the turn"))
        {
            SetAutoSaveAtBeginningOfTurn(config.StrParams("auto save at the beginning of the turn") == "on");
        }

        if (config.Exists("cursor soft rendering"))
        {
            if (config.StrParams("cursor soft rendering") == "on")
            {
                _gameOptions |= GameCursorSoftEmulation;
            }
            else
            {
                _gameOptions &= ~GameCursorSoftEmulation;
            }
        }

        if (config.Exists("screen scaling type"))
        {
            SetScreenScalingTypeNearest(config.StrParams("screen scaling type") == "nearest");
        }

        if (config.Exists("editor animation"))
        {
            SetEditorAnimation(config.StrParams("editor animation") == "on");
        }

        if (config.Exists("editor passability"))
        {
            SetEditorPassability(config.StrParams("editor passability") == "on");
        }

        if (config.Exists("save file sorting"))
        {
            _saveFileSortType = config.StrParams("save file sorting") == "date" ? SaveFileSortingMethod.Timestamp : SaveFileSortingMethod.Filename;
        }

        return true;
    }

    /// <summary>
    /// <c>Settings::Save</c> (settings.cpp:388-404): writes the options to
    /// <c>GetConfigDirectory("fheroes2")/fileName</c>.
    /// </summary>
    public bool Save(string fileName)
    {
        if (fileName.Length == 0)
        {
            return false;
        }

        string directory = SystemPaths.GetConfigDirectory("fheroes2");
        string path = SystemPaths.ConcatPath(directory, fileName);
        try
        {
            // StreamFile::open creates the directory (serialize.cpp); File.WriteAllText does not.
            if (directory.Length != 0)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, GetOptionsString());
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// <c>Settings::getOptionsString</c> (settings.cpp:406-582): the text of the configuration
    /// file. The <c>videomode</c> line uses the current resolution (in the reference it is the
    /// display size, which equals the on-screen resolution in <c>_resolutionInfo</c>).
    /// </summary>
    public string GetOptionsString()
    {
        StringBuilder os = new();

        string musicType = MusicType() switch
        {
            MusicSource.External => "external",
            MusicSource.MidiExpansion => "expansion",
            _ => "original",
        };

        os.Append("# fheroes2 configuration file (saved by version ").Append(HotKeys.EngineVersion).Append(")\n");
        os.Append('\n');
        os.Append("# !!! WARNING !!!\n");
        os.Append("# Only modify this file if you are absolutely sure of what you are doing!\n");
        os.Append("# !!! WARNING !!!\n");

        os.Append('\n').Append("# Resolution: in-game width x height : on-screen width x height\n");
        // settings.cpp:430 uses the display size: display.width() x height : display.screenSize().w x h.
        // Display::screenSize() reflects the resolution set by Display::setResolution() (screen.cpp:1495).
        // The display object belongs to the render engine; the game layer keeps its observable state
        // here, set through SetDisplaySize (called by the UI when the display is resized).
        os.Append("videomode = ").Append(Invariant(DisplaySize.Width)).Append('x').Append(Invariant(DisplaySize.Height))
            .Append(':').Append(Invariant(DisplayScreenSize.Width)).Append('x').Append(Invariant(DisplayScreenSize.Height)).Append('\n');

        os.Append('\n').Append("# Position of the game's window\n");
        os.Append("game window position = [ ").Append(Invariant(_windowPos.X)).Append(", ").Append(Invariant(_windowPos.Y)).Append(" ]\n");

        os.Append('\n').Append("# Music type: original, expansion, external\n");
        os.Append("music = ").Append(musicType).Append('\n');

        os.Append('\n').Append("# Sound volume: 0 - 10\n");
        os.Append("sound volume = ").Append(Invariant(_soundVolume)).Append('\n');

        os.Append('\n').Append("# Music volume: 0 - 10\n");
        os.Append("music volume = ").Append(Invariant(_musicVolume)).Append('\n');

        os.Append('\n').Append("# Toggle fullscreen mode: on/off\n");
        os.Append("fullscreen = ").Append(OnOff((_gameOptions & GameFullscreen) != 0)).Append('\n');

        os.Append('\n').Append("# Print debug messages (only for development, see src/engine/logging.h for possible values)\n");
        os.Append("debug = ").Append(Invariant(DebugLevel)).Append('\n');

        os.Append('\n').Append("# Hero movement speed: 1 - 10\n");
        os.Append("heroes speed = ").Append(Invariant(_heroesSpeed)).Append('\n');

        os.Append('\n').Append("# AI movement speed: 0 - 10\n");
        os.Append("ai speed = ").Append(Invariant(_aiSpeed)).Append('\n');

        os.Append('\n').Append("# Battle animation speed: 1 - 10\n");
        os.Append("battle speed = ").Append(Invariant(_battleSpeed)).Append('\n');

        os.Append('\n').Append("# Adventure Map scrolling speed: 0 - 4. 0 means no scrolling\n");
        os.Append("scroll speed = ").Append(Invariant(_scrollSpeed)).Append('\n');

        os.Append('\n').Append("# Smooth scrolling when panning the Adventure Map by dragging: on/off\n");
        os.Append("map smooth scrolling = ").Append(OnOff(_isMapSmoothScrollingEnabled)).Append('\n');

        os.Append('\n').Append("# Toggle battle grid: on/off\n");
        os.Append("battle grid = ").Append(OnOff((_gameOptions & GameBattleShowGrid) != 0)).Append('\n');

        os.Append('\n').Append("# Show battle shadow movement: on/off\n");
        os.Append("battle shadow movement = ").Append(OnOff((_gameOptions & GameBattleShowMoveShadow) != 0)).Append('\n');

        os.Append('\n').Append("# Show battle shadow cursor: on/off\n");
        os.Append("battle shadow cursor = ").Append(OnOff((_gameOptions & GameBattleShowMouseShadow) != 0)).Append('\n');

        os.Append('\n').Append("# Highlight battle movement area: on/off\n");
        os.Append("highlight movement area = ").Append(OnOff((_gameOptions & GameBattleHighlightMovementArea) != 0)).Append('\n');

        os.Append('\n').Append("# Show battle damage information: on/off\n");
        os.Append("battle show damage = ").Append(OnOff((_gameOptions & GameBattleShowDamage) != 0)).Append('\n');

        os.Append('\n').Append("# Show hit points bar: on/off\n");
        os.Append("battle show hit points bar = ").Append(OnOff((_gameOptions & GameBattleShowHitPointsBar) != 0)).Append('\n');

        os.Append('\n').Append("# Enable auto resolve battles: on/off\n");
        os.Append("auto resolve battles = ").Append(OnOff((_gameOptions & GameBattleAutoResolve) != 0)).Append('\n');

        os.Append('\n').Append("# Enable auto combat spell casting: on/off\n");
        os.Append("auto spell casting = ").Append(OnOff((_gameOptions & GameBattleAutoSpellcast) != 0)).Append('\n');

        os.Append('\n').Append("# Show turn order during battle: on/off\n");
        os.Append("battle turn order = ").Append(_battleTurnOrderState switch
        {
            BattleTurnOrderState.Top => "top",
            BattleTurnOrderState.Bottom => "bottom",
            _ => "off",
        }).Append('\n');

        os.Append('\n').Append("# Interface type: good/evil/dynamic\n");
        os.Append("interface type = ").Append(_interfaceType switch
        {
            InterfaceType.Good => "good",
            InterfaceType.Evil => "evil",
            _ => "dynamic",
        }).Append('\n');

        os.Append('\n').Append("# Hide interface elements on the adventure map: on/off\n");
        os.Append("hide interface = ").Append(OnOff((_gameOptions & GameHideInterface) != 0)).Append('\n');

        os.Append('\n').Append("# Position of the radar window on the adventure map when interface elements are hidden\n");
        os.Append("radar window position = [ ").Append(Invariant(_posRadar.X)).Append(", ").Append(Invariant(_posRadar.Y)).Append(" ]\n");

        os.Append('\n').Append("# Position of the buttons window on the adventure map when interface elements are hidden\n");
        os.Append("buttons window position = [ ").Append(Invariant(_posButtons.X)).Append(", ").Append(Invariant(_posButtons.Y)).Append(" ]\n");

        os.Append('\n').Append("# Position of the icons window on the adventure map when interface elements are hidden\n");
        os.Append("icons window position = [ ").Append(Invariant(_posIcons.X)).Append(", ").Append(Invariant(_posIcons.Y)).Append(" ]\n");

        os.Append('\n').Append("# Position of the status window on the adventure map when interface elements are hidden\n");
        os.Append("status window position = [ ").Append(Invariant(_posStatus.X)).Append(", ").Append(Invariant(_posStatus.Y)).Append(" ]\n");

        os.Append('\n').Append("# Game language (an empty value means English)\n");
        os.Append("lang = ").Append(_gameLanguage).Append('\n');

        os.Append('\n').Append("# Controller pointer speed: 0 - 100\n");
        os.Append("controller pointer speed = ").Append(Invariant(_controllerPointerSpeed)).Append('\n');

        os.Append('\n').Append("# First time game run (show additional hints): on/off\n");
        os.Append("first time game run = ").Append(OnOff((_gameOptions & GameFirstRun) != 0)).Append('\n');

        os.Append('\n').Append("# Enable V-Sync (Vertical Synchronization) for rendering\n");
        os.Append("v-sync = ").Append(OnOff((_gameOptions & GameRenderVSync) != 0)).Append('\n');

        os.Append('\n').Append("# Enable text support mode that outputs extra information in console window: on/off\n");
        os.Append("text support mode = ").Append(OnOff((_gameOptions & GameTextSupportMode) != 0)).Append('\n');

        os.Append('\n').Append("# Toggle monochrome (black and white) cursors in the game: on/off\n");
        os.Append("monochrome cursor = ").Append(OnOff((_gameOptions & GameMonochromeCursor) != 0)).Append('\n');

        os.Append('\n').Append("# Enable 3D audio for objects on Adventure Map: on/off\n");
        os.Append("3d audio = ").Append(OnOff((_gameOptions & Game3DAudio) != 0)).Append('\n');

        os.Append('\n').Append("# Display system information: on/off\n");
        os.Append("system info = ").Append(OnOff((_gameOptions & GameSystemInfo) != 0)).Append('\n');

        os.Append('\n').Append("# Perform auto save at the beginning of the turn instead of the end of the turn: on/off\n");
        os.Append("auto save at the beginning of the turn = ").Append(OnOff((_gameOptions & GameAutoSaveAtBeginningOfTurn) != 0)).Append('\n');

        os.Append('\n').Append("# Enable cursor software rendering: on/off\n");
        os.Append("cursor soft rendering = ").Append(OnOff((_gameOptions & GameCursorSoftEmulation) != 0)).Append('\n');

        os.Append('\n').Append("# Screen scaling type: nearest or linear\n");
        os.Append("screen scaling type = ").Append((_gameOptions & GameScreenScalingTypeNearest) != 0 ? "nearest" : "linear").Append('\n');

        os.Append('\n').Append("# Show object animation in the Editor: on/off\n");
        os.Append("editor animation = ").Append(OnOff((_editorOptions & EditorAnimation) != 0)).Append('\n');

        os.Append('\n').Append("# Display object passability in the Editor: on/off\n");
        os.Append("editor passability = ").Append(OnOff((_editorOptions & EditorPassability) != 0)).Append('\n');

        os.Append('\n').Append("# Save files sorting method: name/date\n");
        os.Append("save file sorting = ").Append(_saveFileSortType == SaveFileSortingMethod.Timestamp ? "date" : "name").Append('\n');

        os.Append('\n').Append("# Show army size estimates: in 'canonical' (few, several, lots, ...) or 'numeric' (1-4, 5-9, 10-19, ...) way\n");
        os.Append("army estimation view type = ").Append((_gameOptions & GameNumericArmyEstimationView) != 0 ? "numeric" : "canonical").Append('\n');

        return os.ToString();
    }

    /// <summary>
    /// <c>Settings::setGameLanguage</c> (settings.cpp:591-620): selects the language and its
    /// translation catalog. <c>updateAlphabet</c> (ui_language.cpp:291-311) is delegated to the
    /// font resources and is not executed here. The catalog is searched as
    /// <c>files/lang/&lt;language&gt;.mo</c> (settings.cpp:611) or through <paramref name="catalogLoader"/>.
    /// </summary>
    public bool SetGameLanguage(string language, string? langDirectory = null, Func<string, byte[]>? catalogLoader = null)
    {
        ArgumentNullException.ThrowIfNull(language);

        // fheroes2::updateAlphabet( language ) is a font-resource operation (see remarks).

        _gameLanguage = language;

        if (_gameLanguage.Length == 0)
        {
            Text.Reset();
            return true;
        }

        string? search = langDirectory;
        if (search is null && catalogLoader is null)
        {
            string filesLang = SystemPaths.ConcatPath("files", "lang"); // System::concatPath( "files", "lang" )
            search = Directory.Exists(filesLang) ? filesLang : Path.Combine(AppContext.BaseDirectory, "translations");
        }

        return Text.SetLanguage(language, search, catalogLoader);
    }

    /// <summary><c>Settings::SetProgramPath</c> (settings.cpp:642-649).</summary>
    public string ProgramPath { get; private set; } = string.Empty;

    public void SetProgramPath(string path) => ProgramPath = path;

    /// <summary>
    /// <c>Settings::setCurrentMapInfo</c> (settings.cpp:584-590): stores the scenario map chosen
    /// in the scenario selection dialog. The reference also calls <c>players.Init( _currentMapInfo )</c>;
    /// the players layer is not ported yet.
    /// </summary>
    public void SetCurrentMapInfo(Maps.FileInfo fi)
    {
        ArgumentNullException.ThrowIfNull(fi);
        _currentMapInfo = fi;
    }

    /// <summary><c>Settings::getCurrentMapInfo</c> (settings.h:109-112): the last selected scenario map.</summary>
    public Maps.FileInfo GetCurrentMapInfo() => _currentMapInfo;

    /// <summary><c>Settings::GetPlayers</c> (settings.h:362-370): the players of the current scenario.</summary>
    public Players GetPlayers() => Players.Current;

    /// <summary><c>Settings::CurrentColor</c> (settings.h:372-375).</summary>
    public PlayerColor CurrentColor() => Players.Current.CurrentColor;

    /// <summary><c>Settings::SetCurrentColor</c> (settings.h:378-381).</summary>
    public void SetCurrentColor(PlayerColor color) => Players.Current.SetCurrentColor(color);

    /// <summary><c>Settings::SetAIMoveSpeed</c> (settings.cpp:760-763): 0 - 10.</summary>
    public void SetAIMoveSpeed(int speed) => _aiSpeed = Math.Clamp(speed, 0, 10);

    /// <summary><c>Settings::SetHeroesMoveSpeed</c> (settings.cpp:765-768): 1 - 10.</summary>
    public void SetHeroesMoveSpeed(int speed) => _heroesSpeed = Math.Clamp(speed, 1, 10);

    /// <summary><c>Settings::SetBattleSpeed</c> (settings.cpp:770-773): 1 - 10.</summary>
    public void SetBattleSpeed(int speed) => _battleSpeed = Math.Clamp(speed, 1, 10);

    /// <summary><c>Settings::SetScrollSpeed</c> (settings.cpp:954-957): 0 - 4.</summary>
    public void SetScrollSpeed(int speed) => _scrollSpeed = Math.Clamp(speed, (int)AdventureMapScrollSpeed.None, (int)AdventureMapScrollSpeed.VeryFast);

    /// <summary><c>Settings::SetSoundVolume</c> (settings.cpp:1197-1200): 0 - 10.</summary>
    public void SetSoundVolume(int v) => _soundVolume = Math.Clamp(v, 0, 10);

    /// <summary><c>Settings::SetMusicVolume</c> (settings.cpp:1202-1205): 0 - 10.</summary>
    public void SetMusicVolume(int v) => _musicVolume = Math.Clamp(v, 0, 10);

    public int HeroesMoveSpeed() => _heroesSpeed;

    public int AIMoveSpeed() => _aiSpeed;

    public int BattleSpeed() => _battleSpeed;

    public int ScrollSpeed() => _scrollSpeed;

    public int SoundVolume() => _soundVolume;

    public int MusicVolume() => _musicVolume;

    public MusicSource MusicType() => _musicType;

    /// <summary><c>Settings::SetMusicType</c> (settings.h:320-323): values above MUSIC_EXTERNAL clamp to it.</summary>
    public void SetMusicType(int v) => _musicType = MusicSource.External <= (MusicSource)v ? MusicSource.External : (MusicSource)v;

    /// <summary><c>Settings::MusicMIDI</c> (settings.h:247-250).</summary>
    public bool MusicMIDI() => _musicType is MusicSource.MidiOriginal or MusicSource.MidiExpansion;

    public bool IsMapSmoothScrollingEnabled() => _isMapSmoothScrollingEnabled;

    public void SetMapSmoothScrolling(bool enable) => _isMapSmoothScrollingEnabled = enable;

    public int GameDifficulty() => _gameDifficulty;

    public void SetGameDifficulty(int difficulty) => _gameDifficulty = difficulty;

    public string GetGameLanguage() => _gameLanguage;

    public string LoadedFileLanguage() => _loadedFileLanguage;

    public Point PosRadar() => _posRadar;

    public Point PosButtons() => _posButtons;

    public Point PosIcons() => _posIcons;

    public Point PosStatus() => _posStatus;

    public void SetPosRadar(Point pt) => _posRadar = pt;

    public void SetPosButtons(Point pt) => _posButtons = pt;

    public void SetPosIcons(Point pt) => _posIcons = pt;

    public void SetPosStatus(Point pt) => _posStatus = pt;

    public bool FullScreen() => (_gameOptions & GameFullscreen) != 0;

    public bool ShowControlPanel() => (_gameOptions & GameShowControlPanel) != 0;

    public bool ShowRadar() => (_gameOptions & GameShowRadar) != 0;

    public bool ShowIcons() => (_gameOptions & GameShowIcons) != 0;

    public bool ShowButtons() => (_gameOptions & GameShowButtons) != 0;

    public bool ShowStatus() => (_gameOptions & GameShowStatus) != 0;

    public bool BattleShowGrid() => (_gameOptions & GameBattleShowGrid) != 0;

    public bool BattleShowMouseShadow() => (_gameOptions & GameBattleShowMouseShadow) != 0;

    public bool BattleShowMoveShadow() => (_gameOptions & GameBattleShowMoveShadow) != 0;

    public bool BattleAutoResolve() => (_gameOptions & GameBattleAutoResolve) != 0;

    public bool BattleAutoSpellcast() => (_gameOptions & GameBattleAutoSpellcast) != 0;

    public bool IsPriceOfLoyaltySupported() => (_gameOptions & GamePriceLoyalty) != 0;

    public bool IsMonochromeCursorEnabled() => (_gameOptions & GameMonochromeCursor) != 0;

    public bool IsTextSupportModeEnabled() => (_gameOptions & GameTextSupportMode) != 0;

    public bool Is3DAudioEnabled() => (_gameOptions & Game3DAudio) != 0;

    public bool IsSystemInfoEnabled() => (_gameOptions & GameSystemInfo) != 0;

    public bool IsAutoSaveAtBeginningOfTurnEnabled() => (_gameOptions & GameAutoSaveAtBeginningOfTurn) != 0;

    public bool IsBattleShowDamageInfoEnabled() => (_gameOptions & GameBattleShowDamage) != 0;

    public bool IsHideInterfaceEnabled() => (_gameOptions & GameHideInterface) != 0;

    public bool IsArmyEstimationViewNumeric() => (_gameOptions & GameNumericArmyEstimationView) != 0;

    public bool IsScreenScalingTypeNearest() => (_gameOptions & GameScreenScalingTypeNearest) != 0;

    /// <summary>
    /// <c>Settings::isEvilInterfaceEnabled</c> (settings.cpp:1014-1045). For
    /// <see cref="InterfaceType.Dynamic"/> the reference looks at the current player's race; the
    /// player/race model is not ported yet, so the dynamic mode falls back to the GOOD interface
    /// (the same result as when there is no current human player).
    /// </summary>
    public bool IsEvilInterfaceEnabled()
    {
        switch (_interfaceType)
        {
            case InterfaceType.Good:
                return false;
            case InterfaceType.Evil:
                return true;
            case InterfaceType.Dynamic:
                // TODO(M5+): return Race::isEvilRace( current or last human player race ).
                return false;
            default:
                return false;
        }
    }

    public bool IsBattleMovementAreaHighlightEnabled() => (_gameOptions & GameBattleHighlightMovementArea) != 0;

    public bool IsBattleHitPointsBarEnabled() => (_gameOptions & GameBattleShowHitPointsBar) != 0;

    public bool IsCursorSoftwareEmulationEnabled() => (_gameOptions & GameCursorSoftEmulation) != 0;

    public InterfaceType GetInterfaceType() => _interfaceType;

    public void SetInterfaceType(InterfaceType type) => _interfaceType = type;

    /// <summary><c>Settings::switchToNextInterfaceType</c> (settings.cpp:1057-1070): DYNAMIC -> GOOD -> EVIL -> DYNAMIC.</summary>
    public void SwitchToNextInterfaceType() => _interfaceType = _interfaceType switch
    {
        InterfaceType.Dynamic => InterfaceType.Good,
        InterfaceType.Good => InterfaceType.Evil,
        _ => InterfaceType.Dynamic,
    };

    public BattleTurnOrderState GetBattleTurnOrderState() => _battleTurnOrderState;

    public void SetBattleTurnOrderState(BattleTurnOrderState state) => _battleTurnOrderState = state;

    /// <summary><c>Settings::switchToNextBattleTurnOrderState</c> (settings.cpp:1072-1085): OFF -> TOP -> BOTTOM -> OFF.</summary>
    public void SwitchToNextBattleTurnOrderState() => _battleTurnOrderState = _battleTurnOrderState switch
    {
        BattleTurnOrderState.Off => BattleTurnOrderState.Top,
        BattleTurnOrderState.Top => BattleTurnOrderState.Bottom,
        _ => BattleTurnOrderState.Off,
    };

    public SaveFileSortingMethod GetSaveFileSortingMethod() => _saveFileSortType;

    public void SetSaveFileSortingMethod(SaveFileSortingMethod sortType) => _saveFileSortType = sortType;

    public bool IsEditorAnimationEnabled() => (_editorOptions & EditorAnimation) != 0;

    public bool IsEditorPassabilityEnabled() => (_editorOptions & EditorPassability) != 0;

    public void SetEditorAnimation(bool enable) => SetOption(ref _editorOptions, EditorAnimation, enable);

    public void SetEditorPassability(bool enable) => SetOption(ref _editorOptions, EditorPassability, enable);

    /// <summary><c>Settings::LoadedGameVersion</c> (settings.h:240-245).</summary>
    public bool LoadedGameVersion() => (_gameType & 0x80) != 0;

    public bool IsVSyncEnabled() => (_gameOptions & GameRenderVSync) != 0;

    public bool IsFirstGameRun() => (_gameOptions & GameFirstRun) != 0;

    public void ResetFirstGameRun() => _gameOptions &= ~GameFirstRun;

    public ResolutionInfo CurrentResolutionInfo() => _resolutionInfo;

    public void SetResolutionInfo(ResolutionInfo info) => _resolutionInfo = info;

    public Point GetSavedWindowPos() => _windowPos;

    public void SetStartWindowPos(Point pos) => _windowPos = pos;

    /// <summary>
    /// <c>Settings::EnablePriceOfLoyaltySupport</c> (settings.cpp:1212-1222): disabling it turns
    /// expansion MIDI music back into original MIDI music.
    /// </summary>
    public void EnablePriceOfLoyaltySupport(bool set)
    {
        if (set)
        {
            _gameOptions |= GamePriceLoyalty;
        }
        else
        {
            _gameOptions &= ~GamePriceLoyalty;
            if (_musicType == MusicSource.MidiExpansion)
            {
                _musicType = MusicSource.MidiOriginal;
            }
        }
    }

    public void SetBattleGrid(bool f) => SetOption(ref _gameOptions, GameBattleShowGrid, f);

    public void SetBattleMovementShaded(bool f) => SetOption(ref _gameOptions, GameBattleShowMoveShadow, f);

    public void SetBattleMouseShaded(bool f) => SetOption(ref _gameOptions, GameBattleShowMouseShadow, f);

    public void SetShowControlPanel(bool f) => SetOption(ref _gameOptions, GameShowControlPanel, f);

    public void SetShowRadar(bool f) => SetOption(ref _gameOptions, GameShowRadar, f);

    public void SetShowIcons(bool f) => SetOption(ref _gameOptions, GameShowIcons, f);

    public void SetShowButtons(bool f) => SetOption(ref _gameOptions, GameShowButtons, f);

    public void SetShowStatus(bool f) => SetOption(ref _gameOptions, GameShowStatus, f);

    /// <summary>
    /// <c>Settings::setFullScreen</c> (settings.cpp:795-808): sets the option; the engine window
    /// toggle (<c>fheroes2::engine().toggleFullScreen()</c>) is not part of the game layer.
    /// </summary>
    public void SetFullScreen(bool enable) => SetOption(ref _gameOptions, GameFullscreen, enable);

    /// <summary>
    /// <c>Settings::setMonochromeCursor</c> (settings.cpp:810-822): sets the option;
    /// <c>Cursor::Get().setMonochromeCursor</c> and <c>Cursor::Refresh()</c> are applied by the UI.
    /// </summary>
    public void SetMonochromeCursor(bool enable) => SetOption(ref _gameOptions, GameMonochromeCursor, enable);

    /// <summary>
    /// <c>Settings::setTextSupportMode</c> (settings.cpp:824-834): sets the option;
    /// <c>Logging::setTextSupportMode</c> is applied by the diagnostics layer.
    /// </summary>
    public void SetTextSupportMode(bool enable) => SetOption(ref _gameOptions, GameTextSupportMode, enable);

    public void Set3DAudio(bool enable) => SetOption(ref _gameOptions, Game3DAudio, enable);

    /// <summary><c>Settings::setVSync</c> (settings.cpp:846-856): sets the option; engine VSync is applied by the UI.</summary>
    public void SetVSync(bool enable) => SetOption(ref _gameOptions, GameRenderVSync, enable);

    public void SetSystemInfo(bool enable) => SetOption(ref _gameOptions, GameSystemInfo, enable);

    public void SetAutoSaveAtBeginningOfTurn(bool enable) => SetOption(ref _gameOptions, GameAutoSaveAtBeginningOfTurn, enable);

    public void SetBattleDamageInfo(bool enable) => SetOption(ref _gameOptions, GameBattleShowDamage, enable);

    public void SetBattleHitPointsBar(bool enable) => SetOption(ref _gameOptions, GameBattleShowHitPointsBar, enable);

    public void SetHideInterface(bool enable) => SetOption(ref _gameOptions, GameHideInterface, enable);

    public void SetNumericArmyEstimationView(bool enable) => SetOption(ref _gameOptions, GameNumericArmyEstimationView, enable);

    /// <summary><c>Settings::setScreenScalingTypeNearest</c> (settings.cpp:920-932): sets the option; engine scaling is applied by the UI.</summary>
    public void SetScreenScalingTypeNearest(bool enable) => SetOption(ref _gameOptions, GameScreenScalingTypeNearest, enable);

    public void SetHighlightBattleMovementArea(bool enable) => SetOption(ref _gameOptions, GameBattleHighlightMovementArea, enable);

    public void SetCursorSoftwareEmulation(bool enable) => SetOption(ref _gameOptions, GameCursorSoftEmulation, enable);

    public void SetBattleAutoResolve(bool enable) => SetOption(ref _gameOptions, GameBattleAutoResolve, enable);

    public void SetBattleAutoSpellcast(bool enable) => SetOption(ref _gameOptions, GameBattleAutoSpellcast, enable);

    public int IsGameType(int type) => _gameType & type;

    public int GameType() => _gameType;

    public void SetGameType(int type) => _gameType = type;

    /// <summary><c>Settings::isCampaignGameType</c> (settings.cpp:1207-1210).</summary>
    public bool IsCampaignGameType() => (_gameType & TypeCampaign) != 0;

    public int ControllerPointerSpeed() => _controllerPointerSpeed;

    public void SetControllerPointerSpeed(int speed) => _controllerPointerSpeed = Math.Clamp(speed, 0, 100);

    public ZoomLevel ViewWorldZoomLevel() => _viewWorldZoomLevel;

    public void SetViewWorldZoomLevel(ZoomLevel zoomLevel) => _viewWorldZoomLevel = zoomLevel;

    private const uint EditorPassability = 0x00000004;

    private static string OnOff(bool value) => value ? "on" : "off";

    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static void SetOption(ref uint options, uint flag, bool enable)
    {
        if (enable)
        {
            options |= flag;
        }
        else
        {
            options &= ~flag;
        }
    }
}

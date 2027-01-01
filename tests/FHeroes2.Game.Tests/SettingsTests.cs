using FHeroes2.Core.Geometry;
using FHeroes2.Game;

namespace FHeroes2.Game.Tests;

/// <summary>
/// Tests for the <c>Settings</c> option model and the configuration file handling
/// (<c>settings.cpp</c>, <c>tinyconfig.cpp</c>).
/// </summary>
public class SettingsTests
{
    private static Settings Create() => new();

    [Fact]
    public void Defaults_match_the_reference_constructor()
    {
        Settings settings = Create();

        Assert.Equal(string.Empty, settings.GetGameLanguage());
        Assert.Equal(MusicSource.External, settings.MusicType());
        Assert.False(settings.MusicMIDI());
        Assert.Equal(6, settings.SoundVolume());
        Assert.Equal(6, settings.MusicVolume());
        Assert.Equal(5, settings.AIMoveSpeed());
        Assert.Equal(5, settings.HeroesMoveSpeed());
        Assert.Equal((int)AdventureMapScrollSpeed.Normal, settings.ScrollSpeed());
        Assert.Equal(Settings.DefaultBattleSpeed, settings.BattleSpeed());
        Assert.False(settings.IsMapSmoothScrollingEnabled());
        Assert.Equal(10, settings.ControllerPointerSpeed());
        Assert.Equal(SaveFileSortingMethod.Filename, settings.GetSaveFileSortingMethod());
        Assert.Equal(InterfaceType.Good, settings.GetInterfaceType());
        Assert.False(settings.IsEvilInterfaceEnabled());
        Assert.Equal(BattleTurnOrderState.Off, settings.GetBattleTurnOrderState());
        Assert.Equal(new ResolutionInfo(640, 480, 640, 480), settings.CurrentResolutionInfo());
        Assert.Equal(new Point(-1, -1), settings.GetSavedWindowPos());

        Assert.True(settings.IsFirstGameRun());
        Assert.True(settings.ShowRadar());
        Assert.True(settings.ShowIcons());
        Assert.True(settings.ShowButtons());
        Assert.True(settings.ShowStatus());
        Assert.False(settings.ShowControlPanel());
        Assert.True(settings.BattleShowGrid());
        Assert.True(settings.BattleShowMouseShadow());
        Assert.True(settings.BattleShowMoveShadow());
        Assert.True(settings.BattleAutoResolve());
        Assert.False(settings.BattleAutoSpellcast());
        Assert.False(settings.FullScreen());
        Assert.False(settings.IsVSyncEnabled());
        Assert.False(settings.IsTextSupportModeEnabled());
        Assert.False(settings.IsMonochromeCursorEnabled());
        Assert.False(settings.Is3DAudioEnabled());
        Assert.False(settings.IsSystemInfoEnabled());
        Assert.False(settings.IsAutoSaveAtBeginningOfTurnEnabled());
        Assert.False(settings.IsBattleShowDamageInfoEnabled());
        Assert.False(settings.IsBattleHitPointsBarEnabled());
        Assert.False(settings.IsHideInterfaceEnabled());
        Assert.False(settings.IsArmyEstimationViewNumeric());
        Assert.False(settings.IsBattleMovementAreaHighlightEnabled());
        Assert.False(settings.IsCursorSoftwareEmulationEnabled());
        Assert.False(settings.IsScreenScalingTypeNearest());
        Assert.False(settings.IsPriceOfLoyaltySupported());
        Assert.True(settings.IsEditorAnimationEnabled());
        Assert.False(settings.IsEditorPassabilityEnabled());
    }

    [Fact]
    public void Setters_clamp_like_the_reference()
    {
        Settings settings = Create();

        settings.SetSoundVolume(11);
        settings.SetMusicVolume(-3);
        settings.SetAIMoveSpeed(20);
        settings.SetHeroesMoveSpeed(0);
        settings.SetBattleSpeed(42);
        settings.SetScrollSpeed(9);
        settings.SetControllerPointerSpeed(150);

        Assert.Equal(10, settings.SoundVolume());
        Assert.Equal(0, settings.MusicVolume());
        Assert.Equal(10, settings.AIMoveSpeed());
        Assert.Equal(1, settings.HeroesMoveSpeed());
        Assert.Equal(10, settings.BattleSpeed());
        Assert.Equal((int)AdventureMapScrollSpeed.VeryFast, settings.ScrollSpeed());
        Assert.Equal(100, settings.ControllerPointerSpeed());
    }

    [Fact]
    public void Interface_type_cycles_and_enables_the_evil_interface()
    {
        Settings settings = Create();
        settings.SetInterfaceType(InterfaceType.Dynamic);

        settings.SwitchToNextInterfaceType();
        Assert.Equal(InterfaceType.Good, settings.GetInterfaceType());
        Assert.False(settings.IsEvilInterfaceEnabled());

        settings.SwitchToNextInterfaceType();
        Assert.Equal(InterfaceType.Evil, settings.GetInterfaceType());
        Assert.True(settings.IsEvilInterfaceEnabled());

        settings.SwitchToNextInterfaceType();
        Assert.Equal(InterfaceType.Dynamic, settings.GetInterfaceType());
        // No players exist in the option model: the dynamic mode falls back to the GOOD interface.
        Assert.False(settings.IsEvilInterfaceEnabled());
    }

    [Fact]
    public void Price_of_loyalty_disables_expansion_music()
    {
        Settings settings = Create();
        settings.SetMusicType((int)MusicSource.MidiExpansion);
        Assert.True(settings.MusicMIDI());

        settings.EnablePriceOfLoyaltySupport(true);
        Assert.True(settings.IsPriceOfLoyaltySupported());
        Assert.Equal(MusicSource.MidiExpansion, settings.MusicType());

        settings.EnablePriceOfLoyaltySupport(false);
        Assert.False(settings.IsPriceOfLoyaltySupported());
        Assert.Equal(MusicSource.MidiOriginal, settings.MusicType());
        Assert.True(settings.MusicMIDI());

        settings.SetMusicType(5);
        Assert.Equal(MusicSource.External, settings.MusicType());
    }

    [Fact]
    public void Read_parses_the_configuration_file()
    {
        string file = Path.Combine(Path.GetTempPath(), "fheroes2-cfg-" + Guid.NewGuid().ToString("N") + ".cfg");
        try
        {
            File.WriteAllText(file,
                "lang = ru\n"
                + "music = expansion\n"
                + "sound volume = 3\n"
                + "music volume = 11\n"
                + "ai speed = 2\n"
                + "heroes speed = 0\n"
                + "scroll speed = 9\n"
                + "battle speed = 7\n"
                + "map smooth scrolling = off\n"
                + "battle grid = off\n"
                + "battle shadow movement = off\n"
                + "battle shadow cursor = off\n"
                + "highlight movement area = on\n"
                + "battle show damage = on\n"
                + "battle show hit points bar = on\n"
                + "auto resolve battles = off\n"
                + "auto spell casting = on\n"
                + "battle turn order = on\n"
                + "interface type = evil\n"
                + "hide interface = on\n"
                + "radar window position = [ 12, -34 ]\n"
                + "buttons window position = [ 1, 2 ]\n"
                + "icons window position = [ 3, 4 ]\n"
                + "status window position = [ 5, 6 ]\n"
                + "videomode = 1280 x 720 : 2560 x 1440\n"
                + "game window position = [ 100, 200 ]\n"
                + "fullscreen = on\n"
                + "controller pointer speed = 150\n"
                + "first time game run = off\n"
                + "v-sync = on\n"
                + "text support mode = on\n"
                + "monochrome cursor = on\n"
                + "3d audio = on\n"
                + "system info = on\n"
                + "auto save at the beginning of the turn = on\n"
                + "cursor soft rendering = on\n"
                + "screen scaling type = nearest\n"
                + "editor animation = off\n"
                + "editor passability = on\n"
                + "save file sorting = date\n"
                + "army estimation view type = numeric\n");

            Settings settings = Create();
            Assert.True(settings.Read(file));

            Assert.Equal("ru", settings.GetGameLanguage());
            Assert.Equal(MusicSource.MidiExpansion, settings.MusicType());
            Assert.Equal(3, settings.SoundVolume());
            Assert.Equal(10, settings.MusicVolume());
            Assert.Equal(2, settings.AIMoveSpeed());
            Assert.Equal(1, settings.HeroesMoveSpeed());
            Assert.Equal(4, settings.ScrollSpeed());
            Assert.Equal(7, settings.BattleSpeed());
            Assert.False(settings.IsMapSmoothScrollingEnabled());
            Assert.False(settings.BattleShowGrid());
            Assert.False(settings.BattleShowMouseShadow());
            Assert.False(settings.BattleShowMoveShadow());
            Assert.True(settings.IsBattleMovementAreaHighlightEnabled());
            Assert.True(settings.IsBattleShowDamageInfoEnabled());
            Assert.True(settings.IsBattleHitPointsBarEnabled());
            Assert.False(settings.BattleAutoResolve());
            Assert.True(settings.BattleAutoSpellcast());
            Assert.Equal(BattleTurnOrderState.Top, settings.GetBattleTurnOrderState()); // "on" is the legacy alias for TOP
            Assert.Equal(InterfaceType.Evil, settings.GetInterfaceType());
            Assert.True(settings.IsHideInterfaceEnabled());
            Assert.Equal(new Point(12, -34), settings.PosRadar());
            Assert.Equal(new Point(1, 2), settings.PosButtons());
            Assert.Equal(new Point(3, 4), settings.PosIcons());
            Assert.Equal(new Point(5, 6), settings.PosStatus());
            Assert.Equal(new ResolutionInfo(1280, 720, 2560, 1440), settings.CurrentResolutionInfo());
            Assert.Equal(new Point(100, 200), settings.GetSavedWindowPos());
            Assert.True(settings.FullScreen());
            Assert.Equal(100, settings.ControllerPointerSpeed());
            Assert.False(settings.IsFirstGameRun());
            Assert.True(settings.IsVSyncEnabled());
            Assert.True(settings.IsTextSupportModeEnabled());
            Assert.True(settings.IsMonochromeCursorEnabled());
            Assert.True(settings.Is3DAudioEnabled());
            Assert.True(settings.IsSystemInfoEnabled());
            Assert.True(settings.IsAutoSaveAtBeginningOfTurnEnabled());
            Assert.True(settings.IsCursorSoftwareEmulationEnabled());
            Assert.True(settings.IsScreenScalingTypeNearest());
            Assert.False(settings.IsEditorAnimationEnabled());
            Assert.True(settings.IsEditorPassabilityEnabled());
            Assert.Equal(SaveFileSortingMethod.Timestamp, settings.GetSaveFileSortingMethod());
            Assert.True(settings.IsArmyEstimationViewNumeric());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Read_handles_legacy_and_alternative_formats()
    {
        string file = Path.Combine(Path.GetTempPath(), "fheroes2-cfg-" + Guid.NewGuid().ToString("N") + ".cfg");
        try
        {
            File.WriteAllText(file,
                "use evil interface = on\n"
                + "battle turn order = bottom\n"
                + "videomode = 800 x 600 x 2\n"
                + "sound volume = abc\n"
                + "interface type = good\n");
            Settings settings = Create();
            Assert.True(settings.Read(file));
            Assert.Equal(InterfaceType.Evil, settings.GetInterfaceType()); // "use evil interface" wins over "interface type"
            Assert.Equal(BattleTurnOrderState.Bottom, settings.GetBattleTurnOrderState());
            Assert.Equal(new ResolutionInfo(800, 600, 1600, 1200), settings.CurrentResolutionInfo());
            Assert.Equal(0, settings.SoundVolume()); // non-numeric value means 0 (and is applied)

            File.WriteAllText(file, "interface type = dynamic\nvideomode = 1024 x 768\nbattle turn order = off\n");
            Assert.True(settings.Read(file));
            Assert.Equal(InterfaceType.Dynamic, settings.GetInterfaceType());
            Assert.False(settings.IsEvilInterfaceEnabled());
            Assert.Equal(new ResolutionInfo(1024, 768), settings.CurrentResolutionInfo());
            Assert.Equal(BattleTurnOrderState.Off, settings.GetBattleTurnOrderState());

            Assert.False(settings.Read(Path.Combine(Path.GetTempPath(), "fheroes2-missing-" + Guid.NewGuid().ToString("N") + ".cfg")));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Options_string_serializes_every_option()
    {
        Settings settings = Create();
        settings.SetGameLanguage("ru", catalogLoader: _ => Array.Empty<byte>());
        settings.SetMusicType((int)MusicSource.MidiExpansion);
        settings.SetSoundVolume(3);
        settings.SetFullScreen(true);
        settings.DebugLevel = 5460;
        settings.SetHideInterface(true);
        settings.SetBattleTurnOrderState(BattleTurnOrderState.Top);
        settings.SetInterfaceType(InterfaceType.Evil);
        settings.SetResolutionInfo(new ResolutionInfo(1280, 720, 2560, 1440));
        settings.SetStartWindowPos(new Point(100, 200));
        settings.DisplaySize = (2560, 1440);
        settings.DisplayScreenSize = (2560, 1440);

        string text = settings.GetOptionsString();
        string[] lines = text.Split('\n');

        Assert.Equal("# fheroes2 configuration file (saved by version 1.1.19)", lines[0]);
        Assert.Contains("videomode = 2560x1440:2560x1440", lines);
        Assert.Contains("game window position = [ 100, 200 ]", lines);
        Assert.Contains("music = expansion", lines);
        Assert.Contains("sound volume = 3", lines);
        Assert.Contains("fullscreen = on", lines);
        Assert.Contains("debug = 5460", lines);
        Assert.Contains("hide interface = on", lines);
        Assert.Contains("battle turn order = top", lines);
        Assert.Contains("interface type = evil", lines);
        Assert.Contains("lang = ru", lines);
        Assert.Contains("screen scaling type = linear", lines);
        Assert.Contains("army estimation view type = canonical", lines);

        // Every line is either a comment, empty or "key = value".
        foreach (string line in lines.Where(l => l.Length != 0))
        {
            Assert.True(line.StartsWith('#') || line.Contains(" = "), line);
        }

        // The output parses back into an equivalent configuration.
        string file = Path.Combine(Path.GetTempPath(), "fheroes2-cfg-" + Guid.NewGuid().ToString("N") + ".cfg");
        try
        {
            File.WriteAllText(file, text);
            Settings reloaded = Create();
            Assert.True(reloaded.Read(file));
            Assert.Equal("ru", reloaded.GetGameLanguage());
            Assert.Equal(MusicSource.MidiExpansion, reloaded.MusicType());
            Assert.Equal(3, reloaded.SoundVolume());
            Assert.True(reloaded.FullScreen());
            Assert.True(reloaded.IsHideInterfaceEnabled());
            Assert.Equal(BattleTurnOrderState.Top, reloaded.GetBattleTurnOrderState());
            Assert.Equal(InterfaceType.Evil, reloaded.GetInterfaceType());
            Assert.Equal(new ResolutionInfo(2560, 1440, 2560, 1440), reloaded.CurrentResolutionInfo());
            Assert.Equal(new Point(100, 200), reloaded.GetSavedWindowPos());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void SetGameLanguage_selects_the_catalog_and_falls_back_to_english()
    {
        Settings settings = new(new FHeroes2.Assets.Localization.GameText());
        // (a fresh GameText instance: the process-wide Settings.Get() may already hold a catalog)
        byte[] catalog = FHeroes2.Core.Localization.MoWriter.Compile(
            "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Okay\"\nmsgstr \"\u041e\u041a\"\n");

        Assert.True(settings.SetGameLanguage("ru", catalogLoader: lang => lang == "ru" ? catalog : Array.Empty<byte>()));
        Assert.Equal("ru", settings.GetGameLanguage());
        Assert.Equal("\u041e\u041a", settings.Text.GetText("Okay"));

        // An unknown language is remembered but has no catalog: the failed load leaves the
        // previous catalog active (translations.cpp:585-604 keeps "current" unchanged).
        Assert.False(settings.SetGameLanguage("xx", catalogLoader: _ => Array.Empty<byte>()));
        Assert.Equal("xx", settings.GetGameLanguage());
        Assert.Equal("\u041e\u041a", settings.Text.GetText("Okay"));

        // The empty language resets the translation (Translation::reset).
        Assert.True(settings.SetGameLanguage(string.Empty, catalogLoader: _ => Array.Empty<byte>()));
        Assert.Equal(string.Empty, settings.GetGameLanguage());
        Assert.Equal("Okay", settings.Text.GetText("Okay"));

        // Switching back to a cached catalog restores the translation; the loader is not called
        // again because the catalog is in the cache (translations.cpp:572-579).
        bool loaderCalled = false;
        Assert.True(settings.SetGameLanguage("ru", catalogLoader: _ => { loaderCalled = true; return Array.Empty<byte>(); }));
        Assert.False(loaderCalled);
        Assert.Equal("\u041e\u041a", settings.Text.GetText("Okay"));
    }

    [Fact]
    public void Tiny_config_normalizes_keys_and_parses_values()
    {
        TinyConfig config = new('=', '#');
        config.LoadText(
            "# comment\r\n"
            + "   Sound   Volume = 7 \r\n"
            + "no separator line\r\n"
            + "position = [ -5, 42 ]\r\n"
            + "bad position = [ a, b ]\r\n"
            + "video = 800 x 600 : 1600 x 1200\r\n"
            + "old video = 640 x 480 x 3\r\n"
            + "short video = 320 x 200\r\n"
            + "dup = 1\r\n"
            + "dup = 2\r\n"
            + "number = -12abc\r\n");

        Assert.True(config.Exists("sound volume"));
        Assert.True(config.Exists("  SOUND\tVOLUME  "));
        Assert.Equal(7, config.IntParams("sound volume"));
        Assert.Equal("7", config.StrParams("sound volume"));
        Assert.Equal(string.Empty, config.StrParams("missing"));
        Assert.Equal(0, config.IntParams("number"));
        Assert.Equal(new Point(-5, 42), config.PointParams("position", Point.Zero));
        Assert.Equal(new Point(-9, -9), config.PointParams("bad position", new Point(-9, -9)));
        Assert.Equal(new ResolutionInfo(800, 600, 1600, 1200), config.ResolutionParams("video", default));
        Assert.Equal(new ResolutionInfo(640, 480, 1920, 1440), config.ResolutionParams("old video", default));
        Assert.Equal(new ResolutionInfo(320, 200, 320, 200), config.ResolutionParams("short video", default));
        Assert.Equal("1", config.StrParams("dup")); // the first value wins
        Assert.Equal(1, config.IntParams("dup"));
    }
}

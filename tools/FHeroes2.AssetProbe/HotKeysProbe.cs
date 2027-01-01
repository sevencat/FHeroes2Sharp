using System.Globalization;
using System.Text;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Input;
using FHeroes2.Game;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Writes <c>&lt;OUTDIR&gt;/hotkeys.txt</c> with the behavior of <see cref="HotKeys"/> (the port of
/// fheroes2 <c>game_hotkeys.cpp</c>) and <see cref="Settings"/> (the port of
/// <c>settings.cpp</c> / <c>tinyconfig.cpp</c>). The text must be identical to what
/// <c>fh2_reference hotkeys</c> writes with the real fheroes2 sources (same sections, same
/// values); <c>tools/scripts/CompareHotKeysWithReference.ps1</c> runs both and diffs the files.
/// </summary>
internal static class HotKeysProbe
{
    public static int Run(string outputDirectory, string? homeDirectory)
    {
        if (!string.IsNullOrEmpty(homeDirectory))
        {
            // SystemPaths reads HOME/APPDATA lazily; redirect the home so that the config directory
            // of the probe lands inside the work folder.
            Environment.SetEnvironmentVariable("HOME", homeDirectory);
            Environment.SetEnvironmentVariable("APPDATA", homeDirectory);
        }

        Directory.CreateDirectory(outputDirectory);
        StringBuilder output = new();

        string tempDirectory = Path.Combine(outputDirectory, "hotkey-tmp");
        Directory.CreateDirectory(tempDirectory);
        string overrideFile = Path.Combine(tempDirectory, "fheroes2.key");
        File.WriteAllText(overrideFile,
            "# override\n"
            + "hotkey|toggle fullscreen = F2\n"
            + "  Hotkey|New   Game  =  K \n"
            + "hotkey|quit = NotAKey\n"
            + "hotkey|credits = mouse backward\n"
            + "unknown|entry = A\n");

        HotKeys.Load(Path.Combine(outputDirectory, "hotkey-missing.key"));

        output.Append("[table]\n");
        for (int i = 1; i < (int)HotKeyEvent.NO_EVENT; ++i)
        {
            HotKeyEvent eventId = (HotKeyEvent)i;
            // The raw msgid as returned by getHotKeyEventNameByEventId (it still carries the
            // "hotkey|" context; gettext strips it when the name is displayed).
            output.Append(Invariant(i)).Append('\t').Append(Invariant((int)HotKeys.GetHotKeyForEvent(eventId))).Append('\t')
                .Append(HotKeys.GetHotKeyNameByEventId(eventId)).Append('\t')
                .Append(HotKeys.GetHotKeyEventNameByEventId(eventId)).Append('\n');
        }

        output.Append("[categories]\n");
        for (int c = 0; c <= (int)HotKeyCategory.EDITOR; ++c)
        {
            output.Append(GameText.GetNonTranslated(HotKeys.GetHotKeyCategoryName((HotKeyCategory)c))).Append('\n');
        }

        output.Append("[file]\n");
        AppendHotKeyFileSnapshot(output);

        Settings settings = Settings.Get();
        output.Append("[enabled]\n");
        foreach ((HotKeyEvent eventId, HotKeyCategory category) in HotKeys.GetAllHotKeyEvents())
        {
            output.Append(Invariant((int)eventId)).Append('\t').Append(Invariant((int)category)).Append('\n');
        }

        HotKeys.Load(overrideFile);
        output.Append("[after-load]\n");
        output.Append("fullscreen=").Append(Invariant((int)HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN))).Append('\n');
        output.Append("fullscreenName=").Append(HotKeys.GetHotKeyNameByEventId(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN)).Append('\n');
        output.Append("newgame=").Append(Invariant((int)HotKeys.GetHotKeyForEvent(HotKeyEvent.MAIN_MENU_NEW_GAME))).Append('\n');
        output.Append("quit=").Append(Invariant((int)HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_APP_QUIT))).Append('\n');
        output.Append("credits=").Append(Invariant((int)HotKeys.GetHotKeyForEvent(HotKeyEvent.MAIN_MENU_CREDITS))).Append('\n');
        output.Append("creditsName=").Append(HotKeys.GetHotKeyNameByEventId(HotKeyEvent.MAIN_MENU_CREDITS)).Append('\n');
        output.Append("file:\n");
        AppendHotKeyFileSnapshot(output);

        HotKeys.Load(Path.Combine(tempDirectory, "missing.key"));
        output.Append("restored=").Append(Invariant((int)HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN))).Append('\n');

        output.Append("[defaults]\n");
        AppendSettingsState(output, settings);

        string settingsFile = Path.Combine(tempDirectory, "fheroes2.cfg");
        File.WriteAllText(settingsFile,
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
        // debug level: the reference prints Logging::getDebugLevel() which is DBG_ALL in a fresh
        // probe process (logging.cpp keeps it in a static) -- see Settings.DebugLevel.
        settings.DebugLevel = 5460;
        bool readOk = settings.Read(settingsFile);
        output.Append("[read]\n").Append(readOk ? "true" : "false").Append('\n');
        AppendSettingsState(output, settings);
        output.Append("[options-string]\n").Append(settings.GetOptionsString());

        File.WriteAllText(settingsFile,
            "use evil interface = on\n"
            + "battle turn order = bottom\n"
            + "videomode = 800 x 600 x 2\n"
            + "sound volume = abc\n"
            + "interface type = good\n");
        settings.Read(settingsFile);
        output.Append("[alt]\n")
            .Append("evil=").Append(settings.IsEvilInterfaceEnabled() ? "1" : "0").Append('\n')
            .Append("turnOrder=").Append(Invariant((int)settings.GetBattleTurnOrderState())).Append('\n')
            .Append("video=").Append(Invariant(settings.CurrentResolutionInfo().GameWidth)).Append('x').Append(Invariant(settings.CurrentResolutionInfo().GameHeight)).Append(':')
            .Append(Invariant(settings.CurrentResolutionInfo().ScreenWidth)).Append('x').Append(Invariant(settings.CurrentResolutionInfo().ScreenHeight)).Append('\n')
            .Append("sound=").Append(Invariant(settings.SoundVolume())).Append('\n');

        File.WriteAllText(settingsFile, "interface type = dynamic\nvideomode = 1024 x 768\nturn order = x\nbattle turn order = off\n");
        settings.Read(settingsFile);
        output.Append("dynamic=").Append(settings.IsEvilInterfaceEnabled() ? "1" : "0").Append('\t').Append(Invariant((int)settings.GetInterfaceType())).Append('\n');
        output.Append("shortVideo=").Append(Invariant(settings.CurrentResolutionInfo().GameWidth)).Append('x').Append(Invariant(settings.CurrentResolutionInfo().GameHeight)).Append(':')
            .Append(Invariant(settings.CurrentResolutionInfo().ScreenWidth)).Append('x').Append(Invariant(settings.CurrentResolutionInfo().ScreenHeight)).Append('\n');

        settings.SetInterfaceType(InterfaceType.Dynamic);
        settings.SwitchToNextInterfaceType();
        output.Append("next1=").Append(Invariant((int)settings.GetInterfaceType())).Append('\n');
        settings.SwitchToNextInterfaceType();
        output.Append("next2=").Append(Invariant((int)settings.GetInterfaceType())).Append('\n');
        settings.SwitchToNextInterfaceType();
        output.Append("next3=").Append(Invariant((int)settings.GetInterfaceType())).Append('\n');
        settings.SetMusicType((int)MusicSource.MidiExpansion);
        settings.EnablePriceOfLoyaltySupport(true);
        output.Append("pol=").Append(settings.IsPriceOfLoyaltySupported() ? "1" : "0").Append('\t').Append(Invariant((int)settings.MusicType())).Append('\n');
        settings.EnablePriceOfLoyaltySupport(false);
        output.Append("noPol=").Append(Invariant((int)settings.MusicType())).Append('\t').Append(settings.MusicMIDI() ? "1" : "0").Append('\n');

        File.WriteAllText(Path.Combine(outputDirectory, "hotkeys.txt"), output.ToString());
        return 0;
    }

    /// <summary>
    /// Reads back the file written by <see cref="HotKeys.Save"/> into the config directory
    /// (<c>GetConfigDirectory("fheroes2")/fheroes2.key</c>), like the reference exporter does.
    /// </summary>
    private static void AppendHotKeyFileSnapshot(StringBuilder output)
    {
        HotKeys.Save();
        string configDirectory = SystemPaths.GetConfigDirectory("fheroes2");
        string path = SystemPaths.ConcatPath(configDirectory, HotKeys.HotkeyFileName);
        if (!Directory.Exists(configDirectory))
        {
            Directory.CreateDirectory(configDirectory);
            HotKeys.Save();
        }

        if (!File.Exists(path))
        {
            output.Append("(missing hotkey file at ").Append(path).Append(")\n");
            return;
        }

        string text = File.ReadAllText(path);
        if (text.Length == 0)
        {
            output.Append("(empty hotkey file at ").Append(path).Append(")\n");
            return;
        }

        output.Append(text);
    }

    private static void AppendSettingsState(StringBuilder output, Settings conf)
    {
        output.Append("lang=").Append(conf.GetGameLanguage()).Append('\n')
            .Append("musicType=").Append(Invariant((int)conf.MusicType())).Append('\n')
            .Append("musicMIDI=").Append(Bit(conf.MusicMIDI())).Append('\n')
            .Append("sound=").Append(Invariant(conf.SoundVolume())).Append('\n')
            .Append("music=").Append(Invariant(conf.MusicVolume())).Append('\n')
            .Append("ai=").Append(Invariant(conf.AIMoveSpeed())).Append('\n')
            .Append("heroes=").Append(Invariant(conf.HeroesMoveSpeed())).Append('\n')
            .Append("scroll=").Append(Invariant(conf.ScrollSpeed())).Append('\n')
            .Append("battle=").Append(Invariant(conf.BattleSpeed())).Append('\n')
            .Append("smooth=").Append(Bit(conf.IsMapSmoothScrollingEnabled())).Append('\n')
            .Append("fire0=").Append(Bit(conf.FullScreen())).Append(Bit(conf.IsVSyncEnabled())).Append(Bit(conf.IsTextSupportModeEnabled()))
            .Append(Bit(conf.IsMonochromeCursorEnabled())).Append(Bit(conf.Is3DAudioEnabled())).Append(Bit(conf.IsSystemInfoEnabled()))
            .Append(Bit(conf.IsAutoSaveAtBeginningOfTurnEnabled())).Append(Bit(conf.IsBattleShowDamageInfoEnabled()))
            .Append(Bit(conf.IsBattleHitPointsBarEnabled())).Append(Bit(conf.IsHideInterfaceEnabled())).Append(Bit(conf.IsArmyEstimationViewNumeric()))
            .Append(Bit(conf.IsScreenScalingTypeNearest())).Append('\n')
            .Append("fire1=").Append(Bit(conf.ShowRadar())).Append(Bit(conf.ShowIcons())).Append(Bit(conf.ShowButtons())).Append(Bit(conf.ShowStatus()))
            .Append(Bit(conf.BattleShowGrid())).Append(Bit(conf.BattleShowMouseShadow())).Append(Bit(conf.BattleShowMoveShadow()))
            .Append(Bit(conf.BattleAutoResolve())).Append(Bit(conf.BattleAutoSpellcast())).Append(Bit(conf.IsBattleMovementAreaHighlightEnabled()))
            .Append(Bit(conf.IsCursorSoftwareEmulationEnabled())).Append(Bit(conf.IsEditorAnimationEnabled())).Append(Bit(conf.IsEditorPassabilityEnabled()))
            .Append(Bit(conf.IsFirstGameRun())).Append(Bit(conf.IsPriceOfLoyaltySupported())).Append('\n')
            .Append("interface=").Append(Invariant((int)conf.GetInterfaceType())).Append('\n')
            .Append("evil=").Append(Bit(conf.IsEvilInterfaceEnabled())).Append('\n')
            .Append("turnOrder=").Append(Invariant((int)conf.GetBattleTurnOrderState())).Append('\n')
            .Append("sort=").Append(Invariant((int)conf.GetSaveFileSortingMethod())).Append('\n')
            .Append("pointer=").Append(Invariant(conf.ControllerPointerSpeed())).Append('\n')
            .Append("video=").Append(Invariant(conf.CurrentResolutionInfo().GameWidth)).Append('x').Append(Invariant(conf.CurrentResolutionInfo().GameHeight)).Append(':')
            .Append(Invariant(conf.CurrentResolutionInfo().ScreenWidth)).Append('x').Append(Invariant(conf.CurrentResolutionInfo().ScreenHeight)).Append('\n')
            .Append("window=").Append(Invariant(conf.GetSavedWindowPos().X)).Append(',').Append(Invariant(conf.GetSavedWindowPos().Y)).Append('\n')
            .Append("radar=").Append(Invariant(conf.PosRadar().X)).Append(',').Append(Invariant(conf.PosRadar().Y)).Append('\n')
            .Append("buttons=").Append(Invariant(conf.PosButtons().X)).Append(',').Append(Invariant(conf.PosButtons().Y)).Append('\n')
            .Append("icons=").Append(Invariant(conf.PosIcons().X)).Append(',').Append(Invariant(conf.PosIcons().Y)).Append('\n')
            .Append("status=").Append(Invariant(conf.PosStatus().X)).Append(',').Append(Invariant(conf.PosStatus().Y)).Append('\n');
    }

    private static string Bit(bool value) => value ? "1" : "0";

    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);
}

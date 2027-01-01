using FHeroes2.Assets.Localization;
using FHeroes2.Core.Input;
using FHeroes2.Game;

namespace FHeroes2.Game.Tests;

/// <summary>
/// Tests for the hotkey table of <c>game_hotkeys.cpp</c> (the reference behavior is also compared
/// byte for byte by <c>tools/scripts/CompareHotKeysWithReference.ps1</c>). The hotkey table is
/// process-wide mutable state, so the tests of this class run sequentially against a known state.
/// </summary>
[Collection("HotKeys")]
public class HotKeysTests
{
    public HotKeysTests()
    {
        // HotKeysLoad restores the default table (initializeHotKeyEvents) and then reads the
        // missing file as a no-op; it also calls HotKeySave() which writes the default file into
        // the config directory (like the reference does).
        HotKeys.Load(Path.Combine(Path.GetTempPath(), "fheroes2-missing-" + Guid.NewGuid().ToString("N") + ".key"));
    }

    [Fact]
    public void Table_has_119_entries_from_default_to_swap()
    {
        Assert.Equal(119, HotKeys.EventCount);
        Assert.Equal(HotKeyEvent.NONE, (HotKeyEvent)0);
        Assert.Equal(118, (int)HotKeyEvent.ARMY_SWAP);
        Assert.Equal(119, (int)HotKeyEvent.NO_EVENT);
        Assert.Equal(Keys.NONE, HotKeys.GetHotKeyForEvent(HotKeyEvent.NONE));
        Assert.Equal(string.Empty, HotKeys.GetHotKeyEventNameByEventId(HotKeyEvent.NONE));
    }

    [Theory]
    [InlineData(HotKeyEvent.DEFAULT_OKAY, Keys.KEY_ENTER, HotKeyCategory.DEFAULT, "hotkey|default okay event")]
    [InlineData(HotKeyEvent.DEFAULT_CANCEL, Keys.KEY_ESCAPE, HotKeyCategory.DEFAULT, "hotkey|default cancel event")]
    [InlineData(HotKeyEvent.DEFAULT_DELETE, Keys.KEY_DELETE, HotKeyCategory.GLOBAL, "hotkey|default delete")]
    [InlineData(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN, Keys.KEY_F4, HotKeyCategory.GLOBAL, "hotkey|toggle fullscreen")]
    [InlineData(HotKeyEvent.GLOBAL_APP_QUIT, Keys.KEY_Q, HotKeyCategory.GLOBAL, "hotkey|quit")]
    [InlineData(HotKeyEvent.MAIN_MENU_NEW_GAME, Keys.KEY_N, HotKeyCategory.MAIN_MENU, "hotkey|new game")]
    [InlineData(HotKeyEvent.MAIN_MENU_NEW_EXPANSION_CAMPAIGN, Keys.KEY_E, HotKeyCategory.MAIN_MENU, "hotkey|choose the expansion campaign")]
    [InlineData(HotKeyEvent.EDITOR_MAIN_MENU, Keys.KEY_E, HotKeyCategory.EDITOR, "hotkey|map editor main menu")]
    [InlineData(HotKeyEvent.EDITOR_AUTO_PLAYTEST, Keys.KEY_A, HotKeyCategory.WORLD_MAP, "hotkey|auto playtest")]
    [InlineData(HotKeyEvent.CAMPAIGN_ROLAND, Keys.KEY_1, HotKeyCategory.CAMPAIGN, "hotkey|roland campaign")]
    [InlineData(HotKeyEvent.WORLD_LEFT, Keys.KEY_KP_4, HotKeyCategory.WORLD_MAP, "hotkey|world map left")]
    [InlineData(HotKeyEvent.WORLD_QUICK_SELECT_HERO, Keys.KEY_LEFT_SHIFT, HotKeyCategory.WORLD_MAP, "hotkey|change to hero under cursor")]
    [InlineData(HotKeyEvent.BATTLE_RETREAT, Keys.KEY_R, HotKeyCategory.BATTLE, "hotkey|retreat from battle")]
    [InlineData(HotKeyEvent.TOWN_MERGE_TROOPS_WITH_GARRISON, Keys.KEY_UP, HotKeyCategory.TOWN, "hotkey|merge troops with garrison")]
    [InlineData(HotKeyEvent.ARMY_SPLIT_STACK_BY_ONE, Keys.KEY_LEFT_CONTROL, HotKeyCategory.ARMY, "hotkey|split stack by one")]
    [InlineData(HotKeyEvent.ARMY_SWAP, Keys.KEY_X, HotKeyCategory.ARMY, "hotkey|exchange all troops")]
    public void Event_matches_the_reference_table(HotKeyEvent eventId, Keys key, HotKeyCategory category, string name)
    {
        Assert.Equal(key, HotKeys.GetHotKeyForEvent(eventId));
        Assert.Equal(name, HotKeys.GetHotKeyEventNameByEventId(eventId));

        Settings settings = new();
        settings.EnablePriceOfLoyaltySupport(true);
        List<(HotKeyEvent Event, HotKeyCategory Category)> all = HotKeys.GetAllHotKeyEvents(settings);
        (HotKeyEvent Event, HotKeyCategory Category) entry = Assert.Single(all, e => e.Event == eventId);
        Assert.Equal(category, entry.Category);
    }

    [Fact]
    public void Category_names_match_the_reference()
    {
        Assert.Equal("Default Actions", HotKeys.GetHotKeyCategoryName(HotKeyCategory.DEFAULT));
        Assert.Equal("Global Actions", HotKeys.GetHotKeyCategoryName(HotKeyCategory.GLOBAL));
        Assert.Equal("Main Menu", HotKeys.GetHotKeyCategoryName(HotKeyCategory.MAIN_MENU));
        Assert.Equal("Campaign", HotKeys.GetHotKeyCategoryName(HotKeyCategory.CAMPAIGN));
        Assert.Equal("World Map", HotKeys.GetHotKeyCategoryName(HotKeyCategory.WORLD_MAP));
        Assert.Equal("Battle Screen", HotKeys.GetHotKeyCategoryName(HotKeyCategory.BATTLE));
        Assert.Equal("Town Screen", HotKeys.GetHotKeyCategoryName(HotKeyCategory.TOWN));
        Assert.Equal("Army Actions", HotKeys.GetHotKeyCategoryName(HotKeyCategory.ARMY));
        Assert.Equal("Editor", HotKeys.GetHotKeyCategoryName(HotKeyCategory.EDITOR));
    }

    [Fact]
    public void GetAllHotKeyEvents_skips_editor_events_without_price_of_loyalty()
    {
        // A dedicated Settings instance keeps this test independent from the process-wide
        // Settings.Get() that the settings dialog and the hotkey UI read.
        Settings settings = new();
        {
            settings.EnablePriceOfLoyaltySupport(false);
            List<(HotKeyEvent Event, HotKeyCategory Category)> withoutPol = HotKeys.GetAllHotKeyEvents(settings);
            Assert.Equal(HotKeys.EventCount - 1 - 9, withoutPol.Count); // 118 - 9 EDITOR-category events
            Assert.DoesNotContain(withoutPol, e => e.Category == HotKeyCategory.EDITOR);
            Assert.Contains(withoutPol, e => e.Event == HotKeyEvent.EDITOR_AUTO_PLAYTEST);

            settings.EnablePriceOfLoyaltySupport(true);
            List<(HotKeyEvent Event, HotKeyCategory Category)> withPol = HotKeys.GetAllHotKeyEvents(settings);
            Assert.Equal(HotKeys.EventCount - 1, withPol.Count);
            Assert.Equal(9, withPol.Count(e => e.Category == HotKeyCategory.EDITOR));
        }
    }

    [Fact]
    public void File_content_has_the_reference_header_and_category_comments()
    {
        string[] lines = HotKeys.GetHotKeyFileContent().Split('\n');
        Assert.Equal("# fheroes2 hotkey file (saved by version 1.1.19)", lines[0]);
        Assert.Equal(string.Empty, lines[1]);
        Assert.Equal("# Default Actions:", lines[2]);
        Assert.Equal("default okay event = RETURN", lines[3]);
        Assert.Equal("default cancel event = ESCAPE", lines[4]);
        Assert.Contains("# Editor:", lines);
        Assert.Contains("# Army Actions:", lines);
        // One line per event plus the header lines and the category comments.
        Assert.Contains("exchange all troops = X", lines);
    }

    [Fact]
    public void Load_overrides_keys_by_name_and_ignores_unknown_entries()
    {
        // SDL_GetKeyName requires SDL2.dll next to the test executable (copied by the csproj);
        // without it every key name is empty and the file cannot be parsed.
        if (FHeroes2.Core.Input.KeySym.GetName(Keys.KEY_F2).Length == 0)
        {
            return;
        }

        string directory = Path.Combine(Path.GetTempPath(), "fheroes2-hotkeys-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string configDirectory = SystemPaths.GetConfigDirectory("fheroes2");
        string savedKeyFile = Path.Combine(configDirectory, HotKeys.HotkeyFileName);
        // The test restores the user's file afterwards; SystemPaths caches the config directory
        // per process, so redirecting HOME inside the test is not enough.
        byte[]? savedContent = File.Exists(savedKeyFile) ? File.ReadAllBytes(savedKeyFile) : null;
        try
        {
            // HotKeySave writes into the process-wide config directory; keep the test independent
            // from the user's real file by also restoring it in the finally block below.
            string overrideFile = Path.Combine(directory, "fheroes2.key");
            File.WriteAllText(overrideFile,
                "# override\n"
                + "hotkey|toggle fullscreen = F2\n"
                + "  Hotkey|New   Game  =  K \n"
                + "hotkey|quit = NotAKey\n"
                + "hotkey|credits = mouse backward\n"
                + "unknown|entry = A\n");

            // The override file uses the saved-file format: the untranslated event names
            // (Translation::getNonTranslated strips the "hotkey|" context), the same as
            // GetHotKeyFileContent writes.
            File.WriteAllText(overrideFile,
                "# override\n"
                + "toggle fullscreen = F2\n"
                + "  New   Game  =  K \n"
                + "quit = NotAKey\n"
                + "credits = mouse backward\n"
                + "unknown entry = A\n");

            // SDL_GetKeyName (SDL2.dll next to the test executable) is required to map the key
            // names back to key codes; without it HotKeysLoad cannot resolve any name.
            if (FHeroes2.Core.Input.KeySym.GetName(Keys.KEY_F2).Length == 0)
            {
                return;
            }

            HotKeys.Load(overrideFile);
            Assert.Equal(Keys.KEY_F2, HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN));
            Assert.Equal("F2", HotKeys.GetHotKeyNameByEventId(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN));
            Assert.Equal(Keys.KEY_Q, HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_APP_QUIT));
            Assert.Equal(Keys.KEY_MOUSE_BUTTON_BACKWARD, HotKeys.GetHotKeyForEvent(HotKeyEvent.MAIN_MENU_CREDITS));
            Assert.Equal("MOUSE BACKWARD", HotKeys.GetHotKeyNameByEventId(HotKeyEvent.MAIN_MENU_CREDITS));

            // The saved file in the config directory reflects the override.
            Assert.True(File.Exists(savedKeyFile));
            string saved = File.ReadAllText(savedKeyFile);
            Assert.Contains("toggle fullscreen = F2", saved);
            Assert.Contains("new game = K", saved);

            // Loading restores the defaults first (HotKeysLoad calls initializeHotKeyEvents).
            HotKeys.Load(Path.Combine(directory, "missing.key"));
            Assert.Equal(Keys.KEY_F4, HotKeys.GetHotKeyForEvent(HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN));
            Assert.Equal(Keys.KEY_N, HotKeys.GetHotKeyForEvent(HotKeyEvent.MAIN_MENU_NEW_GAME));
        }
        finally
        {
            HotKeys.Load(Path.Combine(directory, "missing.key"));
            if (savedContent is not null)
            {
                File.WriteAllBytes(savedKeyFile, savedContent);
            }

            Directory.Delete(directory, recursive: true);
        }
    }

    private static Keys FindKeyBySdlName(string name)
    {
        for (int i = (int)Keys.NONE; i < (int)Keys.LAST_KEY; ++i)
        {
            if (string.Equals(FHeroes2.Game.KeysText.ToUpper(FHeroes2.Core.Input.KeySym.GetName((Keys)i)), name, StringComparison.Ordinal))
            {
                return (Keys)i;
            }
        }

        return Keys.NONE;
    }
}

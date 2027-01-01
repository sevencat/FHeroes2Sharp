using System.Text;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Input;

namespace FHeroes2.Game;

/// <summary>
/// Hotkey event identifiers, the equivalent of <c>Game::HotKeyEvent</c>
/// (fheroes2 <c>src/fheroes2/game/game_hotkeys.h:37-194</c>). Numeric values match the C++ enum. The
/// entries guarded by <c>WITH_DEBUG</c> in the reference (GLOBAL_TOGGLE_DEVELOPER_MODE,
/// EDITOR_RANDOM_MAP_REGENERATE, EDITOR_RANDOM_MAP_RECONFIGURE, EDITOR_OUTPUT_ALL_TEXT,
/// WORLD_TRANSFER_CONTROL_TO_AI) are not part of the release build and are omitted; this keeps the
/// table size equal to the reference release build.
/// </summary>
public enum HotKeyEvent : int
{
    NONE = 0,
    DEFAULT_OKAY = 1,
    DEFAULT_CANCEL = 2,
    DEFAULT_LEFT = 3,
    DEFAULT_RIGHT = 4,
    DEFAULT_UP = 5,
    DEFAULT_DOWN = 6,
    DEFAULT_DELETE = 7,
    GLOBAL_TOGGLE_FULLSCREEN = 8,
    GLOBAL_TOGGLE_TEXT_SUPPORT_MODE = 9,
    GLOBAL_APP_QUIT = 10,
    MAIN_MENU_NEW_GAME = 11,
    MAIN_MENU_LOAD_GAME = 12,
    MAIN_MENU_HIGHSCORES = 13,
    MAIN_MENU_CREDITS = 14,
    MAIN_MENU_STANDARD = 15,
    MAIN_MENU_CAMPAIGN = 16,
    MAIN_MENU_MULTI = 17,
    MAIN_MENU_SETTINGS = 18,
    MAIN_MENU_SELECT_MAP = 19,
    MAIN_MENU_MAP_SIZE_SMALL = 20,
    MAIN_MENU_MAP_SIZE_MEDIUM = 21,
    MAIN_MENU_MAP_SIZE_LARGE = 22,
    MAIN_MENU_MAP_SIZE_EXTRA_LARGE = 23,
    MAIN_MENU_MAP_SIZE_ALL = 24,
    MAIN_MENU_HOTSEAT = 25,
    MAIN_MENU_BATTLEONLY = 26,
    MAIN_MENU_NEW_ORIGINAL_CAMPAIGN = 27,
    MAIN_MENU_NEW_EXPANSION_CAMPAIGN = 28,
    EDITOR_MAIN_MENU = 29,
    EDITOR_NEW_MAP_MENU = 30,
    EDITOR_LOAD_MAP_MENU = 31,
    EDITOR_FROM_SCRATCH_MAP_MENU = 32,
    EDITOR_RANDOM_MAP_MENU = 33,
    EDITOR_UNDO_LAST_ACTION = 34,
    EDITOR_REDO_LAST_ACTION = 35,
    EDITOR_TO_GAME_MAIN_MENU = 36,
    EDITOR_TOGGLE_PASSABILITY = 37,
    EDITOR_AUTO_PLAYTEST = 38,
    CAMPAIGN_ROLAND = 39,
    CAMPAIGN_ARCHIBALD = 40,
    CAMPAIGN_PRICE_OF_LOYALTY = 41,
    CAMPAIGN_VOYAGE_HOME = 42,
    CAMPAIGN_WIZARDS_ISLE = 43,
    CAMPAIGN_DESCENDANTS = 44,
    CAMPAIGN_SELECT_FIRST_BONUS = 45,
    CAMPAIGN_SELECT_SECOND_BONUS = 46,
    CAMPAIGN_SELECT_THIRD_BONUS = 47,
    CAMPAIGN_VIEW_INTRO = 48,
    CAMPAIGN_SELECT_DIFFICULTY = 49,
    CAMPAIGN_RESTART_SCENARIO = 50,
    WORLD_LEFT = 51,
    WORLD_RIGHT = 52,
    WORLD_UP = 53,
    WORLD_DOWN = 54,
    WORLD_UP_LEFT = 55,
    WORLD_UP_RIGHT = 56,
    WORLD_DOWN_LEFT = 57,
    WORLD_DOWN_RIGHT = 58,
    WORLD_SAVE_GAME = 59,
    WORLD_QUICK_SAVE = 60,
    WORLD_RESTART_GAME = 61,
    WORLD_NEXT_HERO = 62,
    WORLD_QUICK_SELECT_HERO = 63,
    WORLD_MOVE_HERO_PORTRAIT_UP_MODIFIER = 64,
    WORLD_START_HERO_MOVEMENT = 65,
    WORLD_CAST_SPELL = 66,
    WORLD_SLEEP_HERO = 67,
    WORLD_NEXT_TOWN = 68,
    WORLD_END_TURN = 69,
    WORLD_FILE_OPTIONS = 70,
    WORLD_ADVENTURE_OPTIONS = 71,
    WORLD_PUZZLE_MAP = 72,
    WORLD_SCENARIO_INFORMATION = 73,
    WORLD_DIG_ARTIFACT = 74,
    WORLD_VIEW_WORLD = 75,
    WORLD_KINGDOM_SUMMARY = 76,
    WORLD_DEFAULT_ACTION = 77,
    WORLD_OPEN_FOCUS = 78,
    WORLD_SYSTEM_OPTIONS = 79,
    WORLD_SCROLL_LEFT = 80,
    WORLD_SCROLL_RIGHT = 81,
    WORLD_SCROLL_UP = 82,
    WORLD_SCROLL_DOWN = 83,
    WORLD_TOGGLE_CONTROL_PANEL = 84,
    WORLD_TOGGLE_RADAR = 85,
    WORLD_TOGGLE_BUTTONS = 86,
    WORLD_TOGGLE_STATUS = 87,
    WORLD_TOGGLE_ICONS = 88,
    BATTLE_RETREAT = 89,
    BATTLE_SURRENDER = 90,
    BATTLE_TOGGLE_AUTO_COMBAT = 91,
    BATTLE_QUICK_COMBAT = 92,
    BATTLE_OPTIONS = 93,
    BATTLE_SKIP = 94,
    BATTLE_CAST_SPELL = 95,
    BATTLE_TOGGLE_TURN_ORDER_DISPLAY = 96,
    TOWN_DWELLING_LEVEL_1 = 97,
    TOWN_DWELLING_LEVEL_2 = 98,
    TOWN_DWELLING_LEVEL_3 = 99,
    TOWN_DWELLING_LEVEL_4 = 100,
    TOWN_DWELLING_LEVEL_5 = 101,
    TOWN_DWELLING_LEVEL_6 = 102,
    TOWN_WELL = 103,
    TOWN_MARKETPLACE = 104,
    TOWN_MAGE_GUILD = 105,
    TOWN_SHIPYARD = 106,
    TOWN_THIEVES_GUILD = 107,
    TOWN_TAVERN = 108,
    TOWN_CONSTRUCTION = 109,
    TOWN_WELL_BUY_ALL = 110,
    TOWN_MERGE_TROOPS_WITH_HERO = 111,
    TOWN_MERGE_TROOPS_WITH_GARRISON = 112,
    ARMY_SPLIT_STACK_BY_HALF = 113,
    ARMY_SPLIT_STACK_BY_ONE = 114,
    ARMY_JOIN_STACKS = 115,
    ARMY_UPGRADE_TROOP = 116,
    ARMY_DISMISS = 117,
    ARMY_SWAP = 118,
    /// <summary>Sentinel placed above the last event (game_hotkeys.h:192).</summary>
    NO_EVENT = 119,
}

/// <summary>
/// Hotkey categories, the equivalent of <c>Game::HotKeyCategory</c> (game_hotkeys.h:196-207).
/// </summary>
public enum HotKeyCategory : byte
{
    DEFAULT = 0,
    GLOBAL = 1,
    MAIN_MENU = 2,
    CAMPAIGN = 3,
    WORLD_MAP = 4,
    BATTLE = 5,
    TOWN = 6,
    ARMY = 7,
    EDITOR = 8,
}

/// <summary>
/// One entry of the hotkey table, the equivalent of the anonymous namespace
/// <c>HotKeyEventInfo</c> (game_hotkeys.cpp:55-79). <c>Name</c> is the untranslatable msgid
/// (with its <c>hotkey|</c> context); <see cref="GameText"/>/<see cref="GameText.GetNonTranslated"/> strips
/// the context when the text is needed.
/// </summary>
public readonly record struct HotKeyEventInfo(HotKeyCategory Category, string Name, Keys Key);

/// <summary>
/// The hotkey event table and the hotkey configuration functions, the equivalent of
/// <c>src/fheroes2/game/game_hotkeys.cpp</c> (table: initializeHotKeyEvents, lines 88-351; file
/// content: getHotKeyFileContent, lines 353-385; load: HotKeysLoad, lines 442-480; save: HotKeySave,
/// lines 482-495; accessors: lines 404-440 and 571-599).
/// </summary>
public static class HotKeys
{
    /// <summary><c>Game::hotkeyFileName</c> (game_hotkeys.h:35).</summary>
    public const string HotkeyFileName = "fheroes2.key";

    /// <summary><c>ENGINE_VERSION</c> of the reference (version.h:24-34), written into the saved file header.</summary>
    public const string EngineVersion = "1.1.19";

    /// <summary>
    /// <c>hotKeyEventInfo</c> (game_hotkeys.cpp:86): the size of the table
    /// (<c>hotKeyEventToInt( Game::HotKeyEvent::NO_EVENT )</c>).
    /// </summary>
    public const int EventCount = 119;

    /// <summary>
    /// Index 0 (<see cref="HotKeyEvent.NONE"/>) keeps the default member values of the C++ struct
    /// (game_hotkeys.cpp:74-78: category DEFAULT, name "", key NONE).
    /// </summary>
    public static readonly HotKeyEventInfo EventDefault = new(HotKeyCategory.DEFAULT, string.Empty, Keys.NONE);

    private static readonly HotKeyEventInfo[] HotKeyEventInfo = CreateTable();

    /// <summary>
    /// <c>initializeHotKeyEvents</c> (game_hotkeys.cpp:88-351): builds the table. Index 0
    /// (<see cref="HotKeyEvent.NONE"/>) keeps the default values of the C++ struct (category
    /// DEFAULT, empty name, key NONE).
    /// </summary>
    private static HotKeyEventInfo[] CreateTable()
    {
        HotKeyEventInfo[] table = new HotKeyEventInfo[EventCount];
        Array.Fill(table, HotKeys.EventDefault);

        table[(int)HotKeyEvent.DEFAULT_OKAY] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default okay event", Keys.KEY_ENTER); // 91
        table[(int)HotKeyEvent.DEFAULT_CANCEL] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default cancel event", Keys.KEY_ESCAPE); // 93
        table[(int)HotKeyEvent.DEFAULT_LEFT] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default left", Keys.KEY_LEFT); // 95
        table[(int)HotKeyEvent.DEFAULT_RIGHT] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default right", Keys.KEY_RIGHT); // 97
        table[(int)HotKeyEvent.DEFAULT_UP] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default up", Keys.KEY_UP); // 99
        table[(int)HotKeyEvent.DEFAULT_DOWN] = new HotKeyEventInfo(HotKeyCategory.DEFAULT, "hotkey|default down", Keys.KEY_DOWN); // 101
        table[(int)HotKeyEvent.DEFAULT_DELETE] = new HotKeyEventInfo(HotKeyCategory.GLOBAL, "hotkey|default delete", Keys.KEY_DELETE); // 103
        table[(int)HotKeyEvent.GLOBAL_TOGGLE_FULLSCREEN] = new HotKeyEventInfo(HotKeyCategory.GLOBAL, "hotkey|toggle fullscreen", Keys.KEY_F4); // 106
        table[(int)HotKeyEvent.GLOBAL_TOGGLE_TEXT_SUPPORT_MODE] = new HotKeyEventInfo(HotKeyCategory.GLOBAL, "hotkey|toggle text support mode", Keys.KEY_F10); // 108
        table[(int)HotKeyEvent.GLOBAL_APP_QUIT] = new HotKeyEventInfo(HotKeyCategory.GLOBAL, "hotkey|quit", Keys.KEY_Q); // 116
        table[(int)HotKeyEvent.MAIN_MENU_NEW_GAME] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|new game", Keys.KEY_N); // 118
        table[(int)HotKeyEvent.MAIN_MENU_LOAD_GAME] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|load game", Keys.KEY_L); // 120
        table[(int)HotKeyEvent.MAIN_MENU_HIGHSCORES] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|high scores", Keys.KEY_H); // 122
        table[(int)HotKeyEvent.MAIN_MENU_CREDITS] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|credits", Keys.KEY_C); // 124
        table[(int)HotKeyEvent.MAIN_MENU_STANDARD] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|standard game", Keys.KEY_S); // 126
        table[(int)HotKeyEvent.MAIN_MENU_CAMPAIGN] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|campaign game", Keys.KEY_C); // 128
        table[(int)HotKeyEvent.MAIN_MENU_MULTI] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|multi-player game", Keys.KEY_M); // 130
        table[(int)HotKeyEvent.MAIN_MENU_SETTINGS] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|settings", Keys.KEY_T); // 132
        table[(int)HotKeyEvent.MAIN_MENU_SELECT_MAP] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select map", Keys.KEY_S); // 134
        table[(int)HotKeyEvent.MAIN_MENU_MAP_SIZE_SMALL] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select small map size", Keys.KEY_S); // 136
        table[(int)HotKeyEvent.MAIN_MENU_MAP_SIZE_MEDIUM] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select medium map size", Keys.KEY_M); // 138
        table[(int)HotKeyEvent.MAIN_MENU_MAP_SIZE_LARGE] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select large map size", Keys.KEY_L); // 140
        table[(int)HotKeyEvent.MAIN_MENU_MAP_SIZE_EXTRA_LARGE] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select extra large map size", Keys.KEY_X); // 142
        table[(int)HotKeyEvent.MAIN_MENU_MAP_SIZE_ALL] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|select all map sizes", Keys.KEY_A); // 144
        table[(int)HotKeyEvent.MAIN_MENU_HOTSEAT] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|hot seat game", Keys.KEY_H); // 146
        table[(int)HotKeyEvent.MAIN_MENU_BATTLEONLY] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|battle only game", Keys.KEY_B); // 148
        table[(int)HotKeyEvent.MAIN_MENU_NEW_ORIGINAL_CAMPAIGN] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|choose the original campaign", Keys.KEY_O); // 150
        table[(int)HotKeyEvent.MAIN_MENU_NEW_EXPANSION_CAMPAIGN] = new HotKeyEventInfo(HotKeyCategory.MAIN_MENU, "hotkey|choose the expansion campaign", Keys.KEY_E); // 152
        table[(int)HotKeyEvent.EDITOR_MAIN_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|map editor main menu", Keys.KEY_E); // 155
        table[(int)HotKeyEvent.EDITOR_NEW_MAP_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|new map menu", Keys.KEY_N); // 157
        table[(int)HotKeyEvent.EDITOR_LOAD_MAP_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|load map menu", Keys.KEY_L); // 159
        table[(int)HotKeyEvent.EDITOR_FROM_SCRATCH_MAP_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|new map from scratch", Keys.KEY_S); // 161
        table[(int)HotKeyEvent.EDITOR_RANDOM_MAP_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|new random map", Keys.KEY_R); // 163
        table[(int)HotKeyEvent.EDITOR_UNDO_LAST_ACTION] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|undo last action", Keys.KEY_U); // 165
        table[(int)HotKeyEvent.EDITOR_REDO_LAST_ACTION] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|redo last action", Keys.KEY_R); // 167
        table[(int)HotKeyEvent.EDITOR_TO_GAME_MAIN_MENU] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|open game main menu", Keys.KEY_M); // 169
        table[(int)HotKeyEvent.EDITOR_TOGGLE_PASSABILITY] = new HotKeyEventInfo(HotKeyCategory.EDITOR, "hotkey|toggle passability", Keys.KEY_P); // 171
        table[(int)HotKeyEvent.EDITOR_AUTO_PLAYTEST] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|auto playtest", Keys.KEY_A); // 173
        table[(int)HotKeyEvent.CAMPAIGN_ROLAND] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|roland campaign", Keys.KEY_1); // 185
        table[(int)HotKeyEvent.CAMPAIGN_ARCHIBALD] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|archibald campaign", Keys.KEY_2); // 187
        table[(int)HotKeyEvent.CAMPAIGN_PRICE_OF_LOYALTY] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|price of loyalty campaign", Keys.KEY_1); // 189
        table[(int)HotKeyEvent.CAMPAIGN_VOYAGE_HOME] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|voyage home campaign", Keys.KEY_2); // 191
        table[(int)HotKeyEvent.CAMPAIGN_WIZARDS_ISLE] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|wizard's isle campaign", Keys.KEY_3); // 193
        table[(int)HotKeyEvent.CAMPAIGN_DESCENDANTS] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|descendants campaign", Keys.KEY_4); // 195
        table[(int)HotKeyEvent.CAMPAIGN_SELECT_FIRST_BONUS] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|select first campaign bonus", Keys.KEY_1); // 197
        table[(int)HotKeyEvent.CAMPAIGN_SELECT_SECOND_BONUS] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|select second campaign bonus", Keys.KEY_2); // 199
        table[(int)HotKeyEvent.CAMPAIGN_SELECT_THIRD_BONUS] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|select third campaign bonus", Keys.KEY_3); // 201
        table[(int)HotKeyEvent.CAMPAIGN_VIEW_INTRO] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|view campaign intro", Keys.KEY_V); // 203
        table[(int)HotKeyEvent.CAMPAIGN_SELECT_DIFFICULTY] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|select campaign difficulty", Keys.KEY_D); // 205
        table[(int)HotKeyEvent.CAMPAIGN_RESTART_SCENARIO] = new HotKeyEventInfo(HotKeyCategory.CAMPAIGN, "hotkey|restart campaign scenario", Keys.KEY_R); // 207
        table[(int)HotKeyEvent.WORLD_LEFT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map left", Keys.KEY_KP_4); // 210
        table[(int)HotKeyEvent.WORLD_RIGHT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map right", Keys.KEY_KP_6); // 212
        table[(int)HotKeyEvent.WORLD_UP] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map up", Keys.KEY_KP_8); // 214
        table[(int)HotKeyEvent.WORLD_DOWN] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map down", Keys.KEY_KP_2); // 216
        table[(int)HotKeyEvent.WORLD_UP_LEFT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map up left", Keys.KEY_KP_7); // 218
        table[(int)HotKeyEvent.WORLD_UP_RIGHT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map up right", Keys.KEY_KP_9); // 220
        table[(int)HotKeyEvent.WORLD_DOWN_LEFT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map down left", Keys.KEY_KP_1); // 222
        table[(int)HotKeyEvent.WORLD_DOWN_RIGHT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|world map down right", Keys.KEY_KP_3); // 224
        table[(int)HotKeyEvent.WORLD_SAVE_GAME] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|save game", Keys.KEY_S); // 226
        table[(int)HotKeyEvent.WORLD_QUICK_SAVE] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|quick save", Keys.KEY_F2); // 228
        table[(int)HotKeyEvent.WORLD_RESTART_GAME] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|restart game", Keys.KEY_R); // 230
        table[(int)HotKeyEvent.WORLD_NEXT_HERO] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|next hero", Keys.KEY_H); // 232
        table[(int)HotKeyEvent.WORLD_QUICK_SELECT_HERO] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|change to hero under cursor", Keys.KEY_LEFT_SHIFT); // 234
        table[(int)HotKeyEvent.WORLD_MOVE_HERO_PORTRAIT_UP_MODIFIER] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|hold and left click to move hero portrait to top of list", Keys.KEY_LEFT_SHIFT); // 236
        table[(int)HotKeyEvent.WORLD_START_HERO_MOVEMENT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|start hero movement", Keys.KEY_M); // 238
        table[(int)HotKeyEvent.WORLD_CAST_SPELL] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|cast adventure spell", Keys.KEY_C); // 240
        table[(int)HotKeyEvent.WORLD_SLEEP_HERO] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|put hero to sleep", Keys.KEY_Z); // 242
        table[(int)HotKeyEvent.WORLD_NEXT_TOWN] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|next town", Keys.KEY_T); // 244
        table[(int)HotKeyEvent.WORLD_END_TURN] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|end turn", Keys.KEY_E); // 246
        table[(int)HotKeyEvent.WORLD_FILE_OPTIONS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|file options", Keys.KEY_F); // 248
        table[(int)HotKeyEvent.WORLD_ADVENTURE_OPTIONS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|adventure options", Keys.KEY_A); // 250
        table[(int)HotKeyEvent.WORLD_PUZZLE_MAP] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|puzzle map", Keys.KEY_P); // 252
        table[(int)HotKeyEvent.WORLD_SCENARIO_INFORMATION] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|scenario information", Keys.KEY_I); // 254
        table[(int)HotKeyEvent.WORLD_DIG_ARTIFACT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|dig for artifact", Keys.KEY_D); // 256
        table[(int)HotKeyEvent.WORLD_VIEW_WORLD] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|view world", Keys.KEY_V); // 258
        table[(int)HotKeyEvent.WORLD_KINGDOM_SUMMARY] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|kingdom summary", Keys.KEY_K); // 260
        table[(int)HotKeyEvent.WORLD_DEFAULT_ACTION] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|default action", Keys.KEY_SPACE); // 262
        table[(int)HotKeyEvent.WORLD_OPEN_FOCUS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|open focus", Keys.KEY_ENTER); // 264
        table[(int)HotKeyEvent.WORLD_SYSTEM_OPTIONS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|system options", Keys.KEY_O); // 266
        table[(int)HotKeyEvent.WORLD_SCROLL_LEFT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|scroll left", Keys.KEY_LEFT); // 268
        table[(int)HotKeyEvent.WORLD_SCROLL_RIGHT] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|scroll right", Keys.KEY_RIGHT); // 270
        table[(int)HotKeyEvent.WORLD_SCROLL_UP] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|scroll up", Keys.KEY_UP); // 272
        table[(int)HotKeyEvent.WORLD_SCROLL_DOWN] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|scroll down", Keys.KEY_DOWN); // 274
        table[(int)HotKeyEvent.WORLD_TOGGLE_CONTROL_PANEL] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|toggle control panel", Keys.KEY_1); // 276
        table[(int)HotKeyEvent.WORLD_TOGGLE_RADAR] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|toggle radar", Keys.KEY_2); // 278
        table[(int)HotKeyEvent.WORLD_TOGGLE_BUTTONS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|toggle buttons", Keys.KEY_3); // 280
        table[(int)HotKeyEvent.WORLD_TOGGLE_STATUS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|toggle status", Keys.KEY_4); // 282
        table[(int)HotKeyEvent.WORLD_TOGGLE_ICONS] = new HotKeyEventInfo(HotKeyCategory.WORLD_MAP, "hotkey|toggle icons", Keys.KEY_5); // 284
        table[(int)HotKeyEvent.BATTLE_RETREAT] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|retreat from battle", Keys.KEY_R); // 292
        table[(int)HotKeyEvent.BATTLE_SURRENDER] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|surrender during battle", Keys.KEY_S); // 294
        table[(int)HotKeyEvent.BATTLE_TOGGLE_AUTO_COMBAT] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|toggle auto combat mode", Keys.KEY_A); // 296
        table[(int)HotKeyEvent.BATTLE_QUICK_COMBAT] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|quick combat", Keys.KEY_Q); // 298
        table[(int)HotKeyEvent.BATTLE_OPTIONS] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|battle options", Keys.KEY_O); // 300
        table[(int)HotKeyEvent.BATTLE_SKIP] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|skip turn in battle", Keys.KEY_SPACE); // 302
        table[(int)HotKeyEvent.BATTLE_CAST_SPELL] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|cast battle spell", Keys.KEY_C); // 304
        table[(int)HotKeyEvent.BATTLE_TOGGLE_TURN_ORDER_DISPLAY] = new HotKeyEventInfo(HotKeyCategory.BATTLE, "hotkey|toggle display of battle turn order", Keys.KEY_T); // 306
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_1] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 1", Keys.KEY_1); // 309
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_2] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 2", Keys.KEY_2); // 311
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_3] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 3", Keys.KEY_3); // 313
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_4] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 4", Keys.KEY_4); // 315
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_5] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 5", Keys.KEY_5); // 317
        table[(int)HotKeyEvent.TOWN_DWELLING_LEVEL_6] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|dwelling level 6", Keys.KEY_6); // 319
        table[(int)HotKeyEvent.TOWN_WELL] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|well", Keys.KEY_W); // 321
        table[(int)HotKeyEvent.TOWN_MARKETPLACE] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|marketplace", Keys.KEY_M); // 322
        table[(int)HotKeyEvent.TOWN_MAGE_GUILD] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|mage guild", Keys.KEY_S); // 324
        table[(int)HotKeyEvent.TOWN_SHIPYARD] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|shipyard", Keys.KEY_N); // 326
        table[(int)HotKeyEvent.TOWN_THIEVES_GUILD] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|thieves guild", Keys.KEY_T); // 327
        table[(int)HotKeyEvent.TOWN_TAVERN] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|tavern", Keys.KEY_R); // 329
        table[(int)HotKeyEvent.TOWN_CONSTRUCTION] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|construction screen", Keys.KEY_B); // 330
        table[(int)HotKeyEvent.TOWN_WELL_BUY_ALL] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|buy all monsters in well", Keys.KEY_M); // 332
        table[(int)HotKeyEvent.TOWN_MERGE_TROOPS_WITH_HERO] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|merge troops with hero", Keys.KEY_DOWN); // 334
        table[(int)HotKeyEvent.TOWN_MERGE_TROOPS_WITH_GARRISON] = new HotKeyEventInfo(HotKeyCategory.TOWN, "hotkey|merge troops with garrison", Keys.KEY_UP); // 336
        table[(int)HotKeyEvent.ARMY_SPLIT_STACK_BY_HALF] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|split stack by half", Keys.KEY_LEFT_SHIFT); // 339
        table[(int)HotKeyEvent.ARMY_SPLIT_STACK_BY_ONE] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|split stack by one", Keys.KEY_LEFT_CONTROL); // 341
        table[(int)HotKeyEvent.ARMY_JOIN_STACKS] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|join stacks", Keys.KEY_LEFT_ALT); // 343
        table[(int)HotKeyEvent.ARMY_UPGRADE_TROOP] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|upgrade troop", Keys.KEY_U); // 345
        table[(int)HotKeyEvent.ARMY_DISMISS] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|dismiss hero or troop", Keys.KEY_D); // 347
        table[(int)HotKeyEvent.ARMY_SWAP] = new HotKeyEventInfo(HotKeyCategory.ARMY, "hotkey|exchange all troops", Keys.KEY_X); // 349
        return table;
    }

    /// <summary>
    /// <c>Game::getHotKeyForEvent</c> (game_hotkeys.cpp:404-407).
    /// </summary>
    public static Keys GetHotKeyForEvent(HotKeyEvent eventID) => HotKeyEventInfo[(int)eventID].Key;

    /// <summary>
    /// <c>Game::setHotKeyForEvent</c> (game_hotkeys.cpp:409-412).
    /// </summary>
    public static void SetHotKeyForEvent(HotKeyEvent eventID, Keys key) => HotKeyEventInfo[(int)eventID] = HotKeyEventInfo[(int)eventID] with { Key = key };

    /// <summary>
    /// <c>Game::getHotKeyNameByEventId</c> (game_hotkeys.cpp:414-417): the uppercase SDL key
    /// name of the key bound to the event.
    /// </summary>
    public static string GetHotKeyNameByEventId(HotKeyEvent eventID) => KeysText.ToUpper(KeySym.GetName(HotKeyEventInfo[(int)eventID].Key));

    /// <summary>
    /// <c>Game::getHotKeyEventNameByEventId</c> (game_hotkeys.cpp:419-422): the msgid of the
    /// event name (with the <c>hotkey|</c> context, exactly like the reference).
    /// </summary>
    public static string GetHotKeyEventNameByEventId(HotKeyEvent eventID) => HotKeyEventInfo[(int)eventID].Name;

    /// <summary>
    /// <c>Game::getAllHotKeyEvents</c> (game_hotkeys.cpp:424-440): every event from index 1 up to
    /// the end of the table; the EDITOR events are skipped when Price of Loyalty is not supported.
    /// </summary>
    public static List<(HotKeyEvent Event, HotKeyCategory Category)> GetAllHotKeyEvents() => GetAllHotKeyEvents(Settings.Get());

    /// <summary>
    /// <c>Game::getAllHotKeyEvents</c> (game_hotkeys.cpp:424-440) evaluated for the given
    /// <paramref name="settings"/> (the reference reads <c>Settings::Get()</c>; the overload exists
    /// so callers and tests can pass an explicit option model).
    /// </summary>
    public static List<(HotKeyEvent Event, HotKeyCategory Category)> GetAllHotKeyEvents(Settings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        List<(HotKeyEvent, HotKeyCategory)> events = new(HotKeyEventInfo.Length - 1);

        bool disableEditor = !settings.IsPriceOfLoyaltySupported();

        for (int i = 1; i < HotKeyEventInfo.Length; ++i)
        {
            if (disableEditor && HotKeyEventInfo[i].Category == HotKeyCategory.EDITOR)
            {
                continue;
            }

            events.Add(((HotKeyEvent)i, HotKeyEventInfo[i].Category));
        }

        return events;
    }

    /// <summary>
    /// <c>Game::HotKeysLoad</c> (game_hotkeys.cpp:442-480): rebuilds the table, then overrides the
    /// keys from the <c>name = KEYNAME</c> lines of <paramref name="filename"/> (TinyConfig with
    /// separator '=' and comment '#'). Unknown names or key names are ignored. At the end the
    /// file is saved back to the default config directory (HotKeySave, game_hotkeys.cpp:479).
    /// </summary>
    public static void Load(string filename)
    {
        HotKeyEventInfo[] fresh = CreateTable();
        Array.Copy(fresh, HotKeyEventInfo, fresh.Length);

        TinyConfig? config = TinyConfig.TryLoad(filename, '=', '#');
        if (config is not null)
        {
            Dictionary<string, Keys> nameToKey = new(StringComparer.Ordinal);
            for (int i = (int)Keys.NONE; i < (int)Keys.LAST_KEY; ++i)
            {
                Keys key = (Keys)i;
                string keyName = KeySym.GetName(key);
                if (keyName.Length == 0)
                {
                    continue;
                }

                nameToKey.TryAdd(KeysText.ToUpper(keyName), key);
            }

            for (int eventId = (int)HotKeyEvent.NONE + 1; eventId < (int)HotKeyEvent.NO_EVENT; ++eventId)
            {
                // Load the original name without using translation (game_hotkeys.cpp:459-461):
                // Translation::getNonTranslated() strips the "hotkey|" context prefix (stripContext,
                // translations.cpp:646-649).
                string eventName = GameText.GetNonTranslated(HotKeyEventInfo[eventId].Name);
                string value = config.StrParams(eventName);
                if (value.Length == 0)
                {
                    continue;
                }

                value = KeysText.ToUpper(value);
                if (!nameToKey.TryGetValue(value, out Keys foundKey))
                {
                    continue;
                }

                HotKeyEventInfo[eventId] = HotKeyEventInfo[eventId] with { Key = foundKey };
            }
        }

        Save();
    }

    /// <summary>
    /// <c>Game::HotKeySave</c> (game_hotkeys.cpp:482-495): writes the table to
    /// <c>GetConfigDirectory("fheroes2")/fheroes2.key</c>.
    /// </summary>
    public static void Save()
    {
        string directory = SystemPaths.GetConfigDirectory("fheroes2");
        string filename = SystemPaths.ConcatPath(directory, HotkeyFileName);
        if (directory.Length != 0)
        {
            // StreamFile::open creates the directory (serialize.cpp); File.WriteAllText does not.
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filename, GetHotKeyFileContent());
    }

    /// <summary>
    /// <c>getHotKeyFileContent</c> (game_hotkeys.cpp:353-385): the text of the hotkey file,
    /// with the category comments and the untranslated <c>name = KEYNAME</c> lines. Lines end
    /// with <c>\n</c> like the <c>std::endl</c> output of the reference.
    /// </summary>
    public static string GetHotKeyFileContent()
    {
        StringBuilder os = new();
        os.Append("# fheroes2 hotkey file (saved by version ").Append(EngineVersion).Append(")\n");
        os.Append('\n');

        HotKeyCategory currentCategory = HotKeyEventInfo[(int)HotKeyEvent.NONE + 1].Category;
        os.Append("# ").Append(GameText.GetNonTranslated(GetHotKeyCategoryName(currentCategory))).Append(":\n");

        for (int eventId = (int)HotKeyEvent.NONE + 1; eventId < (int)HotKeyEvent.NO_EVENT; ++eventId)
        {
            if (currentCategory != HotKeyEventInfo[eventId].Category)
            {
                currentCategory = HotKeyEventInfo[eventId].Category;
                os.Append('\n');
                os.Append("# ").Append(GameText.GetNonTranslated(GetHotKeyCategoryName(currentCategory))).Append(":\n");
            }

            // Use the original name without translation to keep the configuration file consistent for all languages.
            string eventName = GameText.GetNonTranslated(HotKeyEventInfo[eventId].Name);
            os.Append(eventName).Append(" = ").Append(KeysText.ToUpper(KeySym.GetName(HotKeyEventInfo[eventId].Key))).Append('\n');
        }

        return os.ToString();
    }

    /// <summary>
    /// <c>Game::getHotKeyCategoryName</c> (game_hotkeys.cpp:571-599): the untranslated msgid of
    /// the category name; the caller translates it.
    /// </summary>
    public static string GetHotKeyCategoryName(HotKeyCategory category) => category switch
    {
        HotKeyCategory.DEFAULT => "Default Actions",
        HotKeyCategory.GLOBAL => "Global Actions",
        HotKeyCategory.MAIN_MENU => "Main Menu",
        HotKeyCategory.CAMPAIGN => "Campaign",
        HotKeyCategory.WORLD_MAP => "World Map",
        HotKeyCategory.BATTLE => "Battle Screen",
        HotKeyCategory.TOWN => "Town Screen",
        HotKeyCategory.ARMY => "Army Actions",
        HotKeyCategory.EDITOR => "Editor",
        _ => string.Empty,
    };
}

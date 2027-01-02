namespace FHeroes2.Assets.Icn;

/// <summary>
/// File names of the ICN entries used by the main menu, the substring of the reference
/// <c>ICN::icnMap</c> (fheroes2 <c>src/fheroes2/agg/icn.cpp:36-222</c>, accessor
/// <c>ICN::getIcnFileName</c> at icn.cpp:224-227).
/// </summary>
/// <remarks>
/// The full table has 1000+ entries; only the names the port has reached are listed here, in
/// the order they were ported. Each constant is the exact archived file name (uppercase, with
/// the <c>.ICN</c> extension) so <see cref="IcnAssets.GetImage"/> can look it up directly.
/// </remarks>
public static class IcnFiles
{
    /// <summary><c>ICN::BTNSHNGL</c> (icn.h:84, icn.cpp:57) — the five main-menu signs and the editor sign.</summary>
    public const string BtnShngl = "BTNSHNGL.ICN";

    /// <summary><c>ICN::HEROES</c> (icn.h:313, icn.cpp:102) — the main menu background, 640×480.</summary>
    public const string Heroes = "HEROES.ICN";

    /// <summary><c>ICN::SHNGANIM</c> (icn.h:622, icn.cpp:164) — the lantern animation and the settings door.</summary>
    public const string ShngAnim = "SHNGANIM.ICN";

    /// <summary><c>ICN::STONEBAK</c> — the stone window background used for the screen borders.</summary>
    public const string StoneBak = "STONEBAK.ICN";

    /// <summary>
    /// <c>ICN::STONEBAK_EVIL</c> (game_assets.cpp:4619-4627): not an archive entry but generated
    /// from <c>STONEBAK</c> with the <c>GOOD_TO_EVIL_INTERFACE</c> palette by <see cref="IcnAssets"/>.
    /// </summary>
    public const string StoneBakEvil = "STONEBAK_EVIL";

    /// <summary>Generated empty button templates (game_assets.cpp:4881-5010), see <see cref="IcnAssets"/>.</summary>
    public const string EmptyGoodButton = "EMPTY_GOOD_BUTTON";
    public const string EmptyEvilButton = "EMPTY_EVIL_BUTTON";
    public const string EmptyPolButton = "EMPTY_POL_BUTTON";
    public const string EmptyGuildwellButton = "EMPTY_GUILDWELL_BUTTON";

    /// <summary><c>ICN::EMPTY_VERTICAL_GOOD_BUTTON</c> (icn.h:1009), used by the vertical campaign
    /// buttons; defined as a name so the button helper table can name it.</summary>
    public const string EmptyVerticalGoodButton = "EMPTY_VERTICAL_GOOD_BUTTON";

    /// <summary><c>ICN::EMPTY_MAP_SELECT_BUTTON</c> (icn.h:1010), the map-select empty button.</summary>
    public const string EmptyMapSelectButton = "EMPTY_MAP_SELECT_BUTTON";

    /// <summary><c>ICN::FONT</c> — the normal bitmap font.</summary>
    public const string Font = "FONT.ICN";

    /// <summary><c>ICN::SMALFONT</c> — the small bitmap font.</summary>
    public const string SmaLfont = "SMALFONT.ICN";

    /// <summary><c>ICN::YELLOW_FONT</c> (game_assets.cpp:2560) — <c>FONT</c> recoloured with the yellow table.</summary>
    public const string YellowFont = "YELLOW_FONT";

    /// <summary><c>ICN::YELLOW_SMALLFONT</c> (game_assets.cpp:2564) — <c>SMALFONT</c> recoloured yellow.</summary>
    public const string YellowSmallFont = "YELLOW_SMALLFONT";

    /// <summary><c>ICN::GRAY_FONT</c> (game_assets.cpp:2566) — <c>FONT</c> recoloured with the gray table.</summary>
    public const string GrayFont = "GRAY_FONT";

    /// <summary><c>ICN::GRAY_SMALL_FONT</c> (game_assets.cpp:2569) — <c>SMALFONT</c> recoloured gray.</summary>
    public const string GraySmallFont = "GRAY_SMALLFONT";

    /// <summary><c>ICN::GOLDEN_GRADIENT_FONT</c> (game_assets.cpp:2572) — gradient face of <c>FONT</c>.</summary>
    public const string GoldenGradientFont = "GOLDEN_GRADIENT_FONT";

    /// <summary><c>ICN::SILVER_GRADIENT_FONT</c> (game_assets.cpp:2578) — gradient face of <c>FONT</c>.</summary>
    public const string SilverGradientFont = "SILVER_GRADIENT_FONT";

    /// <summary><c>ICN::WHITE_LARGE_FONT</c> (game_assets.cpp:3054) — <c>FONT</c> scaled by 2.</summary>
    public const string WhiteLargeFont = "WHITE_LARGE_FONT";

    /// <summary><c>ICN::GOLDEN_GRADIENT_LARGE_FONT</c> (game_assets.cpp:2575).</summary>
    public const string GoldenGradientLargeFont = "GOLDEN_GRADIENT_LARGE_FONT";

    /// <summary><c>ICN::SILVER_GRADIENT_LARGE_FONT</c> (game_assets.cpp:2581).</summary>
    public const string SilverGradientLargeFont = "SILVER_GRADIENT_LARGE_FONT";

    /// <summary><c>ICN::EDITOR</c> — the editor main-menu background.</summary>
    public const string Editor = "EDITOR.ICN";

    /// <summary><c>ICN::SURDRBKG</c> (icn.h:649, icn.cpp:170) — the good window horizontal border.</summary>
    public const string Surdrbkg = "SURDRBKG.ICN";

    /// <summary><c>ICN::SURDRBKE</c> (icn.h:650) — the evil window horizontal border.</summary>
    public const string Surdrbke = "SURDRBKE.ICN";

    /// <summary><c>ICN::WINLOSE</c> (icn.h:216) — the good window vertical border and corners.</summary>
    public const string Winlose = "WINLOSE.ICN";

    /// <summary><c>ICN::WINLOSEE</c> (icn.h:216) — the evil window vertical border and corners.</summary>
    public const string Winlosee = "WINLOSEE.ICN";

    /// <summary><c>ICN::BUYBUILD</c> / <c>ICN::BUYBUILE</c> (icn.cpp:57) — the FrameBox artwork.</summary>
    public const string BuyBuild = "BUYBUILD.ICN";
    public const string BuyBuildEvil = "BUYBUILE.ICN";

    /// <summary><c>ICN::ADVBORD</c> / <c>ICN::ADVBORDE</c> (icn.cpp:47) — the scrollbar background.</summary>
    public const string AdvBord = "ADVBORD.ICN";
    public const string AdvBorde = "ADVBORDE.ICN";

    /// <summary><c>ICN::REDBACK</c> (icn.cpp:160) — the dialog gem corner art.</summary>
    public const string RedBack = "REDBACK.ICN";

    /// <summary><c>ICN::EVIL_DIALOG_PLAIN_CORNERS</c> (icn.h) — the evil dialog corner pieces.</summary>
    public const string EvilDialogPlainCorners = "EVIL_DIALOG_PLAIN_CORNERS.ICN";

    /// <summary><c>ICN::CPANEL</c> / <c>ICN::CPANELE</c> (icn.cpp:82) — the small CANCEL buttons.</summary>
    public const string CPanel = "CPANEL.ICN";
    public const string CPanelEvil = "CPANELE.ICN";

    /// <summary><c>ICN::SPANBTN</c> / <c>ICN::SPANBTNE</c> (icn.cpp:166) — the small OKAY buttons.</summary>
    public const string SpBtn = "SPANBTN.ICN";
    public const string SpBtnEvil = "SPANBTNE.ICN";

    /// <summary><c>ICN::SYSTEM</c> / <c>ICN::SYSTEME</c> — the uniform OKAY/CANCEL and YES/NO buttons.</summary>
    public const string System = "SYSTEM.ICN";
    public const string SystemEvil = "SYSTEME.ICN";

    /// <summary><c>ICN::X_CMPBTN</c> — the PoL empty button source.</summary>
    public const string XCmpBtn = "X_CMPBTN.ICN";

    /// <summary><c>ICN::BUTTON_SMALL_YES_GOOD/EVIL</c> / <c>BUTTON_SMALL_NO_GOOD/EVIL</c>
    /// (game_assets.cpp:1143-1181) — generated text buttons of the YES/NO dialog.</summary>
    public const string ButtonSmallYesGood = "BUTTON_SMALL_YES_GOOD";
    public const string ButtonSmallYesEvil = "BUTTON_SMALL_YES_EVIL";
    public const string ButtonSmallNoGood = "BUTTON_SMALL_NO_GOOD";
    public const string ButtonSmallNoEvil = "BUTTON_SMALL_NO_EVIL";

    /// <summary><c>ICN::BUTTON_SMALL_OKAY_GOOD/EVIL</c> / <c>BUTTON_SMALL_CANCEL_GOOD/EVIL</c>
    /// (game_assets.cpp:1022-1062) — generated text buttons of the OK/CANCEL dialog.</summary>
    public const string ButtonSmallOkayGood = "BUTTON_SMALL_OKAY_GOOD";
    public const string ButtonSmallOkayEvil = "BUTTON_SMALL_OKAY_EVIL";
    public const string ButtonSmallCancelGood = "BUTTON_SMALL_CANCEL_GOOD";
    public const string ButtonSmallCancelEvil = "BUTTON_SMALL_CANCEL_EVIL";

    /// <summary><c>ICN::UNIFORM_GOOD_OKAY_BUTTON/EVIL</c> / <c>UNIFORM_GOOD_CANCEL_BUTTON/EVIL</c>
    /// (game_assets.cpp:1314-1347) — generated text buttons on the uniform dialog background.</summary>
    public const string UniformGoodOkayButton = "UNIFORM_GOOD_OKAY_BUTTON";
    public const string UniformEvilOkayButton = "UNIFORM_EVIL_OKAY_BUTTON";
    public const string UniformGoodCancelButton = "UNIFORM_GOOD_CANCEL_BUTTON";
    public const string UniformEvilCancelButton = "UNIFORM_EVIL_CANCEL_BUTTON";

    /// <summary><c>ICN::UNIFORMBAK_GOOD/EVIL</c> (game_assets.cpp:4659-4671) — the uniform button background.</summary>
    public const string UniformBakGood = "UNIFORMBAK_GOOD";
    public const string UniformBakEvil = "UNIFORMBAK_EVIL";

    /// <summary><c>ICN::X_TRACK1</c> — presence marks the expansion (Price of Loyalty) resources.</summary>
    public const string XTrack1 = "X_TRACK1.ICN";

    /// <summary><c>ICN::WELLXTRA</c> — the guildwell empty button source.</summary>
    public const string WellXtra = "WELLXTRA.ICN";

    /// <summary><c>ICN::SPANEL</c> (icn.cpp:166) - the settings panel icons (audio, interface type, cursor, language, text support).</summary>
    public const string Spanel = "SPANEL.ICN";

    /// <summary><c>ICN::CSPANEL</c> (icn.cpp:83) - the colour variant of the settings panel icons.</summary>
    public const string CSpanel = "CSPANEL.ICN";

    /// <summary><c>ICN::ESPANBKG</c> (icn.cpp:93) - the source of <c>EMPTY_OPTION_ICON_BACKGROUND</c> (game_assets.cpp:5202-5212).</summary>
    public const string ESpanBkg = "ESPANBKG.ICN";

    /// <summary>
    /// <c>ICN::EMPTY_OPTION_ICON_BACKGROUND</c> / <c>ICN::GAME_OPTION_ICON</c> (game_assets.cpp:5202-5266):
    /// generated from <c>ESPANBKG</c> frame 0 and the H2D icons, see <see cref="IcnAssets"/>.
    /// </summary>
    public const string EmptyOptionIconBackground = "EMPTY_OPTION_ICON_BACKGROUND";
    public const string GameOptionIcon = "GAME_OPTION_ICON";

    /// <summary><c>ICN::SCROLL</c> / <c>ICN::SCROLLE</c> (icn.cpp:163) - the list scrollbar.</summary>
    public const string Scroll = "SCROLL.ICN";
    public const string ScrollEvil = "SCROLLE.ICN";

    /// <summary><c>ICN::MONS32</c> (icn.cpp:129) - the creature sprites on the adventure map.</summary>
    public const string MonS32 = "MONS32.ICN";

    /// <summary><c>ICN::CLOP32</c> (icn.cpp:65): partial fog tile overlays.</summary>
    public const string Clop32 = "CLOP32.ICN";

    /// <summary><c>ICN::OBJNHAUN</c> (icn.cpp:135): the Haunted House ghost animation, also used for the flying ghosts on the map.</summary>
    public const string ObjnHaun = "OBJNHAUN.ICN";

    /// <summary><c>ICN::FLAG32</c> (icn.cpp:96): the hero flags / lighthouse flags.</summary>
    public const string Flag32 = "FLAG32.ICN";

    /// <summary><c>ICN::SHADOW32</c> (icn.cpp:164): the hero shadows.</summary>
    public const string Shadow32 = "SHADOW32.ICN";

    /// <summary><c>ICN::BOATSHAD</c> (icn.cpp:52): boat shadows.</summary>
    public const string BoatShad = "BOATSHAD.ICN";

    /// <summary><c>ICN::BOAT32</c> (icn.cpp:52): the boat sprites.</summary>
    public const string Boat32 = "BOAT32.ICN";

    /// <summary><c>ICN::MINIHERO</c> (icn.cpp:113): the hero markers used by the map editor.</summary>
    public const string MiniHero = "MINIHERO.ICN";

    /// <summary><c>ICN::FROTH</c> (icn.cpp:99): the water froth of moving boats.</summary>
    public const string Froth = "FROTH.ICN";

    /// <summary><c>ICN::KNGT32</c> (icn.cpp:107) and the other race hero sprites on the adventure map.</summary>
    public const string Kngt32 = "KNGT32.ICN";
    public const string Barb32 = "BARB32.ICN";
    public const string Sorc32 = "SORC32.ICN";
    public const string Wrlk32 = "WRLK32.ICN";
    public const string Wzrd32 = "WZRD32.ICN";
    public const string Necr32 = "NECR32.ICN";

    /// <summary>The six player colour hero flags and boat flags (icn.cpp:50-220).</summary>
    public const string BFlag32 = "B-FLAG32.ICN";
    public const string GFlag32 = "G-FLAG32.ICN";
    public const string RFlag32 = "R-FLAG32.ICN";
    public const string YFlag32 = "Y-FLAG32.ICN";
    public const string OFlag32 = "O-FLAG32.ICN";
    public const string PFlag32 = "P-FLAG32.ICN";
    public const string BBflg32 = "B-BFLG32.ICN";
    public const string GBflg32 = "G-BFLG32.ICN";
    public const string RBflg32 = "R-BFLG32.ICN";
    public const string YBflg32 = "Y-BFLG32.ICN";
    public const string OBflg32 = "O-BFLG32.ICN";
    public const string PBflg32 = "P-BFLG32.ICN";

    /// <summary><c>ICN::MINIMON</c> (icn.cpp:114): the small monster sprites used on the adventure map.</summary>
    public const string MiniMon = "MINIMON.ICN";

    /// <summary>
    /// <c>ICN::MINI_MONSTER_IMAGE</c> / <c>ICN::MINI_MONSTER_SHADOW</c> (icn.h:997-998):
    /// generated from <c>MINIMON</c> by processICN (game_assets.cpp:4779-4852).
    /// </summary>
    public const string MiniMonsterImage = "MINI_MONSTER_IMAGE";
    public const string MiniMonsterShadow = "MINI_MONSTER_SHADOW";

    /// <summary><c>ICN::REQSBKG</c> (icn.h:604, icn.cpp:161) - the scenario selection dialog panel (frame 0) and its shadow (frame 1).</summary>
    public const string ReqSbkg = "REQSBKG.ICN";

    /// <summary><c>ICN::UNKNOWN</c> (icn.h:34, icn.cpp:47): the absent icon entry (<c>"UNKNOWN"</c>, no <c>.ICN</c> suffix in the reference table).</summary>
    public const string Unknown = "UNKNOWN";

    /// <summary><c>ICN::REQUESTS</c> (icn.h:606, icn.cpp:161) - the scenario list icons: scroll buttons 5..8, map size 9..18, player count 19..25, map size 26..29, victory 30..35, loss 36..39.</summary>
    public const string Requests = "REQUESTS.ICN";

    /// <summary><c>ICN::ESCROLL</c> (icn.h:263, icn.cpp:92) - the scenario list scrollbar (frame 3 slider, frame 4 up button fixed by processICN).</summary>
    public const string EScroll = "ESCROLL.ICN";

    /// <summary><c>ICN::ARTFX</c> (icn.h:49, icn.cpp:50) - the adventure map object sprites; frames 6 / 90 / 101 feed <c>MAP_TYPE_ICON</c>.</summary>
    public const string ArtFx = "ARTFX.ICN";

    /// <summary><c>ICN::ARTIFACT</c> (icn.h:50) - the large artifact icons; frame 83 feeds <c>ARTFX</c> frame 82 (game_assets.cpp:4327-4333).</summary>
    public const string Artifact = "ARTIFACT.ICN";

    /// <summary>
    /// <c>ICN::MAP_TYPE_ICON</c> (icn.h:960): generated by processICN (game_assets.cpp:3799-3824) from
    /// <c>ARTFX</c> frames 6 / 90 / 101 resized into 17x17 single-layer icons.
    /// </summary>
    public const string MapTypeIcon = "MAP_TYPE_ICON";

    /// <summary>
    /// <c>ICN::BUTTON_MAPSIZE_SMALL/MEDIUM/LARGE/XLARGE/ALL</c> (icn.h:1074-1078): generated by
    /// generateDefaultImages (game_assets.cpp:774-843); the original resources use <c>REQUESTS</c>
    /// frames 9..18, otherwise the S / M / L / X-L / ALL text buttons.
    /// </summary>
    public const string ButtonMapSizeSmall = "BUTTON_MAPSIZE_SMALL";
    public const string ButtonMapSizeMedium = "BUTTON_MAPSIZE_MEDIUM";
    public const string ButtonMapSizeLarge = "BUTTON_MAPSIZE_LARGE";
    public const string ButtonMapSizeXLarge = "BUTTON_MAPSIZE_XLARGE";
    public const string ButtonMapSizeAll = "BUTTON_MAPSIZE_ALL";

    /// <summary><c>ICN::BTNNEWGM</c> (icn.h:83, icn.cpp:56) - the New Game menu button pairs (STANDARD GAME, CAMPAIGN GAME, MULTI-PLAYER GAME).</summary>
    public const string BtnNewGm = "BTNNEWGM.ICN";

    /// <summary><c>ICN::BTNMP</c> (icn.h:80, icn.cpp:56) - the hot seat button pair.</summary>
    public const string BtnMp = "BTNMP.ICN";

    /// <summary><c>ICN::BTNHOTST</c> (icn.h:77, icn.cpp:55) - the 2..6 players button pairs.</summary>
    public const string BtnHotSt = "BTNHOTST.ICN";

    /// <summary><c>ICN::X_LOADCM</c> (icn.h:889, icn.cpp:218) - the PoL campaign selection buttons.</summary>
    public const string XLoadCm = "X_LOADCM.ICN";

    /// <summary><c>ICN::NGHSBKG</c> (icn.cpp:132) - the New Game scenario-info background (difficulty icons source).</summary>

    /// <summary><c>ICN::X_IVY</c> (icn.cpp:217, icn.h) - the Price of Loyalty campaign selection artwork.</summary>
    public const string XIvy = "X_IVY.ICN";

    /// <summary><c>ICN::CAMPBKGG</c> (icn.h:89, icn.cpp:58) - the Roland campaign background.</summary>
    public const string CampBkgGood = "CAMPBKGG.ICN";

    /// <summary><c>ICN::CAMPXTRE</c> (icn.h:90, icn.cpp:58) - the Archibald campaign track icons and button source.</summary>
    public const string CampXtRe = "CAMPXTRE.ICN";

    /// <summary><c>ICN::CAMPXTRG</c> (icn.h:91, icn.cpp:58) - the Roland campaign track icons and button source.</summary>
    public const string CampXtRg = "CAMPXTRG.ICN";

    /// <summary><c>ICN::X_CMPBKG</c> (icn.h:890, icn.cpp:218) - the Price of Loyalty campaign background.</summary>
    public const string XCmpBkg = "X_CMPBKG.ICN";

    /// <summary><c>ICN::X_CMPEXT</c> (icn.h:892, icn.cpp:218) - the PoL campaign track icons (frames 0..14) and name headers (frames 15..18).</summary>
    public const string XCmpExt = "X_CMPEXT.ICN";

    /// <summary><c>ICN::CTRACK00..06</c> (icn.h:231-237, icn.cpp:86-87) - the Succession Wars campaign tracks.</summary>
    public const string CTrack00 = "CTRACK00.ICN";
    public const string CTrack01 = "CTRACK01.ICN";
    public const string CTrack02 = "CTRACK02.ICN";
    public const string CTrack03 = "CTRACK03.ICN";
    public const string CTrack04 = "CTRACK04.ICN";
    public const string CTrack05 = "CTRACK05.ICN";
    public const string CTrack06 = "CTRACK06.ICN";

    /// <summary><c>ICN::X_TRACK2/3/4</c> (icn.h:894-896, icn.cpp:219) - the PoL campaign tracks.</summary>
    public const string XTrack2 = "X_TRACK2.ICN";
    public const string XTrack3 = "X_TRACK3.ICN";
    public const string XTrack4 = "X_TRACK4.ICN";

    /// <summary><c>ICN::GOOD_CAMPAIGN_BUTTONS</c> / <c>EVIL_CAMPAIGN_BUTTONS</c> / <c>POL_CAMPAIGN_BUTTONS</c>
    /// (icn.h:993-995, game_assets.cpp:1772-1827) - generated campaign dialog buttons (5 pairs:
    /// VIEW INTRO, RESTART, OKAY, CANCEL, DIFFICULTY).</summary>
    public const string GoodCampaignButtons = "GOOD_CAMPAIGN_BUTTONS";
    public const string EvilCampaignButtons = "EVIL_CAMPAIGN_BUTTONS";
    public const string PolCampaignButtons = "POL_CAMPAIGN_BUTTONS";

    /// <summary><c>ICN::SWAPWIN</c> (icn.h:655, icn.cpp:171) - the hero meeting dialog background (Battle-Only source).</summary>
    public const string SwapWin = "SWAPWIN.ICN";

    /// <summary><c>ICN::CELLWIN</c> (icn.h:124, icn.cpp:65) - the hero meeting checkbox (Battle-Only defending hero type).</summary>
    public const string CellWin = "CELLWIN.ICN";

    /// <summary><c>ICN::CELLWIN_EVIL</c> (icn.h:991, game_assets.cpp:3310-3325) - CELLWIN recoloured to the evil interface.</summary>
    public const string CellWinEvil = "CELLWIN_EVIL";

    /// <summary><c>ICN::BUTTON_RESET_GOOD/EVIL</c> (icn.h:1062-1063, game_assets.cpp:1886-1896) - Battle-Only RESET buttons.</summary>
    public const string ButtonResetGood = "BUTTON_RESET_GOOD";
    public const string ButtonResetEvil = "BUTTON_RESET_EVIL";

    /// <summary><c>ICN::BUTTON_START_GOOD/EVIL</c> (icn.h:1064-1065, game_assets.cpp:1898-1908) - Battle-Only START buttons.</summary>
    public const string ButtonStartGood = "BUTTON_START_GOOD";
    public const string ButtonStartEvil = "BUTTON_START_EVIL";

    /// <summary><c>ICN::BUTTON_SMALL_EXIT_GOOD/EVIL</c> (icn.h:1044-1045, game_assets.cpp:1181-1231) - Battle-Only EXIT buttons.</summary>
    public const string ButtonSmallExitGood = "BUTTON_SMALL_EXIT_GOOD";
    public const string ButtonSmallExitEvil = "BUTTON_SMALL_EXIT_EVIL";

    /// <summary><c>ICN::STONEBAK_SMALL_POL</c> (game_assets.cpp:4629-4635): 244x28 crop of
    /// <c>X_CMPBKG</c> frame 0 at (width-272, height-52), the PoL campaign button background.</summary>
    public const string StoneBakSmallPol = "STONEBAK_SMALL_POL";

    /// <summary><c>ICN::VIEWARMY</c> / <c>ICN::VIEWARME</c> (icn.cpp:212): button sources for the
    /// original-resource small exit / dismiss / upgrade buttons (game_assets.cpp:1188-1215).</summary>
    public const string ViewArmy = "VIEWARMY.ICN";
    public const string ViewArmE = "VIEWARME.ICN";

    /// <summary><c>ICN::CAMPBKGE</c> (icn.cpp:57) - the evil campaign background, source of the evil metallic textbox.</summary>
    public const string CampBkgEvil = "CAMPBKGE.ICN";
    public const string NghsBkg = "NGHSBKG.ICN";

    /// <summary><c>ICN::NGEXTRA</c> (icn.cpp:132) - the scenario info player type / class / handicap icons.</summary>
    public const string NgExtra = "NGEXTRA.ICN";

    /// <summary><c>ICN::BUTTONS_NEW_GAME_MENU_GOOD/EVIL</c> (icn.h:1014-1015): generated New Game menu buttons (game_assets.cpp:1658-1725 / 1488-1556).</summary>
    public const string ButtonsNewGameMenuGood = "BUTTONS_NEW_GAME_MENU_GOOD";
    public const string ButtonsNewGameMenuEvil = "BUTTONS_NEW_GAME_MENU_EVIL";

    /// <summary><c>ICN::BUTTON_MAP_SELECT_GOOD/EVIL</c> (icn.h:1092-1093): the SELECT map button on the scenario info box.</summary>
    public const string ButtonMapSelectGood = "BUTTON_MAP_SELECT_GOOD";
    public const string ButtonMapSelectEvil = "BUTTON_MAP_SELECT_EVIL";

    /// <summary><c>ICN::DIFFICULTY_ICON_EASY..IMPOSSIBLE</c> (icn.h:1125-1129): generated from NGHSBKG (game_assets.cpp:3993-4041).</summary>
    public const string DifficultyIconEasy = "DIFFICULTY_ICON_EASY";
    public const string DifficultyIconNormal = "DIFFICULTY_ICON_NORMAL";
    public const string DifficultyIconHard = "DIFFICULTY_ICON_HARD";
    public const string DifficultyIconExpert = "DIFFICULTY_ICON_EXPERT";
    public const string DifficultyIconImpossible = "DIFFICULTY_ICON_IMPOSSIBLE";

    /// <summary><c>ICN::METALLIC_BORDERED_TEXTBOX_GOOD/EVIL</c> (icn.h:1131-1132): the scenario title box (game_assets.cpp:4043-4095).</summary>
    public const string MetallicBorderedTextboxGood = "METALLIC_BORDERED_TEXTBOX_GOOD";
    public const string MetallicBorderedTextboxEvil = "METALLIC_BORDERED_TEXTBOX_EVIL";
}

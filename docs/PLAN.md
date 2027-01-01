# 移植计划（PLAN）

> 参考实现：**fheroes2 1.1.19**（`ref/fheroes2-1.1.19/`，`version.txt` = 1.1.19）
> 参考可执行为参照物：`ref/fh2/`（Windows 版 `fheroes2.exe` + `Data/Heroes2.agg` + `Data/Heroes2x.agg` + `Maps/` 174 张地图）
> 目标：C# / .NET 10 / SDL2（复用 ref/fh2 的 SDL2 原生 DLL 与绑定），逻辑分辨率 640×480
> 原则：**1:1 移植**——行为、数据格式、界面布局、随机数、文本与参考实现逐条对齐；对拍优先于"现代化"。

## 参考实现规模（研究结论）

| 区域 | 文件数 | 行数 | 说明 |
| --- | --- | --- | --- |
| `src/engine/` | 55 | 19,904 | 引擎层：AGG/H2D 归档、图像与调色板、屏幕、输入、音频、序列化、SMK、随机、翻译 |
| `src/fheroes2/` | 417 | 197,365 | 游戏层：gui 28,104 / maps 24,605 / battle 21,983 / game 20,348 / editor 15,455 / heroes 14,664 / dialog 14,160 / ai 11,915 / castle 9,546 / world 6,445 / kingdom 5,571 / resource 4,425 / agg 4,094 / army 3,700 / system 2,875 / monster 2,671 / campaign 2,548 / spell 2,382 / audio 1,081 / image 436 / h2d 357 |
| 合计 | 481 | 218,947 | 不含 `thirdparty/libsmacker` 与 `tools/` |

`src/fheroes2/` 里超过 2000 行的大文件（移植时按文件拆任务，单文件即一个原子任务）：

| 文件 | 行数 | 模块 |
| --- | --- | --- |
| `battle/battle_interface.cpp` | 7,565 | 战斗界面（战场绘制、部队面板、命令） |
| `gui/ui_font.cpp` | 7,263 | 字体：位图字形表 + 真体渲染 |
| `maps/map_object_info.cpp` | 6,349 | 对象目录：icn+帧号 → 对象身份/属性 |
| `game/game_assets.cpp` | 6,027 | 资源缓存：ICN/字体/音效懒加载单例 |
| `heroes/heroes_action.cpp` | 4,585 | 地图对象交互（拾取/事件/守卫） |
| `editor/editor_interface.cpp` | 3,697 | 编辑器主界面 |
| `engine/image.cpp` | 3,373 | 图像：Blit 变换层、渐变阴影、抖动过渡 |
| `ai/ai_planner_hero.cpp` | 3,315 | AI 英雄任务规划 |
| `heroes/heroes.cpp` | 2,683 | 英雄本体（属性/技能/移动力） |
| `castle/castle.cpp` | 2,570 | 城堡本体（建造/招募/守卫） |
| `editor/editor_map_specs_window.cpp` | 2,518 | 地图规格窗口 |
| `ai/ai_hero_action.cpp` | 2,510 | AI 地图动作 |
| `maps/maps_tiles_helper.cpp` | 2,450 | tile 辅助（对象增删/UID/序号） |
| `dialog/dialog_selectitems.cpp` | 2,224 | 物品选择对话框 |
| `battle/battle_troop.cpp` | 1,717 | 战斗部队（攻击/伤害/反击） |
| `engine/screen.cpp` | 1,654 | 显示、逻辑分辨率自适应、截屏 |
| `engine/localevent.cpp` | 1,889 | 输入事件（键鼠/手柄/文本输入） |
| `world/world_loadmap.cpp` | 1,825 | 地图载入（tile/addon/信息块 → World） |
| `maps/map_format_helper.cpp` | 2,107 | fh2m 地图格式（fheroes2 自有格式） |
| `army/army.cpp` | 2,040 | 部队（7 槽位） |
| `battle/battle_action.cpp` | 1,658 | 战斗动作（移动/攻击/法术/反击） |
| `castle/castle_building_info.cpp` | 1,639 | 建筑表与建造条件 |
| `editor/editor_interface_panel.cpp` | 1,604 | 编辑器面板 |
| `resource/artifact.cpp` | 1,512 | 宝物（28 件 + Ultimate 书） |
| `battle/battle_arena.cpp` | 1,500 | 战场（15×11 格、回合顺序） |
| `gui/ui_text.cpp` | 1,494 | 文本排版与多行折行 |
| `gui/ui_keyboard.cpp` | 1,366 | 虚拟键盘 |
| `engine/image_color_conversion.cpp` | 1,369 | 图像颜色转换 |
| `world/world_pathfinding.cpp` | 1,434 | 寻路（A*、移动力消耗） |
| `maps/maps_tiles_render.cpp` | 1,327 | tile 渲染（地形/对象/动画） |
| `system/settings.cpp` | 1,300 | 设置（settings.ini） |
| `gui/interface_gamearea.cpp` | 1,285 | 游戏区域（滚动/光标） |
| `resource/artifact_info.cpp` | 1,267 | 宝物信息表 |

## 总体原则

1. **外部资源格式逐字节一致**：AGG / ICN / TIL / MP2 / H2D / SMK / `.mo` / `KB.PAL` / 82M / XMI 的解析必须与 C++ 完全一致，包括名称哈希、条目顺序、裁剪/透明规则、字节序。
2. **行为与界面 1:1**：对话框布局、按钮位置、文本文案、热键、动画时序、随机数调用顺序都对齐参考实现，便于逐帧对拍。
3. **不提交任何原版资源**：仓库只含代码与可再分发字体；`ref/` 在 `.gitignore` 中，测试从本地数据目录读取游戏数据。
4. **每个任务都能运行、能验证**：可执行 + 测试 + 截图/日志证据，对拍工具链是验收门禁。
5. **分层不变**：`FHeroes2.Core`（无 SDL 依赖）→ `FHeroes2.Assets` → `FHeroes2.Rendering` → `FHeroes2.Game` / `FHeroes2.UI` → `FHeroes2.App`（组合根）。C++ 的 `engine/` 对应 `Core`+`Assets`+`Rendering`，`fheroes2/` 对应 `Game`+`UI`+`App`。

## 里程碑总览

| 里程碑 | 对照的 C++ 模块 | 验收标准 | bds |
| --- | --- | --- | --- |
| **M0** 基础设施与对拍工具链 | `git`/`Directory.*.props`/`tools/*` | 构建 0 警告、测试全绿、C++ 参考导出器可编译并对拍 1204 BMP | 3443e9.1 |
| **M1** 图像栈 | `engine/agg_file` `image` `image_tool` `pal` `screen` + `fheroes2/agg/icn` `til` | AGG/ICN/TIL/光标解码与 C++ 逐字节一致；摘要测试钉住 SHA-256 | 3443e9.2 |
| **M2** 主菜单与外壳 | `game/mainmenu` `game_delays` `gui/ui_font` `ui_button` `ui_dialog` `ui_window` `dialog/dialog_game_settings` `dialog_language_selection` `dialog_resolution` | 主菜单可运行、中英文切换、像素基线与参考一致 | 3443e9.3 |
| **M3** 新游戏与场景选择 | `game_newgame` `game_scenarioinfo` `dialog/dialog_selectscenario` `maps/maps_fileinfo` `engine/h2d_file` `maps/mp2` | 列出 174 张地图并进入；场景选择基线 | 3443e9.4 |
| **M4** 冒险地图渲染 | `world/world` `world_loadmap` `maps/maps_tiles*` `map_object_info` `world_pathfinding` `gui/interface_gamearea` `interface_radar` | 同视角截图逐像素一致（tile 级） | 3443e9.5 |
| **M5** 回合与英雄 | `heroes/heroes*` `heroes_action` `kingdom/*` `army/army` `gui/interface_cpanel` | 完整回合可走完；交互动作可对拍 | 3443e9.6 |
| **M6** 城镇 | `castle/*` `dialog_marketplace` `ui_castle` `ui_kingdom` | 建造/招募/交易/出城全流程 | 3443e9.7 |
| **M7** 战斗 | `battle/*` + `agg/m82` | 一场战斗完整到结算，画面与参考一致 | 3443e9.8 |
| **M8** AI | `ai/ai_planner*` `ai_hero_action` `ai_battle*` | AI 能自主完成一回合 | 3443e9.9 |
| **M9** 存档/设置/战役 | `game_io` `serialize` `system/settings` `campaign/*` `game_campaign` `highscores` | 存读档往返一致、战役可通、设置持久化 | 3443e9.10 |
| **M10** 音频/视频 | `engine/audio*` `smk_decoder` `agg/mus` `xmi` `82M` `game_video` | 开场动画与音乐可播放 | 3443e9.11 |
| **E1** 地图编辑器 | `editor/*` 全部 | 编辑器 1:1，读 MP2 另存 fh2m 并在游戏内打开 | 3443e9.12 |

依赖顺序：`M0 → M1 → M2 → M3 → M4 → M5 → M6 → M7 → M8 → M9 → M10`，`E1` 依赖 M4（复用地图渲染与对象目录），可与 M5–M8 并行推进到 M4 之后。每个里程碑内部的细分任务见 bds（`bds dep tree fheroes2sharp-3443e9`）。

## 详细计划

### M0 基础设施与对拍工具链

* 解决方案 `FHeroes2Sharp.slnx`：`FHeroes2.Core` / `FHeroes2.Assets` / `FHeroes2.Rendering` / `FHeroes2.Game` / `FHeroes2.UI` / `FHeroes2.App` + `tests/FHeroes2.*.Tests` + `tools/FHeroes2.AssetProbe`。
* `Directory.Build.props`：`net10.0`、`Nullable=enable`、`TreatWarningsAsErrors`、AOT/裁剪分析器（`IsAotCompatible`）；`Directory.Packages.props`：SDL2 绑定与 `ref/fh2` 里的同名原生 DLL（`SDL2.dll` / `SDL2_image.dll` / `SDL2_mixer.dll`）、`Sevencat.GlyphRaster`、`xunit`。与 C++ 参考实现共用同一套 SDL2，避免 SDL2/SDL3 两套依赖。
* 参考导出器：`tools/reference/fh2_reference.cpp` 链接 `ref/fheroes2-1.1.19/src/engine` 的 `agg_file.cpp` / `image.cpp` / `image_color_conversion.cpp` / `image_palette.cpp` / `image_tool.cpp` / `logging.cpp` / `serialize.cpp` / `system.cpp` / `tools.cpp` / `zzlib.cpp`，用本机 **VS2026（MSVC 14.52）** 编译；`tools/scripts/BuildReferenceTool.ps1` 自动探测 MSVC 与 Windows SDK（不调用 `vcvars64.bat`，避免 `reg.exe` 被限制），SDL2 开发头/库取自 `tools-output/sdl2-devel`（SDL2-devel 2.30.9 VC 包），zlib 源码取自 `tools-output/zlib`（1.3.1）一并编译；脚本也保留 `-MsysRoot` 的 MSYS2 g++ 分支。`CompareWithReference.ps1` 默认在 `ref/fh2/Data` 找 `Heroes2.agg`（`-All` 走 958 条目 / 15,025 BMP）。
* 像素基线与 `AssetProbe compare`（逐像素比对 + 差异图输出，退出码 3 = 有差异）。

### M1 图像栈

| C++ 源文件 | C# 目标 | 备注 |
| --- | --- | --- |
| `engine/agg_file.cpp/.h` | `Assets.Agg.AssetArchive` / `AggFileNameHash` | 打开即校验名称哈希（heroes2.agg 1434 条 + heroes2x.agg 52 条） |
| `fheroes2/agg/agg.cpp` | `Assets.AssetBundle` | 资料片优先、基础归档兜底 |
| `engine/image_tool.cpp`（`decodeICNSprite`） | `Assets.Icn.IcnSpriteDecoder` / `IcnSpriteFile` / `IcnHeader` | 0xC0 变换段、0xC1 单色游程 |
| `engine/til.cpp` | `Assets.Til.TilFile` | 未压缩图块网格 |
| `engine/image.cpp` | `Core.Imaging.Sprite` / `PixelBuffer` / `ScreenBuffer` / `ImageOps` | `Blit` 变换层语义（0 复制 / 1 跳过 / 余者查表）、`ApplyTransform`、`AddGradientShadow`、`CreateDitheringTransition` |
| `engine/image_palette.cpp` | `Core.Imaging.Palette` | 6 bit VGA → `<<2`，水/岩浆循环色复制 |
| `engine/pal.cpp` | `Core.Imaging.PaletteTable` / `PaletteTransformTable` / `PaletteId` | 13 张重着色表 + 16×256 变换表，SHA-256 固定 |
| `engine/image_tool.cpp`（`Save` / `decodeBMPFile`） | `Core.Imaging.BmpWriter` / `Assets.Cursor.MonoCursorFile` | 8 bit 索引 BMP |
| `fheroes2/gui/cursor.*` | `Core.Imaging.CursorTheme` / `CursorLayout` | 主题枚举、热点、图集选择 |
| `engine/screen.cpp` | `Rendering.IScreenPresenter` + `PresentationViewport` | 整数倍 + 黑边 |

### M2 主菜单与外壳

* `game/game_mainmenu.cpp` → `App.Scenes.MainMenuScene`：HEROES.ICN 背景、BTNSHNGL.ICN 招牌（1/5/9/13/17/20）、SHNGANIM 灯笼（第 0 帧灯体 + 1..39 帧 250 ms 动画）、设置门（第 18 帧下半、命中区 `63,202 108×160`）。
* `gui/ui_font.cpp`（7,263 行）→ `Assets.Fonts.BitmapFont` / `TrueTypeGlyphSource` / `CompositeGlyphSource` / `GlyphText`；位图字体来自 `FONT.ICN`/`SMALFONT.ICN`，CJK 补位用 `Sevencat.GlyphRaster`。
* `gui/ui_dialog.cpp` / `dialog_frameborder.cpp` / `dialog_box.cpp` → `UI.Dialogs.FrameBox` / `MessageBox`（BUYBUILD.ICN 左/右列拼框）、`StandardWindow`（SURDRBKG.ICN / WINLOSE.ICN / STONEBAK.ICN）。
* `gui/ui_button.cpp` → `UI.Widgets.Button` / `ButtonSprite` / `ButtonBase` / `ButtonGroup` / `ButtonArtwork` / `DialogButtonTemplate`（`resizeButton` / `addButtonShine` / `makeTransparentBackground` 逐像素移植）。
* `dialog/dialog_game_settings.cpp`、`dialog_language_selection.cpp`、`dialog_resolution.cpp`、`dialog_hotkeys.cpp`、`dialog_audio.cpp` → 设置对话框与子对话框。
* `engine/translations.cpp` + `files/lang/*.po` → `Assets.Localization.MoCatalog`（GNU MO）、`GameText`（msgid 回退英文）、`F2` 切中英文。

### M3 新游戏与场景选择

* `maps/maps_fileinfo.cpp`（823 行）：MP2 信息头 428 字节（地图名/尺寸/玩家颜色/难度/胜利条件/描述）。
* `engine/h2d_file.cpp`：H2D 资源包（`resurrection.h2d` 等）。
* `maps/mp2.cpp`：MP2 地图读取（tile 20 字节、add-on、城堡表 72 槽、可占领表 144 槽、事件/传闻/路牌/方尖碑）。
* `dialog/dialog_selectscenario.cpp`：场景选择对话框（地图列表 + 预览缩略图 + 信息区）。
* `game/game_scenarioinfo.cpp`：场景信息（大小/玩家/种族/难度/胜利条件）。
* `game/game_campaign.cpp` + `campaign/*`：战役入口（继承之战 4 战役 + Price of Loyalty）。

### M4 冒险地图渲染

* `world/world.cpp`（1,767 行）+ `world_loadmap.cpp`（1,825 行）：World 模型（地图、对象、英雄、城堡、事件、UID）。
* `maps/maps_tiles.cpp`（1,984 行）+ `maps_tiles_helper.cpp`（2,450 行）+ `maps_tiles_render.cpp`（1,327 行）：tile 全语义（地形/海岸/遮挡/迷雾/对象层）。
* `maps/map_object_info.cpp`（6,349 行）：对象目录（`icn + 帧号 → 对象身份`、数量语义、可访问性）。
* `world/world_pathfinding.cpp`（1,434 行）：寻路（A*、地形消耗、对角线 1.5 倍）。
* `gui/interface_gamearea.cpp`（1,285 行）+ `gui/interface_radar.cpp`：滚动、光标、小地图。
* `world/world_regions.cpp`：区域划分（AI 用）。

### M5 回合与英雄

* `heroes/heroes.cpp`（2,683 行）：英雄属性、移动力、技能、法术书、队伍。
* `heroes/heroes_action.cpp`（4,585 行）：地图对象交互（拾取资源、宝箱、矿井、守卫、事件、方尖碑、漩涡……）。
* `heroes/heroes_move.cpp` / `route.cpp`：移动动画与路径。
* `kingdom/*`（5,571 行）：资源、士气、幸运、增长速度、回合事件、谜题。
* `army/army.cpp`（2,040 行）：7 槽位部队、合并、拆分。
* `gui/interface_cpanel.cpp` / `gui/interface_status.cpp` / `player_info.cpp`：冒险地图控制面板。

### M6 城镇

* `castle/castle.cpp`（2,570 行）+ `castle_building.cpp` + `castle_building_info.cpp`（1,639 行）：建筑表、建造条件、产物、守卫。
* `castle_dialog.cpp` / `castle_mageguild.cpp` / `castle_tavern.cpp` / `castle_town.cpp` / `castle_well.cpp`：城镇界面。
* `dialog/dialog_marketplace.cpp`：市场交易。
* `gui/ui_castle.cpp` / `ui_kingdom.cpp`：城镇与王国界面。

### M7 战斗

* `battle/battle_arena.cpp`（1,500 行）：战场 15×11、回合顺序（速度）。
* `battle/battle_troop.cpp`（1,717 行）：部队（攻击/防御/伤害/反击/士气/幸运）。
* `battle/battle_action.cpp`（1,658 行）：移动、攻击、法术、撤退。
* `battle/battle_interface.cpp`（7,565 行）：战斗界面（战场绘制、部队面板、命令栏）。
* `battle/battle_board.cpp` / `battle_pathfinding.cpp` / `battle_tower.cpp` / `battle_catapult.cpp` / `battle_bridge.cpp` / `battle_grave.cpp`：攻城要素。
* `battle/battle_dialogs.cpp`：战斗对话框。
* `agg/m82.cpp`：82M 怪物动画解码。

### M8 AI

* `ai/ai_planner.cpp`（188 行）/ `ai_planner_hero.cpp`（3,315 行）/ `ai_planner_castle.cpp`（536 行）/ `ai_planner_kingdom.cpp`（987 行）：回合规划（`AI::Planner::Get().KingdomTurn`）。
* `ai/ai_hero_action.cpp`（2,510 行）：AI 地图动作。
* `ai/ai_battle.cpp`（2,152 行）/ `ai_battle_spell.cpp`（984 行）：战斗 AI。
* `ai/ai_common.cpp` / `ai_personality.cpp`：公共与个性。

### M9 存档/设置/战役

* `engine/serialize.cpp/.h`（687 + 758 行）：流式序列化（`CURRENT_FORMAT_VERSION = FORMAT_VERSION_1190_RELEASE`，兼容 `LAST_SUPPORTED_FORMAT_VERSION = FORMAT_VERSION_1005_RELEASE`）。
* `game/game_io.cpp` / `game_loadgame.cpp` / `game_static.cpp`：存读档。
* `system/settings.cpp`（1,300 行）：settings.ini 配置。
* `game/game_campaign.cpp`（1,731 行）+ `campaign/*`：战役。
* `game/game_intro.cpp` / `game_credits.cpp` / `highscores.cpp`：开场、制作人员、高分榜。

### M10 音频/视频

* `engine/audio.cpp`（1,126 行）/ `engine/audio_xmi2mid.cpp`（692 行）：XMI → MIDI、MIDI 播放。
* `fheroes2/agg/mus.cpp` / `xmi.cpp`：音乐表与 XMI 资源。
* `audio/audio_manager.cpp`：音乐/音效管理器。
* `engine/smk_decoder.cpp`（325 行）：Smacker 视频解码。
* `game/game_video.cpp`：视频播放（NWCLOGO.SMK / CYLOGO.SMK / H2XINTRO.SMK）。

### E1 地图编辑器

* `editor/editor_interface.cpp`（3,697 行）+ `editor_interface_panel.cpp`（1,604 行）：编辑器主界面与面板。
* `editor/editor_map_specs_window.cpp`（2,518 行）：地图规格窗口。
* `editor_mainmenu.cpp` / `editor_options.cpp` / `editor_save_map_window.cpp`：菜单、选项、保存。
* `editor_event_details_window.cpp` / `editor_daily_events_window.cpp` / `editor_daily_event_spec_window.cpp` / `editor_castle_details_window.cpp` / `editor_rumor_window.cpp` / `editor_spell_selection.cpp` / `editor_secondary_skill_selection.cpp` / `editor_sphinx_window.cpp`：对象属性窗口。
* `editor/history_manager.cpp`：撤销/重做。
* `maps/map_format_helper.cpp`（2,107 行）/ `maps/map_format_info.cpp`（877 行）：fheroes2 自有地图格式 `.fh2m` 读写。

## 依赖方向（单向，不允许反向引用）

```
FHeroes2.Core  ←  FHeroes2.Assets  ←  FHeroes2.Rendering  ←  FHeroes2.UI
                        ↑                    ↑                    ↑
                        └──── FHeroes2.Game ─┴────────────────────┘
FHeroes2.App  →  引用以上全部（组合根）
```

## 主要风险与对策

| 风险 | 对策 |
| --- | --- |
| 参考实现规模大（218,947 行 C++ / 481 文件） | 按里程碑 + 单文件拆成原子任务（每个任务 ≤ 1 个 C++ 源文件量级），bds 依赖树锁定顺序 |
| ICN 变换层/裁剪语义复杂 | M1 起用「C++ 参考导出器 ↔ C# 导出」逐字节对拍（`CompareWithReference.ps1`） |
| 字体：位图字体 vs 真体度量差异 | `IGlyphSource` 抽象：`BitmapFont` 走 `FONT.ICN`/`SMALFONT.ICN`，`TrueTypeGlyphSource` 只补 CJK，共享 `GlyphText` 布局 |
| 地图对象语义（`map_object_info.cpp` 6349 行） | 按 `icn + 帧号 → 对象身份` 表整体移植，用对象目录测试覆盖全部条目 |
| 存档与 C++ 不互通 | 目标改为与参考实现互读（`FORMAT_VERSION_1190_RELEASE`）；先做版本兼容层 |
| AI 行为难以逐像素对拍 | 以「不崩溃、不卡死、行为合理」验收，并保留随机种子对照 |
| 音频/视频后端差异 | SMK 与 XMI→MIDI 作为独立可测试组件，先做数据层再接 `ref/fh2` 的 SDL2_mixer |
| 未来可能需要 NativeAOT | 自 M0 起开启 AOT/裁剪分析器并禁止反射（ADR-011），M10 评估 |

## 对拍与验收工具链

| 脚本 | 作用 |
| --- | --- |
| `tools/scripts/BuildReferenceTool.ps1` | 编译 C++ 参考导出器（`tools/reference/fh2_reference.cpp`） |
| `tools/scripts/CompareWithReference.ps1` | 导出 AGG 条目 / 解码 ICN、TIL 并逐字节比对（`-All` 958 条目 / 15,025 BMP） |
| `tools/scripts/CompareEffectsWithReference.ps1` | 图像效果（变换、阴影、抖动过渡）8 个用例逐字节比对 |
| `tools/scripts/CompareWindowWithReference.ps1` | 窗口边框（SURDRBKG/WINLOSE/STONEBAK）4 个用例逐字节比对 |
| `tools/scripts/VerifyMenuBaseline.ps1` | 主菜单像素基线 `tests/baselines/menu.png` |
| `tools/scripts/VerifySettingsBaseline.ps1` | 设置对话框基线（`settings.png` / `settings.zh_CN.png`） |
| `tools/scripts/VerifyScenarioBaseline.ps1` | 场景选择基线 `scenario.png` |
| `tools/scripts/VerifyAdventureMapBaseline.ps1` | 冒险地图基线 `adventure-map.png` |
| `tools/scripts/VerifyEditorBaseline.ps1` | 编辑器基线 `editor.png` |
| `tools/scripts/PixelBaseline.ps1` | 生成/刷新像素基线 |

using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Localization;
using FHeroes2.Assets.Til;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Icn;

/// <summary>
/// ICN sprite registry, the counterpart of <c>Assets::getImage</c> in fheroes2
/// <c>src/fheroes2/game/game_assets.cpp:5922-5948</c>.
/// </summary>
/// <remarks>
/// <para>
/// The reference keeps one vector of sprites per ICN id, fills it lazily from the AGG archive
/// (<c>readIcnFromAgg</c>, game_assets.cpp:679-742) and then runs per-id fix-ups
/// (<c>processICN</c>, game_assets.cpp:2461). This class does the same for the sprites the port
/// has to produce so far: it caches the decoded <see cref="IcnSpriteFile"/> per file name and
/// exposes a <see cref="GetImage"/> that never returns <see langword="null"/> (missing images are
/// an empty 1×1 sprite, the <c>errorImage</c> of game_assets.cpp:5873).
/// </para>
/// <para>
/// <c>processICN</c> includes the main-menu fix-up at game_assets.cpp:3451-3458: the
/// <c>HEROES.ICN</c> background has its transform layer disabled and the pixel at linear index
/// 195460 (x = 260, y = 305, 640×480) set to 31.
/// </para>
/// </remarks>
public sealed class IcnAssets
{
    private readonly AssetBundle _bundle;
    private readonly Dictionary<string, IcnSpriteFile?> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<Sprite>?> _generated = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Sprite[][]?> _tilShapes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Sprite _errorImage = new(1, 1);
    private SupportedLanguage _currentLanguage = SupportedLanguage.English;
    private SupportedLanguage? _resourceLanguage;

    /// <summary>
    /// The current game language, <c>fheroes2::getCurrentLanguage()</c> (ui_language.cpp): the
    /// language of <c>Settings::getGameLanguage()</c>, English when unset. It decides which
    /// language-dependent ICNs use the original archive resources (<c>useOriginalResources</c>,
    /// game_assets.cpp:201-222).
    /// </summary>
    public SupportedLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set => _currentLanguage = value;
    }

    /// <summary>
    /// <c>fheroes2::getResourceLanguage()</c> (ui_language.cpp:88-112): the language of the archive
    /// fonts, detected from the CRC-32 of <c>FONT.ICN</c>.
    /// </summary>
    public SupportedLanguage ResourceLanguage
    {
        get
        {
            if (_resourceLanguage is null)
            {
                byte[] data = _bundle.GetDataFromAggFile(IcnFiles.Font);
                _resourceLanguage = Languages.GetResourceLanguage(data.Length == 0 ? null : Crc32(data));
            }

            return _resourceLanguage.Value;
        }
    }

    private static uint Crc32(byte[] data)
    {
        // ui_language.cpp:103: calculateCRC32 (src/engine/tools.cpp), the standard zlib polynomial.
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int k = 0; k < 8; ++k)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }

    /// <summary><c>useOriginalResources</c> (game_assets.cpp:201-222).</summary>
    private bool UseOriginalResources()
    {
        SupportedLanguage current = CurrentLanguage;
        if (current != ResourceLanguage)
        {
            return false;
        }

        return current is SupportedLanguage.Czech or SupportedLanguage.English or SupportedLanguage.French or SupportedLanguage.German or SupportedLanguage.Polish;
    }

    public IcnAssets(AssetBundle bundle)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        _bundle = bundle;
    }

    /// <summary>
    /// <c>Assets::getImage( icnId, index )</c> (game_assets.cpp:5922-5939): returns the sprite
    /// with that index or the shared error image when the entry is missing or the index is out of
    /// range.
    /// </summary>
    public Sprite GetImage(string icnFileName, int index)
    {
        List<Sprite>? generated = GetGenerated(icnFileName);
        if (generated is not null)
        {
            return index >= 0 && index < generated.Count ? generated[index] : _errorImage;
        }

        IcnSpriteFile? file = GetFile(icnFileName);
        if (file is null || index < 0 || index >= file.Count)
        {
            return _errorImage;
        }

        Sprite sprite = file.Sprites[index];
        if (string.Equals(icnFileName, "HEROES.ICN", StringComparison.OrdinalIgnoreCase) && index == 0)
        {
            // game_assets.cpp:3451-3458: processICN( ICN::HEROES ).
            sprite.DisableTransformLayer();
            if (sprite.Width == 640 && sprite.Height == 480)
            {
                sprite.Image.Pixels[195460] = 31;
            }
        }

        return sprite;
    }

    /// <summary>
    /// <c>Assets::getTileImage( tilId, index, shapeId )</c> (game_assets.cpp:5950-5970): the
    /// adventure map terrain tile with its flipped shape (shapeId bit 1 = vertical flip, bit 2 =
    /// horizontal flip; game_assets.cpp:5851-5867).
    /// </summary>
    public Sprite GetTileImage(string tilFileName, int index, int shapeId = 0)
    {
        if (shapeId < 0 || shapeId > 3)
        {
            // game_assets.cpp:5952-5954: invalid shape ids return the error image.
            return _errorImage;
        }

        Sprite[][]? shapes = GetTileShapes(tilFileName);
        if (shapes is null || index < 0 || index >= shapes[0].Length)
        {
            return _errorImage;
        }

        return shapes[shapeId][index];
    }

    private Sprite[][]? GetTileShapes(string tilFileName)
    {
        if (_tilShapes.TryGetValue(tilFileName, out Sprite[][]? cached))
        {
            return cached;
        }

        byte[] data = _bundle.GetDataFromAggFile(tilFileName);
        TilFile? til = data.Length > 0 ? TilFile.TryParse(data) : null;
        if (til is null)
        {
            _tilShapes[tilFileName] = null;
            return null;
        }

        // game_assets.cpp:5848-5868: shape 0 is the decoded TIL, shapes 1..3 are flipped copies
        // ( single layer, transform layer disabled ).
        Sprite[][] shapes = new Sprite[4][];
        shapes[0] = new Sprite[til.Count];
        for (int i = 0; i < til.Count; ++i)
        {
            shapes[0][i] = til.Images[i];
        }

        for (int shapeId = 1; shapeId < 4; ++shapeId)
        {
            shapes[shapeId] = new Sprite[til.Count];
            bool horizontalFlip = (shapeId & 2) != 0;
            bool verticalFlip = (shapeId & 1) != 0;

            for (int i = 0; i < til.Count; ++i)
            {
                Sprite source = til.Images[i];
                Sprite flipped = new(source.Width, source.Height);
                flipped.DisableTransformLayer();
                ImageOps.Flip(source, 0, 0, flipped, 0, 0, source.Width, source.Height, horizontalFlip, verticalFlip);
                shapes[shapeId][i] = flipped;
            }
        }

        _tilShapes[tilFileName] = shapes;
        return shapes;
    }

    /// <summary><c>Assets::getImageCount( icnId )</c> (game_assets.cpp:5941-5948).</summary>
    public int GetImageCount(string icnFileName)
    {
        List<Sprite>? generated = GetGenerated(icnFileName);
        if (generated is not null)
        {
            return generated.Count;
        }

        IcnSpriteFile? file = GetFile(icnFileName);
        return file?.Count ?? 0;
    }

    /// <summary>Number of sprite entries in <paramref name="icnFileName"/>, 0 when the entry is absent.</summary>
    public int GetCount(string icnFileName) => GetImageCount(icnFileName);

    /// <summary>
    /// Sprites that the reference engine generates at run time instead of reading them from the
    /// archive (<c>processICN</c>, game_assets.cpp:4619-4627 and 4881-5010): the evil stone
    /// background and the empty button templates used by the dialog framework.
    /// </summary>
    private List<Sprite>? GetGenerated(string icnFileName)
    {
        if (_generated.TryGetValue(icnFileName, out List<Sprite>? cached))
        {
            return cached;
        }

        List<Sprite>? result = null;
        if (string.Equals(icnFileName, IcnFiles.Font, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.SmaLfont, StringComparison.OrdinalIgnoreCase))
        {
            // processICN() for the base fonts (game_assets.cpp:2471-2567): the glyph fixes of
            // modifyBaseNormalFont/modifyBaseSmallFont, then 32 copies of the first sprite are
            // prepended so that the table index equals the character code.
            IcnSpriteFile? baseFile = GetFile(icnFileName);
            if (baseFile is not null && baseFile.Count >= 96)
            {
                List<Sprite> glyphs = [];
                foreach (Sprite glyph in baseFile.Sprites)
                {
                    glyphs.Add(glyph.Clone());
                }

                if (icnFileName == IcnFiles.SmaLfont)
                {
                    BaseFontModifier.ModifyBaseSmallFont(glyphs);
                }
                else
                {
                    foreach (Sprite glyph in glyphs)
                    {
                        // game_assets.cpp:2512-2515: image layer value 50 would become a UTF-8
                        // control code, so such pixels are marked as transform 2.
                        ImageOps.ReplaceColorIdByTransformId(glyph, 50, 2);
                    }

                    BaseFontModifier.ModifyBaseNormalFont(glyphs);
                }

                Sprite firstSprite = glyphs[0];
                for (int i = 0; i < 32; ++i)
                {
                    glyphs.Insert(i, firstSprite);
                }

                result = glyphs;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.StoneBakEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4619-4627: copy STONEBAK frame 0 and convert it to the evil interface.
            Sprite source = GetImage(IcnFiles.StoneBak, 0);
            if (source.Width > 0 && source.Height > 0)
            {
                Sprite evil = source.Clone();
                ImageOps.ApplyPalette(evil, PaletteId.GoodToEvilInterface);
                result = [evil];
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.EmptyGoodButton, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.EmptyEvilButton, StringComparison.OrdinalIgnoreCase))
        {
            result = BuildEmptyButton(icnFileName == IcnFiles.EmptyGoodButton);
        }
        else if (string.Equals(icnFileName, IcnFiles.EmptyPolButton, StringComparison.OrdinalIgnoreCase))
        {
            result = BuildEmptyPolButton();
        }
        else if (string.Equals(icnFileName, IcnFiles.EmptyGuildwellButton, StringComparison.OrdinalIgnoreCase))
        {
            result = BuildEmptyGuildwellButton();
        }
        else if (string.Equals(icnFileName, IcnFiles.YellowFont, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.GrayFont, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.YellowSmallFont, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.GraySmallFont, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:2560-2570 CopyICNWithPalette: the colour faces are the processed
            // base font (± the 32-glyph prefix) recoloured through the palette table.
            string baseName = icnFileName is IcnFiles.YellowSmallFont or IcnFiles.GraySmallFont ? IcnFiles.SmaLfont : IcnFiles.Font;
            PaletteId palette = icnFileName is IcnFiles.YellowFont or IcnFiles.YellowSmallFont ? PaletteId.YellowFont : PaletteId.GrayFont;
            int baseCount = GetImageCount(baseName);
            if (baseCount > 0)
            {
                List<Sprite> faces = new(baseCount);
                for (int i = 0; i < baseCount; ++i)
                {
                    Sprite copy = GetImage(baseName, i).Clone();
                    ImageOps.ApplyPalette(copy, palette);
                    faces.Add(copy);
                }

                result = faces;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.UniformBakGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.UniformBakEvil, StringComparison.OrdinalIgnoreCase))
        {
            result = BuildUniformBak(icnFileName == IcnFiles.UniformBakEvil);
        }
        else if (IsTextButton(icnFileName))
        {
            // game_assets.cpp:1022-1062 (BUTTON_SMALL_OKAY/CANCEL), 1143-1181 (BUTTON_SMALL_YES/NO),
            // 1314-1347 (UNIFORM_OKAY/CANCEL): generated text buttons drawn on empty templates.
            result = BuildTextButton(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.EmptyOptionIconBackground, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:5202-5212: a single-layer 65x65 frame cut from ESPANBKG frame 0 at (69, 47).
            result = BuildEmptyOptionIconBackground();
        }
        else if (string.Equals(icnFileName, IcnFiles.GameOptionIcon, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:5216-5266: the Hot Keys / Graphics / Linear / Nearest option icons.
            result = BuildGameOptionIcons();
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonMapSizeSmall, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonMapSizeMedium, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonMapSizeLarge, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonMapSizeXLarge, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonMapSizeAll, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:774-843 (generateDefaultImages): original REQUESTS frames 9..18 when
            // the resources are original, otherwise the S/M/L/X-L/ALL text buttons.
            result = BuildMapSizeButton(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonsNewGameMenuGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonsNewGameMenuEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1658-1725 (BUTTONS_NEW_GAME_MENU_GOOD) / 1488-1556 (palette swap for EVIL).
            result = BuildNewGameMenuButtons(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonMapSelectGood, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:752-759 (generateDefaultImages BUTTON_MAP_SELECT_GOOD).
            result = BuildMapSelectButton(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonMapSelectEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1488-1556 (convertToEvilButtonBackground with GOOD_TO_EVIL_BUTTON).
            result = BuildPaletteSwappedButtons(IcnFiles.ButtonMapSelectGood);
        }
        else if (string.Equals(icnFileName, IcnFiles.DifficultyIconEasy, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.DifficultyIconNormal, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.DifficultyIconHard, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.DifficultyIconExpert, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.DifficultyIconImpossible, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:3993-4041 (processICN ICN::DIFFICULTY_ICON_*).
            result = BuildDifficultyIcon(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.MetallicBorderedTextboxGood, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4043-4064 (processICN ICN::METALLIC_BORDERED_TEXTBOX_GOOD).
            result = BuildMetallicTextboxGood();
        }
        else if (string.Equals(icnFileName, IcnFiles.MetallicBorderedTextboxEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4066-4095 (processICN ICN::METALLIC_BORDERED_TEXTBOX_EVIL).
            result = BuildMetallicTextboxEvil();
        }
        else if (string.Equals(icnFileName, IcnFiles.NgExtra, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:3940-3993 (processICN ICN::NGEXTRA).
            result = BuildNgExtra();
        }
        else if (string.Equals(icnFileName, IcnFiles.BtnNewGm, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.BtnMp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.BtnHotSt, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.XLoadCm, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:2786-2830 (processICN BTN*): remove the embedded shadow / background.
            result = BuildButtonPairIcn(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.MapTypeIcon, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:3799-3824 (processICN ICN::MAP_TYPE_ICON).
            result = BuildMapTypeIcons();
        }
        else if (string.Equals(icnFileName, IcnFiles.EScroll, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:3789-3798 (processICN ICN::ESCROLL): fix the missing black border on
            // the right side of the "up" button (frame 4).
            IcnSpriteFile? file = GetFile(icnFileName);
            if (file is not null)
            {
                List<Sprite> sprites = new(file.Count);
                foreach (Sprite item in file.Sprites)
                {
                    sprites.Add(item);
                }

                if (sprites.Count > 4 && sprites[4].Width == 16 && sprites[4].Height == 16)
                {
                    Sprite up = sprites[4];
                    up.DisableTransformLayer();
                    ImageOps.Copy(up, 0, 0, up, 15, 0, 1, 16);
                }

                result = sprites;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.ArtFx, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4327-4346 (processICN ICN::ARTFX).
            IcnSpriteFile? file = GetFile(icnFileName);
            if (file is not null)
            {
                List<Sprite> sprites = new(file.Count);
                foreach (Sprite item in file.Sprites)
                {
                    sprites.Add(item);
                }

                if (sprites.Count > 82)
                {
                    // Frame 82 is the ARTIFACT frame 83 subpixel-resized (editor ultimate artifact).
                    // The reference ARTIFACT load runs processICN before this read
                    // (game_assets.cpp:4347-4375), so the frame comes from the processed table.
                    GetImage(IcnFiles.Artifact, 83);
                    Sprite artifact = _generated.TryGetValue(IcnFiles.Artifact, out List<Sprite>? artifactFrames) && artifactFrames is not null && artifactFrames.Count > 83
                        ? artifactFrames[83]
                        : GetImage(IcnFiles.Artifact, 83);
                    Sprite resized = new(0, 0);
                    ImageOps.SubpixelResize(artifact, resized);
                    sprites[82] = resized;
                }

                if (sprites.Count > 63)
                {
                    // "Golden Bow" (#63) small artifact icon: remove the glowing yellow pixel.
                    ImageOps.Copy(sprites[63], 12, 17, sprites[63], 16, 12, 1, 1);
                }

                if (sprites.Count == 103 && H2D.H2DImages.ReadImage("steaming-scroll-artifact-small.image", out Sprite steamingScroll))
                {
                    sprites.Add(steamingScroll);
                }

                result = sprites;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.CellWinEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:3310-3326 (processICN ICN::CELLWIN_EVIL): the first 19 CELLWIN frames
            // recoloured with the GOOD_TO_EVIL_INTERFACE + GRAY combined palette.
            result = BuildCellWinEvil();
        }
        else if (string.Equals(icnFileName, IcnFiles.StoneBakSmallPol, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4629-4635 (processICN ICN::STONEBAK_SMALL_POL): 244x28 crop of
            // X_CMPBKG frame 0 at (width - 272, height - 52).
            Sprite original = GetImage(IcnFiles.XCmpBkg, 0);
            if (original.Width > 0 && original.Height > 0)
            {
                Sprite cropped = ImageOps.Crop(original, original.Width - 272, original.Height - 52, 244, 28);
                result = [cropped];
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.GoodCampaignButtons, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.EvilCampaignButtons, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1772-1815 (processICN GOOD/EVIL_CAMPAIGN_BUTTONS).
            result = BuildCampaignButtons(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.PolCampaignButtons, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1817-1866 (processICN POL_CAMPAIGN_BUTTONS).
            result = BuildPolCampaignButtons();
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonResetGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonResetEvil, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonStartGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonStartEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1886-1909 (processICN BUTTON_RESET_*/BUTTON_START_*).
            result = BuildResetOrStartButton(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.ButtonSmallExitGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.ButtonSmallExitEvil, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:1181-1231 (processICN BUTTON_SMALL_EXIT_*).
            result = BuildButtonSmallExit(icnFileName);
        }
        else if (string.Equals(icnFileName, IcnFiles.SwapWin, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:5198-5205 (processICN ICN::SWAPWIN): frame 0 has its transform layer disabled.
            IcnSpriteFile? swapFile = GetFile(IcnFiles.SwapWin);
            if (swapFile is not null)
            {
                List<Sprite> sprites = new(swapFile.Count);
                for (int i = 0; i < swapFile.Count; ++i)
                {
                    Sprite sprite = swapFile.Sprites[i].Clone();
                    if (i == 0)
                    {
                        sprite.DisableTransformLayer();
                    }

                    sprites.Add(sprite);
                }

                result = sprites;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.Artifact, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4347-4375 (processICN ICN::ARTIFACT): Golden Bow fix, the transparent
            // Arm of the Martyr (#88) / Sphere of Negation (#99) pixels and the placed surface
            // frames of those two artifacts.
            IcnSpriteFile? file = GetFile(icnFileName);
            if (file is not null)
            {
                List<Sprite> sprites = new(file.Count);
                foreach (Sprite item in file.Sprites)
                {
                    sprites.Add(item);
                }

                if (sprites.Count > 99)
                {
                    ImageOps.Copy(sprites[64], 35, 24, sprites[64], 56, 12, 1, 1);

                    foreach (int index in new[] { 88, 99 })
                    {
                        Sprite originalImage = sprites[index];
                        Sprite temp = new(0, 0);
                        temp.DisableTransformLayer();
                        temp.Resize(originalImage.Width, originalImage.Height);
                        temp.SetPosition(originalImage.OffsetX, originalImage.OffsetY);
                        temp.Reset();
                        ImageOps.Copy(originalImage, 0, 0, temp, 0, 0, originalImage.Width, originalImage.Height);
                        sprites[index] = temp;
                    }
                }

                result = sprites;
            }
        }
        else if (string.Equals(icnFileName, IcnFiles.Flag32, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4718-4741 (processICN ICN::FLAG32): the Lighthouse flags 42..48 are
            // shifted and cropped to render correctly on the adventure map.
            List<Sprite>? sprites = CloneFileSprites(icnFileName);
            if (sprites is not null && sprites.Count == 49)
            {
                for (int i = 0; i < 14; ++i)
                {
                    sprites.Add(sprites[0]);
                }

                for (int i = 42; i < 42 + 7; ++i)
                {
                    Sprite original = sprites[i];

                    Sprite shifted = ImageOps.Crop(original, 0, 0, -original.OffsetX, original.Height);
                    shifted.SetPosition(32 + original.OffsetX, original.OffsetY);
                    sprites[i + 7] = shifted;

                    Sprite rest = ImageOps.Crop(original, -original.OffsetX, 0, original.Width, original.Height);
                    rest.SetPosition(0, original.OffsetY);
                    sprites[i + 7 + 7] = rest;
                }
            }

            result = sprites;
        }
        else if (IsBoatFlagIcn(icnFileName))
        {
            // game_assets.cpp:4708-4717 (processICN ICN::B_BFLG32 and the other boat flags):
            // frame 31 (248 pixels tall) is cropped to its top 4 rows.
            List<Sprite>? sprites = CloneFileSprites(icnFileName);
            if (sprites is not null && sprites.Count > 31 && sprites[31].Height == 248)
            {
                Sprite original = sprites[31];
                Sprite cropped = ImageOps.Crop(original, 0, 0, original.Width, 4);
                cropped.SetPosition(original.OffsetX, original.OffsetY);
                sprites[31] = cropped;
            }

            result = sprites;
        }
        else if (string.Equals(icnFileName, IcnFiles.Shadow32, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4742-4778 (processICN ICN::SHADOW32): the hero shadow sprites are
            // shifted to match the hero sprite positions.
            List<Sprite>? sprites = CloneFileSprites(icnFileName);
            if (sprites is not null && sprites.Count == 86)
            {
                for (int i = 0; i < 45; ++i)
                {
                    sprites[i].SetPosition(sprites[i].OffsetX, sprites[i].OffsetY - 3);
                }

                for (int i = 59; i < 68; ++i)
                {
                    sprites[i].SetPosition(sprites[i].OffsetX + 1, sprites[i].OffsetY - 3);
                }

                for (int i = 68; i < 77; ++i)
                {
                    sprites[i].SetPosition(sprites[i].OffsetX - 5, sprites[i].OffsetY - 3);
                }

                for (int i = 77; i < 86; ++i)
                {
                    if (i == 80)
                    {
                        sprites[i].SetPosition(sprites[i].OffsetX - 5, sprites[i].OffsetY - 3);
                    }
                    else
                    {
                        sprites[i].SetPosition(sprites[i].OffsetX - 10, sprites[i].OffsetY - 3);
                    }
                }
            }

            result = sprites;
        }
        else if (string.Equals(icnFileName, IcnFiles.MiniMon, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.MiniMonsterImage, StringComparison.OrdinalIgnoreCase)
            || string.Equals(icnFileName, IcnFiles.MiniMonsterShadow, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:4779-4852 (processICN ICN::MINI_MONSTER_IMAGE / MINI_MONSTER_SHADOW):
            // both are derived from MINIMON.
            result = BuildMiniMonsterSprites(icnFileName);
        }

        _generated[icnFileName] = result;
        return result;
    }

    private List<Sprite>? CloneFileSprites(string icnFileName)
    {
        IcnSpriteFile? file = GetFile(icnFileName);
        if (file is null)
        {
            return null;
        }

        List<Sprite> sprites = new(file.Count);
        for (int i = 0; i < file.Count; ++i)
        {
            sprites.Add(file.Sprites[i].Clone());
        }

        return sprites;
    }

    private static bool IsBoatFlagIcn(string icnFileName) =>
        string.Equals(icnFileName, IcnFiles.BBflg32, StringComparison.OrdinalIgnoreCase)
        || string.Equals(icnFileName, IcnFiles.GBflg32, StringComparison.OrdinalIgnoreCase)
        || string.Equals(icnFileName, IcnFiles.RBflg32, StringComparison.OrdinalIgnoreCase)
        || string.Equals(icnFileName, IcnFiles.YBflg32, StringComparison.OrdinalIgnoreCase)
        || string.Equals(icnFileName, IcnFiles.OBflg32, StringComparison.OrdinalIgnoreCase)
        || string.Equals(icnFileName, IcnFiles.PBflg32, StringComparison.OrdinalIgnoreCase);

    private List<Sprite>? BuildMiniMonsterSprites(string icnFileName)
    {
        List<Sprite>? miniMon = GetMiniMonSprites();
        if (miniMon is null)
        {
            return null;
        }

        if (string.Equals(icnFileName, IcnFiles.MiniMon, StringComparison.OrdinalIgnoreCase))
        {
            return miniMon;
        }

        bool isImage = string.Equals(icnFileName, IcnFiles.MiniMonsterImage, StringComparison.OrdinalIgnoreCase);
        List<Sprite> derived = new(miniMon.Count);
        foreach (Sprite source in miniMon)
        {
            Sprite clone = source.Clone();
            byte[]? transform = clone.Transform;
            if (transform is not null)
            {
                if (isImage)
                {
                    // game_assets.cpp:4831-4839: MINI_MONSTER_IMAGE keeps only visible/transparent.
                    for (int i = 0; i < transform.Length; ++i)
                    {
                        if (transform[i] > 1)
                        {
                            transform[i] = 1;
                        }
                    }
                }
                else
                {
                    // game_assets.cpp:4841-4849: MINI_MONSTER_SHADOW becomes invisible where the
                    // monster image was visible.
                    for (int i = 0; i < transform.Length; ++i)
                    {
                        if (transform[i] == 0)
                        {
                            transform[i] = 1;
                        }
                    }
                }
            }

            derived.Add(clone);
        }

        return derived;
    }

    private List<Sprite>? GetMiniMonSprites()
    {
        if (_generated.TryGetValue(IcnFiles.MiniMon, out List<Sprite>? cached))
        {
            return cached;
        }

        List<Sprite>? sprites = CloneFileSprites(IcnFiles.MiniMon);
        if (sprites is not null && sprites.Count > 303)
        {
            // game_assets.cpp:4784-4825: the Minotaur King's blue armlets become gold (-42).
            if (sprites[297].Width == 38 && sprites[297].Height == 34)
            {
                SubtractColorOffset(sprites[297], [599, 600, 601, 638], 42);
            }

            for (int icnNumber = 298; icnNumber < 300; ++icnNumber)
            {
                if (sprites[icnNumber].Width == 44 && sprites[icnNumber].Height == 32)
                {
                    SubtractColorOffset(sprites[icnNumber], [777, 778, 780, 822, 823, 830, 874, 918], 42);
                }
            }

            if (sprites[300].Width == 45 && sprites[300].Height == 32)
            {
                SubtractColorOffset(sprites[300], [795, 796, 798, 841, 842, 849, 894, 939], 42);
            }

            if (sprites[301].Width == 45 && sprites[301].Height == 32)
            {
                SubtractColorOffset(sprites[301], [794, 795, 797, 840, 841, 849, 894, 939], 42);
            }

            if (sprites[302].Width == 45 && sprites[302].Height == 32)
            {
                SubtractColorOffset(sprites[302], [755, 794, 795, 797, 798, 799, 840, 841, 886, 932], 42);
            }

            if (sprites[303].Width == 44 && sprites[303].Height == 32)
            {
                SubtractColorOffset(sprites[303], [777, 778, 822, 823, 867], 42);
            }
        }

        _generated[IcnFiles.MiniMon] = sprites;
        return sprites;
    }

    private static void SubtractColorOffset(Sprite sprite, int[] pixelNumbers, byte offset)
    {
        byte[] pixels = sprite.Image.Pixels;
        foreach (int pixelNumber in pixelNumbers)
        {
            pixels[pixelNumber] = unchecked((byte)(pixels[pixelNumber] - offset));
        }
    }

    /// <summary>
    /// <c>BUTTONS_NEW_GAME_MENU_GOOD</c> (game_assets.cpp:1658-1725): the New Game menu button
    /// pairs. With the original resources the first three pairs are the BTNNEWGM buttons, the
    /// BATTLE ONLY / SETTINGS buttons are regenerated, the cancel and hot seat pairs come from
    /// BTNNEWGM/BTNMP and the player count pairs from BTNHOTST; the evil variant palette-swaps the
    /// good pairs (game_assets.cpp:1488-1556).
    /// </summary>
    private List<Sprite>? BuildNewGameMenuButtons(string name)
    {
        bool isEvil = string.Equals(name, IcnFiles.ButtonsNewGameMenuEvil, StringComparison.OrdinalIgnoreCase);
        if (isEvil)
        {
            return BuildPaletteSwappedButtons(IcnFiles.ButtonsNewGameMenuGood);
        }

        bool hasPol = _bundle.GetDataFromAggFile(IcnFiles.XTrack1).Length > 0;
        int count = hasPol ? 28 : 24;
        List<Sprite> sprites = new(count);
        for (int i = 0; i < count; ++i)
        {
            sprites.Add(new Sprite(0, 0));
        }

        if (UseOriginalResources())
        {
            for (int i = 0; i < 3; ++i)
            {
                sprites[i * 2] = GetImage(IcnFiles.BtnNewGm, i * 2);
                sprites[(i * 2) + 1] = GetImage(IcnFiles.BtnNewGm, (i * 2) + 1);
            }

            Sprite first = sprites[0];
            Core.Geometry.Size buttonSize = new(first.Width - 10, first.Height);
            ButtonSpriteFactory.MakeButtonSprites(this, out Sprite battleReleased, out Sprite battlePressed, "BATTLE\nONLY", buttonSize, false, IcnFiles.StoneBak);
            sprites[6] = battleReleased;
            sprites[7] = battlePressed;

            ButtonSpriteFactory.MakeButtonSprites(this, out Sprite settingsReleased, out Sprite settingsPressed, "SETTINGS", buttonSize, false, IcnFiles.StoneBak);
            sprites[8] = settingsReleased;
            sprites[9] = settingsPressed;

            sprites[10] = GetImage(IcnFiles.BtnNewGm, 6);
            sprites[11] = GetImage(IcnFiles.BtnNewGm, 7);
            sprites[12] = GetImage(IcnFiles.BtnMp, 0);
            sprites[13] = GetImage(IcnFiles.BtnMp, 1);
            for (int i = 0; i < 5; ++i)
            {
                sprites[(i + 7) * 2] = GetImage(IcnFiles.BtnHotSt, i * 2);
                sprites[((i + 7) * 2) + 1] = GetImage(IcnFiles.BtnHotSt, (i * 2) + 1);
            }

            if (hasPol)
            {
                sprites[24] = GetImage(IcnFiles.XLoadCm, 0);
                sprites[27] = GetImage(IcnFiles.XLoadCm, 3);
                sprites[26] = GetImage(IcnFiles.XLoadCm, 2);
                sprites[25] = GetImage(IcnFiles.XLoadCm, 1);
            }

            return sprites;
        }

        string[] texts =
        [
            "STANDARD\nGAME", "CAMPAIGN\nGAME", "MULTI-\nPLAYER\nGAME", "BATTLE\nONLY", "SETTINGS", "CANCEL",
            "HOT SEAT", "2 PLAYERS", "3 PLAYERS", "4 PLAYERS", "5 PLAYERS", "6 PLAYERS",
        ];
        if (hasPol)
        {
            texts = [.. texts, "ORIGINAL\nCAMPAIGN", "EXPANSION\nCAMPAIGN"];
        }

        return ButtonSpriteFactory.MakeSymmetricBackgroundSprites(this, texts, false, 117);
    }

    /// <summary>
    /// <c>BUTTON_MAP_SELECT_GOOD</c> (game_assets.cpp:752-759): the SELECT map button; original
    /// resources use NGEXTRA frames 64/65, otherwise the text button on the empty map select
    /// template.
    /// </summary>
    private List<Sprite>? BuildMapSelectButton(string name)
    {
        if (UseOriginalResources())
        {
            return [GetImage(IcnFiles.NgExtra, 64), GetImage(IcnFiles.NgExtra, 65)];
        }

        ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite released, out Sprite pressed, "SELECT", IcnFiles.EmptyMapSelectButton, null);
        return [released, pressed];
    }

    /// <summary>
    /// The palette swap of <c>convertToEvilButtonBackground</c> (game_assets.cpp:534-542): the
    /// released / pressed pairs of the good ICN recoloured with the GOOD_TO_EVIL_BUTTON palette.
    /// </summary>
    private List<Sprite>? BuildPaletteSwappedButtons(string goodName)
    {
        int count = GetImageCount(goodName);
        if (count == 0)
        {
            return null;
        }

        List<Sprite> sprites = new(count);
        for (int i = 0; i < count; ++i)
        {
            Sprite copy = GetImage(goodName, i).Clone();
            ImageOps.ApplyPalette(copy, PaletteId.GoodToEvilButton);
            sprites.Add(copy);
        }

        return sprites;
    }

    /// <summary>
    /// <c>processICN</c> for <c>DIFFICULTY_ICON_*</c> (game_assets.cpp:3993-4041): a 65x65 crop of
    /// NGHSBKG frame 0 at the difficulty icon position (easy 24, normal 101, hard 177, expert 254,
    /// impossible 331, y 94), plus the evil variant recoloured with GOOD_TO_EVIL_INTERFACE.
    /// </summary>
    private List<Sprite>? BuildDifficultyIcon(string name)
    {
        int iconOffsetX = name switch
        {
            IcnFiles.DifficultyIconEasy => 24,
            IcnFiles.DifficultyIconNormal => 101,
            IcnFiles.DifficultyIconHard => 177,
            IcnFiles.DifficultyIconExpert => 254,
            IcnFiles.DifficultyIconImpossible => 331,
            _ => 24,
        };

        Sprite originalBackground = GetImage(IcnFiles.NghsBkg, 0);
        if (originalBackground.Width == 0 || originalBackground.Height == 0)
        {
            return null;
        }

        const int iconSideLength = 65;
        const int iconOffsetY = 94;

        Sprite good = ImageOps.Crop(originalBackground, iconOffsetX, iconOffsetY, iconSideLength, iconSideLength);
        good.SetPosition(0, 0);

        Sprite evil = good.Clone();
        ImageOps.ApplyPalette(good, evil, PaletteId.GoodToEvilInterface);
        return [good, evil];
    }

    /// <summary><c>METALLIC_BORDERED_TEXTBOX_GOOD</c> (game_assets.cpp:4043-4064).</summary>
    private List<Sprite>? BuildMetallicTextboxGood()
    {
        Sprite originalBackground = GetImage(IcnFiles.NghsBkg, 0);
        if (originalBackground.Width == 0 || originalBackground.Height == 0)
        {
            return null;
        }

        const int boxWidth = 371;
        const int boxHeight = 30;
        const int goodOriginalBoxOffsetX = 24;
        const int goodOriginalBoxOffsetY = 40;

        Sprite box = ImageOps.Crop(originalBackground, goodOriginalBoxOffsetX, goodOriginalBoxOffsetY, boxWidth, boxHeight);
        box.SetPosition(0, 0);

        // Copy the red pattern and cover the embedded button: fheroes2::Flip( Crop(...), true, false )
        // mirrors the 81x19 pattern horizontally (image.cpp:2371-2396).
        Sprite redPart = ImageOps.Crop(originalBackground, 80, 45, 81, 19);
        Sprite flipped = new(0, 0);
        if (redPart.IsSingleLayer)
        {
            flipped.DisableTransformLayer();
        }

        flipped.Resize(redPart.Width, redPart.Height);
        for (int y = 0; y < redPart.Height; ++y)
        {
            for (int x = 0; x < redPart.Width; ++x)
            {
                ImageOps.Blit(redPart, redPart.Width - 1 - x, y, flipped, x, y, 1, 1);
            }
        }

        ImageOps.Copy(flipped, 0, 0, box, 284, 5, 81, 19);
        return [box];
    }

    /// <summary><c>METALLIC_BORDERED_TEXTBOX_EVIL</c> (game_assets.cpp:4066-4095).</summary>
    private List<Sprite>? BuildMetallicTextboxEvil()
    {
        Sprite originalEvilBackground = GetImage(IcnFiles.CampBkgEvil, 0);
        if (originalEvilBackground.Width == 0 || originalEvilBackground.Height == 0)
        {
            return null;
        }

        const int boxWidth = 371;
        const int boxHeight = 30;
        Sprite box = new(0, 0);
        box.Resize(boxWidth, boxHeight);
        box.Reset();

        const int evilOriginalBoxOffsetX = 26;
        const int evilOriginalBoxOffsetY = 27;
        const int upperPartHeight = 20;

        ImageOps.Copy(originalEvilBackground, evilOriginalBoxOffsetX, evilOriginalBoxOffsetY, box, 0, 0, boxWidth, upperPartHeight);
        ImageOps.Copy(originalEvilBackground, evilOriginalBoxOffsetX, evilOriginalBoxOffsetY + upperPartHeight + 14, box, 0, upperPartHeight, boxWidth, 10);

        Sprite goodBox = GetImage(IcnFiles.MetallicBorderedTextboxGood, 0);
        ImageOps.Copy(goodBox, 6, 5, box, 6, 5, 359, 19);
        return [box];
    }

    /// <summary>
    /// <c>processICN</c> for <c>ICN::NGEXTRA</c> (game_assets.cpp:3940-3993): fixes the extra
    /// column of the AI-controlled player icons, the pressed button transform layers and adds
    /// the six editor human/AI icons.
    /// </summary>
    private List<Sprite>? BuildNgExtra()
    {
        IcnSpriteFile? file = GetFile(IcnFiles.NgExtra);
        if (file is null)
        {
            return null;
        }

        List<Sprite> images = new(file.Count);
        foreach (Sprite item in file.Sprites)
        {
            images.Add(item.Clone());
        }

        if (images.Count != 82)
        {
            // game_assets.cpp:3943-3946: the game assets are wrong, skip modifications.
            return images;
        }

        // game_assets.cpp:3949-3960: fix the extra column at the end of the AI controlled player.
        for (int i = 27; i < 34; ++i)
        {
            if (images[i].Width == 62 && images[i].Height == 58)
            {
                ImageOps.Copy(images[i], 58, 44, images[i], 59, 44, 1, 11);
            }
        }

        for (int i = 39; i < 45; ++i)
        {
            if (images[i].Width == 62 && images[i].Height == 58)
            {
                ImageOps.Copy(images[i], 58, 44, images[i], 59, 44, 1, 11);
            }
        }

        // game_assets.cpp:3962-3964: fix the transparent corners of the pressed OKAY/CANCEL buttons.
        ImageOps.CopyTransformLayer(images[66], images[67]);
        ImageOps.CopyTransformLayer(images[68], images[69]);

        // game_assets.cpp:3966-3992: add six special editor icons.
        for (int i = 0; i < 6; ++i)
        {
            images.Add(new Sprite(0, 0));
        }

        for (int i = 0; i < 6; ++i)
        {
            if (images[i + 3].Width != 62 || images[i + 3].Height != 45)
            {
                continue;
            }

            Sprite humanOrAiImage = images[i + 82];
            // game_assets.cpp:3978: this image will have no transparency.
            humanOrAiImage.DisableTransformLayer();
            ImageOps.Copy(images[i + 3], humanOrAiImage);

            // game_assets.cpp:3982: fill the icon with the player's color.
            byte playerColor = humanOrAiImage.Image.Pixels[252];
            ImageOps.Fill(humanOrAiImage, 15, 8, 32, 30, playerColor);

            // game_assets.cpp:3985-3987: cut the human icon's background.
            Sprite temp = new(33, 35);
            ImageOps.Copy(images[i + 9], 15, 5, temp, 0, 0, 33, 35);
            ImageOps.ReplaceColorIdByTransformId(temp, playerColor, 1);

            ImageOps.Copy(images[i + 3], 15, 8, humanOrAiImage, 27, 8, 31, 30);
            ImageOps.Blit(temp, humanOrAiImage, 4, 5);
            images[i + 82] = humanOrAiImage;
        }

        return images;
    }

    /// <summary>
    /// <c>processICN</c> for the button ICN pairs (game_assets.cpp:2786-2830): removes the 5x6
    /// embedded shadow from both frames and makes the released corners transparent.
    /// </summary>
    private List<Sprite>? BuildButtonPairIcn(string name)
    {
        IcnSpriteFile? file = GetFile(name);
        if (file is null)
        {
            return null;
        }

        List<Sprite> sprites = new(file.Count);
        foreach (Sprite item in file.Sprites)
        {
            sprites.Add(item.Clone());
        }

        const int removedShadowOffsetWidth = 5;
        const int removedShadowOffsetHeight = 6;

        for (int i = 0; i < sprites.Count / 2; ++i)
        {
            Sprite released = sprites[i * 2];
            Sprite pressed = sprites[(i * 2) + 1];

            Sprite tempReleased = new(0, 0);
            Sprite tempPressed = new(0, 0);
            tempReleased.Resize(released.Width - removedShadowOffsetWidth, released.Height - removedShadowOffsetHeight);
            tempPressed.Resize(pressed.Width - removedShadowOffsetWidth, pressed.Height - removedShadowOffsetHeight);
            tempReleased.Reset();
            tempPressed.Reset();

            ImageOps.Copy(released, removedShadowOffsetWidth, 0, tempReleased, 0, 0, released.Width - removedShadowOffsetWidth, released.Height - removedShadowOffsetHeight);
            ImageOps.Copy(pressed, removedShadowOffsetWidth, 0, tempPressed, 0, 0, pressed.Width - removedShadowOffsetWidth, pressed.Height - removedShadowOffsetHeight);
            sprites[i * 2] = tempReleased;
            sprites[(i * 2) + 1] = tempPressed;

            SetButtonCornersTransparent(tempReleased);
        }

        if (string.Equals(name, IcnFiles.BtnNewGm, StringComparison.OrdinalIgnoreCase))
        {
            // game_assets.cpp:2819-2826: fix the disabled state for the campaign button.
            if (sprites.Count > 3)
            {
                Sprite common = ImageOps.ExtractCommonPattern([sprites[2], sprites[3]]);
                common = ImageOps.FilterOnePixelNoise(common);
                common = ImageOps.FilterOnePixelNoise(common);
                common = ImageOps.FilterOnePixelNoise(common);
                ImageOps.Blit(common, sprites[2]);
            }
        }

        return sprites;
    }

    /// <summary><c>setButtonCornersTransparent</c> (game_assets.cpp:582-605): the four 2x2 corner areas become transform 1 (skip).</summary>
    private static void SetButtonCornersTransparent(Sprite buttonSprite)
    {
        if (buttonSprite.IsSingleLayer)
        {
            return;
        }

        ImageOps.FillTransform(buttonSprite, 0, 0, 3, 1, 1);
        ImageOps.FillTransform(buttonSprite, 0, 1, 2, 1, 1);
        ImageOps.FillTransform(buttonSprite, 0, 2, 1, 1, 1);

        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 3, 0, 3, 1, 1);
        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 2, 1, 2, 1, 1);
        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 1, 2, 1, 1, 1);

        ImageOps.FillTransform(buttonSprite, 0, buttonSprite.Height - 3, 1, 1, 1);
        ImageOps.FillTransform(buttonSprite, 0, buttonSprite.Height - 2, 2, 1, 1);
        ImageOps.FillTransform(buttonSprite, 0, buttonSprite.Height - 1, 3, 1, 1);

        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 1, buttonSprite.Height - 3, 1, 1, 1);
        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 2, buttonSprite.Height - 2, 2, 1, 1);
        ImageOps.FillTransform(buttonSprite, buttonSprite.Width - 3, buttonSprite.Height - 1, 3, 1, 1);
    }

    /// <summary>
    /// <c>generateDefaultImages</c> for <c>BUTTON_MAPSIZE_*</c> (game_assets.cpp:774-843): the
    /// released and pressed map size buttons of the scenario selection dialog.
    /// </summary>
    private List<Sprite>? BuildMapSizeButton(string name)
    {
        string[] names = [IcnFiles.ButtonMapSizeSmall, IcnFiles.ButtonMapSizeMedium, IcnFiles.ButtonMapSizeLarge, IcnFiles.ButtonMapSizeXLarge, IcnFiles.ButtonMapSizeAll];
        int index = -1;
        for (int i = 0; i < names.Length; ++i)
        {
            if (string.Equals(name, names[i], StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return null;
        }

        if (UseOriginalResources())
        {
            // REQUESTS frames 9/10, 11/12, 13/14, 15/16, 17/18.
            return [GetImage(IcnFiles.Requests, 9 + (2 * index)), GetImage(IcnFiles.Requests, 10 + (2 * index))];
        }

        (string text, int width) = index switch
        {
            0 => ("S", 46),
            1 => ("M", 46),
            2 => ("L", 46),
            3 => ("X-L", 46),
            _ => ("ALL", 58),
        };

        // The reference passes _() (the translated text) to getSupportedText, which falls back to
        // the untranslated original when the button font cannot render it (ui_button.cpp:959-963).
        // The probe renders English, where the translation is the original text itself.
        ButtonSpriteFactory.MakeButtonSprites(this, out Sprite released, out Sprite pressed, text, new Core.Geometry.Size(width, 25), false, IcnFiles.StoneBak);
        return [released, pressed];
    }

    /// <summary>
    /// <c>processICN</c> for <c>MAP_TYPE_ICON</c> (game_assets.cpp:3799-3824): three 17x17
    /// single-layer icons filled with 0 and the <c>ARTFX</c> frames 6 (Succession Wars),
    /// 90 (Price of Loyalty) and 101 (Resurrection) resampled into (1, 1, 15, 15).
    /// </summary>
    private List<Sprite> BuildMapTypeIcons()
    {
        List<Sprite> icons = new(3);
        for (int i = 0; i < 3; ++i)
        {
            Sprite icon = new(0, 0);
            icon.DisableTransformLayer();
            icon.Resize(17, 17);
            icon.Reset();
            icons.Add(icon);
        }

        int[] sourceFrames = [6, 90, 101];
        for (int i = 0; i < 3; ++i)
        {
            Sprite source = GetImage(IcnFiles.ArtFx, sourceFrames[i]);
            if (source.Width > 0 && source.Height > 0)
            {
                ImageOps.ResizeRegion(source, 0, 0, source.Width, source.Height, icons[i], 1, 1, 15, 15);
            }
        }

        return icons;
    }

    /// <summary>
    /// <c>EMPTY_GOOD_BUTTON</c> / <c>EMPTY_EVIL_BUTTON</c> (game_assets.cpp:4881-4925): the
    /// released and pressed empty button templates come from <c>SYSTEM.ICN</c> frames 11 and 12.
    /// </summary>
    private List<Sprite>? BuildEmptyButton(bool isGoodInterface)
    {
        string originalName = isGoodInterface ? IcnFiles.System : IcnFiles.SystemEvil;
        IcnSpriteFile? file = GetFile(originalName);
        if (file is null || file.Count < 13)
        {
            return null;
        }

        Sprite released = file.Sprites[11].Clone();
        ImageOps.SetPixel(released, 8, 7, ButtonFillingColor(true, isGoodInterface));

        Sprite originalPressed = file.Sprites[12];
        Sprite pressed = new(0, 0);
        if (originalPressed.Width > 2 && originalPressed.Height > 2)
        {
            // game_assets.cpp:4902-4922: the pressed state is rebuilt as a two-layer sprite
            // (the default Sprite) so the background can be made transparent.
            pressed.Resize(originalPressed.Width, originalPressed.Height);
            // Copy the original pressed button but add the missing darker left side border from the released state.
            ImageOps.Copy(released, 0, 0, pressed, 0, 0, 1, released.Height);
            ImageOps.Copy(originalPressed, 0, 0, pressed, 1, 0, originalPressed.Width - 1, originalPressed.Height);

            // Make the background transparent.
            ImageOps.FillTransform(pressed, 1, 0, pressed.Width - 1, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 1, 1, 1, pressed.Height - 1, 1);
            ImageOps.FillTransform(pressed, 1, 1, 2, 1, 1);
            ImageOps.FillTransform(pressed, 1, 2, 1, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 3, 1, 2, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 2, 2, 1, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 4, pressed.Height - 1, 3, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 3, pressed.Height - 2, 2, 1, 1);
            ImageOps.FillTransform(pressed, pressed.Width - 2, pressed.Height - 3, 1, 1, 1);
        }

        ImageOps.SetPixel(pressed, 90, 5, ButtonFillingColor(false, isGoodInterface));
        return [released, pressed];
    }

    /// <summary>
    /// <c>EMPTY_OPTION_ICON_BACKGROUND</c> (game_assets.cpp:5202-5212): a single-layer 65x65
    /// frame cut from <c>ESPANBKG</c> frame 0 at (69, 47).
    /// </summary>
    private List<Sprite>? BuildEmptyOptionIconBackground()
    {
        IcnSpriteFile? file = GetFile(IcnFiles.ESpanBkg);
        if (file is null || file.Count < 1)
        {
            return null;
        }

        Sprite background = new(0, 0);
        background.DisableTransformLayer();
        background.Resize(65, 65);
        ImageOps.Copy(file.Sprites[0], 69, 47, background, 0, 0, 65, 65);
        return [background];
    }

    /// <summary>
    /// <c>GAME_OPTION_ICON</c> (game_assets.cpp:5216-5266): the four option icons of the settings
    /// dialog. Frame 0 (Hot Keys) and 1 (Graphics) are the H2D artwork over the empty option
    /// background; frame 2 / 3 are the linear / nearest scaling icons built from the creature
    /// <c>MONS32</c> frame 38 (transformed, resampled and drawn over the background) plus the H2D
    /// monocle.
    /// </summary>
    private List<Sprite>? BuildGameOptionIcons()
    {
        List<Sprite>? backgroundList = BuildEmptyOptionIconBackground();
        if (backgroundList is null)
        {
            return null;
        }

        Sprite background = backgroundList[0];
        List<Sprite> icons = new(4);
        for (int i = 0; i < 4; ++i)
        {
            icons.Add(new Sprite(0, 0));
        }

        // Frame 0: hot keys icon.
        icons[0] = background.Clone();
        if (H2D.H2DImages.ReadImage("hotkeys_option_icon.image", out Sprite icon))
        {
            ImageOps.Blit(icon, 0, 0, icons[0], icon.OffsetX, icon.OffsetY, icon.Width, icon.Height);
        }

        icons[0].DisableTransformLayer();

        // Frame 1: graphics icon.
        icons[1] = background.Clone();
        if (H2D.H2DImages.ReadImage("graphics_option_icon.image", out Sprite graphicsIcon))
        {
            ImageOps.Blit(graphicsIcon, 0, 0, icons[1], graphicsIcon.OffsetX, graphicsIcon.OffsetY, graphicsIcon.Width, graphicsIcon.Height);
        }

        icons[1].DisableTransformLayer();

        H2D.H2DImages.ReadImage("monocle.image", out Sprite monocle);

        // Frame 2: linear scaling icon.
        Sprite linearScaling = new(0, 0);
        linearScaling.DisableTransformLayer();
        ImageOps.Copy(background, linearScaling);

        Sprite creature = GetImage(IcnFiles.MonS32, 38);
        // Remove shadows
        ImageOps.SetTransformLayerTransparent(creature);
        Sprite linearCreature = new(creature.Width * 2, creature.Height * 2);
        ImageOps.SubpixelResize(creature, linearCreature);
        linearCreature.SetPosition(creature.OffsetX * 2, creature.OffsetY * 2);
        ImageOps.Blit(linearCreature, 0, 0, linearScaling, 14, 10, linearCreature.Width, 48);
        if (monocle.Width > 0 && monocle.Height > 0)
        {
            ImageOps.Blit(monocle, 0, 0, linearScaling, 1, 8, monocle.Width, monocle.Height);
        }

        icons[2] = linearScaling;

        // Frame 3: nearest scaling icon.
        Sprite nearestScaling = new(0, 0);
        nearestScaling.DisableTransformLayer();
        ImageOps.Copy(background, nearestScaling);
        Sprite nearestCreature = new(linearCreature.Width, linearCreature.Height);
        nearestCreature.SetPosition(linearCreature.OffsetX, linearCreature.OffsetY);
        ImageOps.ResizeImage(creature, nearestCreature);
        ImageOps.Blit(nearestCreature, 0, 0, nearestScaling, 14, 10, linearCreature.Width, 48);
        if (monocle.Width > 0 && monocle.Height > 0)
        {
            ImageOps.Blit(monocle, 0, 0, nearestScaling, 1, 8, monocle.Width, monocle.Height);
        }

        icons[3] = nearestScaling;
        return icons;
    }

    private List<Sprite>? BuildEmptyPolButton()
    {
        // game_assets.cpp:4927-4970.
        IcnSpriteFile? file = GetFile(IcnFiles.XCmpBtn);
        if (file is null || file.Count < 8)
        {
            return null;
        }

        Sprite released = file.Sprites[6].Clone();
        ImageOps.SetPixel(released, 8, 7, ButtonFillingColor(true, true));
        Sprite pressed = file.Sprites[7].Clone();
        ImageOps.SetPixel(pressed, 90, 5, ButtonFillingColor(false, true));
        return [released, pressed];
    }

    private List<Sprite>? BuildEmptyGuildwellButton()
    {
        // game_assets.cpp:4975-5005.
        IcnSpriteFile? file = GetFile(IcnFiles.WellXtra);
        if (file is null || file.Count < 3)
        {
            return null;
        }

        List<Sprite> result = [];
        for (int i = 0; i < 2; ++i)
        {
            Sprite original = file.Sprites[i];
            Sprite output = new(0, 0);
            if (original.IsSingleLayer)
            {
                output.DisableTransformLayer();
            }

            output.Resize(original.Width - 1, original.Height);
            ImageOps.Copy(original, 0, 0, output, 0, 0, original.Width - 4, original.Height);
            ImageOps.Copy(original, original.Width - 3, 0, output, original.Width - 4, 0, 3, original.Height);
            ImageOps.Fill(output, 3 - i, 2 + i, 55, 14, ButtonFillingColor(i == 0));
            byte borderColor = (byte)(i == 0 ? 38 : 41);
            ImageOps.DrawLine(output, new Core.Geometry.Point(3 - i, 3 + i), new Core.Geometry.Point(4 - i, 2 + i), borderColor);
            ImageOps.SetPixel(output, 5 - (3 * i), 2 + i, borderColor);
            ImageOps.SetPixel(output, 57 - i, 2 + i, borderColor);
            ImageOps.DrawLine(output, new Core.Geometry.Point(26, 1 + i), new Core.Geometry.Point(42, 1 + i), borderColor);
            byte secondBorderColor = (byte)(i == 0 ? 42 : 46);
            ImageOps.DrawLine(output, new Core.Geometry.Point(26, 0 + i), new Core.Geometry.Point(42, 0 + i), secondBorderColor);
            result.Add(output);
        }

        return result;
    }

    /// <summary>
    /// <c>UNIFORMBAK_GOOD</c> / <c>UNIFORMBAK_EVIL</c> (game_assets.cpp:4659-4671): the uniform
    /// dialog background is 246x45, the top half of the BUYBUILD middle piece twice.
    /// </summary>
    private List<Sprite>? BuildUniformBak(bool isEvilInterface)
    {
        IcnSpriteFile? file = GetFile(isEvilInterface ? IcnFiles.BuyBuildEvil : IcnFiles.BuyBuild);
        if (file is null || file.Count < 2)
        {
            return null;
        }

        Sprite original = file.Sprites[1];
        if (original.Width == 0 || original.Height == 0)
        {
            return null;
        }

        Sprite background = new(246, 45);
        background.Reset();
        ImageOps.Copy(original, 0, 0, background, 0, 0, 123, 45);
        ImageOps.Copy(original, 0, 0, background, 123, 0, 123, 45);
        return [background];
    }

    /// <summary>Texts and sources of the generated text buttons (game_assets.cpp).</summary>
    private static bool IsTextButton(string name) =>
        name is IcnFiles.ButtonSmallYesGood or IcnFiles.ButtonSmallYesEvil or IcnFiles.ButtonSmallNoGood or IcnFiles.ButtonSmallNoEvil
            or IcnFiles.ButtonSmallOkayGood or IcnFiles.ButtonSmallOkayEvil or IcnFiles.ButtonSmallCancelGood or IcnFiles.ButtonSmallCancelEvil
            or IcnFiles.UniformGoodOkayButton or IcnFiles.UniformEvilOkayButton or IcnFiles.UniformGoodCancelButton or IcnFiles.UniformEvilCancelButton;

    private List<Sprite>? BuildTextButton(string name)
    {
        bool evil = name is IcnFiles.ButtonSmallYesEvil or IcnFiles.ButtonSmallNoEvil or IcnFiles.ButtonSmallOkayEvil or IcnFiles.ButtonSmallCancelEvil
            or IcnFiles.UniformEvilOkayButton or IcnFiles.UniformEvilCancelButton;

        string emptyButton = evil ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton;
        string text;
        string background;

        if (name is IcnFiles.ButtonSmallYesGood or IcnFiles.ButtonSmallYesEvil)
        {
            text = "YES";
            background = evil ? IcnFiles.UniformBakEvil : IcnFiles.UniformBakGood;
        }
        else if (name is IcnFiles.ButtonSmallNoGood or IcnFiles.ButtonSmallNoEvil)
        {
            text = "NO";
            background = evil ? IcnFiles.UniformBakEvil : IcnFiles.UniformBakGood;
        }
        else if (name is IcnFiles.ButtonSmallOkayGood or IcnFiles.ButtonSmallOkayEvil)
        {
            text = "OKAY";
            background = evil ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak;
        }
        else if (name is IcnFiles.ButtonSmallCancelGood or IcnFiles.ButtonSmallCancelEvil)
        {
            text = "CANCEL";
            background = evil ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak;
        }
        else if (name is IcnFiles.UniformGoodOkayButton or IcnFiles.UniformEvilOkayButton)
        {
            text = "OKAY";
            background = evil ? IcnFiles.UniformBakEvil : IcnFiles.UniformBakGood;
        }
        else
        {
            text = "CANCEL";
            background = evil ? IcnFiles.UniformBakEvil : IcnFiles.UniformBakGood;
        }

        ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite released, out Sprite pressed, text, emptyButton, background);
        return [released, pressed];
    }

    /// <summary>
    /// <c>processICN</c> for <c>ICN::CELLWIN_EVIL</c> (game_assets.cpp:3310-3326): the first 19
    /// frames of <c>CELLWIN</c> recoloured with the combined GOOD_TO_EVIL_INTERFACE + GRAY table.
    /// </summary>
    private List<Sprite>? BuildCellWinEvil()
    {
        IcnSpriteFile? file = GetFile(IcnFiles.CellWin);
        if (file is null || file.Count <= 18)
        {
            return null;
        }

        byte[] palette = PaletteTable.Combine(PaletteId.GoodToEvilInterface, PaletteId.Gray);
        List<Sprite> sprites = new(19);
        for (int i = 0; i < 19; ++i)
        {
            Sprite image = file.Sprites[i].Clone();
            ImageOps.ApplyPalette(image, palette);
            sprites.Add(image);
        }

        return sprites;
    }

    /// <summary>
    /// <c>processICN</c> for <c>GOOD_CAMPAIGN_BUTTONS</c> / <c>EVIL_CAMPAIGN_BUTTONS</c>
    /// (game_assets.cpp:1772-1815). With the original resources the 8 first frames are cut from
    /// <c>CAMPXTRG</c> / <c>CAMPXTRE</c> (shadows removed, corners transparent, background
    /// transparent) and the DIFFICULTY pair is generated; otherwise the five text pairs come from
    /// <see cref="CreateCampaignButtonSet"/>.
    /// </summary>
    private List<Sprite>? BuildCampaignButtons(string name)
    {
        bool isEvil = string.Equals(name, IcnFiles.EvilCampaignButtons, StringComparison.OrdinalIgnoreCase);
        List<Sprite> sprites = [];
        for (int i = 0; i < 10; ++i)
        {
            sprites.Add(new Sprite(0, 0));
        }

        string emptyButton = isEvil ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton;
        string buttonBackground = isEvil ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak;

        if (UseOriginalResources())
        {
            string originalIcnId = isEvil ? IcnFiles.CampXtRe : IcnFiles.CampXtRg;

            // The evil buttons' released state are 2 pixels wider (game_assets.cpp:1781-1782).
            int offsetEvilX = isEvil ? 2 : 0;

            // Remove embedded shadows so that we can generate shadows with our own code later.
            for (int i = 0; i < 8; i += 2)
            {
                Sprite originalReleased = GetImage(originalIcnId, i);
                Sprite released = sprites[i];
                released.Resize(originalReleased.Width - 6 + offsetEvilX, originalReleased.Height - 8);
                released.Reset();
                ImageOps.Copy(originalReleased, 6 - offsetEvilX, 0, released, 0, 0, originalReleased.Width - 1, originalReleased.Height - 8);

                Sprite originalPressed = GetImage(originalIcnId, i + 1);
                Sprite pressed = sprites[i + 1];
                pressed.Resize(originalPressed.Width, originalPressed.Height);
                pressed.Reset();
                ImageOps.Copy(originalPressed, 0, 1, pressed, 0, 1, originalPressed.Width - 1, originalPressed.Height);
                SetButtonCornersTransparent(released);
                ButtonSpriteFactory.MakeTransparentBackground(released, pressed, this, buttonBackground);
            }

            // Generate the DIFFICULTY button because it is not present in the original resources.
            ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite difficultyReleased, out Sprite difficultyPressed, "DIFFICULTY", emptyButton, buttonBackground);
            sprites[8] = difficultyReleased;
            sprites[9] = difficultyPressed;
            return sprites;
        }

        CreateCampaignButtonSet(sprites, emptyButton, buttonBackground);
        return sprites;
    }

    /// <summary>
    /// <c>processICN</c> for <c>POL_CAMPAIGN_BUTTONS</c> (game_assets.cpp:1817-1866). With the
    /// original resources the 8 first frames are rebuilt from <c>X_CMPBTN</c> and the DIFFICULTY
    /// pair is generated; otherwise the five text pairs come from
    /// <see cref="CreateCampaignButtonSet"/>.
    /// </summary>
    private List<Sprite>? BuildPolCampaignButtons()
    {
        List<Sprite> sprites = [];
        for (int i = 0; i < 10; ++i)
        {
            sprites.Add(new Sprite(0, 0));
        }

        if (UseOriginalResources())
        {
            for (int i = 0; i < 8; i += 2)
            {
                Sprite originalReleased = GetImage(IcnFiles.XCmpBtn, i);
                Sprite released = sprites[i];
                released.Resize(originalReleased.Width + 1, originalReleased.Height + 1);
                released.Reset();
                ImageOps.Copy(originalReleased, 0, 0, released, 1, 0, originalReleased.Width, originalReleased.Height);

                Sprite originalPressed = GetImage(IcnFiles.XCmpBtn, i + 1);

                // The released state is missing the darker borders of the pressed state.
                ImageOps.Copy(originalPressed, 0, 0, released, 0, 1, 1, originalPressed.Height);
                ImageOps.Copy(originalPressed, 0, 2, released, 0, originalPressed.Height - 1, 1, 2);
                ImageOps.Copy(originalPressed, 1, originalPressed.Height - 1, released, 1, originalPressed.Height, originalPressed.Width, 1);
                ImageOps.Copy(originalPressed, 0, 2, released, 1, originalPressed.Height, 1, 1);
                ImageOps.Copy(originalReleased, 0, 2, released, 1, originalPressed.Height - 2, 1, 1);
                ImageOps.Copy(originalReleased, 0, 2, released, 2, originalPressed.Height - 1, 1, 1);
                ImageOps.Copy(originalReleased, 0, 2, released, 1, originalPressed.Height - 1, 1, 1);
                ImageOps.Copy(originalReleased, 1, 2, released, 2, originalPressed.Height - 2, 1, 1);

                // Pressed state.
                Sprite pressed = sprites[i + 1];
                pressed.Resize(originalPressed.Width + 1, originalPressed.Height + 1);
                pressed.Reset();
                ImageOps.Copy(originalPressed, 0, 0, pressed, 0, 1, originalPressed.Width, originalPressed.Height);

                // The pressed state has an incomplete lower left corner.
                ImageOps.Copy(originalPressed, 0, 2, pressed, 0, originalPressed.Height - 1, 1, 2);
                ImageOps.Copy(originalPressed, 0, 2, pressed, 1, originalPressed.Height, 1, 1);
                ImageOps.Copy(originalPressed, 1, 2, pressed, 1, originalPressed.Height - 1, 1, 1);
                pressed.SetPosition(0, 0);

                ButtonSpriteFactory.MakeTransparentBackground(released, pressed, this, IcnFiles.StoneBakSmallPol);
            }

            // Generate the DIFFICULTY button as it is not present in the original resources.
            ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite difficultyReleased, out Sprite difficultyPressed, "DIFFICULTY", IcnFiles.EmptyPolButton, IcnFiles.StoneBakSmallPol);
            sprites[8] = difficultyReleased;
            sprites[9] = difficultyPressed;
            return sprites;
        }

        CreateCampaignButtonSet(sprites, IcnFiles.EmptyPolButton, IcnFiles.StoneBakSmallPol);
        return sprites;
    }

    /// <summary><c>createCampaignButtonSet</c> (game_assets.cpp:544-574): the five campaign button text pairs.</summary>
    private void CreateCampaignButtonSet(List<Sprite> sprites, string emptyButtonIcnFileName, string buttonBackgroundIcnFileName)
    {
        string[] untranslatedTexts = ["VIEW INTRO", "RESTART", "OKAY", "CANCEL", "DIFFICULTY"];
        for (int i = 0; i < untranslatedTexts.Length; ++i)
        {
            int icnIndex = 2 * i;
            ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite released, out Sprite pressed, untranslatedTexts[i], emptyButtonIcnFileName, buttonBackgroundIcnFileName);
            sprites[icnIndex] = released;
            sprites[icnIndex + 1] = pressed;
        }
    }

    /// <summary>
    /// <c>processICN</c> for <c>BUTTON_RESET_GOOD/EVIL</c> and <c>BUTTON_START_GOOD/EVIL</c>
    /// (game_assets.cpp:1886-1909).
    /// </summary>
    private List<Sprite>? BuildResetOrStartButton(string name)
    {
        bool isEvil = string.Equals(name, IcnFiles.ButtonResetEvil, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, IcnFiles.ButtonStartEvil, StringComparison.OrdinalIgnoreCase);
        bool isReset = string.Equals(name, IcnFiles.ButtonResetGood, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, IcnFiles.ButtonResetEvil, StringComparison.OrdinalIgnoreCase);

        string emptyButton = isEvil ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton;
        string buttonBackground = isEvil ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak;
        ButtonSpriteFactory.GetTextAdaptedSprite(this, out Sprite released, out Sprite pressed, isReset ? "RESET" : "START", emptyButton, buttonBackground);
        return [released, pressed];
    }

    /// <summary>
    /// <c>processICN</c> for <c>BUTTON_SMALL_EXIT_GOOD/EVIL</c> (game_assets.cpp:1181-1231): with
    /// the original resources the pair is cut from <c>VIEWARMY</c> / <c>VIEWARME</c> frames 3/4
    /// (2 pixel left border and 1 pixel bottom shadow removed, corners transparent), otherwise the
    /// EXIT text button.
    /// </summary>
    private List<Sprite>? BuildButtonSmallExit(string name)
    {
        bool isEvil = string.Equals(name, IcnFiles.ButtonSmallExitEvil, StringComparison.OrdinalIgnoreCase);

        if (UseOriginalResources())
        {
            // /VIEWARMY frame 3/4 is copied as a two-layer sprite: the original has no transform layer.
            string buttonIcnID = isEvil ? IcnFiles.ViewArmE : IcnFiles.ViewArmy;
            Sprite originalReleased = GetImage(buttonIcnID, 3);
            Sprite originalPressed = GetImage(buttonIcnID, 4);
            int originalWidth = originalReleased.Width;
            int originalHeight = originalReleased.Height;
            Sprite released = new(0, 0);
            released.Resize(originalWidth - 2, originalHeight - 1);
            Sprite pressed = new(0, 0);
            pressed.Resize(originalWidth - 2, originalHeight - 1);
            ImageOps.Copy(originalReleased, 2, 0, released, 0, 0, originalWidth - 2, originalHeight - 1);
            ImageOps.Copy(originalPressed, 2, 0, pressed, 0, 0, originalWidth - 2, originalHeight - 1);
            SetButtonCornersTransparent(released);
            SetButtonCornersTransparent(pressed);
            return [released, pressed];
        }

        ButtonSpriteFactory.GetTextAdaptedSprite(
            this,
            out Sprite textReleased,
            out Sprite textPressed,
            "EXIT",
            isEvil ? IcnFiles.EmptyEvilButton : IcnFiles.EmptyGoodButton,
            isEvil ? IcnFiles.StoneBakEvil : IcnFiles.StoneBak);
        return [textReleased, textPressed];
    }

    /// <summary><c>getButtonFillingColor</c> (game_assets.cpp:525-531).</summary>
    private static byte ButtonFillingColor(bool isReleasedState, bool isGoodInterface = true)
    {
        if (isGoodInterface)
        {
            return isReleasedState ? ColorConversionTable.GetColorId(216, 184, 152) : ColorConversionTable.GetColorId(184, 136, 96);
        }

        return isReleasedState ? ColorConversionTable.GetColorId(180, 180, 180) : ColorConversionTable.GetColorId(144, 144, 144);
    }

    private IcnSpriteFile? GetFile(string icnFileName)
    {
        // game_assets.cpp:5922-5939 IsValidICNId(): an invalid id (the default -1 of a Button
        // that has no ICN set, ui_button.h:315-317) returns the shared error image instead of
        // looking anything up. The C# Button leaves the name null, which arrives as "".
        if (string.IsNullOrEmpty(icnFileName))
        {
            return null;
        }

        if (_files.TryGetValue(icnFileName, out IcnSpriteFile? cached))
        {
            return cached;
        }

        IcnSpriteFile? file = null;
        try
        {
            // agg.cpp:118-135: getDataFromAggFile returns an empty vector when the entry is missing.
            byte[] data = _bundle.GetDataFromAggFile(icnFileName);
            if (data.Length > 0)
            {
                file = IcnSpriteFile.TryParse(data);
            }
        }
        catch (InvalidDataException)
        {
            file = null;
        }

        _files[icnFileName] = file;
        return file;
    }
}

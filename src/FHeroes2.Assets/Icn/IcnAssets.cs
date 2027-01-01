using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Localization;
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

        _generated[icnFileName] = result;
        return result;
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

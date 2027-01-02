using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Buttons;

/// <summary>
/// A group of dialog buttons, the equivalent of <c>fheroes2::ButtonGroup</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_button.h:317-394</c>, <c>ui_button.cpp:480-641</c>).
/// </summary>
public sealed class ButtonGroup
{
    private readonly List<ButtonBase> _buttons = [];
    private readonly List<int> _values = [];

    /// <summary>
    /// <c>ButtonGroup( area, buttonTypes )</c> (ui_button.cpp:480-548): the OK/CANCEL/YES/NO
    /// buttons placed inside <paramref name="area"/>.
    /// </summary>
    /// <remarks>
    /// The reference reads the evil interface flag from <c>Settings</c>. The buttons are the
    /// generated ones of the game asset layer: BUTTON_SMALL_YES/NO, UNIFORM_OKAY/CANCEL.
    /// </remarks>
    public ButtonGroup(IcnAssets assets, Rect area, int buttonTypes, bool isEvilInterface = false)
    {
        _assets = assets;

        string yesIcn = isEvilInterface ? IcnFiles.ButtonSmallYesEvil : IcnFiles.ButtonSmallYesGood;
        string noIcn = isEvilInterface ? IcnFiles.ButtonSmallNoEvil : IcnFiles.ButtonSmallNoGood;
        string okayIcn = isEvilInterface ? IcnFiles.UniformEvilOkayButton : IcnFiles.UniformGoodOkayButton;
        string cancelIcn = isEvilInterface ? IcnFiles.UniformEvilCancelButton : IcnFiles.UniformGoodCancelButton;

        const int Yes = 0x0001;
        const int Ok = 0x0002;
        const int No = 0x0004;
        const int Cancel = 0x0008;

        switch (buttonTypes)
        {
            case Yes | No:
            {
                Sprite yesSprite = assets.GetImage(yesIcn, 0);
                Sprite noSprite = assets.GetImage(noIcn, 0);
                int horizontalFreeSpace = area.Width - yesSprite.Width - noSprite.Width;
                int padding = horizontalFreeSpace / 4;

                int offsetX = area.X + padding;
                int offsetY = area.Y + area.Height - yesSprite.Height;
                CreateButton(offsetX, offsetY, yesIcn, 0, 1, Yes);

                offsetX = area.X + area.Width - noSprite.Width - padding;
                offsetY = area.Y + area.Height - noSprite.Height;
                CreateButton(offsetX, offsetY, noIcn, 0, 1, No);
                break;
            }

            case Ok | Cancel:
            {
                Sprite okaySprite = assets.GetImage(okayIcn, 0);
                Sprite cancelSprite = assets.GetImage(cancelIcn, 0);
                int horizontalFreeSpace = area.Width - okaySprite.Width - cancelSprite.Width;
                int padding = horizontalFreeSpace / 4;

                int offsetX = area.X + padding;
                int offsetY = area.Y + area.Height - okaySprite.Height;
                CreateButton(offsetX, offsetY, okayIcn, 0, 1, Ok);

                offsetX = area.X + area.Width - cancelSprite.Width - padding;
                offsetY = area.Y + area.Height - cancelSprite.Height;
                CreateButton(offsetX, offsetY, cancelIcn, 0, 1, Cancel);
                break;
            }

            case Ok:
            {
                Sprite okaySprite = assets.GetImage(okayIcn, 0);
                int offsetX = area.X + ((area.Width - okaySprite.Width) / 2);
                int offsetY = area.Y + area.Height - okaySprite.Height;
                CreateButton(offsetX, offsetY, okayIcn, 0, 1, Ok);
                break;
            }

            case Cancel:
            {
                Sprite cancelSprite = assets.GetImage(cancelIcn, 0);
                int offsetX = area.X + ((area.Width - cancelSprite.Width) / 2);
                int offsetY = area.Y + area.Height - cancelSprite.Height;
                CreateButton(offsetX, offsetY, cancelIcn, 0, 1, Cancel);
                break;
            }
        }
    }

    /// <summary>
    /// The default constructor <c>ButtonGroup()</c> (ui_button.h:325): an empty group that the
    /// caller fills with <see cref="CreateButton(int, int, string, int, int, int)"/>
    /// (game_newgame.cpp:435-439).
    /// </summary>
    public ButtonGroup(IcnAssets assets)
    {
        _assets = assets;
    }

    /// <summary><c>ButtonGroup( texts )</c> (ui_button.cpp:550-561): text buttons on stone backgrounds.</summary>
    public ButtonGroup(IcnAssets assets, IReadOnlyList<string> texts, bool isEvilInterface = false)
    {
        _assets = assets;
        List<Sprite> sprites = ButtonSpriteFactory.MakeSymmetricBackgroundSprites(assets, texts, isEvilInterface, 86);
        for (int i = 0; i < texts.Count; ++i)
        {
            CreateButton(0, 0, sprites[i * 2], sprites[i * 2 + 1], i);
        }
    }

    /// <summary><c>ButtonGroup( icnID )</c> (ui_button.cpp:563-570): released/pressed pairs from an ICN.</summary>
    public ButtonGroup(IcnAssets assets, string icnFileName)
    {
        _assets = assets;
        int buttonCount = assets.GetImageCount(icnFileName) / 2;
        for (int i = 0; i < buttonCount; ++i)
        {
            CreateButton(0, 0, icnFileName, i * 2, (i * 2) + 1, i);
        }
    }

    private readonly IcnAssets _assets;

    public int ButtonsCount => _buttons.Count;

    public ButtonBase Button(int id) => _buttons[id];

    public void CreateButton(int offsetX, int offsetY, string icnFileName, int releasedIndex, int pressedIndex, int returnValue)
    {
        _buttons.Add(new Button(_assets, offsetX, offsetY, icnFileName, releasedIndex, pressedIndex));
        _values.Add(returnValue);
    }

    public void CreateButton(int offsetX, int offsetY, Sprite released, Sprite pressed, int returnValue)
    {
        _buttons.Add(new ButtonSprite(offsetX, offsetY, released, pressed));
        _values.Add(returnValue);
    }

    public void CreateButton(ButtonBase button, int returnValue)
    {
        _buttons.Add(button);
        _values.Add(returnValue);
    }

    /// <summary><c>ButtonGroup::draw</c> (ui_button.h:338-343).</summary>
    public void Draw(Sprite output)
    {
        foreach (ButtonBase button in _buttons)
        {
            button.Draw(output);
        }
    }

    /// <summary><c>ButtonGroup::drawShadows</c> (ui_button.h:346-351).</summary>
    public void DrawShadows(Sprite output)
    {
        foreach (ButtonBase button in _buttons)
        {
            button.DrawShadow(output);
        }
    }

    public void Disable()
    {
        foreach (ButtonBase button in _buttons)
        {
            button.Disable();
        }
    }

    public void Enable()
    {
        foreach (ButtonBase button in _buttons)
        {
            button.Enable();
        }
    }
}

/// <summary>
/// Disables a button for the scope of an operation and restores it afterwards, the equivalent
/// of <c>fheroes2::ButtonRestorer</c> (ui_button.h:398-411, ui_button.cpp:643-665).
/// </summary>
public sealed class ButtonRestorer : IDisposable
{
    private readonly ButtonBase _button;
    private readonly bool _isEnabled;

    private readonly Sprite _display;

    public ButtonRestorer(ButtonBase button, Sprite display)
    {
        _button = button;
        _display = display;
        _isEnabled = button.IsEnabled;
        if (_isEnabled)
        {
            _button.Disable();
            _button.Draw(_display);
        }
    }

    public void Dispose()
    {
        if (_isEnabled)
        {
            _button.Enable();
            _button.Draw(_display);
        }
    }
}

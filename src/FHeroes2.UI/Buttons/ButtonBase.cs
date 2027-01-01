using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Buttons;

/// <summary>
/// Base class of the dialog buttons, the equivalent of <c>fheroes2::ButtonBase</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_button.h:44-221</c>).
/// </summary>
public abstract class ButtonBase : ActionObject
{
    private int _offsetX;
    private int _offsetY;
    private Rect _areaPressed;
    private Rect _areaReleased;
    private bool _isPressed;
    private bool _isEnabled = true;
    private bool _isVisible = true;

    private Sprite? _disabledSprite;
    private Sprite? _disabledSource;

    protected ButtonBase()
    {
    }

    protected ButtonBase(int offsetX, int offsetY)
    {
        _offsetX = offsetX;
        _offsetY = offsetY;
    }

    public bool IsEnabled => _isEnabled;

    public bool IsDisabled => !_isEnabled;

    public bool IsPressed => _isPressed;

    public bool IsReleased => !_isPressed;

    public bool IsVisible => _isVisible;

    public bool IsHidden => !_isVisible;

    /// <summary><c>area()</c> (ui_button.h:180-183): the pressed or released rectangle.</summary>
    public Rect Area => _isPressed ? _areaPressed : _areaReleased;

    public bool Press()
    {
        if (!IsEnabled)
        {
            return false;
        }

        _isPressed = true;
        NotifySubscriber();
        return true;
    }

    public bool Release()
    {
        if (!IsEnabled)
        {
            return false;
        }

        _isPressed = false;
        NotifySubscriber();
        return true;
    }

    public void Enable()
    {
        _isEnabled = true;
        NotifySubscriber();
        UpdateReleasedArea();
    }

    public void Disable()
    {
        _isEnabled = false;
        _isPressed = false; // a button can't be disabled and pressed
        NotifySubscriber();
        UpdateReleasedArea();
    }

    public void Show()
    {
        _isVisible = true;
        NotifySubscriber();
    }

    public void Hide()
    {
        _isVisible = false;
        NotifySubscriber();
    }

    public void SetPosition(int offsetX, int offsetY)
    {
        _areaPressed = _areaPressed with { X = _areaPressed.X + (offsetX - _offsetX), Y = _areaPressed.Y + (offsetY - _offsetY) };
        _areaReleased = _areaReleased with { X = _areaReleased.X + (offsetX - _offsetX), Y = _areaReleased.Y + (offsetY - _offsetY) };

        _offsetX = offsetX;
        _offsetY = offsetY;
    }

    /// <summary><c>ButtonBase::draw( Image &amp; )</c> (ui_button.cpp:376-393).</summary>
    public bool Draw(Sprite output)
    {
        if (!IsVisible)
        {
            return false;
        }

        if (IsPressed)
        {
            Sprite pressed = GetPressed();
            ImageOps.Blit(pressed, output, _areaPressed);
        }
        else
        {
            Sprite sprite = IsEnabled ? GetReleased() : GetDisabled();
            ImageOps.Blit(sprite, output, _areaReleased);
        }

        return true;
    }

    /// <summary><c>ButtonBase::drawShadow( Image &amp; )</c> (ui_button.cpp:395-401).</summary>
    public void DrawShadow(Sprite output)
    {
        Point buttonPoint = Area.Position;
        ImageOps.AddGradientShadow(GetReleased(), output, buttonPoint, new Point(-5, 5));
    }

    /// <summary><c>ButtonBase::drawOnPress</c> (ui_button.cpp:403-419).</summary>
    public bool DrawOnPress(Sprite output)
    {
        if (IsPressed)
        {
            return false;
        }

        if (!Press())
        {
            return false;
        }

        if (IsVisible)
        {
            Draw(output);
        }

        return true;
    }

    /// <summary><c>ButtonBase::drawOnRelease</c> (ui_button.cpp:421-437).</summary>
    public bool DrawOnRelease(Sprite output)
    {
        if (!IsPressed)
        {
            return false;
        }

        if (!Release())
        {
            return false;
        }

        if (IsVisible)
        {
            Draw(output);
        }

        return true;
    }

    public bool DrawOnState(bool isPressedState, Sprite output) =>
        isPressedState ? DrawOnPress(output) : DrawOnRelease(output);

    /// <summary><c>ButtonBase::_getDisabled</c> (ui_button.cpp:439-449): the released sprite darkened.</summary>
    protected virtual Sprite GetDisabled()
    {
        Sprite sprite = GetReleased();
        if (_disabledSprite is null || !ReferenceEquals(_disabledSource, sprite))
        {
            _disabledSource = sprite;
            Sprite copy = sprite.Clone();
            ImageOps.ApplyPalette(copy, PaletteId.Darkening);
            _disabledSprite = copy;
        }

        return _disabledSprite;
    }

    protected abstract Sprite GetPressed();

    protected abstract Sprite GetReleased();

    protected void UpdateButtonAreas()
    {
        UpdatePressedArea();
        UpdateReleasedArea();
    }

    private void UpdatePressedArea()
    {
        Sprite pressed = GetPressed();
        _areaPressed = new Rect(_offsetX + pressed.OffsetX, _offsetY + pressed.OffsetY, pressed.Width, pressed.Height);
    }

    private void UpdateReleasedArea()
    {
        Sprite released = IsEnabled ? GetReleased() : GetDisabled();
        _areaReleased = new Rect(_offsetX + released.OffsetX, _offsetY + released.OffsetY, released.Width, released.Height);
    }
}

/// <summary>
/// A button made of two sprites from an ICN file, the equivalent of <c>fheroes2::Button</c>
/// (ui_button.h:223-268, ui_button.cpp:451-459).
/// </summary>
public sealed class Button : ButtonBase
{
    private readonly IcnAssets _assets;
    private string? _icnFileName;
    private int _releasedIndex;
    private int _pressedIndex;

    public Button(IcnAssets assets, int offsetX = 0, int offsetY = 0)
        : base(offsetX, offsetY)
    {
        _assets = assets;
    }

    public Button(IcnAssets assets, int offsetX, int offsetY, string icnFileName, int releasedIndex, int pressedIndex)
        : base(offsetX, offsetY)
    {
        _assets = assets;
        _icnFileName = icnFileName;
        _releasedIndex = releasedIndex;
        _pressedIndex = pressedIndex;
        UpdateButtonAreas();
    }

    public void SetIcnInfo(string icnFileName, int releasedIndex, int pressedIndex)
    {
        _icnFileName = icnFileName;
        _releasedIndex = releasedIndex;
        _pressedIndex = pressedIndex;
        UpdateButtonAreas();
    }

    public void SetIcnIndexes(int releasedIndex, int pressedIndex)
    {
        _releasedIndex = releasedIndex;
        _pressedIndex = pressedIndex;
        UpdateButtonAreas();
    }

    protected override Sprite GetPressed() => _assets.GetImage(_icnFileName ?? string.Empty, _pressedIndex);

    protected override Sprite GetReleased() => _assets.GetImage(_icnFileName ?? string.Empty, _releasedIndex);
}

/// <summary>
/// A button made of custom sprites, the equivalent of <c>fheroes2::ButtonSprite</c>
/// (ui_button.h:271-315, ui_button.cpp:461-478).
/// </summary>
public sealed class ButtonSprite : ButtonBase
{
    private Sprite _released = new(0, 0);
    private Sprite _pressed = new(0, 0);
    private Sprite _disabled = new(0, 0);

    public ButtonSprite(int offsetX = 0, int offsetY = 0)
        : base(offsetX, offsetY)
    {
    }

    public ButtonSprite(int offsetX, int offsetY, Sprite released, Sprite pressed, Sprite? disabled = null)
        : base(offsetX, offsetY)
    {
        _released = released;
        _pressed = pressed;
        _disabled = disabled ?? new Sprite(0, 0);
        UpdateButtonAreas();
    }

    public void SetSprite(Sprite released, Sprite pressed, Sprite? disabled = null)
    {
        _released = released;
        _pressed = pressed;
        _disabled = disabled ?? new Sprite(0, 0);
        UpdateButtonAreas();
    }

    protected override Sprite GetPressed() => _pressed;

    protected override Sprite GetReleased() => _released;

    protected override Sprite GetDisabled() => _disabled.Width == 0 || _disabled.Height == 0 ? base.GetDisabled() : _disabled;
}

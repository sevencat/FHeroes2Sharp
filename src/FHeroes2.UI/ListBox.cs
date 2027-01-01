using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Timing;
using FHeroes2.UI.Buttons;

namespace FHeroes2.UI;

/// <summary>
/// Input abstraction of the list box event loop, the equivalent of the <c>LocalEvent</c> queries
/// used by <c>ListBox::QueueEventProcessing</c> (<c>interface_list.h:357-582</c>). The concrete
/// implementation is the SDL event layer; tests use their own implementation.
/// </summary>
public interface IListEventSource
{
    bool IsMouseLeftButtonPressedAndHeldInArea(Rect area);

    bool IsKeyPressed(int key);

    bool MouseClickLeft(Rect area);

    bool IsMouseWheelUpInArea(Rect area);

    bool IsMouseWheelDownInArea(Rect area);

    bool IsMouseLeftButtonPressedInArea(Rect area);

    bool IsMouseRightButtonPressedInArea(Rect area);

    bool IsDragInProgress();

    void RegisterDrag();

    bool MouseLongPressLeft(Rect area);

    Point MouseCursorPos { get; }
}

/// <summary>
/// The base class of the list boxes, the equivalent of <c>Interface::ListBasic</c>
/// (fheroes2 <c>src/fheroes2/gui/interface_list.h:35-52</c>).
/// </summary>
public abstract class ListBasic
{
    protected int CurrentIdInternal = -1;
    protected int TopIdInternal = -1;

    /// <summary><c>getTopId()</c> (interface_list.h:43-46).</summary>
    public int TopId => TopIdInternal;

    public abstract bool IsNeedRedraw();

    public abstract void Redraw();

    public abstract bool QueueEventProcessing();
}

/// <summary>
/// The scrollable list of items, the equivalent of <c>Interface::ListBox&lt;Item&gt;</c>
/// (fheroes2 <c>src/fheroes2/gui/interface_list.h:54-666</c>). The template subclasses override the
/// abstract <c>RedrawItem</c>/<c>RedrawBackground</c>/<c>Action*</c> members; the list state
/// machine, the scrollbar and the keyboard/mouse handling are identical to the reference.
/// </summary>
/// <remarks>
/// <c>SetListContent( std::vector&lt;Item&gt; &amp; )</c> keeps a pointer to the caller's vector;
/// the C# version keeps the same <c>List&lt;Item&gt;</c> instance so both sides share it
/// (<c>RemoveSelected</c> erases from it). The reference's <c>QueueEventProcessing</c> reads the
/// <c>LocalEvent</c> singleton; the C# version takes the same queries through
/// <see cref="IListEventSource"/> as <c>_listEvents</c> set by <see cref="SetEventSource"/> (the
/// game sets it to the SDL event layer; when null no input is processed).
/// <para>
/// C# note: the reference has <c>SetCurrent( size_t )</c> and <c>SetCurrent( const Item &amp; )</c>
/// (interface_list.h:259-266 and 308-319). After instantiation with an integral <c>Item</c> both
/// overloads have the same signature <c>SetCurrent( int )</c> in C#, and C# overload resolution
/// prefers the non-generic one, so <c>SetCurrent( item )</c> cannot be called for such lists.
/// The game's list item types are classes or structs, where the two overloads stay distinct.
/// </para>
/// </remarks>
public abstract class ListBox<T> : ListBasic
{
    protected bool NeedRedrawInternal;

    protected Rect RtAreaItems;

    protected Button PgUpButton;
    protected Button PgDnButton;

    protected Scrollbar ScrollbarField = new();

    private List<T>? _content;
    private int _maxItems;

    private Point _ptRedraw;
    private Point _dragStartPos;

    private bool _useHotkeys = true;
    private bool _updateScrollbar;
    private bool _lockClick;
    private bool _doubleClicked;

    private readonly TimeDelay _delayBeforeFirstUpdatePgUp = new(500);
    private readonly TimeDelay _delayBetweenUpdatePgUp = new(100);
    private readonly TimeDelay _delayBeforeFirstUpdatePgDn = new(500);
    private readonly TimeDelay _delayBetweenUpdatePgDn = new(100);

    protected ListBox(IcnAssets assets, Point pt = default)
    {
        _ptRedraw = pt;
        PgUpButton = new Button(assets);
        PgDnButton = new Button(assets);
    }

    /// <summary><c>TimedEventValidator::isDelayPassed</c> (ui_button.h:384-392): an auto-repeat
    /// timer that fires 500 ms after the press and then every 100 ms (the pg-up / pg-down buttons
    /// of the list).</summary>
    private bool TimedButtonDelayPassed(bool isPressed, TimeDelay delayBeforeFirstUpdate, TimeDelay delayBetweenUpdate)
    {
        if (delayBeforeFirstUpdate.IsPassed() && delayBetweenUpdate.IsPassed() && isPressed)
        {
            delayBetweenUpdate.Reset();
            return true;
        }

        return false;
    }

    /// <summary>The source of mouse/keyboard queries (see remarks).</summary>
    public IListEventSource? ListEvents { get; set; }

    public void SetEventSource(IListEventSource? events) => ListEvents = events;

    /// <summary><c>isDoubleClicked()</c>: the last processed mouse click was on the current item.</summary>
    public bool IsDoubleClicked() => _doubleClicked;

    /// <summary><c>RedrawItem</c> (interface_list.h:68).</summary>
    public abstract void RedrawItem(T item, int ox, int oy, bool current);

    /// <summary><c>RedrawBackground</c> (interface_list.h:69).</summary>
    public abstract void RedrawBackground(Point position);

    /// <summary><c>ActionCurrentUp</c> (interface_list.h:71).</summary>
    public abstract void ActionCurrentUp();

    /// <summary><c>ActionCurrentDn</c> (interface_list.h:72).</summary>
    public abstract void ActionCurrentDn();

    /// <summary><c>ActionListDoubleClick</c> (interface_list.h:74, 83-86).</summary>
    public abstract void ActionListDoubleClick(T item);

    /// <summary><c>ActionListSingleClick</c> (interface_list.h:75, 88-91).</summary>
    public abstract void ActionListSingleClick(T item);

    /// <summary><c>ActionListPressRight</c> (interface_list.h:76, 93-96).</summary>
    public abstract void ActionListPressRight(T item);

    /// <summary><c>ActionListLongPress</c> (interface_list.h:78-81): does nothing by default.</summary>
    public virtual void ActionListLongPress(T item)
    {
    }

    /// <summary><c>ActionListDoubleClick( item, mousePos, itemOffsetX, itemOffsetY )</c> (interface_list.h:83-86).</summary>
    public virtual void ActionListDoubleClick(T item, Point mousePos, int itemOffsetX, int itemOffsetY) => ActionListDoubleClick(item);

    /// <summary><c>ActionListSingleClick( item, mousePos, itemOffsetX, itemOffsetY )</c> (interface_list.h:88-91).</summary>
    public virtual void ActionListSingleClick(T item, Point mousePos, int itemOffsetX, int itemOffsetY) => ActionListSingleClick(item);

    /// <summary><c>ActionListPressRight( item, mousePos, itemOffsetX, itemOffsetY )</c> (interface_list.h:93-96).</summary>
    public virtual void ActionListPressRight(T item, Point mousePos, int itemOffsetX, int itemOffsetY) => ActionListPressRight(item);

    /// <summary><c>ActionListCursor</c> (interface_list.h:98-101): returns false by default.</summary>
    public virtual bool ActionListCursor(T item, Point cursor) => false;

    /// <summary><c>SetTopLeft</c> (interface_list.h:103-106).</summary>
    public void SetTopLeft(Point tl) => _ptRedraw = tl;

    /// <summary><c>SetScrollButtonUp</c> (interface_list.h:108-112).</summary>
    public void SetScrollButtonUp(string icnFileName, int index1, int index2, Point pos)
    {
        PgUpButton.SetIcnInfo(icnFileName, index1, index2);
        PgUpButton.SetPosition(pos.X, pos.Y);
    }

    /// <summary><c>SetScrollButtonDn</c> (interface_list.h:114-118).</summary>
    public void SetScrollButtonDn(string icnFileName, int index1, int index2, Point pos)
    {
        PgDnButton.SetIcnInfo(icnFileName, index1, index2);
        PgDnButton.SetPosition(pos.X, pos.Y);
    }

    /// <summary><c>setScrollBarArea</c> (interface_list.h:120-123).</summary>
    public void SetScrollBarArea(Rect area) => ScrollbarField.SetArea(area);

    /// <summary><c>setScrollBarImage( Image )</c> (interface_list.h:125-128).</summary>
    public void SetScrollBarImage(Sprite image) => ScrollbarField.SetImage(image);

    /// <summary><c>updateScrollBarImage</c> (interface_list.h:135-142).</summary>
    public void UpdateScrollBarImage()
    {
        int scrollBarWidth = ScrollbarField.Width;

        SetScrollBarImage(Scrollbar.GenerateScrollbarSlider(ScrollbarField.Sprite, false, ScrollbarField.Area.Height, VisibleItemCount(), _size(),
            new Rect(0, 0, scrollBarWidth, 8), new Rect(0, 7, scrollBarWidth, 8)));
        ScrollbarField.MoveToIndex(TopIdInternal);
    }

    /// <summary><c>GetScrollbar()</c> (interface_list.h:144-147).</summary>
    public Scrollbar GetScrollbar() => ScrollbarField;

    /// <summary><c>SetAreaMaxItems</c> (interface_list.h:149-153).</summary>
    public void SetAreaMaxItems(int maxValue)
    {
        _maxItems = maxValue;
        Reset();
    }

    /// <summary><c>SetAreaItems</c> (interface_list.h:155-158).</summary>
    public void SetAreaItems(Rect rt) => RtAreaItems = rt;

    /// <summary><c>SetListContent</c> (interface_list.h:160-168): the list keeps a reference to <paramref name="list"/>.</summary>
    public void SetListContent(List<T> list)
    {
        _content = list;
        Reset();

        if (IsValid())
        {
            CurrentIdInternal = 0;
        }
    }

    /// <summary><c>Reset</c> (interface_list.h:170-185).</summary>
    public void Reset()
    {
        if (_content is null || _content.Count == 0)
        {
            // Empty content. It is non-initialized array, initialize it.
            CurrentIdInternal = -1;
            TopIdInternal = -1;
            ScrollbarField.SetRange(0, 0);
        }
        else
        {
            CurrentIdInternal = -1; // no selection
            TopIdInternal = 0;

            int newMaxValue = Math.Max(_size() - _maxItems, 0);
            ScrollbarField.SetRange(0, newMaxValue);
        }
    }

    /// <summary><c>DisableHotkeys</c> (interface_list.h:187-190).</summary>
    public void DisableHotkeys(bool f) => _useHotkeys = !f;

    /// <summary><c>Redraw</c> (interface_list.h:192-211).</summary>
    public override void Redraw()
    {
        NeedRedrawInternal = false;

        RedrawBackground(_ptRedraw);

        PgUpButton.Draw(_display);
        PgDnButton.Draw(_display);
        ScrollbarField.Redraw(_display);

        Verify(); // reset values if they are wrong

        if (IsValid())
        {
            // we have something to display
            int id = TopIdInternal;
            int end = (TopIdInternal + _maxItems) > _size() ? _size() - TopIdInternal : TopIdInternal + _maxItems;
            for (; id < end; ++id)
            {
                RedrawItem(_content![id], RtAreaItems.X, RtAreaItems.Y + (id - TopIdInternal) * RtAreaItems.Height / _maxItems, id == CurrentIdInternal);
            }
        }
    }

    /// <summary>
    /// The display the list draws its control sprites on (the reference uses
    /// <c>Display::instance()</c>). Set by the screen layer; defaults to a 640×480 buffer.
    /// </summary>
    public Sprite Display { get; set; } = new(640, 480);

    private Sprite _display => Display;

    /// <summary><c>IsValid</c> (interface_list.h:213-216).</summary>
    public bool IsValid() =>
        _content is not null && _content.Count != 0 && TopIdInternal >= 0 && TopIdInternal < _size() && CurrentIdInternal < _size() && _maxItems > 0;

    /// <summary><c>IsNeedRedraw</c> (interface_list.h:218-221).</summary>
    public override bool IsNeedRedraw() => NeedRedrawInternal;

    /// <summary><c>GetCurrent</c> (interface_list.h:223-226): always call this function only after IsValid().</summary>
    public T GetCurrent() => _content![CurrentIdInternal];

    /// <summary><c>getCurrentId</c> (interface_list.h:228-231).</summary>
    public int GetCurrentId() => CurrentIdInternal;

    /// <summary><c>GetFromPosition</c> (interface_list.h:233-257).</summary>
    public T? GetFromPosition(Point mp)
    {
        Verify();
        if (!IsValid())
        {
            return default;
        }

        if (mp.Y < RtAreaItems.Y || mp.Y >= RtAreaItems.Y + RtAreaItems.Height)
        {
            // Out of boundaries.
            return default;
        }

        if (mp.X < RtAreaItems.X || mp.X >= RtAreaItems.X + RtAreaItems.Width)
        {
            // Out of boundaries.
            return default;
        }

        int id = (mp.Y - RtAreaItems.Y) * _maxItems / RtAreaItems.Height;
        if (TopIdInternal + id >= _size())
        {
            // Out of items.
            return default;
        }

        return _content![TopIdInternal + id];
    }

    /// <summary><c>SetCurrent( size_t posId )</c> (interface_list.h:259-266).</summary>
    public void SetCurrent(int posId)
    {
        if (posId >= 0 && posId < _content!.Count)
        {
            CurrentIdInternal = posId;
        }

        SetCurrentVisible();
    }

    /// <summary><c>SetCurrentVisible</c> (interface_list.h:268-290).</summary>
    public void SetCurrentVisible()
    {
        Verify();

        if (!IsValid())
        {
            Reset();
            return;
        }

        if (CurrentIdInternal >= 0 && (TopIdInternal > CurrentIdInternal || TopIdInternal + _maxItems <= CurrentIdInternal))
        {
            // out of view
            if (TopIdInternal > CurrentIdInternal)
            {
                // Scroll up, put current id on top.
                TopIdInternal = CurrentIdInternal;
            }
            else if (TopIdInternal + _maxItems <= CurrentIdInternal)
            {
                // Scroll down, put current id at bottom.
                TopIdInternal = CurrentIdInternal + 1 - _maxItems;
            }
        }

        UpdateScrollbarRange();
        ScrollbarField.MoveToIndex(TopIdInternal);
    }

    /// <summary><c>setTopVisibleItem</c> (interface_list.h:292-306).</summary>
    public void SetTopVisibleItem(int topId)
    {
        Verify();

        if (!IsValid())
        {
            Reset();
            return;
        }

        TopIdInternal = Math.Max(0, Math.Min(topId, _size() - _maxItems));

        UpdateScrollbarRange();
        ScrollbarField.MoveToIndex(TopIdInternal);
    }

    /// <summary>
    /// <c>SetCurrent( const Item &amp; item )</c> (interface_list.h:308-319): selects the given
    /// item; a missing item calls <c>Reset()</c> (selection cleared, top back to 0) and then
    /// <c>SetCurrentVisible()</c>, which leaves the list valid and unselected.
    /// </summary>
    public void SetCurrent(T item)
    {
        int pos = _content is null ? -1 : _content.IndexOf(item);
        if (pos < 0)
        {
            Reset();
        }
        else
        {
            CurrentIdInternal = pos;
        }

        SetCurrentVisible();
    }

    /// <summary><c>RemoveSelected</c> (interface_list.h:321-339).</summary>
    public void RemoveSelected()
    {
        if (_content is not null && CurrentIdInternal >= 0 && CurrentIdInternal < _size())
        {
            _content.RemoveAt(CurrentIdInternal);

            if (CurrentIdInternal < TopIdInternal && TopIdInternal > 0)
            {
                // The removed item is upper than the list top - reduce the top position.
                --TopIdInternal;
            }

            if (CurrentIdInternal >= _size())
            {
                // The removed item is the last in the list - reduce the current position.
                --CurrentIdInternal;
            }

            // List item is removed, so we need to redraw the list.
            NeedRedrawInternal = true;
        }
    }

    /// <summary><c>isSelected</c> (interface_list.h:341-344).</summary>
    public bool IsSelected() => IsValid() && CurrentIdInternal >= 0;

    /// <summary><c>Unselect</c> (interface_list.h:346-355).</summary>
    public void Unselect()
    {
        Verify();
        if (IsValid())
        {
            CurrentIdInternal = -1;

            // List item is unselected, so we need to redraw the list with no selected elements.
            NeedRedrawInternal = true;
        }
    }

    /// <summary><c>QueueEventProcessing</c> (interface_list.h:357-582).</summary>
    public override bool QueueEventProcessing()
    {
        IListEventSource? events = ListEvents;
        if (events is null)
        {
            // No SDL event layer attached: nothing to process (the reference reads LocalEvent::Get()).
            return false;
        }

        IListEventSource le = events;
        _doubleClicked = false;

        PgUpButton.DrawOnState(le.IsMouseLeftButtonPressedAndHeldInArea(PgUpButton.Area), _display);
        PgDnButton.DrawOnState(le.IsMouseLeftButtonPressedAndHeldInArea(PgDnButton.Area), _display);

        if (!IsValid())
        {
            return false;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_PAGE_UP))
        {
            SetCurrentVisible();
            if (TopIdInternal > 0)
            {
                NeedRedrawInternal = true;

                int prevTop = TopIdInternal;
                if (TopIdInternal > _maxItems)
                {
                    TopIdInternal -= _maxItems;
                }
                else
                {
                    TopIdInternal = 0;
                }

                UpdateScrollbarRange();
                ScrollbarField.MoveToIndex(TopIdInternal);
                CurrentIdInternal = Math.Clamp(CurrentIdInternal - (prevTop - TopIdInternal), TopIdInternal, _lastVisibleId());
            }
            else if (CurrentIdInternal != 0)
            {
                // The view is at the top of the list, but selection isn't
                CurrentIdInternal = 0;
                NeedRedrawInternal = true;
            }

            return true;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_PAGE_DOWN))
        {
            SetCurrentVisible();
            if (TopIdInternal + _maxItems < _size())
            {
                NeedRedrawInternal = true;

                int prevTop = TopIdInternal;
                TopIdInternal += _maxItems;
                if (TopIdInternal + _maxItems >= _size())
                {
                    TopIdInternal = _size() - _maxItems;
                }

                UpdateScrollbarRange();
                ScrollbarField.MoveToIndex(TopIdInternal);
                CurrentIdInternal = Math.Clamp(CurrentIdInternal + (TopIdInternal - prevTop), TopIdInternal, _lastVisibleId());
            }
            else if (CurrentIdInternal < _size() - 1)
            {
                // The view is at the bottom of the list, but the selection isn't
                CurrentIdInternal = _size() - 1;
                NeedRedrawInternal = true;
            }

            return true;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_UP) && CurrentIdInternal > 0)
        {
            NeedRedrawInternal = true;

            --CurrentIdInternal;
            SetCurrentVisible();
            ActionCurrentUp();

            return true;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_DOWN) && CurrentIdInternal + 1 < _size())
        {
            NeedRedrawInternal = true;

            ++CurrentIdInternal;
            SetCurrentVisible();
            ActionCurrentDn();

            return true;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_HOME) && (TopIdInternal > 0 || CurrentIdInternal > 0))
        {
            NeedRedrawInternal = true;

            TopIdInternal = 0;
            CurrentIdInternal = TopIdInternal;

            UpdateScrollbarRange();
            ScrollbarField.MoveToIndex(TopIdInternal);

            return true;
        }

        if (_useHotkeys && le.IsKeyPressed((int)Core.Input.Keys.KEY_END) && (TopIdInternal + _maxItems < _size() || CurrentIdInternal < _lastVisibleId()))
        {
            NeedRedrawInternal = true;

            TopIdInternal = Math.Max(0, _size() - _maxItems);
            CurrentIdInternal = _size() - 1;

            UpdateScrollbarRange();
            ScrollbarField.MoveToIndex(TopIdInternal);

            return true;
        }

        if ((le.MouseClickLeft(PgUpButton.Area) || le.IsMouseWheelUpInArea(RtAreaItems) || le.IsMouseWheelUpInArea(ScrollbarField.Area)
                || TimedButtonDelayPassed(PgUpButton.IsPressed, _delayBeforeFirstUpdatePgUp, _delayBetweenUpdatePgUp))
            && TopIdInternal > 0)
        {
            NeedRedrawInternal = true;

            --TopIdInternal;
            ScrollbarField.Backward();

            return true;
        }

        if ((le.MouseClickLeft(PgDnButton.Area) || le.IsMouseWheelDownInArea(RtAreaItems) || le.IsMouseWheelDownInArea(ScrollbarField.Area)
                || TimedButtonDelayPassed(PgDnButton.IsPressed, _delayBeforeFirstUpdatePgDn, _delayBetweenUpdatePgDn))
            && TopIdInternal + _maxItems < _size())
        {
            NeedRedrawInternal = true;

            ++TopIdInternal;
            ScrollbarField.Forward();

            return true;
        }

        if (!_lockClick && le.MouseLongPressLeft(RtAreaItems))
        {
            Point mousePos = le.MouseCursorPos;
            int id = (mousePos.Y - RtAreaItems.Y) * _maxItems / RtAreaItems.Height + TopIdInternal;
            if ((long)(id + 1) <= _content!.Count)
            {
                ActionListLongPress(_content[id]); // id is always >= 0
            }

            return true;
        }

        if (le.IsMouseLeftButtonPressedInArea(ScrollbarField.Area) || le.IsMouseLeftButtonPressedInArea(RtAreaItems))
        {
            Point mousePosition = le.MouseCursorPos;

            int prevScrollbarX = ScrollbarField.X;
            int prevScrollbarY = ScrollbarField.Y;

            UpdateScrollbarRange();

            if (le.IsMouseLeftButtonPressedInArea(ScrollbarField.Area) && _size() > _maxItems)
            {
                ScrollbarField.MoveToPos(mousePosition);
            }

            if (le.IsMouseLeftButtonPressedInArea(RtAreaItems))
            {
                if (!le.IsDragInProgress())
                {
                    // Remember where has the drag started.
                    _dragStartPos = mousePosition;
                    le.RegisterDrag();

                    // We have just started the drag, it might as well be a legitimate click.
                    _lockClick = false;
                }

                int delta = ScrollbarField.IsVertical ? _dragStartPos.Y - mousePosition.Y : _dragStartPos.X - mousePosition.X;
                int itemSize = (ScrollbarField.IsVertical ? RtAreaItems.Height : RtAreaItems.Width) / _maxItems;

                // We have dragged past the size of one list-item.
                if (Math.Abs(delta) > itemSize)
                {
                    // Scroll the list accordingly, update the drag start reference point.
                    ScrollbarField.MoveToIndex(ScrollbarField.CurrentIndex + delta / itemSize);
                    _dragStartPos = mousePosition;

                    // Disable the leftclick on the list, so finishing the drag does not result in clicking on the list-item.
                    _lockClick = true;
                }
            }

            // We don't need to render the scrollbar if it's position is not changed.
            if (ScrollbarField.X == prevScrollbarX && ScrollbarField.Y == prevScrollbarY)
            {
                return false;
            }

            TopIdInternal = ScrollbarField.CurrentIndex;

            NeedRedrawInternal = true;
            _updateScrollbar = true;

            return true;
        }

        if (_updateScrollbar)
        {
            _updateScrollbar = false;
            if (ScrollbarField.UpdatePosition())
            {
                NeedRedrawInternal = true;
                return true;
            }
        }

        Point mousePos2 = le.MouseCursorPos;
        if (RtAreaItems.Contains(mousePos2))
        {
            // within our rectangle
            NeedRedrawInternal = true;

            int id = (mousePos2.Y - RtAreaItems.Y) * _maxItems / RtAreaItems.Height + TopIdInternal;

            if (id < _size())
            {
                T item = _content![id]; // id is always >= 0
                int offsetY = (id - TopIdInternal) * RtAreaItems.Height / _maxItems;

                if (ActionListCursor(item, mousePos2))
                {
                    return true;
                }

                if (!_lockClick && le.MouseClickLeft(RtAreaItems))
                {
                    // This is a legitimate click and not a mouse-up on a finished drag.
                    if (id == CurrentIdInternal)
                    {
                        _doubleClicked = true;
                        ActionListDoubleClick(item, mousePos2, RtAreaItems.X, RtAreaItems.Y + offsetY);
                    }
                    else
                    {
                        CurrentIdInternal = id;
                        ActionListSingleClick(item, mousePos2, RtAreaItems.X, RtAreaItems.Y + offsetY);
                    }

                    return true;
                }

                if (le.IsMouseLeftButtonPressedInArea(RtAreaItems))
                {
                    ActionListLongPress(item);
                    return true;
                }

                if (le.IsMouseRightButtonPressedInArea(RtAreaItems))
                {
                    ActionListPressRight(item, mousePos2, RtAreaItems.X, RtAreaItems.Y + offsetY);
                    return true;
                }
            }

            NeedRedrawInternal = false;
        }

        return false;
    }

    /// <summary><c>VisibleItemCount</c> (interface_list.h:594-597).</summary>
    protected int VisibleItemCount() => _maxItems;

    /// <summary><c>_size</c> (interface_list.h:599-602).</summary>
    protected int SizeInternal() => _content is null ? 0 : _content.Count;

    private int _size() => SizeInternal();

    /// <summary>The list the box shows (the reference keeps a raw pointer).</summary>
    protected List<T>? Content => _content;

    protected int MaxItems => _maxItems;

    /// <summary><c>_lastVisibleId</c> (interface_list.h:619-622).</summary>
    private int _lastVisibleId() => Math.Min(TopIdInternal + _maxItems, _size()) - 1;

    /// <summary><c>Verify</c> (interface_list.h:624-656).</summary>
    private void Verify()
    {
        if (_content is null || _content.Count == 0)
        {
            CurrentIdInternal = -1;
            TopIdInternal = -1;
        }
        else
        {
            int listSize = _size();
            int maxTopId = Math.Max(listSize - _maxItems, 0);

            if (CurrentIdInternal >= listSize)
            {
                CurrentIdInternal = -1;
            }

            if (TopIdInternal < 0 || TopIdInternal > maxTopId)
            {
                // Top position is out of list boundaries.
                if (CurrentIdInternal == -1)
                {
                    // There is no item selected. Show the list from its very top.
                    TopIdInternal = 0;
                }
                else
                {
                    // Set top position to show the selected item.
                    TopIdInternal = Math.Clamp(CurrentIdInternal - _maxItems / 2, 0, maxTopId);
                }
            }

            // Update scrollbar range if needed.
            if (ScrollbarField.MaxIndex != maxTopId)
            {
                ScrollbarField.SetRange(0, maxTopId);
                ScrollbarField.MoveToIndex(TopIdInternal);
            }
        }
    }

    /// <summary><c>UpdateScrollbarRange</c> (interface_list.h:658-665).</summary>
    private void UpdateScrollbarRange()
    {
        int newMaxValue = _size() - _maxItems;
        int maxValue = (_content is not null && newMaxValue > 0) ? newMaxValue : 0;
        if (ScrollbarField.MaxIndex != maxValue)
        {
            ScrollbarField.SetRange(0, maxValue);
        }
    }
}

using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Unit tests for <see cref="ListBox{T}"/> (fheroes2 <c>src/fheroes2/gui/interface_list.h</c>):
/// the content / selection / scroll state machine and the keyboard and mouse event handling of
/// <c>QueueEventProcessing</c>. The abstract widget callbacks are recorded instead of drawing.
/// The items are strings: with an integral item type the two <c>SetCurrent</c> overloads collide
/// after instantiation (T equals int), which is a C# limitation of the template port.
/// </summary>
public sealed class ListBoxTests
{
    /// <summary>Test double: records the callbacks and draws nothing.</summary>
    private sealed class RecordingList : ListBox<string>
    {
        public RecordingList(IcnAssets? assets = null)
            : base(assets!)
        {
        }

        public List<string> RedrawnItems { get; } = [];

        public int BackgroundRedraws { get; private set; }

        public int CurrentUpActions { get; private set; }

        public int CurrentDnActions { get; private set; }

        public List<string> DoubleClicked { get; } = [];

        public List<string> SingleClicked { get; } = [];

        public List<string> RightPressed { get; } = [];

        public List<string> LongPressed { get; } = [];

        public override void RedrawItem(string item, int ox, int oy, bool current) => RedrawnItems.Add(item);

        public override void RedrawBackground(Point position) => ++BackgroundRedraws;

        public override void ActionCurrentUp() => ++CurrentUpActions;

        public override void ActionCurrentDn() => ++CurrentDnActions;

        public override void ActionListDoubleClick(string item) => DoubleClicked.Add(item);

        public override void ActionListSingleClick(string item) => SingleClicked.Add(item);

        public override void ActionListPressRight(string item) => RightPressed.Add(item);

        public override void ActionListLongPress(string item) => LongPressed.Add(item);

        public override bool ActionListCursor(string item, Point cursor) => false;
    }

    /// <summary>Scriptable event source for <see cref="ListBox{T}.QueueEventProcessing"/>.</summary>
    private sealed class FakeEvents : IListEventSource
    {
        public HashSet<int> PressedKeys { get; } = [];

        public Point Cursor { get; set; }

        public bool LeftButtonPressed { get; set; }

        public bool LeftButtonHeld { get; set; }

        public bool LeftClick { get; set; }

        public bool RightClick { get; set; }

        public bool LongPress { get; set; }

        public bool WheelUp { get; set; }

        public bool WheelDown { get; set; }

        public bool DragInProgress { get; set; }

        public bool RegisterDragCalled { get; private set; }

        public bool IsMouseLeftButtonPressedAndHeldInArea(Rect area) => LeftButtonHeld && area.Contains(Cursor);

        public bool IsKeyPressed(int key) => PressedKeys.Contains(key);

        public bool MouseClickLeft(Rect area) => LeftClick && area.Contains(Cursor);

        public bool IsMouseWheelUpInArea(Rect area) => WheelUp && area.Contains(Cursor);

        public bool IsMouseWheelDownInArea(Rect area) => WheelDown && area.Contains(Cursor);

        public bool IsMouseLeftButtonPressedInArea(Rect area) => LeftButtonPressed && area.Contains(Cursor);

        public bool IsMouseRightButtonPressedInArea(Rect area) => RightClick && area.Contains(Cursor);

        public bool IsDragInProgress() => DragInProgress;

        public void RegisterDrag() => RegisterDragCalled = true;

        public bool MouseLongPressLeft(Rect area) => LongPress && area.Contains(Cursor);

        public Point MouseCursorPos => Cursor;
    }

    private static IcnAssets? TryLoadAssets()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                AssetBundle? bundle = AssetBundle.OpenFromArchive(candidate);
                return bundle is null ? null : new IcnAssets(bundle);
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static (RecordingList List, List<string> Content) CreateList(int count = 10, int visible = 4)
    {
        RecordingList list = new();
        list.Display = new Sprite(640, 480);
        list.SetAreaItems(new Rect(10, 20, 100, 80)); // 4 items of 20 pixels
        list.SetAreaMaxItems(visible);
        List<string> content = [.. Enumerable.Range(0, count).Select(i => $"item-{i}")];
        list.SetListContent(content);
        list.SetScrollBarArea(new Rect(200, 20, 8, 80));
        list.SetScrollBarImage(new Sprite(8, 10));
        return (list, content);
    }

    [Fact]
    public void SetListContent_SelectsTheFirstItemAndScrollsToTop()
    {
        (RecordingList list, _) = CreateList();

        Assert.True(list.IsValid());
        Assert.Equal(0, list.GetCurrentId());
        Assert.Equal(0, list.TopId);
        Assert.Equal("item-0", list.GetCurrent());
        Assert.True(list.IsSelected());
        Assert.Equal(0, list.GetScrollbar().CurrentIndex);
    }

    [Fact]
    public void EmptyList_IsNotValid_AndClearsTheIds()
    {
        RecordingList list = new();
        list.SetAreaMaxItems(4);
        list.SetListContent([]);

        Assert.False(list.IsValid());
        Assert.False(list.IsSelected());
        Assert.Equal(-1, list.GetCurrentId());
        Assert.Equal(-1, list.TopId);
    }

    [Fact]
    public void SetAreaMaxItems_LargerThanContent_KeepsTheRangeAtZero()
    {
        (RecordingList list, _) = CreateList(count: 3, visible: 6);
        Assert.Equal(0, list.GetScrollbar().MinIndex);
        Assert.Equal(0, list.GetScrollbar().MaxIndex);
    }

    [Fact]
    public void SetCurrent_OutOfRange_IsIgnored()
    {
        (RecordingList list, _) = CreateList();
        list.SetCurrent(3);
        Assert.Equal(3, list.GetCurrentId());
        Assert.Equal(0, list.TopId); // item 3 is still visible (items 0..3)

        list.SetCurrent(99);
        Assert.Equal(3, list.GetCurrentId());
    }

    [Fact]
    public void SetCurrentVisible_ScrollsUpOrDownToKeepTheSelectionVisible()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        list.SetCurrent(5);
        // TopId moves so the selection is at the bottom: 5 + 1 - 4 = 2.
        Assert.Equal(2, list.TopId);
        Assert.Equal(2, list.GetScrollbar().CurrentIndex);

        list.SetCurrent(0);
        Assert.Equal(0, list.TopId);
    }

    [Fact]
    public void SetTopVisibleItem_ClampsToTheLastPage()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        list.SetTopVisibleItem(99);
        Assert.Equal(6, list.TopId);
        Assert.Equal(6, list.GetScrollbar().CurrentIndex);

        list.SetTopVisibleItem(-5);
        Assert.Equal(0, list.TopId);
    }

    [Fact]
    public void SetCurrentByItem_SelectsTheIndex()
    {
        (RecordingList list, _) = CreateList();
        list.SetCurrent("item-7");
        Assert.Equal(7, list.GetCurrentId());
        Assert.Equal(4, list.TopId);

        // The index overload SetCurrent( int ) accepts an index inside the content and keeps the
        // previous selection otherwise (interface_list.h:259-266).
        list.SetCurrent(3);
        Assert.Equal(3, list.GetCurrentId());

        // SetCurrent( const Item & ) with a missing item calls Reset() (currentId = -1,
        // top = 0) and then SetCurrentVisible(); the list is valid but unselected.
        list.SetCurrent("missing");
        Assert.Equal(-1, list.GetCurrentId());
        Assert.Equal(0, list.TopId);
        Assert.True(list.IsValid());
        Assert.False(list.IsSelected());

        // Re-selecting a valid item restores the list state.
        list.SetCurrent("item-2");
        Assert.Equal(2, list.GetCurrentId());
        Assert.True(list.IsSelected());
    }

    [Fact]
    public void GetFromPosition_MapsTheMouseToTheVisibleItem()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        list.SetTopVisibleItem(2);

        Assert.Equal("item-2", list.GetFromPosition(new Point(50, 20)));   // row 0 -> item 2
        Assert.Equal("item-3", list.GetFromPosition(new Point(50, 45)));   // row 1 -> item 3
        Assert.Equal("item-4", list.GetFromPosition(new Point(50, 79)));   // row 3 -> item 4 (int division)
        Assert.Null(list.GetFromPosition(new Point(5, 25)));               // outside X -> no item
        Assert.Null(list.GetFromPosition(new Point(50, 105)));             // outside Y -> no item
    }

    [Fact]
    public void Redraw_DrawsTheVisibleItemsAndBg()
    {
        IcnAssets? assets = TryLoadAssets();
        if (assets is null)
        {
            return;
        }

        RecordingList list = new(assets);
        list.Display = new Sprite(640, 480);
        list.SetAreaItems(new Rect(10, 20, 100, 80));
        list.SetAreaMaxItems(4);
        list.SetListContent([.. Enumerable.Range(0, 10).Select(i => $"item-{i}")]);
        list.SetScrollBarArea(new Rect(200, 20, 8, 80));
        list.SetScrollBarImage(new Sprite(8, 10));
        list.SetTopVisibleItem(4);
        list.SetCurrent(5);
        list.Redraw();

        Assert.Equal(1, list.BackgroundRedraws);
        Assert.Equal(["item-4", "item-5", "item-6", "item-7"], list.RedrawnItems);
        Assert.False(list.IsNeedRedraw());
    }

    [Fact]
    public void RemoveSelected_RemovesTheItemAndKeepsTheSelectionValid()
    {
        (RecordingList list, List<string> content) = CreateList(count: 5, visible: 4);
        list.SetCurrent(4);        // last item, visible window 1..4
        list.RemoveSelected();

        Assert.Equal(4, content.Count);
        Assert.DoesNotContain("item-4", content);
        Assert.True(list.IsNeedRedraw());
        Assert.Equal(3, list.GetCurrentId());
        Assert.Equal("item-3", list.GetCurrent());
    }

    [Fact]
    public void Unselect_ClearsTheSelection()
    {
        (RecordingList list, _) = CreateList();
        list.Unselect();
        Assert.False(list.IsSelected());
        Assert.Equal(-1, list.GetCurrentId());
        Assert.True(list.IsNeedRedraw());
    }

    [Fact]
    public void QueueEventProcessing_WithoutEventSource_DoesNothing()
    {
        (RecordingList list, _) = CreateList();
        Assert.False(list.QueueEventProcessing());
    }

    [Fact]
    public void QueueEventProcessing_DownAndUpMoveTheSelection()
    {
        (RecordingList list, _) = CreateList();
        FakeEvents events = new() { Cursor = new Point(0, 0) };
        list.SetEventSource(events);

        events.PressedKeys.Add((int)Core.Input.Keys.KEY_DOWN);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(1, list.GetCurrentId());
        Assert.Equal(1, list.CurrentDnActions);
        Assert.True(list.IsNeedRedraw());

        events.PressedKeys.Clear();
        events.PressedKeys.Add((int)Core.Input.Keys.KEY_UP);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(0, list.GetCurrentId());
        Assert.Equal(1, list.CurrentUpActions);
    }

    [Fact]
    public void QueueEventProcessing_HomeAndEnd()
    {
        (RecordingList list, _) = CreateList();
        FakeEvents events = new() { Cursor = new Point(0, 0) };
        list.SetEventSource(events);

        events.PressedKeys.Add((int)Core.Input.Keys.KEY_END);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(9, list.GetCurrentId());
        Assert.Equal(6, list.TopId);

        events.PressedKeys.Clear();
        events.PressedKeys.Add((int)Core.Input.Keys.KEY_HOME);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(0, list.GetCurrentId());
        Assert.Equal(0, list.TopId);
        events.PressedKeys.Clear();
    }

    [Fact]
    public void QueueEventProcessing_PageDownAndPageUp()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        FakeEvents events = new() { Cursor = new Point(0, 0) };
        list.SetEventSource(events);

        events.PressedKeys.Add((int)Core.Input.Keys.KEY_PAGE_DOWN);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(4, list.TopId);
        Assert.Equal(4, list.GetCurrentId());

        events.PressedKeys.Clear();
        events.PressedKeys.Add((int)Core.Input.Keys.KEY_PAGE_UP);
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(0, list.TopId);
        Assert.Equal(0, list.GetCurrentId());
    }

    [Fact]
    public void QueueEventProcessing_DisabledHotkeys_IgnoresKeys()
    {
        (RecordingList list, _) = CreateList();
        FakeEvents events = new() { Cursor = new Point(0, 0) };
        list.SetEventSource(events);
        list.DisableHotkeys(true);

        events.PressedKeys.Add((int)Core.Input.Keys.KEY_END);
        Assert.False(list.QueueEventProcessing());
        Assert.Equal(0, list.GetCurrentId());
    }

    [Fact]
    public void QueueEventProcessing_MouseWheelScrollsTheTop()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        FakeEvents events = new() { Cursor = new Point(50, 40) };
        list.SetEventSource(events);

        events.WheelDown = true;
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(1, list.TopId);

        events.WheelDown = false;
        events.WheelUp = true;
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(0, list.TopId);

        // At the top the wheel up is not handled any more.
        Assert.False(list.QueueEventProcessing());
    }

    [Fact]
    public void QueueEventProcessing_LeftClickSelectsAndDoubleClickIsDetected()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        FakeEvents events = new() { Cursor = new Point(50, 65) }; // row 2
        list.SetEventSource(events);

        events.LeftClick = true;
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(2, list.GetCurrentId());
        Assert.Equal(["item-2"], list.SingleClicked);
        Assert.Empty(list.DoubleClicked);
        Assert.False(list.IsDoubleClicked());

        // Clicking the same row again is a double click.
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(["item-2"], list.DoubleClicked);
        Assert.True(list.IsDoubleClicked());
    }

    [Fact]
    public void QueueEventProcessing_RightClickReportsRightPress()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        FakeEvents events = new() { Cursor = new Point(50, 25) };
        list.SetEventSource(events);

        events.RightClick = true;
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(["item-0"], list.RightPressed);
    }

    [Fact]
    public void QueueEventProcessing_LongPressReportsTheItem()
    {
        (RecordingList list, _) = CreateList(count: 10, visible: 4);
        FakeEvents events = new() { Cursor = new Point(50, 45) };
        list.SetEventSource(events);

        events.LongPress = true;
        Assert.True(list.QueueEventProcessing());
        Assert.Equal(["item-1"], list.LongPressed);
    }
}

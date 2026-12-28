using System.Collections;
using System.Collections.Specialized;
using CushtyUI;

namespace CushtyMaui.Handlers;

/// <summary>
/// A collection view. Only the rows on screen have views, whatever their number; a row is as high as its template
/// measures.
/// </summary>
public class CushtyCollectionViewHandler : CushtyViewHandler<IView>
{
    private enum Kind
    {
        Header,
        GroupHeader,
        Items,
        GroupFooter,
        Footer,
        Empty,
    }

    // A row: one item, several side by side in a grid, or a header or footer. Item is the first one or the group.
    // How a view was last measured and arranged. Scrolling moves rows without changing them, so this still holds.
    private readonly record struct Placed(int Version, double Wide, double High, Size Wanted, Size Given);

    private readonly record struct RowData(Kind Kind, object? Item, int First, int Count);

    private readonly List<RowData> _rows = [];
    private readonly List<object?> _items = [];
    private readonly Dictionary<(Kind Kind, int Index), View> _views = [];
    private readonly HashSet<(Kind Kind, int Index)> _shown = [];
    private readonly List<(Kind Kind, int Index)> _gone = [];
    private readonly Dictionary<View, Placed> _placed = [];
    private readonly List<INotifyCollectionChanged> _heard = [];
    private ListRows _list = new(44);
    private IEnumerable? _source;
    private object? _madeFor;
    private bool _stale = true;
    private bool _thresholdSent;
    private ItemsView? _scrolls;

    private ItemsView Items => (ItemsView)VirtualView;

    private SelectableItemsView? Selectable => VirtualView as SelectableItemsView;

    private IItemsLayout? ItemsLayout => (VirtualView as StructuredItemsView)?.ItemsLayout;

    private int Span => ItemsLayout is GridItemsLayout grid ? Math.Max(1, grid.Span) : 1;

    private bool Across => ItemsLayout is ItemsLayout { Orientation: ItemsLayoutOrientation.Horizontal };

    private double Spacing => ItemsLayout switch
    {
        LinearItemsLayout linear => linear.ItemSpacing,
        GridItemsLayout grid => grid.VerticalItemSpacing,
        _ => 0,
    };

    private double ColumnSpacing => ItemsLayout is GridItemsLayout grid ? grid.HorizontalItemSpacing : 0;

    /// <inheritdoc/>
    protected override void DisconnectHandler(CushtyView platformView)
    {
        if (_scrolls != null)
        {
            _scrolls.ScrollToRequested -= ScrollRequested;
            _scrolls = null;
        }

        Unhear();
        Drop();
        base.DisconnectHandler(platformView);
    }

    /// <inheritdoc/>
    public override void UpdateValue(string property)
    {
        if (property is nameof(ItemsView.ItemsSource) or nameof(ItemsView.ItemTemplate) or nameof(ItemsView.EmptyView)
            or nameof(StructuredItemsView.ItemsLayout) or nameof(StructuredItemsView.Header)
            or nameof(StructuredItemsView.Footer) or nameof(GroupableItemsView.IsGrouped))
        {
            _stale = true;
        }

        base.UpdateValue(property);
    }

    private void Unhear()
    {
        foreach (INotifyCollectionChanged source in _heard)
        {
            source.CollectionChanged -= SourceChanged;
        }

        _heard.Clear();
    }

    private void Hear(object? source)
    {
        if (source is INotifyCollectionChanged changes)
        {
            changes.CollectionChanged += SourceChanged;
            _heard.Add(changes);
        }
    }

    // May come from another thread; the rows are read again on the app's.
    private void SourceChanged(object? sender, NotifyCollectionChangedEventArgs change)
    {
        if (Items.Dispatcher.IsDispatchRequired)
        {
            Items.Dispatcher.Dispatch(Refresh);
        }
        else
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        _stale = true;
        Window.InvalidateLayout();
    }

    private void Drop()
    {
        foreach (View view in _views.Values)
        {
            Discard(view);
        }

        _views.Clear();
    }

    private void Discard(View view)
    {
        _placed.Remove(view);
        Items.RemoveLogicalChild(view);
        view.Handler?.DisconnectHandler();
    }

    private void ReadRows()
    {
        if (!_stale && ReferenceEquals(_source, Items.ItemsSource))
        {
            return;
        }

        _stale = false;
        _source = Items.ItemsSource;
        Unhear();
        Hear(_source);
        List<object?> before = [.. _items];
        int rowsBefore = _rows.Count;
        _rows.Clear();
        _items.Clear();
        StructuredItemsView? structured = VirtualView as StructuredItemsView;
        if (structured?.Header != null || structured?.HeaderTemplate != null)
        {
            _rows.Add(new RowData(Kind.Header, structured.Header, 0, 1));
        }

        if (VirtualView is GroupableItemsView { IsGrouped: true } grouped && _source != null)
        {
            int index = 0;
            foreach (object? group in _source)
            {
                Hear(group);
                if (grouped.GroupHeaderTemplate != null)
                {
                    _rows.Add(new RowData(Kind.GroupHeader, group, index, 1));
                }

                AddItems(group as IEnumerable);
                if (grouped.GroupFooterTemplate != null)
                {
                    _rows.Add(new RowData(Kind.GroupFooter, group, index, 1));
                }

                index++;
            }
        }
        else
        {
            AddItems(_source);
        }

        if (_items.Count == 0 && (Items.EmptyView != null || Items.EmptyViewTemplate != null))
        {
            _rows.Add(new RowData(Kind.Empty, Items.EmptyView, 0, 1));
        }

        if (structured?.Footer != null || structured?.FooterTemplate != null)
        {
            _rows.Add(new RowData(Kind.Footer, structured.Footer, 0, 1));
        }

        KeepViews(before);
        if (!ReferenceEquals(_madeFor, _source))
        {
            _madeFor = _source;
            _list = new ListRows(44);
            _list.Reset(_rows.Count);
        }
        else if (_rows.Count != rowsBefore)
        {
            // Rows added at the end leave the ones measured alone, so the view stays where it is.
            if (_rows.Count > rowsBefore && before.SequenceEqual(_items.Take(before.Count)))
            {
                _list.Add(_rows.Count - rowsBefore);
            }
            else
            {
                _list.Reset(_rows.Count);
            }
        }

        _thresholdSent = false;
    }

    // An item's view goes with the item when the list changes round it.
    private void KeepViews(List<object?> before)
    {
        Dictionary<object, Queue<View>> known = new(ReferenceEqualityComparer.Instance);
        foreach (((Kind kind, int index), View view) in _views)
        {
            if (kind == Kind.Items && index < before.Count && before[index] is { } item && !item.GetType().IsValueType)
            {
                if (!known.TryGetValue(item, out Queue<View>? queue))
                {
                    known[item] = queue = new Queue<View>();
                }

                queue.Enqueue(view);
            }
            else
            {
                Discard(view);
            }
        }

        _views.Clear();
        for (int i = 0; i < _items.Count && known.Count > 0; i++)
        {
            if (_items[i] is { } item && known.TryGetValue(item, out Queue<View>? queue) && queue.TryDequeue(out View? view))
            {
                _views[(Kind.Items, i)] = view;
            }
        }

        foreach (View view in known.Values.SelectMany(queue => queue))
        {
            Discard(view);
        }
    }

    private void AddItems(IEnumerable? items)
    {
        int first = _items.Count;
        foreach (object? item in items ?? Array.Empty<object>())
        {
            _items.Add(item);
        }

        for (int at = first; at < _items.Count; at += Span)
        {
            _rows.Add(new RowData(Kind.Items, _items[at], at, Math.Min(Span, _items.Count - at)));
        }
    }

    internal static View ContentOf(DataTemplate template, object? item, BindableObject container)
    {
        DataTemplate chosen = template is DataTemplateSelector selector ? selector.SelectTemplate(item, container) : template;
        return chosen.CreateContent() as View
            ?? throw new InvalidOperationException("An item template must make a View.");
    }

    private View ViewOf(Kind kind, int index, object? item)
    {
        _shown.Add((kind, index));
        if (_views.TryGetValue((kind, index), out View? known))
        {
            return known;
        }

        StructuredItemsView? structured = VirtualView as StructuredItemsView;
        GroupableItemsView? grouped = VirtualView as GroupableItemsView;
        DataTemplate? template = kind switch
        {
            Kind.Items => Items.ItemTemplate,
            Kind.Header => structured?.HeaderTemplate,
            Kind.Footer => structured?.FooterTemplate,
            Kind.GroupHeader => grouped?.GroupHeaderTemplate,
            Kind.GroupFooter => grouped?.GroupFooterTemplate,
            _ => Items.EmptyViewTemplate,
        };
        View view;
        if (template != null)
        {
            view = ContentOf(template, item, Items);
            view.BindingContext = item;
        }
        else
        {
            view = item as View ?? new Label { Text = item?.ToString(), Padding = new Thickness(8, 6) };
        }

        _views[(kind, index)] = view;
        if (view.Parent == null)
        {
            Items.AddLogicalChild(view);
        }

        return view;
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        ReadRows();
        double wide = double.IsInfinity(width) ? 300 : width;
        if (!double.IsInfinity(height))
        {
            return new Size(wide, height);
        }

        // With no height to fill it is as high as its rows, by what's measured of them.
        return new Size(wide, Across ? 120 : _list.Total + (Math.Max(0, _rows.Count - 1) * Spacing));
    }

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.Clip();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        ReadRows();
        _shown.Clear();
        if (Across)
        {
            RenderAcross(ui, size);
        }
        else
        {
            RenderDown(ui, size);
        }

        foreach ((Kind, int) key in _views.Keys)
        {
            if (!_shown.Contains(key))
            {
                _gone.Add(key);
            }
        }

        foreach ((Kind, int) key in _gone)
        {
            Discard(_views[key]);
            _views.Remove(key);
        }

        _gone.Clear();

        SendThreshold();
    }

    private void RenderDown(CushtyUi ui, Size size)
    {
        using CushtyContainer list = ui.Column(id: PlatformView.ControlId, role: Role.List).Size((float)size.Width, (float)size.Height)
            .Gap((float)Spacing).Virtualize(_list, Cmd.Of(this, static handler => handler.Window.Invalidate()));
        list.OnScroll(Cmd.Of(this, static handler => handler.Scrolled()));
        foreach (int index in list.RowsOnScreen)
        {
            RowData row = _rows[index];
            double cell = row.Kind == Kind.Items ? (size.Width - ((Span - 1) * ColumnSpacing)) / Span : size.Width;
            double high = 0;
            for (int i = 0; i < row.Count; i++)
            {
                View view = ViewAt(row, i);
                high = Math.Max(high, Measured(view, cell, double.PositiveInfinity).Height);
            }

            using (ui.Row(id: index).Size((float)size.Width, (float)Math.Max(1, high)).KeepSize().Snap())
            {
                for (int i = 0; i < row.Count; i++)
                {
                    Cell(ui, row, i, new Rect(i * (cell + ColumnSpacing), 0, cell, high));
                }
            }
        }
    }

    // A horizontal list isn't virtual: CushtyUI's virtual lists run down.
    private void RenderAcross(CushtyUi ui, Size size)
    {
        using (ui.Row(id: PlatformView.ControlId, role: Role.List).Size((float)size.Width, (float)size.Height)
                   .Gap((float)Spacing).ScrollX())
        {
            for (int index = 0; index < _rows.Count; index++)
            {
                RowData row = _rows[index];
                for (int i = 0; i < row.Count; i++)
                {
                    View view = ViewAt(row, i);
                    double wide = Measured(view, double.PositiveInfinity, size.Height).Width;
                    using (ui.Row(id: (index * 1000) + i).Size((float)wide, (float)size.Height).KeepSize().Snap())
                    {
                        Cell(ui, row, i, new Rect(0, 0, wide, size.Height));
                    }
                }
            }
        }
    }

    private Size Measured(View view, double wide, double high)
    {
        if (_placed.TryGetValue(view, out Placed known) && known.Version == Window.LayoutVersion && known.Wide == wide
            && known.High == high)
        {
            return known.Wanted;
        }

        Window.HandlerOf(view);
        Size wanted = ((IView)view).Measure(wide, high);
        _placed[view] = new Placed(Window.LayoutVersion, wide, high, wanted, new Size(-1, -1));
        return wanted;
    }

    private void Arrange(View view, Size size)
    {
        Placed known = _placed[view];
        if (known.Version != Window.LayoutVersion)
        {
            // Its visual state changed since it was measured.
            Measured(view, known.Wide, known.High);
            known = _placed[view];
        }

        if (known.Given != size)
        {
            ((IView)view).Arrange(new Rect(Point.Zero, size));
            _placed[view] = known with { Given = size };
        }
    }

    private View ViewAt(RowData row, int i) => ViewOf(row.Kind, row.First + i, row.Kind == Kind.Items ? _items[row.First + i] : row.Item);

    private void Cell(CushtyUi ui, RowData row, int i, Rect bounds)
    {
        View view = ViewAt(row, i);
        bool canSelect = row.Kind == Kind.Items && Selectable is { SelectionMode: not SelectionMode.None };
        bool selected = canSelect && IsSelected(_items[row.First + i]);
        if (canSelect)
        {
            VisualStateManager.GoToState(view, selected ? VisualStateManager.CommonStates.Selected : VisualStateManager.CommonStates.Normal);
        }

        Arrange(view, bounds.Size);
        using CushtyContainer cell = ui.Column(id: i, role: row.Kind == Kind.Items ? Role.ListItem : Role.None)
            .Absolute((float)bounds.X, 0).Size((float)bounds.Width, (float)bounds.Height).Snap();
        if (canSelect)
        {
            cell.Selected(selected).Fill(selected ? Window.Palette.Selection : null).HoverFill(Window.Palette.Hover).Focusable()
                .OnClick(Cmd.Of(this, static (handler, item) => handler.Choose(item), row.First + i));
        }

        Window.RenderView(view, ui);
    }

    private bool IsSelected(object? item) => Selectable!.SelectionMode == SelectionMode.Single
        ? item != null && Equals(Selectable.SelectedItem, item)
        : item != null && Selectable.SelectedItems.Contains(item);

    private void Choose(int index)
    {
        if (index >= _items.Count || _items[index] is not { } item || Selectable is not { } view)
        {
            return;
        }

        if (view.SelectionMode == SelectionMode.Single)
        {
            view.SelectedItem = item;
        }
        else if (!view.SelectedItems.Remove(item))
        {
            view.SelectedItems.Add(item);
        }

        Window.Invalidate();
    }

    private void Scrolled()
    {
        Window.Invalidate();
        Vector2 offset = Window.ScrollOffsetOf(PlatformView.ControlId);
        Items.SendScrolled(new ItemsViewScrolledEventArgs { VerticalOffset = offset.Y, FirstVisibleItemIndex = _list.TopRow });
    }

    private void SendThreshold()
    {
        if (Items.RemainingItemsThreshold < 0 || _thresholdSent || _items.Count == 0)
        {
            return;
        }

        int last = -1;
        foreach ((Kind kind, int index) in _shown)
        {
            last = kind == Kind.Items ? Math.Max(last, index) : last;
        }

        if (last >= _items.Count - 1 - Items.RemainingItemsThreshold)
        {
            _thresholdSent = true;

            // After the render: loading more changes the rows it is reading.
            Items.Dispatcher.Dispatch(Items.SendRemainingItemsThresholdReached);
        }
    }

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
        if (command == nameof(ItemsView.ScrollTo) && args is ScrollToRequestEventArgs request)
        {
            ReadRows();
            int item = request.Mode == ScrollToMode.Element ? _items.IndexOf(request.Item) : request.Index;
            int row = _rows.FindIndex(row => row.Kind == Kind.Items && item >= row.First && item < row.First + row.Count);
            if (row >= 0)
            {
                _list.ShowAtTop(row);
                Window.Invalidate();
            }

            return;
        }

        base.Invoke(command, args);
    }

    /// <inheritdoc/>
    public override void SetVirtualView(IView view)
    {
        if (_scrolls != null)
        {
            _scrolls.ScrollToRequested -= ScrollRequested;
        }

        base.SetVirtualView(view);
        _scrolls = Items;
        _scrolls.ScrollToRequested += ScrollRequested;
    }

    private void ScrollRequested(object? sender, ScrollToRequestEventArgs request) => Invoke(nameof(ItemsView.ScrollTo), request);
}

/// <summary>A carousel: one item at a time, moved by a swipe, the arrow keys or its position.</summary>
public class CushtyCarouselViewHandler : CushtyViewHandler<IView>
{
    private readonly PointerDrag _swipe = new();
    private List<object?> _items = [];
    private IEnumerable? _source;
    private View? _view;
    private object? _viewItem;

    private CarouselView Carousel => (CarouselView)VirtualView;

    /// <inheritdoc/>
    public override void UpdateValue(string property)
    {
        base.UpdateValue(property);

        // MAUI leaves it to the platform to keep the position and the current item in step.
        if (property == nameof(CarouselView.CurrentItem) && _items.IndexOf(Carousel.CurrentItem) is >= 0 and int index
            && !Equals(_items.ElementAtOrDefault(Carousel.Position), Carousel.CurrentItem))
        {
            Carousel.Position = index;
        }
        else if (property == nameof(CarouselView.Position))
        {
            FollowPosition();
        }
    }

    private void FollowPosition()
    {
        if (_items.Count > 0 && _items[Math.Clamp(Carousel.Position, 0, _items.Count - 1)] is { } item
            && !Equals(item, Carousel.CurrentItem))
        {
            Carousel.CurrentItem = item;
        }
    }

    private void Read()
    {
        if (!ReferenceEquals(_source, Carousel.ItemsSource))
        {
            if (_source is INotifyCollectionChanged old)
            {
                old.CollectionChanged -= Changed;
            }

            _source = Carousel.ItemsSource;
            if (_source is INotifyCollectionChanged changes)
            {
                changes.CollectionChanged += Changed;
            }

            _items = [.. _source?.Cast<object?>() ?? []];
            if (Carousel.CurrentItem != null && _items.IndexOf(Carousel.CurrentItem) is >= 0 and int index)
            {
                Carousel.Position = index;
            }

            FollowPosition();
        }

        object? item = _items.Count == 0 ? null : _items[Math.Clamp(Carousel.Position, 0, _items.Count - 1)];
        if (item != null && (_view == null || !Equals(item, _viewItem)))
        {
            Discard();
            _viewItem = item;
            _view = Carousel.ItemTemplate is { } template
                ? CushtyCollectionViewHandler.ContentOf(template, item, Carousel)
                : new Label { Text = item.ToString() };
            _view.BindingContext = item;
            Carousel.AddLogicalChild(_view);
        }
        else if (item == null)
        {
            Discard();
        }
    }

    private void Changed(object? sender, NotifyCollectionChangedEventArgs change) => Carousel.Dispatcher.Dispatch(() =>
    {
        _items = [.. _source?.Cast<object?>() ?? []];
        Window.InvalidateLayout();
    });

    private void Discard()
    {
        if (_view != null)
        {
            Carousel.RemoveLogicalChild(_view);
            _view.Handler?.DisconnectHandler();
            _view = null;
            _viewItem = null;
        }
    }

    /// <inheritdoc/>
    protected override void DisconnectHandler(CushtyView platformView)
    {
        if (_source is INotifyCollectionChanged changes)
        {
            changes.CollectionChanged -= Changed;
        }

        Discard();
        base.DisconnectHandler(platformView);
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Read();
        if (_view == null)
        {
            return Size.Zero;
        }

        Window.HandlerOf(_view);
        Size size = ((IView)_view).Measure(width, height);
        return new Size(double.IsInfinity(width) ? size.Width : width, double.IsInfinity(height) ? size.Height : height);
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        if (_view != null)
        {
            Window.Place(_view, new Rect(Point.Zero, size));
        }
    }

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size)
    {
        box.Clip().Focusable().OnKey(Keys.Left, Cmd.Of(this, static handler => handler.Move(-1)))
            .OnKey(Keys.Right, Cmd.Of(this, static handler => handler.Move(1)));
        if (Carousel.IsSwipeEnabled)
        {
            box.OnDrag(_swipe, Cmd.Of(this, static handler => handler.Swiped()));
        }
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) => Window.RenderView(_view, ui);

    private void Swiped()
    {
        if (_swipe is { Phase: DragPhase.Up, Cancelled: false } && Math.Abs(_swipe.Travel.X) > 40)
        {
            Move(_swipe.Travel.X < 0 ? 1 : -1);
        }
    }

    private void Move(int by)
    {
        if (_items.Count == 0)
        {
            return;
        }

        int position = Carousel.Position + by;
        position = Carousel.Loop ? (position + _items.Count) % _items.Count : Math.Clamp(position, 0, _items.Count - 1);
        Carousel.Position = position;
    }
}

/// <summary>The dots under a carousel.</summary>
public class CushtyIndicatorViewHandler : CushtyViewHandler<IIndicatorView>
{
    private int Shown => VirtualView.HideSingle && VirtualView.Count <= 1 ? 0 : Math.Min(VirtualView.Count, VirtualView.MaximumVisible);

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) =>
        new(Shown * (VirtualView.IndicatorSize + 8), Shown == 0 ? 0 : VirtualView.IndicatorSize + 8);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        using (ui.Row().FillWidth().Gap(8).JustifyCenter())
        {
            for (int i = 0; i < Shown; i++)
            {
                bool current = i == VirtualView.Position;
                Paint? paint = current ? VirtualView.SelectedIndicatorColor : VirtualView.IndicatorColor;
                ui.Box(id: i, role: Role.Button, label: $"Item {i + 1}").Size((float)VirtualView.IndicatorSize).Pill()
                    .Fill(Platform.Conversions.ToCushtyColor(paint) ?? (current ? Window.Palette.Accent : Window.Palette.Track))
                    .OnClick(Cmd.Of(this, static (handler, item) => handler.VirtualView.Position = item, i));
            }
        }
    }
}

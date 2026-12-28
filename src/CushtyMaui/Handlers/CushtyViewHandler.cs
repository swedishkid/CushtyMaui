using System.Collections.Specialized;
using CushtyMaui.Platform;

namespace CushtyMaui.Handlers;

/// <summary>A handler whose view is described into a CushtyUI render.</summary>
public interface ICushtyViewHandler : IViewHandler
{
    /// <summary>Describes the view and what it holds, at the frame it was arranged in.</summary>
    void Render(CushtyUi ui);
}

/// <summary>
/// The base of every CushtyMaui view handler. Derive from it to draw a control of your own: measure it in
/// <see cref="MeasureContent"/>, describe it in <see cref="RenderContent"/>, and register it with
/// <c>ConfigureMauiHandlers</c>. Any property of the view that changes renders the window again.
/// </summary>
public abstract class CushtyViewHandler<TView> : ViewHandler<TView, CushtyView>, ICushtyViewHandler
    where TView : class, IView
{
    private static readonly PropertyMapper<IView, IViewHandler> NoMapper = new();
#if !BROWSER
    private readonly Dictionary<(double, double), Size> _measured = [];
    private int _measuredVersion = -1;
#endif
    private CushtyUI.PointerDrag? _drag;
    private CushtyUI.PointerState? _pointer;
    private bool _pointerInside;
    private int _panId;
    private bool _tapHeld;
    private INotifyCollectionChanged? _gestures;
    private Paint? _background;
    private bool _backgroundKnown;

    /// <summary>Makes the handler.</summary>
    protected CushtyViewHandler() : base(NoMapper)
    {
    }

    /// <summary>The window the view is in.</summary>
    protected CushtyWindow Window =>
        (MauiContext as CushtyMauiContext)?.Window
        ?? throw new InvalidOperationException("The view isn't in a CushtyMaui window.");

    /// <summary>
    /// The view's background. MAUI makes a new brush and paint each time it's asked for one, so it's kept until a
    /// property changes.
    /// </summary>
    protected Paint? Background
    {
        get
        {
            if (!_backgroundKnown)
            {
                _background = VirtualView.Background;
                _backgroundKnown = true;
            }

            return _background;
        }
    }

    /// <inheritdoc/>
    protected override CushtyView CreatePlatformView() => new();

    /// <summary>
    /// Whether the content draws <see cref="IView.Background"/> itself (a button's fill), not the box round it.
    /// </summary>
    protected virtual bool DrawsBackground => false;

    /// <summary>
    /// Whether the control in the box carries the view's <c>SemanticProperties.Description</c>, so the box round it
    /// doesn't say it a second time.
    /// </summary>
    protected virtual bool NamesItself => VirtualView is ITextInput or IButton or Microsoft.Maui.IImage or ICheckBox or ISwitch
        or ISlider or IProgress or IActivityIndicator or IPicker or IDatePicker or ITimePicker or IWebView;

    /// <summary>The size the content takes in the room given, either side of which may be infinite.</summary>
    protected virtual Size MeasureContent(double width, double height) => Size.Zero;

    /// <summary>Places what the view holds, once it has its size.</summary>
    protected virtual void ArrangeContent(Size size)
    {
    }

    /// <summary>Describes the content, inside a box as large as <paramref name="size"/>.</summary>
    protected abstract void RenderContent(CushtyUi ui, Size size);

    /// <summary>More settings for the box round the view: a border, a corner radius, scrolling.</summary>
    protected virtual void StyleBox(CushtyContainer box, Size size)
    {
    }

    /// <inheritdoc/>
    public override void SetVirtualView(IView view)
    {
        _backgroundKnown = false;
        base.SetVirtualView(view);
#if BROWSER
        PlatformView.SetText($"{view.GetType().Name} is drawn by CushtyUI, which a web page doesn't have");
#else
        WatchGestures((view as View)?.GestureRecognizers as INotifyCollectionChanged);
        Window.InvalidateLayout();
#endif
    }

    /// <inheritdoc/>
    protected override void DisconnectHandler(CushtyView platformView)
    {
        WatchGestures(null);
        base.DisconnectHandler(platformView);
    }

    // A recognizer added to a view on screen changes no property of it, so nothing else would render it.
    private void WatchGestures(INotifyCollectionChanged? gestures)
    {
        if (_gestures != null)
        {
            _gestures.CollectionChanged -= GesturesChanged;
        }

        _gestures = gestures;
        if (gestures != null)
        {
            gestures.CollectionChanged += GesturesChanged;
        }
    }

    private void GesturesChanged(object? sender, NotifyCollectionChangedEventArgs change) =>
        (MauiContext as CushtyMauiContext)?.Window?.Invalidate();

    /// <inheritdoc/>
    public override void UpdateValue(string property)
    {
        _backgroundKnown = false;
        base.UpdateValue(property);
        if ((MauiContext as CushtyMauiContext)?.Window is not { } window)
        {
            return;
        }

        switch (property)
        {
            // Where a layout put the view, not a reason for another. A ContentPage moves to 0, 0 and back each time it
            // is arranged, so hearing these would lay the window out for ever.
            case nameof(VisualElement.X) or nameof(VisualElement.Y) or nameof(VisualElement.Width)
                or nameof(VisualElement.Height) or nameof(IView.Frame) or nameof(VisualElement.Window):
                break;

            // These leave every size as it was, so an animation doesn't lay the window out.
            case nameof(IView.TranslationX) or nameof(IView.TranslationY) or nameof(IView.Opacity)
                or nameof(IView.Rotation) or nameof(IView.Scale) or nameof(IView.ScaleX) or nameof(IView.ScaleY)
                or nameof(IView.IsFocused) or nameof(IView.Background) or nameof(VisualElement.BackgroundColor)
                or nameof(ITextStyle.TextColor) or nameof(Button.IsPressed) or "ContainerView":
                window.Invalidate();
                break;
            default:
                window.InvalidateLayout();
                break;
        }
    }

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
#if BROWSER
        (args as RetrievePlatformValueRequest<bool>)?.TrySetResult(false);
#else
        switch (command)
        {
            case nameof(IView.InvalidateMeasure):
                Window.InvalidateLayout();
                break;
            case nameof(IView.Focus):
                Window.Focus(PlatformView.ControlId);
                (args as RetrievePlatformValueRequest<bool>)?.TrySetResult(true);
                break;
            case nameof(IView.Unfocus):
                Window.Unfocus();
                break;
            case nameof(IView.ZIndex):
                Window.Invalidate();
                break;
            default:
                base.Invoke(command, args);
                break;
        }
#endif
    }

    /// <inheritdoc/>
    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
        IView view = VirtualView;
        double width = Room(widthConstraint, view.Width, view.MaximumWidth);
        double height = Room(heightConstraint, view.Height, view.MaximumHeight);
#if BROWSER
        Size content = PlatformView.Measure(width, height);
#else
        if (_measuredVersion != Window.LayoutVersion)
        {
            _measured.Clear();
            _measuredVersion = Window.LayoutVersion;
        }

        if (_measured.TryGetValue((widthConstraint, heightConstraint), out Size known))
        {
            return known;
        }

        Size content = MeasureContent(width, height);
#endif
        Size size = new(
            Resolve(content.Width, view.Width, view.MinimumWidth, view.MaximumWidth),
            Resolve(content.Height, view.Height, view.MinimumHeight, view.MaximumHeight));
#if !BROWSER
        _measured[(widthConstraint, heightConstraint)] = size;
#endif
        return size;
    }

    private static double Room(double given, double set, double most)
    {
        double room = double.IsFinite(set) && set >= 0 ? set : given;
        return double.IsFinite(most) ? Math.Min(room, most) : room;
    }

    private static double Resolve(double measured, double set, double least, double most)
    {
        double value = double.IsFinite(set) && set >= 0 ? set : measured;
        value = double.IsFinite(most) ? Math.Min(value, most) : value;
        return double.IsFinite(least) ? Math.Max(value, least) : value;
    }

    /// <inheritdoc/>
    public override void PlatformArrange(Rect rect)
    {
#if BROWSER
        PlatformView.SetFrame(rect);
#else
        if (PlatformView.Frame != rect)
        {
            PlatformView.Frame = rect;
            Window.Moved();
        }

        ArrangeContent(rect.Size);
#endif
    }

    /// <inheritdoc/>
    public void Render(CushtyUi ui)
    {
        IView view = VirtualView;
        Rect frame = PlatformView.Frame;
        if (view.Visibility != Visibility.Visible || frame.Width <= 0 || frame.Height <= 0)
        {
            return;
        }

        using CushtyContainer box = ui.Column(id: PlatformView.Id)
            .Absolute((float)frame.X, (float)frame.Y)
            .Size((float)frame.Width, (float)frame.Height)
            .Snap(); // MAUI animates its own values; a spring on top would lag behind them
        if (!DrawsBackground)
        {
            box.Paint(Background);
        }

        Decorate(box, view, frame.Size);
        StyleBox(box, frame.Size);
        AddGestures(box, view);
        RenderContent(ui, frame.Size);
    }

    private void Decorate(CushtyContainer box, IView view, Size size)
    {
        if (view.Opacity < 1)
        {
            box.Opacity((float)Math.Max(0, view.Opacity));
        }

        if (view.TranslationX != 0 || view.TranslationY != 0)
        {
            box.Translate((float)view.TranslationX, (float)view.TranslationY);
        }

        double scaleX = view.Scale * view.ScaleX;
        double scaleY = view.Scale * view.ScaleY;
        if (scaleX != 1 || scaleY != 1 || view.Rotation != 0)
        {
            box.TransformOrigin((float)view.AnchorX, (float)view.AnchorY)
                .Scale((float)scaleX, (float)scaleY)
                .Rotate((float)view.Rotation);
        }

        if (view.Clip is { } clip)
        {
            box.Radius(CornerOf(clip, size)).Clip();
        }

        if (view.Shadow is { Paint: { } paint } shadow && paint.ToCushtyColor() is { } color)
        {
            box.Shadow((float)shadow.Offset.X, (float)shadow.Offset.Y, shadow.Radius,
                color.WithAlpha(color.A * shadow.Opacity));
        }

        if (!view.IsEnabled)
        {
            box.Disabled();
        }

        if (view.InputTransparent)
        {
            box.HitTest(false);
        }

        if (view.Semantics is { } semantics)
        {
            if (!NamesItself && !string.IsNullOrEmpty(semantics.Description))
            {
                box.Label(semantics.Description);
            }

            if (!string.IsNullOrEmpty(semantics.Hint))
            {
                box.Description(semantics.Hint);
            }
        }

        if (view is BindableObject bindable && ToolTipProperties.GetText(bindable) is string tip)
        {
            box.Tooltip(tip);
        }
    }

    /// <summary>The corner radius that stands for a shape: CushtyUI clips and borders to rounded boxes.</summary>
    internal static float CornerOf(IShape? shape, Size size) => shape switch
    {
        Microsoft.Maui.Controls.Shapes.RoundRectangle round => Largest(round.CornerRadius),
        Microsoft.Maui.Controls.Shapes.RoundRectangleGeometry round => Largest(round.CornerRadius),
        Microsoft.Maui.Controls.Shapes.Ellipse or Microsoft.Maui.Controls.Shapes.EllipseGeometry =>
            (float)(Math.Min(size.Width, size.Height) / 2),
        _ => 0,
    };

    private static float Largest(CornerRadius radius) => (float)Math.Max(
        Math.Max(radius.TopLeft, radius.TopRight), Math.Max(radius.BottomLeft, radius.BottomRight));

    private void AddGestures(CushtyContainer box, IView view)
    {
        if (view is not View { GestureRecognizers.Count: > 0 } control)
        {
            return;
        }

        bool taps = false, doubleTaps = false, drags = false, moves = false;
        foreach (IGestureRecognizer recognizer in control.GestureRecognizers)
        {
            taps |= recognizer is TapGestureRecognizer { NumberOfTapsRequired: <= 1 };
            doubleTaps |= recognizer is TapGestureRecognizer { NumberOfTapsRequired: 2 };
            drags |= recognizer is PanGestureRecognizer or SwipeGestureRecognizer or PointerGestureRecognizer;
            moves |= recognizer is PointerGestureRecognizer;
        }

        if (moves)
        {
            box.OnPointerMove(_pointer ??= new(), Cmd.Of(this, static handler => handler.PointerMoved()));
        }

        if (drags)
        {
            // The drag has the press, so a tap is a drag that went nowhere.
            _tapHeld = taps || doubleTaps;
            box.OnDrag(_drag ??= new(), Cmd.Of(this, static handler => handler.Dragged()));
            return;
        }

        if (taps)
        {
            box.OnClick(Cmd.Of(this, static handler => handler.Tapped(1)));
        }

        if (doubleTaps)
        {
            box.OnDoubleClick(Cmd.Of(this, static handler => handler.Tapped(2)));
        }
    }

    private void Tapped(int times)
    {
        if (VirtualView is not View view)
        {
            return;
        }

        foreach (TapGestureRecognizer tap in view.GestureRecognizers.OfType<TapGestureRecognizer>().ToArray())
        {
            if (Math.Max(1, tap.NumberOfTapsRequired) == times)
            {
                tap.SendTapped(view, null);
            }
        }
    }

    private void PointerMoved()
    {
        if (VirtualView is not View view || _pointer is not { } pointer)
        {
            return;
        }

        bool entered = pointer.Inside && !_pointerInside;
        bool left = !pointer.Inside && _pointerInside;
        _pointerInside = pointer.Inside;
        foreach (PointerGestureRecognizer recognizer in
                 view.GestureRecognizers.OfType<PointerGestureRecognizer>().ToArray())
        {
            if (entered)
            {
                recognizer.SendPointerEntered(view, PositionOf(pointer.Point), null, ButtonsMask.Primary);
            }

            if (left)
            {
                recognizer.SendPointerExited(view, PositionOf(pointer.Point), null, ButtonsMask.Primary);
            }
            else
            {
                recognizer.SendPointerMoved(view, PositionOf(pointer.Point), null, ButtonsMask.Primary);
            }
        }
    }

    // MAUI asks for the position relative to an element; only the view itself is answered.
    private Func<IElement?, Point?> PositionOf(Vector2 point) =>
        element => element == null || ReferenceEquals(element, VirtualView) ? new Point(point.X, point.Y) : null;

    private void Dragged()
    {
        if (VirtualView is not View view || _drag is not { } drag)
        {
            return;
        }

        IGestureRecognizer[] recognizers = [.. view.GestureRecognizers];
        bool down = drag.Phase == CushtyUI.DragPhase.Down;
        bool up = drag.Phase == CushtyUI.DragPhase.Up;
        if (down)
        {
            _panId++;
        }

        foreach (IGestureRecognizer recognizer in recognizers)
        {
            switch (recognizer)
            {
                case IPanGestureController pan when down:
                    pan.SendPanStarted(view, _panId);
                    break;
                case IPanGestureController pan when up && drag.Cancelled:
                    pan.SendPanCanceled(view, _panId);
                    break;
                case IPanGestureController pan when up:
                    pan.SendPanCompleted(view, _panId);
                    break;
                case IPanGestureController pan:
                    pan.SendPan(view, drag.Travel.X, drag.Travel.Y, _panId);
                    break;
                case SwipeGestureRecognizer swipe when up && !drag.Cancelled && SwipeOf(drag.Travel, swipe.Threshold) is { } way
                    && swipe.Direction.HasFlag(way):
                    swipe.SendSwiped(view, way);
                    break;
                case PointerGestureRecognizer pointer when down:
                    pointer.SendPointerPressed(view, PositionOf(drag.Point), null, ButtonsMask.Primary);
                    break;
                case PointerGestureRecognizer pointer when up:
                    pointer.SendPointerReleased(view, PositionOf(drag.Point), null, ButtonsMask.Primary);
                    break;
            }
        }

        if (up && _tapHeld && !drag.Cancelled && drag.Travel.Length() < 4)
        {
            Tapped(1);
            if (drag.Clicks == 2)
            {
                Tapped(2);
            }
        }
    }

    private static SwipeDirection? SwipeOf(Vector2 travel, uint threshold)
    {
        if (Math.Max(Math.Abs(travel.X), Math.Abs(travel.Y)) < threshold)
        {
            return null;
        }

        return Math.Abs(travel.X) > Math.Abs(travel.Y)
            ? travel.X > 0 ? SwipeDirection.Right : SwipeDirection.Left
            : travel.Y > 0 ? SwipeDirection.Down : SwipeDirection.Up;
    }

    /// <summary>Tells the view whether the control in it has the keyboard focus.</summary>
    protected Cmd FocusChanged => Cmd.Of(this, static handler =>
    {
        bool focused = handler.Window.FocusIsIn(handler.PlatformView.Id);
        if (handler.VirtualView.IsFocused != focused)
        {
            handler.VirtualView.IsFocused = focused;
        }
    });

    /// <summary>Measures a text with the engine that draws it.</summary>
    protected Size MeasureText(string? text, ITextStyle style, double width = double.PositiveInfinity, bool wrap = false,
        double lineHeight = -1) =>
        Window.Text.Measure(text, style.Font, SizeOf(style.Font), width, wrap, lineHeight, style.CharacterSpacing);

    /// <summary>A font's size, or the default where it has none.</summary>
    protected static double SizeOf(Microsoft.Maui.Font font) =>
        double.IsFinite(font.Size) && font.Size > 0 ? font.Size : 14;

    /// <summary>Gives an element a MAUI text style.</summary>
    protected CushtyElement StyleText(CushtyElement element, ITextStyle style)
    {
        element.FontSize((float)SizeOf(style.Font)).Font(Window.Fonts.Resolve(style.Font))
            .TextColor(style.TextColor.ToCushtyOrNull());
        if (style.CharacterSpacing != 0)
        {
            element.LetterSpacing((float)style.CharacterSpacing);
        }

        return element;
    }
}

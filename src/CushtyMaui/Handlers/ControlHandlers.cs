using CushtyMaui.Platform;
using CushtyUI;
using CushtyUI.Imaging;

namespace CushtyMaui.Handlers;

/// <summary>What shows an image: loads it and renders again when it arrives.</summary>
public abstract class CushtyImageHandlerBase<TView> : CushtyViewHandler<TView>
    where TView : class, IView
{
    private IImageSource? _asked;
    private CancellationTokenSource? _loading;

    /// <summary>The image once loaded.</summary>
    protected CushtyImage? Picture { get; private set; }

    /// <summary>Loads <paramref name="source"/> if it isn't the one shown.</summary>
    protected void Load(IImageSource? source, IImageSourcePart? part)
    {
        if (ReferenceEquals(source, _asked))
        {
            return;
        }

        _asked = source;
        _loading?.Cancel();
        _loading = new CancellationTokenSource();
        Picture = null;
        if (source is { IsEmpty: false } and not IFontImageSource)
        {
            _ = LoadAsync(source, part, _loading.Token);
        }
    }

    private async Task LoadAsync(IImageSource source, IImageSourcePart? part, CancellationToken cancel)
    {
        CushtyWindow window = Window;
        CushtyImage? picture = null;
        try
        {
            picture = await window.Images.LoadAsync(source, cancel);
            if (picture is { State: ImageState.Loading })
            {
                // The size is known once decoded, and the layout needs it.
                await Task.Run(() => picture.Wait(TimeSpan.FromSeconds(30)), cancel);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception error) when (error is IOException or HttpRequestException or InvalidOperationException)
        {
            System.Diagnostics.Trace.TraceWarning($"CushtyMaui: an image didn't load: {error.Message}");
        }

        if (!cancel.IsCancellationRequested)
        {
            Picture = picture;
            part?.UpdateIsLoading(false);
            window.InvalidateLayout();
        }
    }

    /// <summary>The image's own size, or its glyph's.</summary>
    protected Size NaturalSize(IImageSource? source)
    {
        if (source is IFontImageSource font)
        {
            return Window.Text.Measure(font.Glyph, font.Font, font.Font.Size > 0 ? font.Font.Size : 30);
        }

        return Picture is { PixelWidth: > 0 } picture ? new Size(picture.Size.X, picture.Size.Y) : Size.Zero;
    }

    /// <summary>Describes the image, or the glyph of a font image.</summary>
    protected void DrawImage(CushtyUi ui, IImageSource? source, Aspect aspect, Size size)
    {
        if (source is IFontImageSource font)
        {
            using (ui.Row().Size((float)size.Width, (float)size.Height).ItemsCenter().JustifyCenter())
            {
                ui.Text(font.Glyph ?? "", role: Role.Decoration).FontSize((float)(font.Font.Size > 0 ? font.Font.Size : 30))
                    .Font(Window.Fonts.Resolve(font.Font)).TextColor(font.Color.ToCushtyOrNull());
            }
        }
        else if (Picture is { } picture)
        {
            // MAUI has no way to say an image is only decoration: one with no description is taken for it.
            string? name = VirtualView.Semantics?.Description;
            ui.Image(picture, role: string.IsNullOrEmpty(name) ? Role.Decoration : null, label: name ?? "").Fit(aspect.ToCushty())
                .Size((float)size.Width, (float)size.Height).Snap();
        }
    }

    /// <inheritdoc/>
    protected override void DisconnectHandler(CushtyView platformView)
    {
        _loading?.Cancel();
        base.DisconnectHandler(platformView);
    }

    /// <summary>An image's size in the room given, keeping its proportions.</summary>
    protected static Size Fit(Size natural, double width, double height)
    {
        if (natural.Width <= 0 || natural.Height <= 0)
        {
            return Size.Zero;
        }

        double scale = Math.Min(1, Math.Min(width / natural.Width, height / natural.Height));
        return new Size(natural.Width * scale, natural.Height * scale);
    }
}

/// <summary>An image.</summary>
public class CushtyImageHandler : CushtyImageHandlerBase<Microsoft.Maui.IImage>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Load(VirtualView.Source, VirtualView);
        Size natural = NaturalSize(VirtualView.Source);

        // With one side set, the other follows the picture's proportions.
        if (VirtualView.Height >= 0 && !(VirtualView.Width >= 0) && natural.Height > 0)
        {
            natural = new Size(natural.Width * VirtualView.Height / natural.Height, VirtualView.Height);
        }
        else if (VirtualView.Width >= 0 && !(VirtualView.Height >= 0) && natural.Width > 0)
        {
            natural = new Size(VirtualView.Width, natural.Height * VirtualView.Width / natural.Width);
        }

        return Fit(natural, width, height);
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) => DrawImage(ui, VirtualView.Source, VirtualView.Aspect, size);
}

/// <summary>What buttons share: the fill, border, corners and presses.</summary>
public abstract class CushtyButtonHandlerBase<TView> : CushtyImageHandlerBase<TView>
    where TView : class, IView, Microsoft.Maui.IButton
{
    /// <inheritdoc/>
    protected override bool DrawsBackground => true;

    /// <summary>The colour a button has when none is set.</summary>
    protected virtual ColorF DefaultFill => Window.Palette.AccentFill;

    /// <summary>The space inside the button, the platform's where the view sets none.</summary>
    protected static Thickness PaddingOf(IPadding view) => double.IsNaN(view.Padding.Left) ? new Thickness(16, 9) : view.Padding;

    /// <summary>Opens the button's box, for its content.</summary>
    protected CushtyContainer OpenButton(CushtyUi ui, Size size, string name)
    {
        IButtonStroke stroke = VirtualView;
        Thickness padding = PaddingOf(VirtualView);
        CushtyContainer button = ui.Row(id: PlatformView.ControlId, role: Role.Button, label: name)
            .Size((float)size.Width, (float)size.Height)
            .Pad(new Edges((float)padding.Left, (float)padding.Top, (float)padding.Right, (float)padding.Bottom))
            .ItemsCenter().JustifyCenter()
            .Radius(stroke.CornerRadius >= 0 ? stroke.CornerRadius : 8)
            .Focusable()
            .OnClick(Cmd.Of(this, static handler => handler.Click()))
            .OnFocusChange(FocusChanged);
        ColorF fill = DefaultFill;
        if (Background is { } background)
        {
            button.Paint(background);
            fill = background.ToCushtyColor() ?? ColorF.Transparent;
        }
        else
        {
            button.Fill(fill);
        }

        if (fill.A > 0.05f)
        {
            // Lighter on a dark fill and darker on a light one, so the change shows on either.
            ColorF towards = fill.Luminance > 0.4f ? ColorF.Black : ColorF.White;
            button.HoverFill(fill.Mix(towards, 0.10f).WithAlpha(fill.A)).PressedFill(fill.Mix(towards, 0.20f).WithAlpha(fill.A));
        }
        else
        {
            button.HoverFill(Window.Palette.Hover).PressedFill(Window.Palette.Pressed);
        }

        if (stroke.StrokeThickness > 0 && stroke.StrokeColor is { } color)
        {
            button.Border((float)stroke.StrokeThickness, color.ToCushty());
        }

        return button;
    }

    private void Click()
    {
        VirtualView.Pressed();
        VirtualView.Released();
        VirtualView.Clicked();
    }
}

/// <summary>A text button, with an image where it has one.</summary>
public class CushtyButtonHandler : CushtyButtonHandlerBase<Microsoft.Maui.IButton>
{
    private ITextButton? Words => VirtualView as ITextButton;

    private IImageSource? Icon => (VirtualView as IImageSourcePart)?.Source;

    private Button.ButtonContentLayout Arrangement =>
        (VirtualView as Button)?.ContentLayout ?? new(Button.ButtonContentLayout.ImagePosition.Left, 10);

    private bool Stacked => Arrangement.Position is Button.ButtonContentLayout.ImagePosition.Top
        or Button.ButtonContentLayout.ImagePosition.Bottom;

    private Size IconSize()
    {
        Load(Icon, VirtualView as IImageSourcePart);
        return NaturalSize(Icon);
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Thickness padding = PaddingOf(VirtualView);
        Size text = Words is { Text.Length: > 0 } words ? MeasureText(words.Text, words) : Size.Zero;
        Size icon = IconSize();
        double gap = icon.Width > 0 && text.Width > 0 ? Arrangement.Spacing : 0;
        Size content = Stacked
            ? new Size(Math.Max(text.Width, icon.Width), text.Height + icon.Height + gap)
            : new Size(text.Width + icon.Width + gap, Math.Max(text.Height, icon.Height));
        return new Size(Math.Min(width, content.Width + padding.HorizontalThickness + 2),
            content.Height + padding.VerticalThickness);
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        string text = Words?.Text ?? "";
        using CushtyContainer button = OpenButton(ui, size, VirtualView.Semantics?.Description ?? text);
        Size icon = IconSize();
        button.Direction(Stacked ? Axis.Column : Axis.Row).Gap((float)Arrangement.Spacing);
        bool after = Arrangement.Position is Button.ButtonContentLayout.ImagePosition.Right
            or Button.ButtonContentLayout.ImagePosition.Bottom;
        if (icon.Width > 0 && !after)
        {
            DrawImage(ui, Icon, Aspect.AspectFit, icon);
        }

        if (Words is { } words && text.Length > 0)
        {
            CushtyElement label = StyleText(ui.Text(text), words).Snap();
            label.Ellipsis();
            if (words.TextColor == null)
            {
                label.TextColor(Background == null ? Window.Palette.OnAccent : Window.Palette.Text);
            }
        }

        if (icon.Width > 0 && after)
        {
            DrawImage(ui, Icon, Aspect.AspectFit, icon);
        }
    }
}

/// <summary>A button that is an image.</summary>
public class CushtyImageButtonHandler : CushtyButtonHandlerBase<IImageButton>
{
    /// <inheritdoc/>
    protected override ColorF DefaultFill => ColorF.Transparent;

    private Thickness Inset => double.IsNaN(VirtualView.Padding.Left) ? Thickness.Zero : VirtualView.Padding;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Load(VirtualView.Source, VirtualView);
        Size size = Fit(NaturalSize(VirtualView.Source), width - Inset.HorizontalThickness, height - Inset.VerticalThickness);
        return new Size(size.Width + Inset.HorizontalThickness, size.Height + Inset.VerticalThickness);
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        using CushtyContainer button = OpenButton(ui, size, VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Image");
        button.Pad(0).Clip();
        DrawImage(ui, VirtualView.Source, VirtualView.Aspect,
            new Size(Math.Max(0, size.Width - Inset.HorizontalThickness), Math.Max(0, size.Height - Inset.VerticalThickness)));
    }
}

/// <summary>A checkbox.</summary>
public class CushtyCheckBoxHandler : CushtyViewHandler<ICheckBox>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(28, 28);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.ItemsCenter().JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) =>
        ui.Checkbox(VirtualView.IsChecked, Cmd.Of(this, static handler =>
                handler.VirtualView.IsChecked = !handler.VirtualView.IsChecked), id: PlatformView.ControlId,
            label: VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Checkbox").OnFocusChange(FocusChanged);
}

/// <summary>A switch.</summary>
public class CushtySwitchHandler : CushtyViewHandler<ISwitch>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(40, 28);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.ItemsCenter().JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        SwitchStyle style = new();
        if (VirtualView.TrackColor is { } track)
        {
            style = style with { On = track.ToCushty() };
        }

        if (VirtualView.ThumbColor is { } thumb)
        {
            style = style with { KnobOn = thumb.ToCushty(), KnobOff = thumb.ToCushty() };
        }

        ui.Switch(VirtualView.IsOn, Cmd.Of(this, static handler => handler.VirtualView.IsOn = !handler.VirtualView.IsOn),
            style, id: PlatformView.ControlId,
            label: VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Switch").OnFocusChange(FocusChanged);
    }
}

/// <summary>A radio button: the group is MAUI's.</summary>
public class CushtyRadioButtonHandler : CushtyViewHandler<IRadioButton>
{
    private string Words => (VirtualView as RadioButton)?.ContentAsString() ?? VirtualView.Content?.ToString() ?? "";

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        if (VirtualView.PresentedContent is { } content)
        {
            Window.HandlerOf(content);
            return VirtualView.CrossPlatformMeasure(width, height);
        }

        Size text = MeasureText(Words, VirtualView);
        return new Size(Math.Min(width, text.Width + 42), Math.Max(28, text.Height + 6));
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        if (VirtualView.PresentedContent != null)
        {
            VirtualView.CrossPlatformArrange(new Rect(Point.Zero, size));
        }
    }

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (VirtualView.PresentedContent is { } content)
        {
            Window.RenderView(content, ui);
            return;
        }

        StyleText(ui.Radio(Words, VirtualView.IsChecked,
            Cmd.Of(this, static handler => handler.VirtualView.IsChecked = true), id: PlatformView.ControlId), VirtualView)
            .OnFocusChange(FocusChanged);
    }
}

/// <summary>A slider.</summary>
public class CushtySliderHandler : CushtyViewHandler<ISlider>
{
    private SliderState _state = new();
    private bool _dragging;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(Math.Min(width, 200), 28);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        float least = (float)VirtualView.Minimum;
        float most = (float)Math.Max(VirtualView.Maximum, VirtualView.Minimum + 1e-6);
        if (_state.Min != least || _state.Max != most)
        {
            _state = new SliderState(least, most, (float)VirtualView.Value);
        }
        else if (!_state.Held)
        {
            _state.Value = (float)VirtualView.Value;
        }

        ui.Slider(_state, Cmd.Of(this, static handler => handler.Moved()), id: PlatformView.ControlId,
                label: VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Slider")
            .FillWidth().OnFocusChange(FocusChanged);
    }

    private void Moved()
    {
        if (_state.Held && !_dragging)
        {
            _dragging = true;
            VirtualView.DragStarted();
        }

        VirtualView.Value = _state.Value;
        if (!_state.Held && _dragging)
        {
            _dragging = false;
            VirtualView.DragCompleted();
        }
    }
}

/// <summary>A stepper: two buttons.</summary>
public class CushtyStepperHandler : CushtyViewHandler<IStepper>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(84, 32);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        using (ui.Row(id: PlatformView.ControlId).Size((float)size.Width, (float)size.Height).Gap(4))
        {
            ui.Button(Icons.Minus, Cmd.Of(this, static handler => handler.Step(-1)), label: "Decrease").Share().FillHeight()
                .Disabled(VirtualView.Value <= VirtualView.Minimum);
            ui.Button(Icons.Plus, Cmd.Of(this, static handler => handler.Step(1)), label: "Increase").Share().FillHeight()
                .Disabled(VirtualView.Value >= VirtualView.Maximum);
        }
    }

    private void Step(int way) => VirtualView.Value =
        Math.Clamp(VirtualView.Value + (way * VirtualView.Interval), VirtualView.Minimum, VirtualView.Maximum);
}

/// <summary>A progress bar.</summary>
public class CushtyProgressBarHandler : CushtyViewHandler<IProgress>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(Math.Min(width, 200), 6);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) =>
        ui.Progress((float)Math.Clamp(VirtualView.Progress, 0, 1), VirtualView.ProgressColor.ToCushtyOrNull(),
            id: PlatformView.ControlId, label: VirtualView.Semantics?.Description ?? "Progress").FillWidth();
}

/// <summary>A spinner, while it runs.</summary>
public class CushtyActivityIndicatorHandler : CushtyViewHandler<IActivityIndicator>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(24, 24);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.ItemsCenter().JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (VirtualView.IsRunning)
        {
            ui.Spinner(id: PlatformView.ControlId, label: VirtualView.Semantics?.Description ?? "Loading")
                .Size((float)Math.Min(size.Width, size.Height)).TextColor(VirtualView.Color.ToCushtyOrNull());
        }
    }
}

/// <summary>A picker: a dropdown.</summary>
public class CushtyPickerHandler : CushtyViewHandler<IPicker>
{
    private readonly SelectState _state = new(-1);
    private SelectOption[] _options = [];

    private void Sync()
    {
        IList<string> items = VirtualView.Items;
        if (_options.Length != items.Count || !_options.Select(option => option.Label).SequenceEqual(items))
        {
            _options = [.. items.Select(item => new SelectOption(item ?? ""))];
        }

        _state.Selected = VirtualView.SelectedIndex;
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        double widest = VirtualView.Items.Append(VirtualView.Title ?? "").Max(item => MeasureText(item, VirtualView).Width);
        return new Size(Math.Min(width, widest + 48), Math.Max(32, MeasureText("X", VirtualView).Height + 14));
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Sync();
        string name = VirtualView.Semantics?.Description ?? VirtualView.Title ?? VirtualView.AutomationId ?? "Picker";
        ui.Select(_state, _options, Cmd.Of(this, static handler => handler.VirtualView.SelectedIndex = handler._state.Selected),
                id: PlatformView.ControlId, label: name)
            .Size((float)size.Width, (float)size.Height).OnFocusChange(FocusChanged);
        if (VirtualView.SelectedIndex < 0 && !string.IsNullOrEmpty(VirtualView.Title))
        {
            ui.Text(VirtualView.Title, role: Role.Decoration).Muted().Pin(Align.Start, Align.Center, 10).HitTest(false);
        }
    }
}

/// <summary>A date picker.</summary>
public class CushtyDatePickerHandler : CushtyViewHandler<IDatePicker>
{
    private DateState? _state;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(Math.Min(width, 150), 32);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        DateOnly? date = DayOf(VirtualView.Date);
        DateOnly least = DayOf(VirtualView.MinimumDate) ?? DateOnly.MinValue;
        DateOnly most = DayOf(VirtualView.MaximumDate) ?? DateOnly.MaxValue;
        if (_state == null || _state.Min != least || _state.Max != most)
        {
            _state = new DateState(date, least, most) { Optional = true };
        }
        else if (_state.Date != date)
        {
            _state.Date = date;
        }

        ui.DateField(_state, Cmd.Of(this, static handler => handler.VirtualView.Date =
                handler._state!.Date?.ToDateTime(TimeOnly.MinValue)), id: PlatformView.ControlId,
            label: VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Date")
            .Size((float)size.Width, (float)size.Height).OnFocusChange(FocusChanged);
    }

    private static DateOnly? DayOf(DateTime? date) => date is { } day ? DateOnly.FromDateTime(day) : null;
}

/// <summary>A time picker.</summary>
public class CushtyTimePickerHandler : CushtyViewHandler<ITimePicker>
{
    private readonly TimeState _state = new(null) { Optional = true };

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(Math.Min(width, 130), 32);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        TimeOnly? time = VirtualView.Time is { } span ? TimeOnly.FromTimeSpan(span) : null;
        if (_state.Time != time)
        {
            _state.Time = time;
        }

        ui.TimeField(_state, Cmd.Of(this, static handler => handler.VirtualView.Time = handler._state.Time?.ToTimeSpan()),
                id: PlatformView.ControlId, label: VirtualView.Semantics?.Description ?? VirtualView.AutomationId ?? "Time")
            .Size((float)size.Width, (float)size.Height).OnFocusChange(FocusChanged);
    }
}

/// <summary>The shapes: rectangles, ellipses, lines, polygons and paths, and a box view.</summary>
public class CushtyShapeHandler : CushtyViewHandler<IShapeView>
{
    private VectorPath? _fill;
    private VectorPath? _line;
    private (Size Size, int Version) _made;

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size)
    {
        // A box view's background follows its corners, as its colour does.
        if (VirtualView is BoxView { CornerRadius: var corners })
        {
            box.Radius((float)Math.Max(Math.Max(corners.TopLeft, corners.TopRight), Math.Max(corners.BottomLeft, corners.BottomRight)));
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        // A path or polygon is as large as its points; the rest fill what they're given, and are 40 where it's endless.
        if (VirtualView is Microsoft.Maui.Controls.Shapes.Path or Microsoft.Maui.Controls.Shapes.Polygon
                or Microsoft.Maui.Controls.Shapes.Polyline or Microsoft.Maui.Controls.Shapes.Line
            && VirtualView.Shape?.PathForBounds(new Rect(0, 0, 0, 0)) is { OperationCount: > 0 } path)
        {
            Microsoft.Maui.Graphics.RectF bounds = path.Bounds;
            return new Size(Math.Min(width, bounds.Right + VirtualView.StrokeThickness),
                Math.Min(height, bounds.Bottom + VirtualView.StrokeThickness));
        }

        return VirtualView is BoxView ? new Size(40, 40) : Size.Zero;
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (_made != (size, Window.LayoutVersion))
        {
            _made = (size, Window.LayoutVersion);
            PathF? path = VirtualView.Shape?.PathForBounds(new Rect(Point.Zero, size));
            float width = (float)size.Width, height = (float)size.Height;
            _fill = path?.ToCushty(width, height);
            _line = VirtualView.StrokeThickness > 0
                ? path?.ToCushty(width, height, new PathStroke((float)VirtualView.StrokeThickness, CapOf(), JoinOf()))
                : null;
        }

        if (_fill != null && VirtualView.Fill.ToCushtyColor() is { } fill)
        {
            Draw(ui.Icon(_fill, role: Role.Decoration), fill, size);
        }

        if (_line != null && VirtualView.Stroke.ToCushtyColor() is { } stroke)
        {
            Draw(ui.Icon(_line, role: Role.Decoration), stroke, size);
        }
    }

    private static void Draw(CushtyElement icon, ColorF color, Size size) =>
        icon.Absolute(0, 0).Size((float)size.Width, (float)size.Height).TextColor(color).Snap();

    private CushtyUI.Imaging.LineCap CapOf() => VirtualView.StrokeLineCap switch
    {
        Microsoft.Maui.Graphics.LineCap.Round => CushtyUI.Imaging.LineCap.Round,
        Microsoft.Maui.Graphics.LineCap.Square => CushtyUI.Imaging.LineCap.Square,
        _ => CushtyUI.Imaging.LineCap.Butt,
    };

    private CushtyUI.Imaging.LineJoin JoinOf() => VirtualView.StrokeLineJoin switch
    {
        Microsoft.Maui.Graphics.LineJoin.Round => CushtyUI.Imaging.LineJoin.Round,
        Microsoft.Maui.Graphics.LineJoin.Bevel => CushtyUI.Imaging.LineJoin.Bevel,
        _ => CushtyUI.Imaging.LineJoin.Miter,
    };
}

/// <summary>A web view, with the system's browser engine.</summary>
public class CushtyWebViewHandler : CushtyViewHandler<Microsoft.Maui.IWebView>, IWebViewDelegate
{
    private readonly WebViewState _state = new();
    private IWebViewSource? _shown;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) =>
        new(double.IsInfinity(width) ? 300 : width, double.IsInfinity(height) ? 300 : height);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (!ReferenceEquals(_shown, VirtualView.Source))
        {
            _shown = VirtualView.Source;
            _shown?.Load(this);
        }

        ui.WebView(_state, Cmd.Of(this, static handler => handler.Changed()), id: PlatformView.ControlId,
            label: VirtualView.Semantics?.Description ?? "Web page").Size((float)size.Width, (float)size.Height);
    }

    private void Changed()
    {
        VirtualView.CanGoBack = _state.CanGoBack;
        VirtualView.CanGoForward = _state.CanGoForward;
    }

    /// <summary>Shows a page's text.</summary>
    public void LoadHtml(string? html, string? baseUrl) => _state.ShowHtml(html ?? "");

    /// <summary>Goes to an address.</summary>
    public void LoadUrl(string? url)
    {
        if (!string.IsNullOrEmpty(url))
        {
            _state.Navigate(url);
        }
    }

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
        switch (command)
        {
            case nameof(Microsoft.Maui.IWebView.GoBack):
                _state.GoBack();
                break;
            case nameof(Microsoft.Maui.IWebView.GoForward):
                _state.GoForward();
                break;
            case nameof(Microsoft.Maui.IWebView.Reload):
                _state.Reload();
                break;
            case nameof(Microsoft.Maui.IWebView.Eval) when args is string script:
                _state.RunScript(script);
                break;
            default:
                base.Invoke(command, args);
                break;
        }
    }
}

/// <summary>Stands in for a control this library can't draw yet, and says which.</summary>
public class CushtyUnsupportedHandler : CushtyViewHandler<IView>
{
    private string Words => $"{VirtualView.GetType().Name} isn't supported by CushtyMaui";

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) => new(Math.Min(width, 280), 40);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) =>
        box.Border(1, Window.Palette.Warning).Radius(6).Pad(8).JustifyCenter();

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) => ui.Text(Words).Small().Ellipsis();
}

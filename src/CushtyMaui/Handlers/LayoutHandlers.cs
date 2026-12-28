using CushtyMaui.Platform;
using CushtyUI;

namespace CushtyMaui.Handlers;

/// <summary>Grids, stacks, flex and absolute layouts: MAUI works out where the children go.</summary>
public class CushtyLayoutHandler : CushtyViewHandler<Microsoft.Maui.ILayout>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        foreach (IView child in VirtualView)
        {
            Window.HandlerOf(child);
        }

        return VirtualView.CrossPlatformMeasure(width, height);
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size) => VirtualView.CrossPlatformArrange(new Rect(Point.Zero, size));

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size) => box.Clip(VirtualView.ClipsToBounds);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        bool layered = false;
        for (int i = 0; i < VirtualView.Count; i++)
        {
            layered |= VirtualView[i].ZIndex != 0;
        }

        if (layered)
        {
            foreach (IView child in VirtualView.OrderBy(child => child.ZIndex))
            {
                Window.RenderView(child, ui);
            }

            return;
        }

        // By index: enumerating the layout would allocate on each render.
        for (int i = 0; i < VirtualView.Count; i++)
        {
            Window.RenderView(VirtualView[i], ui);
        }
    }

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
        base.Invoke(command, args); // Add, Remove, Clear, Insert, Update: the next render reads the children afresh
        Window.InvalidateLayout();
    }
}

/// <summary>What shows one view inside itself: a content view, and the base of pages and borders.</summary>
public class CushtyContentHandler<TView> : CushtyViewHandler<TView>
    where TView : class, IContentView
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        if (VirtualView.PresentedContent is { } content)
        {
            Window.HandlerOf(content);
        }

        return VirtualView.CrossPlatformMeasure(width, height);
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size) => VirtualView.CrossPlatformArrange(new Rect(Point.Zero, size));

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size) => Window.RenderView(VirtualView.PresentedContent, ui);
}

/// <summary>A content view.</summary>
public class CushtyContentViewHandler : CushtyContentHandler<IContentView>;

/// <summary>A content page: it fills the room it's given.</summary>
public class CushtyPageHandler : CushtyContentHandler<IContentView>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Size size = base.MeasureContent(width, height);
        return new Size(double.IsInfinity(width) ? size.Width : width, double.IsInfinity(height) ? size.Height : height);
    }
}

/// <summary>A border: its stroke, and its shape as a corner radius.</summary>
public class CushtyBorderHandler : CushtyContentHandler<IBorderView>
{
    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size)
    {
        box.Radius(CornerOf(VirtualView.Shape, size)).Clip();
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        base.RenderContent(ui, size);
        if (VirtualView.StrokeThickness > 0 && VirtualView.Stroke.ToCushtyColor() is { } stroke)
        {
            // On a box of its own over the content: a border on the outer box would move what is inside it.
            CushtyElement line = ui.Box(role: Role.Decoration).Absolute(0, 0).Size((float)size.Width, (float)size.Height)
                .Radius(CornerOf(VirtualView.Shape, size)).Border((float)VirtualView.StrokeThickness, stroke)
                .HitTest(false).Snap();
            if (VirtualView.StrokeDashPattern is { Length: > 0 })
            {
                line.BorderLine(BorderLine.Dashed);
            }
        }
    }
}

/// <summary>A scroll view: CushtyUI scrolls it, and MAUI hears where to.</summary>
public class CushtyScrollViewHandler : CushtyViewHandler<IScrollView>
{
    private Size _content;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        if (VirtualView.PresentedContent is not { } content)
        {
            return Size.Zero;
        }

        Window.HandlerOf(content);
        Size size = VirtualView.CrossPlatformMeasure(width, height);
        return new Size(Math.Min(size.Width, width), Math.Min(size.Height, height));
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        // MAUI places the content at its own size, as large as the view at least.
        VirtualView.CrossPlatformArrange(new Rect(Point.Zero, size));
        Thickness padding = VirtualView.Padding;
        Rect inside = VirtualView.PresentedContent?.Frame ?? Rect.Zero;
        Thickness margin = VirtualView.PresentedContent?.Margin ?? Thickness.Zero;
        _content = new Size(Math.Max(size.Width, inside.Right + margin.Right + padding.Right),
            Math.Max(size.Height, inside.Bottom + margin.Bottom + padding.Bottom));
    }

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size)
    {
        box.Clip().Scroll(VirtualView.Orientation switch
        {
            ScrollOrientation.Horizontal => ScrollMode.Horizontal,
            ScrollOrientation.Both => ScrollMode.Both,
            ScrollOrientation.Neither => ScrollMode.None,
            _ => ScrollMode.Vertical,
        });
        box.OnScroll(Cmd.Of(this, static handler => handler.Scrolled()));
        if (VirtualView.VerticalScrollBarVisibility == ScrollBarVisibility.Never
            && VirtualView.HorizontalScrollBarVisibility == ScrollBarVisibility.Never)
        {
            box.Scrollbars(0);
        }
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        using (ui.Column(id: PlatformView.ControlId).Size((float)_content.Width, (float)_content.Height).KeepSize().Snap())
        {
            Window.RenderView(VirtualView.PresentedContent, ui);
        }
    }

    private void Scrolled()
    {
        Vector2 offset = Window.ScrollOffsetOf(PlatformView.Id);
        VirtualView.HorizontalOffset = offset.X;
        VirtualView.VerticalOffset = offset.Y;
    }

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
        if (command == nameof(IScrollView.RequestScrollTo) && args is ScrollToRequest request)
        {
            Window.ScrollTo(PlatformView.Id, (float)request.VerticalOffset, (float)request.HorizontalOffset);
            VirtualView.HorizontalOffset = request.HorizontalOffset;
            VirtualView.VerticalOffset = request.VerticalOffset;
            VirtualView.ScrollFinished();
            return;
        }

        base.Invoke(command, args);
    }
}

/// <summary>A refresh view: its content, with a spinner over the top while it refreshes.</summary>
public class CushtyRefreshViewHandler : CushtyViewHandler<IRefreshView>
{
    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        if (VirtualView.Content is not { } content)
        {
            return Size.Zero;
        }

        Window.HandlerOf(content);
        return content.Measure(width, height);
    }

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size) => VirtualView.Content?.Arrange(new Rect(Point.Zero, size));

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Window.RenderView(VirtualView.Content, ui);
        if (VirtualView.IsRefreshing)
        {
            ui.Spinner(label: "Refreshing").Pin(Align.Center, Align.Start, 0, 12)
                .TextColor(VirtualView.RefreshColor.ToCushtyColor());
        }
    }
}

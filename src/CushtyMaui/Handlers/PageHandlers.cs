using CushtyMaui.Platform;
using CushtyUI;

namespace CushtyMaui.Handlers;

/// <summary>
/// What shows a page inside itself with a bar round it: navigation, tabbed and flyout pages, and Shell. The page
/// shown is placed under the bars; the bars are CushtyUI's.
/// </summary>
public abstract class CushtyChromeHandler<TPage> : CushtyViewHandler<IView>
    where TPage : Microsoft.Maui.Controls.Page
{
    /// <summary>How high the title bar is.</summary>
    protected const float BarHeight = 48;

    /// <summary>How high a row of tabs is.</summary>
    protected const float TabsHeight = 40;

    /// <summary>The page.</summary>
    protected TPage Page => (TPage)VirtualView;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height) =>
        new(double.IsInfinity(width) ? 400 : width, double.IsInfinity(height) ? 400 : height);

    /// <summary>
    /// Describes a title bar: a back or menu button, the page's title or title view, and its toolbar items.
    /// </summary>
    protected void Bar(CushtyUi ui, float x, float width, Microsoft.Maui.Controls.Page? page, View? titleView, Cmd back,
        Cmd menu, Color? background, Color? foreground)
    {
        ColorF fill = background?.ToCushty() ?? Window.Palette.Surface;
        ColorF ink = foreground?.ToCushty() ?? Window.Palette.Text;
        using (ui.Row(id: "bar", role: Role.Navigation, label: "Title bar").Absolute(x, 0).Size(width, BarHeight).PadX(12).Gap(8)
                   .ItemsCenter().Fill(fill).BorderBottom(1, Window.Palette.Border).Snap())
        {
            if (menu.IsSet)
            {
                ui.Button(Icons.Menu, menu, ButtonKind.Ghost, label: "Menu").TextColor(ink);
            }

            if (back.IsSet)
            {
                ui.Button(Icons.Back, back, ButtonKind.Ghost, label: "Back").TextColor(ink);
            }

            if (titleView != null)
            {
                using (ui.Column(id: "title-view").Grow().Height(BarHeight))
                {
                    Window.RenderView(titleView, ui);
                }
            }
            else
            {
                ui.Text(page?.Title ?? "", role: Role.Heading).Heading().Bold().TextColor(ink).Grow().Ellipsis();
            }

            int index = 0;
            foreach (ToolbarItem item in page?.ToolbarItems.OrderBy(item => item.Order).ThenBy(item => item.Priority).ToArray() ?? [])
            {
                ui.Button(item.Text ?? "", Cmd.Of(item, static pressed => ((IMenuItemController)pressed).Activate()),
                    ButtonKind.Ghost, id: 1000 + index++).TextColor(ink).Disabled(!item.IsEnabled);
            }
        }
    }

    /// <summary>Places a title view in the room a bar leaves it.</summary>
    protected void PlaceTitle(View? titleView, double width)
    {
        if (titleView != null)
        {
            Window.Place(titleView, new Rect(0, 0, Math.Max(0, width - 120), BarHeight));
        }
    }

    /// <summary>Places a page in a part of this one.</summary>
    protected void PlacePage(Microsoft.Maui.Controls.Page? page, double x, double y, double width, double height)
    {
        if (page != null)
        {
            Window.Place(page, new Rect(x, y, Math.Max(0, width), Math.Max(0, height)));
        }
    }
}

/// <summary>A navigation page: the page on top of its stack, under a bar with a back button.</summary>
public class CushtyNavigationPageHandler : CushtyChromeHandler<NavigationPage>
{
    private bool HasBar => Page.CurrentPage is { } page && NavigationPage.GetHasNavigationBar(page);

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        double top = HasBar ? BarHeight : 0;
        PlacePage(Page.CurrentPage, 0, top, size.Width, size.Height - top);
        PlaceTitle(Page.CurrentPage is { } page ? NavigationPage.GetTitleView(page) : null, size.Width);
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (Page.CurrentPage is not { } page)
        {
            return;
        }

        if (HasBar)
        {
            bool canGoBack = Page.Navigation.NavigationStack.Count > 1 && NavigationPage.GetHasBackButton(page);
            Bar(ui, 0, (float)size.Width, page, NavigationPage.GetTitleView(page),
                canGoBack ? Cmd.Of(this, static handler => handler.Back()) : default, default,
                Page.BarBackgroundColor, Page.BarTextColor);
        }

        Window.RenderView(page, ui);
    }

    private void Back() => Page.SendBackButtonPressed();

    /// <inheritdoc/>
    public override void Invoke(string command, object? args)
    {
        if (command == nameof(IStackNavigation.RequestNavigation) && args is NavigationRequest request)
        {
            // Nothing is animated, so the pages have changed as soon as it's asked; MAUI waits to be told so.
            ((IStackNavigation)VirtualView).NavigationFinished(request.NavigationStack);
            Window.InvalidateLayout();
            return;
        }

        base.Invoke(command, args);
    }
}

/// <summary>A tabbed page: a row of tabs over the page chosen.</summary>
public class CushtyTabbedPageHandler : CushtyChromeHandler<TabbedPage>
{
    /// <inheritdoc/>
    protected override void ArrangeContent(Size size) =>
        PlacePage(Page.CurrentPage, 0, TabsHeight, size.Width, size.Height - TabsHeight);

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        using (ui.Row(id: "tabs").Absolute(0, 0).Size((float)size.Width, TabsHeight).PadX(8).ItemsEnd()
                   .Fill(Page.BarBackgroundColor.ToCushtyOrNull() ?? Window.Palette.Surface))
        {
            using (ui.Tabs(label: Page.Title ?? "Pages"))
            {
                foreach (Microsoft.Maui.Controls.Page tab in Page.Children)
                {
                    ui.Tab(tab.Title ?? "", tab == Page.CurrentPage,
                        Cmd.Of(this, static (handler, chosen) => handler.Page.CurrentPage = chosen, tab), id: tab.Id);
                }
            }
        }

        Window.RenderView(Page.CurrentPage, ui);
    }
}

/// <summary>A flyout page: beside the detail where there's room, over it where there isn't.</summary>
public class CushtyFlyoutPageHandler : CushtyChromeHandler<FlyoutPage>
{
    private const double FlyoutWidth = 280;

    private static bool IsWide(Size size) => size.Width >= 760;

    private bool Beside(Size size) => IsWide(size) && Page.FlyoutLayoutBehavior is not FlyoutLayoutBehavior.Popover;

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        double left = Beside(size) ? FlyoutWidth : 0;
        double top = Beside(size) ? 0 : BarHeight;
        PlacePage(Page.Flyout, 0, 0, FlyoutWidth, size.Height);
        PlacePage(Page.Detail, left, top, size.Width - left, size.Height - top);
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (!Beside(size))
        {
            Bar(ui, 0, (float)size.Width, Page.Detail, null, default,
                Cmd.Of(this, static handler => handler.Page.IsPresented = !handler.Page.IsPresented), null, null);
        }

        Window.RenderView(Page.Detail, ui);
        if (Beside(size))
        {
            Window.RenderView(Page.Flyout, ui);
        }
        else if (Page.IsPresented)
        {
            ui.Box(id: "scrim", label: "Close menu").Absolute(0, 0).Size((float)size.Width, (float)size.Height)
                .Fill(Window.Palette.Scrim).OnClick(Cmd.Of(this, static handler => handler.Page.IsPresented = false));
            using (ui.Column(id: "flyout").Absolute(0, 0).Size((float)FlyoutWidth, (float)size.Height)
                       .Fill(Window.Palette.Surface).HitTest())
            {
                Window.RenderView(Page.Flyout, ui);
            }
        }
    }
}

/// <summary>Shell: the page its navigation is at, with its flyout, tabs and bar.</summary>
public class CushtyShellHandler : CushtyChromeHandler<Shell>
{
    private const double FlyoutWidth = 260;

    private IShellController Controller => Page;

    private ShellSection? Section => Page.CurrentItem?.CurrentItem;

    private IReadOnlyList<ShellSection> BottomTabs =>
        Page.CurrentItem is IShellItemController { ShowTabs: true } item && item.GetItems() is { Count: > 1 } sections ? sections : [];

    private IReadOnlyList<ShellContent> TopTabs =>
        Section is IShellSectionController section && Section.Navigation.NavigationStack.Count <= 1
        && section.GetItems() is { Count: > 1 } contents ? contents : [];

    private Microsoft.Maui.Controls.Page? Shown()
    {
        if (Section is not { } section)
        {
            return null;
        }

        // The first page of a section is made when it's first shown.
        (section.CurrentItem as IShellContentController)?.GetOrCreateContent();
        return ((IShellSectionController)section).PresentedPage ?? Page.CurrentPage;
    }

    private bool HasFlyout => Page.FlyoutBehavior != FlyoutBehavior.Disabled;

    // On a phone a flyout that is always open would leave the page no room: there it opens from the menu button.
    private bool Locked => Page.FlyoutBehavior == FlyoutBehavior.Locked && PlatformView.Frame.Width >= 600;

    private (double Left, double Top) Room(Microsoft.Maui.Controls.Page? page) => (Locked ? FlyoutWidth : 0,
        (page == null || Shell.GetNavBarIsVisible(page) ? BarHeight : 0) + (TopTabs.Count > 0 ? TabsHeight : 0));

    /// <inheritdoc/>
    protected override void ArrangeContent(Size size)
    {
        Microsoft.Maui.Controls.Page? page = Shown();
        (double left, double top) = Room(page);
        double bottom = BottomTabs.Count > 0 ? TabsHeight : 0;
        PlacePage(page, left, top, size.Width - left, size.Height - top - bottom);
        PlaceTitle(page == null ? null : Shell.GetTitleView(page), size.Width - left);
        foreach (View? part in (View?[])[Controller.FlyoutHeader, Controller.FlyoutFooter])
        {
            if (part != null)
            {
                Window.HandlerOf(part);
                Size wanted = part.Measure(FlyoutWidth, double.PositiveInfinity);
                part.Arrange(new Rect(0, 0, FlyoutWidth, wanted.Height));
            }
        }
    }

    // Shell's colours are set on the page, or on whatever it is in.
    private Color? Look(Microsoft.Maui.Controls.Page? page, BindableProperty property)
    {
        for (Element? element = page; element != null; element = element.Parent)
        {
            if (element.IsSet(property) && element.GetValue(property) is Color color)
            {
                return color;
            }
        }

        return Page.GetValue(property) as Color;
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Microsoft.Maui.Controls.Page? page = Shown();
        (double left, double top) = Room(page);
        float width = (float)(size.Width - left);
        if (page == null || Shell.GetNavBarIsVisible(page))
        {
            bool canGoBack = Section?.Navigation.NavigationStack.Count > 1;
            Bar(ui, (float)left, width, page, page == null ? null : Shell.GetTitleView(page),
                canGoBack ? Cmd.Of(this, static handler => handler.Back()) : default,
                HasFlyout && !Locked && !canGoBack
                    ? Cmd.Of(this, static handler => handler.Page.FlyoutIsPresented = !handler.Page.FlyoutIsPresented)
                    : default,
                Look(page, Shell.BackgroundColorProperty),
                Look(page, Shell.TitleColorProperty) ?? Look(page, Shell.ForegroundColorProperty));
        }

        if (TopTabs is { Count: > 0 } contents)
        {
            using (ui.Tabs(id: "top-tabs", label: Section!.Title ?? "Pages").Absolute((float)left, (float)top - TabsHeight)
                       .Size(width, TabsHeight).PadX(8))
            {
                foreach (ShellContent content in contents)
                {
                    ui.Tab(content.Title ?? "", content == Section.CurrentItem,
                        Cmd.Of(this, static (handler, chosen) => handler.Section!.CurrentItem = chosen, content), id: content.Id);
                }
            }
        }

        Window.RenderView(page, ui);
        if (BottomTabs is { Count: > 0 } sections)
        {
            using (ui.Row(id: "tab-bar").Absolute((float)left, (float)size.Height - TabsHeight).Size(width, TabsHeight)
                       .Fill(Look(page, Shell.TabBarBackgroundColorProperty)?.ToCushty() ?? Window.Palette.Surface)
                       .BorderTop(1, Window.Palette.Border).JustifyCenter())
            {
                using (ui.Tabs(label: "Sections"))
                {
                    foreach (ShellSection section in sections)
                    {
                        ui.Tab(section.Title ?? "", section == Section,
                            Cmd.Of(this, static (handler, chosen) => handler.Page.CurrentItem.CurrentItem = chosen, section),
                            id: section.Id);
                    }
                }
            }
        }

        if (Locked)
        {
            Flyout(ui, size);
        }
        else if (HasFlyout && Page.FlyoutIsPresented)
        {
            ui.Box(id: "scrim", label: "Close menu").Absolute(0, 0).Size((float)size.Width, (float)size.Height)
                .Fill(Window.Palette.Scrim).OnClick(Cmd.Of(this, static handler => handler.Page.FlyoutIsPresented = false));
            Flyout(ui, size);
        }
    }

    private void Flyout(CushtyUi ui, Size size)
    {
        ColorF fill = Page.FlyoutBackgroundColor?.ToCushty() ?? Window.Palette.Surface;
        using (ui.Column(id: "flyout", role: Role.Navigation, label: "Menu").Absolute(0, 0)
                   .Size((float)FlyoutWidth, (float)size.Height).Fill(fill).BorderEnd(1, Window.Palette.Border).HitTest())
        {
            Part(ui, Controller.FlyoutHeader, "header");
            using (ui.Column(id: "items").Grow().Pad(8).Gap(2).ScrollY())
            {
                bool first = true;
                foreach (List<Element> group in Controller.GenerateFlyoutGrouping())
                {
                    if (!first)
                    {
                        ui.Box().Height(1).Fill(Window.Palette.Border).Margin(new Edges(0, 6, 0, 6));
                    }

                    first = false;
                    foreach (Element item in group)
                    {
                        bool chosen = item == Page.CurrentItem || item == Section || item == Section?.CurrentItem;
                        string title = item switch
                        {
                            BaseShellItem shell => shell.Title,
                            MenuItem menu => menu.Text,
                            _ => null,
                        } ?? "";
                        ui.Button(title, Cmd.Of(this, static (handler, element) => handler.Choose(element), item),
                                ButtonKind.Ghost, id: item.Id)
                            .FillWidth().TextAlign(CushtyUI.Text.TextAlign.Start).Bold(chosen).Selected(chosen).Fill(chosen ? Window.Palette.Selection : null);
                    }
                }
            }

            Part(ui, Controller.FlyoutFooter, "footer");
        }
    }

    private void Part(CushtyUi ui, View? view, string id)
    {
        if (view != null)
        {
            using (ui.Column(id: id).Size((float)FlyoutWidth, (float)view.Frame.Height).KeepSize())
            {
                Window.RenderView(view, ui);
            }
        }
    }

    private async void Choose(Element item)
    {
        await Controller.OnFlyoutItemSelectedAsync(item);
        if (!Locked && Page.FlyoutIsPresented)
        {
            Page.FlyoutIsPresented = false;
        }

        Window.InvalidateLayout();
    }

    private async void Back()
    {
        await Page.GoToAsync("..");
        Window.InvalidateLayout();
    }
}

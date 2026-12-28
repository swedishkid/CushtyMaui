using CushtyMaui.Handlers;
using CushtyMaui.Platform;
using CushtyUI;
using CushtyUI.Platform;
using Microsoft.Maui.ApplicationModel;

namespace CushtyMaui;

/// <summary>
/// The CushtyUI app behind a MAUI window. Each render runs MAUI's layout if anything changed size, then has every
/// view's handler describe itself where that layout put it.
/// </summary>
public sealed class CushtyWindow : App
{
    private readonly CushtyMauiHost _host;
    private readonly IServiceScope _scope;
    private IWindow? _window;
    private int _laidOut = -1;
    private (float Width, float Height) _size;
    private bool _created;
    private bool _active;
    private bool _themeIsOurs;

    internal CushtyWindow(CushtyMauiHost host, IWindow? window)
    {
        _host = host;
        _window = window;
        _scope = host.Services.CreateScope();
        MauiContext = new CushtyMauiContext(_scope.ServiceProvider, this);
        Fonts = host.Services.GetRequiredService<CushtyFonts>();
        Images = host.Services.GetRequiredService<CushtyImages>();
        Text = new TextMeasurer(this);
        Dialogs = new DialogQueue(this);
    }

    /// <summary>The MAUI window shown; null until the window has started.</summary>
    public IWindow? MauiWindow => _window;

    internal CushtyMauiContext MauiContext { get; }

    internal CushtyFonts Fonts { get; }

    internal CushtyImages Images { get; }

    internal new TextMeasurer Text { get; }

    internal DialogQueue Dialogs { get; }

    /// <summary>Goes up each time something may have changed size: what was measured before no longer counts.</summary>
    internal int LayoutVersion { get; private set; }

    internal double Time => Context.Now;

    internal float TextSizeScale => TextScale;

    /// <summary>The theme in use, for a handler's defaults.</summary>
    internal Theme Palette => Colors;

    private bool _connecting;
    private bool _rendering;

    internal void InvalidateLayout()
    {
        if (_connecting)
        {
            return; // a new handler setting itself up: nothing of its view has been measured yet
        }

        LayoutVersion++;
        Invalidate();
    }

    /// <summary>A view was placed somewhere else. Within a render that is about to be drawn; an app's own call isn't.</summary>
    internal void Moved()
    {
        if (!_rendering)
        {
            Invalidate();
        }
    }

    internal void Unfocus()
    {
        // CushtyUI has no blur call: the focus goes to the window's own box, which shows none.
        Focus("cushtymaui-root");
    }

    /// <inheritdoc/>
    protected override void Started(UiContext ui)
    {
        _host.Dispatcher.Attach(this);
        _host.WindowStarted(this);
        FollowTheme(ui);
        _window ??= _host.CreateFirstWindow(MauiContext);
        if (_window.Handler == null)
        {
            _window.SetHandlerFor(MauiContext);
        }

        if (_window is Window window)
        {
            window.ModalPushed += (_, _) => InvalidateLayout();
            window.ModalPopped += (_, _) => InvalidateLayout();
        }

        if (!_created)
        {
            _created = true;
            _window.Created();
            FollowActive();
        }
    }

    // MAUI's AppInfo has no system theme off its own platforms, so the app is told it as its own, unless it chose one.
    private void FollowTheme(UiContext ui)
    {
        if (_host.Application is not Application app)
        {
            return;
        }

        if (app.UserAppTheme == AppTheme.Unspecified || _themeIsOurs)
        {
            AppTheme system = Theme.Resolve(ui.SystemTheme).IsDark ? AppTheme.Dark : AppTheme.Light;
            _themeIsOurs = true;
            if (app.UserAppTheme != system)
            {
                app.UserAppTheme = system;
            }

            _ourTheme = system;
        }
    }

    private AppTheme _ourTheme;

    /// <inheritdoc/>
    protected override void Render()
    {
        CushtyUi ui = CurrentUi;
        if (_themeIsOurs && _host.Application is Application app)
        {
            if (app.UserAppTheme != _ourTheme)
            {
                _themeIsOurs = false; // the app chose one
            }
            else
            {
                FollowTheme(Context);
            }
        }

        Theme wanted = _themeIsOurs ? Theme.System
            : _host.Application is Application { RequestedTheme: AppTheme.Dark } ? Theme.Dark : Theme.Light;
        if (Theme != wanted)
        {
            Theme = wanted;
        }

        if (_window is { } window)
        {
            _rendering = true;
            Layout(window, ui.Width, ui.Height);
            using (Content(window is Window { Title: { Length: > 0 } title } ? title : _host.Title, id: "cushtymaui-root")
                       .Focusable().RingsFocus(false))
            {
                Show(window.Content, ui);
                foreach (Page modal in Modals(window))
                {
                    // A modal page covers the one below, and takes what is pressed on it.
                    using (ui.Column(id: modal.Id).Absolute(0, 0).Size(ui.Width, ui.Height).Fill(Colors.Background).HitTest())
                    {
                        Show(modal, ui);
                    }
                }
            }

            _rendering = false;
            Dialogs.Render(ui);
        }

        if (_host.Dispatcher.IsClock(this) && !double.IsInfinity(_host.Dispatcher.NextDue))
        {
            At(_host.Dispatcher.NextDue, Cmd.Of(_host.Dispatcher, static dispatcher => dispatcher.RunDue()));
        }
    }

    private static IReadOnlyList<Page> Modals(IWindow window) => (window as Window)?.Navigation.ModalStack ?? [];

    private void Show(IView? view, CushtyUi ui) => RenderView(view, ui);

    /// <summary>Describes a view where it was arranged, giving it a handler if it has none yet.</summary>
    internal void RenderView(IView? view, CushtyUi ui)
    {
        if (view == null)
        {
            return;
        }

        bool isNew = view.Handler == null;
        if (HandlerOf(view) is { } handler)
        {
            if (isNew)
            {
                InvalidateLayout(); // no layout has placed it yet
            }

            handler.Render(ui);
        }
    }

    /// <summary>The view's handler, made on first use.</summary>
    internal ICushtyViewHandler? HandlerOf(IView view)
    {
        if (view.Handler is ICushtyViewHandler known && known.MauiContext == MauiContext)
        {
            return known;
        }

        bool outer = _connecting;
        _connecting = true;
        try
        {
            return view.ToHandler(MauiContext) as ICushtyViewHandler;
        }
        finally
        {
            _connecting = outer;
        }
    }

    /// <summary>Measures and places a view, making its handler first: a view with none has no size.</summary>
    internal Size Place(IView view, Rect bounds)
    {
        HandlerOf(view);
        view.Measure(bounds.Width, bounds.Height);
        return view.Arrange(bounds);
    }

    private void Layout(IWindow window, float width, float height)
    {
        if (_size != (width, height))
        {
            _size = (width, height);
            LayoutVersion++;
            window.FrameChanged(new Rect(double.IsNaN(window.X) ? 0 : window.X, double.IsNaN(window.Y) ? 0 : window.Y, width, height));
        }

        // Placing a view can change it (SizeChanged, OnSizeAllocated), which asks for another pass; a view that
        // changes every time stops here and has the next render.
        for (int pass = 0; pass < 4 && _laidOut != LayoutVersion; pass++)
        {
            _laidOut = LayoutVersion;
            Rect bounds = new(0, 0, width, height);
            if (window.Content is { } content)
            {
                Place(content, bounds);
            }

            foreach (Page modal in Modals(window))
            {
                Place(modal, bounds);
            }
        }
    }

    // MAUI throws when a window is activated or deactivated twice, so it hears only of a change.
    private void FollowActive()
    {
        if (!_created || _active == Window.IsActive)
        {
            return;
        }

        _active = Window.IsActive;
        if (_active)
        {
            _window?.Activated();
        }
        else
        {
            _window?.Deactivated();
        }
    }

    /// <inheritdoc/>
    public override void OnWindowChanged(UiContext ui, WindowChanges changes)
    {
        FollowActive();
        base.OnWindowChanged(ui, changes);
    }

    /// <inheritdoc/>
    public override void OnClosed(UiContext ui)
    {
        base.OnClosed(ui);
        if (_window != null)
        {
            _window.Stopped();
            _window.Destroying();
        }

        _host.Dispatcher.Detach(this);
        _host.WindowClosed(this);
        _scope.Dispose();
    }

    internal void Open(IWindow window)
    {
        CushtyWindow opened = new(_host, window);
        OpenWindow(opened, CushtyMauiHost.OptionsOf(window, _host.Title) with { Owned = false });
    }

    internal void CloseThis() => CloseWindow();

    internal void RaiseThis() => Window.Raise();

    internal void QuitApp() => Quit();
}

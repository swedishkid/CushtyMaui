using CushtyMaui.Platform;
using CushtyUI;
using CushtyUI.Hosting;
using CushtyUI.Text.FreeType;

namespace CushtyMaui;

/// <summary>Runs a MAUI app in CushtyUI's windows, or in none for a test.</summary>
public sealed class CushtyMauiHost
{
    private readonly MauiApp _app;
    private readonly List<CushtyWindow> _windows = [];

    private CushtyMauiHost(MauiApp app)
    {
        _app = app;
        Dispatcher = app.Services.GetService<CushtyDispatcher>()
            ?? throw new InvalidOperationException("Call UseCushtyUI() on the MauiAppBuilder first.");
    }

    internal IServiceProvider Services => _app.Services;

    internal CushtyDispatcher Dispatcher { get; }

    internal IApplication? Application { get; private set; }

    internal string Title => System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "App";

    /// <summary>
    /// Opens the app's window and runs it until its last window closes. Returns the process's exit code.
    /// Command-line switches are CushtyUI's: <c>--headless -c "check; shot page.png"</c> drives the app with no window.
    /// </summary>
    public static int Run(MauiApp app, WindowOptions? window = null, DesktopOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        CushtyMauiHost host = new(app);
        CushtyFonts fonts = app.Services.GetRequiredService<CushtyFonts>();
        options ??= new DesktopOptions();
        Action<FontLibrary>? more = options.AddFonts;
        return DesktopHost.Run(new CushtyWindow(host, null),
            window ?? new WindowOptions { Title = host.Title, Width = 1024, Height = 720 },
            options with
            {
                QuitWhenLastWindowCloses = true,
                AddFonts = library =>
                {
                    fonts.AddTo(library);
                    more?.Invoke(library);
                },
            });
    }

    /// <summary>
    /// Runs the app with no window, for tests: click by name, type, advance the clock and take pictures.
    /// </summary>
    public static HeadlessHost CreateHeadless(MauiApp app, HeadlessOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        CushtyMauiHost host = new(app);
        options ??= new HeadlessOptions();
        if (options.Fonts == null && FontLibrary.CreateDefault() is { } library)
        {
            options = options with { Fonts = library };
        }

        if (options.Fonts != null)
        {
            app.Services.GetRequiredService<CushtyFonts>().AddTo(options.Fonts);
        }

        return new HeadlessHost(new CushtyWindow(host, null), options);
    }

    /// <summary>
    /// The CushtyUI app that shows a MAUI app's window, for a host other than CushtyUI's own to run. Give that host's
    /// fonts to <see cref="AddFonts"/> first.
    /// </summary>
    public static CushtyUI.App CreateApp(MauiApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return new CushtyWindow(new CushtyMauiHost(app), null);
    }

    /// <summary>Adds the fonts named in the app's <c>ConfigureFonts</c> to a host's.</summary>
    public static void AddFonts(MauiApp app, FontLibrary fonts)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(fonts);
        app.Services.GetRequiredService<CushtyFonts>().AddTo(fonts);
    }

    internal void WindowStarted(CushtyWindow window)
    {
        _windows.Add(window);
        if (Application != null)
        {
            return;
        }

        // Made here, not in Run: the app and its pages belong to the thread that runs them.
        CushtyMauiContext context = new(Services, window);
        PlatformApplication platform = new(Services);
        IPlatformApplication.Current = platform;
        Application = Services.GetRequiredService<IApplication>();
        platform.Application = Application;
        ((IElement)Application).Handler = new Handlers.CushtyApplicationHandler(this);
        Application.Handler!.SetMauiContext(context);
        Application.Handler.SetVirtualView(Application);
    }

    internal void WindowClosed(CushtyWindow window) => _windows.Remove(window);

    internal IWindow CreateFirstWindow(IMauiContext context) => Application!.CreateWindow(new ActivationState(context));

    internal void Open(IPersistedState? state)
    {
        CushtyWindow? parent = _windows.LastOrDefault();
        if (parent == null || Application == null)
        {
            return;
        }

        // Application.OpenWindow keeps the window it was given under an id in this state, and CreateWindow finds it there.
        parent.Open(Application.CreateWindow(new ActivationState(parent.MauiContext, state ?? new PersistedState())));
    }

    internal CushtyWindow? Find(IWindow window) => _windows.FirstOrDefault(open => ReferenceEquals(open.MauiWindow, window));

    internal void Quit() => _windows.FirstOrDefault()?.QuitApp();

    internal static WindowOptions OptionsOf(IWindow window, string title) => new()
    {
        Title = string.IsNullOrEmpty(window.Title) ? title : window.Title,
        Width = Whole(window.Width, 1024),
        Height = Whole(window.Height, 720),
        MinWidth = Whole(window.MinimumWidth, 0),
        MinHeight = Whole(window.MinimumHeight, 0),
        MaxWidth = Whole(window.MaximumWidth, 0),
        MaxHeight = Whole(window.MaximumHeight, 0),
    };

    private static int Whole(double value, int otherwise) =>
        double.IsFinite(value) && value > 0 ? (int)Math.Round(value) : otherwise;

    private sealed class PlatformApplication(IServiceProvider services) : IPlatformApplication
    {
        public IServiceProvider Services { get; } = services;

        public IApplication Application { get; set; } = null!;
    }
}

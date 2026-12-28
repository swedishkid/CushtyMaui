namespace CushtyMaui.Handlers;

/// <summary>What the app asks of the system: windows opened and closed, and quitting.</summary>
internal sealed class CushtyApplicationHandler(CushtyMauiHost host)
    : ElementHandler<IApplication, object>(new PropertyMapper<IApplication, CushtyApplicationHandler>())
{
    protected override object CreatePlatformElement() => host;

    public override void Invoke(string command, object? args)
    {
        switch (command)
        {
            case nameof(IApplication.OpenWindow):
                host.Open((args as OpenWindowRequest)?.State);
                break;
            case nameof(IApplication.CloseWindow) when args is IWindow window:
                host.Find(window)?.CloseThis();
                break;
            case nameof(IApplication.ActivateWindow) when args is IWindow window:
                host.Find(window)?.RaiseThis();
                break;
            case "Terminate":
                host.Quit();
                break;
            default:
                base.Invoke(command, args);
                break;
        }
    }
}

/// <summary>Renders the window again when a property of it changes.</summary>
internal sealed class CushtyWindowHandler() : ElementHandler<IWindow, object>(new PropertyMapper<IWindow, CushtyWindowHandler>())
{
    private CushtyWindow? Window => (MauiContext as CushtyMauiContext)?.Window;

    protected override object CreatePlatformElement() => Window!;

    public override void UpdateValue(string property)
    {
        base.UpdateValue(property);
        Window?.InvalidateLayout();
    }

    public override void Invoke(string command, object? args)
    {
        if (command == nameof(IWindow.RequestDisplayDensity) && args is DisplayDensityRequest request)
        {
            request.TrySetResult(Window?.Context.Scale ?? 1);
            return;
        }

        base.Invoke(command, args);
    }
}

internal static class WindowHandlers
{
    public static void SetHandlerFor(this IWindow window, IMauiContext context)
    {
        CushtyWindowHandler handler = new();
        handler.SetMauiContext(context);
        window.Handler = handler;
        handler.SetVirtualView(window);
    }
}

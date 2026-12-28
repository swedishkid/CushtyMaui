using Microsoft.Maui.Platform.Web;
using Microsoft.Maui.Platform.Web.Hosting;

namespace CushtyMaui;

/// <summary>Runs a MAUI app in a web page, with its views as HTML elements.</summary>
public static class CushtyMauiWeb
{
    /// <summary>
    /// Starts the app in the page. It is made in <paramref name="createApp"/>, not before: MAUI needs the page's
    /// scripts loaded first. The task ends once the first window shows, and the app runs on.
    /// </summary>
    /// <param name="createApp">Makes the app: the same <c>MauiProgram.CreateMauiApp</c> as on the desktop.</param>
    /// <param name="hostElement">A CSS selector of the element to put the app in; the whole page if null.</param>
    public static Task RunAsync(Func<MauiApp> createApp, string? hostElement = null)
    {
        ArgumentNullException.ThrowIfNull(createApp);
        return new WebApp(createApp, hostElement).RunAsync();
    }

    // UseMauiAppWeb wants the app's type, to register it if none is: UseMauiApp<App>() has done that already.
    internal static MauiAppBuilder AddTo(MauiAppBuilder builder) =>
        builder.Services.Any(service => service.ServiceType == typeof(IApplication))
            ? builder.UseMauiAppWeb<Application>()
            : throw new InvalidOperationException("Call UseMauiApp<App>() before UseCushtyUI().");

    private sealed class WebApp(Func<MauiApp> createApp, string? hostElement) : WebMauiApplication
    {
        protected override string? HostElementSelector => hostElement;

        protected override MauiApp CreateMauiApp() => createApp();
    }
}

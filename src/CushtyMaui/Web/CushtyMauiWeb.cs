using System.Diagnostics.CodeAnalysis;
using CushtyMaui.Handlers;
using Microsoft.Maui.Platform.Web;
using Microsoft.Maui.Platform.Web.Hosting;

namespace CushtyMaui;

/// <summary>
/// Runs a MAUI app in a web page with its views as HTML elements, made by Platform.Maui.Web, in place of CushtyUI's
/// drawing. For the look the app has elsewhere, run it with <c>CushtyApp.Run</c> from CushtyApps, as on iOS.
/// </summary>
public static class CushtyMauiWeb
{
    /// <summary>
    /// What <c>UseCushtyUI()</c> does instead, once the app has asked for HTML. Set only by <see cref="RunAsync"/>, so
    /// that an app which doesn't call it has none of Platform.Maui.Web in its download.
    /// </summary>
    internal static Func<MauiAppBuilder, MauiAppBuilder>? UseHtml { get; private set; }

    /// <summary>
    /// Starts the app in the page. It is made in <paramref name="createApp"/>, not before: MAUI needs the page's
    /// scripts loaded first. The task ends once the first window shows, and the app runs on.
    /// </summary>
    /// <param name="createApp">Makes the app: the same <c>MauiProgram.CreateMauiApp</c> as on the desktop.</param>
    /// <param name="hostElement">A CSS selector of the element to put the app in; the whole page if null.</param>
    public static Task RunAsync(Func<MauiApp> createApp, string? hostElement = null)
    {
        ArgumentNullException.ThrowIfNull(createApp);
        UseHtml = AddTo;
        return new WebApp(createApp, hostElement).RunAsync();
    }

    // UseMauiAppWeb wants the app's type, to register it if none is: UseMauiApp<App>() has done that already.
    private static MauiAppBuilder AddTo(MauiAppBuilder builder)
    {
        if (!builder.Services.Any(service => service.ServiceType == typeof(IApplication)))
        {
            throw new InvalidOperationException("Call UseMauiApp<App>() before UseCushtyUI().");
        }

        builder.UseMauiAppWeb<Application>();
        ServiceDescriptor made = builder.Services.Last(service => service.ServiceType == typeof(IMauiHandlersFactory));
        builder.Services.AddSingleton<IMauiHandlersFactory>(services => new HtmlHandlers(
            (IMauiHandlersFactory)(made.ImplementationInstance ?? made.ImplementationFactory?.Invoke(services)
                ?? ActivatorUtilities.CreateInstance(services, made.ImplementationType!))));
        return builder;
    }

    private sealed class WebApp(Func<MauiApp> createApp, string? hostElement) : WebMauiApplication
    {
        protected override string? HostElementSelector => hostElement;

        protected override MauiApp CreateMauiApp() => createApp();
    }

    /// <summary>The app's handlers, but for a control CushtyUI draws: HTML has none of it, so a note is in its place.</summary>
    private sealed class HtmlHandlers(IMauiHandlersFactory handlers) : IMauiHandlersFactory
    {
        public object? GetService(Type serviceType) => handlers.GetService(serviceType);

        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        public Type? GetHandlerType(Type iview) =>
            handlers.GetHandlerType(iview) is { } type && type.IsAssignableTo(typeof(ICushtyViewHandler))
                ? typeof(NoteHandler) : handlers.GetHandlerType(iview);

        public IElementHandler? GetHandler(Type type) => Checked(handlers.GetHandler(type));

        public IElementHandler? GetHandler<T>() where T : IElement => Checked(handlers.GetHandler<T>());

        public IMauiHandlersCollection GetCollection() => handlers.GetCollection();

        private static IElementHandler? Checked(IElementHandler? handler) => handler is ICushtyViewHandler ? new NoteHandler() : handler;
    }
}

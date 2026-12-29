using CushtyMaui.Handlers;
using CushtyMaui.Platform;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Maui.Animations;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Dispatching;

namespace CushtyMaui;

/// <summary>Sets a MAUI app up to be drawn by CushtyUI.</summary>
public static class AppHostBuilderExtensions
{
    /// <summary>
    /// Draws the app with CushtyUI. Call it after <c>UseMauiApp&lt;App&gt;()</c>, then run the built app with
    /// <see cref="CushtyMauiHost.Run"/>. A handler registered after it replaces the one here.
    /// On iOS and in a browser, <c>CushtyApp.Run</c> from CushtyApps runs it.
    /// </summary>
    public static MauiAppBuilder UseCushtyUI(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
#if BROWSER
        if (CushtyMauiWeb.UseHtml is { } useHtml)
        {
            return useHtml(builder); // CushtyMauiWeb.RunAsync is making the app
        }

#endif
        IServiceCollection services = builder.Services;
        services.AddSingleton<CushtyDispatcher>();
        services.Replace(ServiceDescriptor.Singleton<IDispatcherProvider>(provider =>
        {
            CushtyDispatcher dispatcher = provider.GetRequiredService<CushtyDispatcher>();
            DispatcherProvider.SetCurrent(dispatcher); // for what is made with no services: a view's own Dispatcher
            return dispatcher;
        }));
        services.RemoveAll<IDispatcher>();
        services.AddSingleton<IDispatcher>(provider =>
            provider.GetRequiredService<IDispatcherProvider>().GetForCurrentThread()!);
        services.RemoveAll<IAnimationManager>();
        services.AddSingleton<IAnimationManager, CushtyAnimationManager>();
        services.AddSingleton<CushtyFonts>();
        services.Replace(ServiceDescriptor.Singleton<IFontRegistrar>(provider => provider.GetRequiredService<CushtyFonts>()));
        services.AddSingleton<CushtyImages>();
        services.AddScoped<IAlertManagerSubscription, CushtyAlerts>();
        return builder.ConfigureMauiHandlers(AddHandlers);
    }

    private static void AddHandlers(IMauiHandlersCollection handlers)
    {
        // Anything with no handler below says so where it would be, rather than stopping the app.
        handlers.AddHandler<GraphicsView, CushtyUnsupportedHandler>();
        handlers.AddHandler<SwipeView, CushtyContentViewHandler>();

        handlers.AddHandler<Window, CushtyWindowHandler>();
        handlers.AddHandler<Layout, CushtyLayoutHandler>();
        handlers.AddHandler<ContentView, CushtyContentViewHandler>();
        handlers.AddHandler<ContentPresenter, CushtyContentViewHandler>();
        handlers.AddHandler<Border, CushtyBorderHandler>();
        handlers.AddHandler<ScrollView, CushtyScrollViewHandler>();
        handlers.AddHandler<RefreshView, CushtyRefreshViewHandler>();

        handlers.AddHandler<Label, CushtyLabelHandler>();
        handlers.AddHandler<Entry, CushtyEntryHandler>();
        handlers.AddHandler<Editor, CushtyEditorHandler>();
        handlers.AddHandler<SearchBar, CushtySearchBarHandler>();

        handlers.AddHandler<Button, CushtyButtonHandler>();
        handlers.AddHandler<ImageButton, CushtyImageButtonHandler>();
        handlers.AddHandler<Image, CushtyImageHandler>();
        handlers.AddHandler<CheckBox, CushtyCheckBoxHandler>();
        handlers.AddHandler<Switch, CushtySwitchHandler>();
        handlers.AddHandler<RadioButton, CushtyRadioButtonHandler>();
        handlers.AddHandler<Slider, CushtySliderHandler>();
        handlers.AddHandler<Stepper, CushtyStepperHandler>();
        handlers.AddHandler<ProgressBar, CushtyProgressBarHandler>();
        handlers.AddHandler<ActivityIndicator, CushtyActivityIndicatorHandler>();
        handlers.AddHandler<Picker, CushtyPickerHandler>();
        handlers.AddHandler<DatePicker, CushtyDatePickerHandler>();
        handlers.AddHandler<TimePicker, CushtyTimePickerHandler>();
        handlers.AddHandler<WebView, CushtyWebViewHandler>();

        handlers.AddHandler<BoxView, CushtyShapeHandler>();
        handlers.AddHandler<Rectangle, CushtyShapeHandler>();
        handlers.AddHandler<RoundRectangle, CushtyShapeHandler>();
        handlers.AddHandler<Ellipse, CushtyShapeHandler>();
        handlers.AddHandler<Line, CushtyShapeHandler>();
        handlers.AddHandler<Polygon, CushtyShapeHandler>();
        handlers.AddHandler<Polyline, CushtyShapeHandler>();
        handlers.AddHandler<Microsoft.Maui.Controls.Shapes.Path, CushtyShapeHandler>();

        handlers.AddHandler<CollectionView, CushtyCollectionViewHandler>();
        handlers.AddHandler<CarouselView, CushtyCarouselViewHandler>();
        handlers.AddHandler<IndicatorView, CushtyIndicatorViewHandler>();

        handlers.AddHandler<Page, CushtyPageHandler>();
        handlers.AddHandler<NavigationPage, CushtyNavigationPageHandler>();
        handlers.AddHandler<TabbedPage, CushtyTabbedPageHandler>();
        handlers.AddHandler<FlyoutPage, CushtyFlyoutPageHandler>();
        handlers.AddHandler<Shell, CushtyShellHandler>();
    }
}

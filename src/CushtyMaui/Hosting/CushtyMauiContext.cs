namespace CushtyMaui;

/// <summary>A MAUI context that knows which CushtyUI window its views are in.</summary>
internal sealed class CushtyMauiContext(IServiceProvider services, CushtyWindow? window) : IMauiContext
{
    public IServiceProvider Services { get; } = services;

    public IMauiHandlersFactory Handlers { get; } = services.GetRequiredService<IMauiHandlersFactory>();

    public CushtyWindow? Window { get; } = window;
}

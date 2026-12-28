global using CushtyUI.Hosting;
global using CushtyUI.Platform;
global using Microsoft.Maui;
global using Microsoft.Maui.Controls;
global using Microsoft.Maui.Controls.Shapes;
global using Microsoft.Maui.Graphics;
global using Xunit;
global using Role = CushtyUI.Role;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;

// MAUI keeps the running app in statics, so only one app can run at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace CushtyMaui.Tests;

/// <summary>A MAUI app with one page, in a headless window.</summary>
internal sealed class TestApp : IDisposable
{
    private readonly MauiApp _app;

    private TestApp(MauiApp app)
    {
        _app = app;
        Host = CushtyMauiHost.CreateHeadless(app);
        Host.Resize(800, 600);
        Host.Settle();
    }

    public HeadlessHost Host { get; }

    public static TestApp Show(Func<Page> page)
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp(_ => new OnePageApp(page)).UseCushtyUI();
        return new TestApp(builder.Build());
    }

    public static TestApp Show(View content) => Show(() => new ContentPage { Content = content });

    public string Dump() => Host.Dump();

    public void Click(string name, Role role = Role.None)
    {
        Host.Click(name, role);
        Host.Settle();
    }

    public void Dispose()
    {
        Host.Dispose();
        _app.Dispose();
    }

    private sealed class OnePageApp(Func<Page> page) : Application
    {
        protected override Window CreateWindow(IActivationState? activationState) => new(page()) { Title = "Test" };
    }
}

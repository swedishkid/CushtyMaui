using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace AppNamespace;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(new MainPage())) { Title = "CushtyMaui-App1" };
}

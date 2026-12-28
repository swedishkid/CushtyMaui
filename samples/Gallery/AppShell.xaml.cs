using Microsoft.Maui.Controls;

namespace Gallery;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("contact", typeof(Pages.ContactPage));
    }
}

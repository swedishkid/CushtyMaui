using Microsoft.Maui.Controls;

namespace AppNamespace;

public partial class MainPage : ContentPage
{
    private int _count;

    public MainPage() => InitializeComponent();

    private void OnCountClicked(object? sender, EventArgs e)
    {
        _count++;
        CountButton.Text = _count == 1 ? "Clicked once" : $"Clicked {_count} times";
    }
}

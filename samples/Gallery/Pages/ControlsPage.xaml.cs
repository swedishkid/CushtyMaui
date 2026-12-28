using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Gallery.Pages;

public partial class ControlsPage : ContentPage
{
    public ControlsPage()
    {
        InitializeComponent();
        BindingContext = new ControlsViewModel(this);
    }

    // Two columns where there is room for them, one on a phone.
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        bool narrow = width < 600;
        if (width > 0 && narrow != (Cards.ColumnDefinitions.Count == 1))
        {
            Cards.ColumnDefinitions = narrow ? [new(GridLength.Star)] : [new(GridLength.Star), new(GridLength.Star)];
            Grid.SetRow(Settings, narrow ? 2 : 1);
            Grid.SetColumn(Settings, narrow ? 0 : 1);
            Grid.SetRow(Shapes, narrow ? 1 : 0);
            Grid.SetColumn(Shapes, narrow ? 0 : 1);
        }
    }
}

public sealed class ControlsViewModel : INotifyPropertyChanged
{
    private readonly Page _page;
    private string _name = "";
    private string _status = "";
    private string? _plan;
    private bool _accepted;
    private bool _notify = true;
    private double _volume = 40;
    private double _seats = 3;

    public ControlsViewModel(Page page)
    {
        _page = page;
        CreateCommand = new Command(Create, () => Accepted);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string[] Plans { get; } = ["Free", "Team", "Enterprise"];

    public Command CreateCommand { get; }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string Status { get => _status; set => Set(ref _status, value); }

    public string? Plan { get => _plan; set => Set(ref _plan, value); }

    public bool Notify { get => _notify; set => Set(ref _notify, value); }

    public double Seats { get => _seats; set => Set(ref _seats, value); }

    public double Fraction => Volume / 100;

    public bool Accepted
    {
        get => _accepted;
        set
        {
            Set(ref _accepted, value);
            CreateCommand.ChangeCanExecute();
        }
    }

    public double Volume
    {
        get => _volume;
        set
        {
            Set(ref _volume, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Fraction)));
        }
    }

    private async void Create()
    {
        bool sure = await _page.DisplayAlertAsync("Create account", $"Create an account for {Name}?", "Create", "Cancel");
        Status = sure ? $"Welcome, {Name}!" : "Maybe later.";
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string property = "")
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
    }
}

namespace CushtyMaui.Tests;

public class ControlTests
{
    [Fact]
    public void AButtonRaisesClickedAndRunsItsCommand()
    {
        int clicks = 0, runs = 0;
        Button button = new() { Text = "Go", Command = new Command(() => runs++) };
        button.Clicked += (_, _) => clicks++;
        using TestApp app = TestApp.Show(button);
        app.Click("Go");
        Assert.Equal((1, 1), (clicks, runs));

        button.IsEnabled = false;
        app.Host.Settle();
        app.Host.Click(400, 300);
        app.Host.Settle();
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void AnEntryIsTypedInAndSetFromCode()
    {
        int completed = 0;
        Entry entry = new() { Placeholder = "Name", MaxLength = 5 };
        entry.Completed += (_, _) => completed++;
        using TestApp app = TestApp.Show(new VerticalStackLayout { entry });
        app.Host.TypeInto("Name", "Augusta");
        app.Host.Settle();
        Assert.Equal("Augus", entry.Text);
        Assert.True(entry.IsFocused);

        app.Host.Key(CushtyUI.Platform.Keys.Enter);
        app.Host.Settle();
        Assert.Equal(1, completed);

        entry.Text = "Ada";
        app.Host.Settle();
        Assert.Contains("Ada", app.Dump());
    }

    // A screen reader's typing comes this way, and so does all typing in a browser.
    [Fact]
    public void AnEntryKeepsTextReplacedInIt()
    {
        Entry entry = new() { Placeholder = "Name", Text = "Ada" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { entry });
        int field = app.Host.WindowSemantics().First(node => node.Role == Role.TextField).VisualId;
        Assert.True(app.Host.WindowActions.ReplaceText(field, 3, 3, "m"));
        app.Host.Settle();
        Assert.Equal("Adam", entry.Text);
        Assert.True(app.Host.WindowActions.ReplaceText(field, 0, 1, ""));
        app.Host.Settle();
        Assert.Equal("dam", entry.Text);
    }

    [Fact]
    public void AnEntryWhoseTextIsTurnedDownShowsWhatItHad()
    {
        Entry entry = new() { Placeholder = "Age", Text = "4" };
        entry.TextChanged += (_, change) =>
        {
            if (!change.NewTextValue.All(char.IsAsciiDigit))
            {
                entry.Text = change.OldTextValue;
            }
        };
        using TestApp app = TestApp.Show(new VerticalStackLayout { entry });
        app.Host.TypeInto("Age", "x");
        app.Host.Settle();
        app.Host.Type("2");
        app.Host.Settle();
        Assert.Equal("42", entry.Text);
        Assert.Contains("\"42\"", app.Dump());
        Assert.DoesNotContain("x\"", app.Dump());
    }

    [Fact]
    public void AnEditorTakesTextWithLines()
    {
        Editor editor = new() { Placeholder = "Notes", HeightRequest = 120 };
        using TestApp app = TestApp.Show(new VerticalStackLayout { editor });
        app.Host.TypeInto("Notes", "one");
        app.Host.Key(CushtyUI.Platform.Keys.Enter);
        app.Host.Type("two");
        app.Host.Settle();
        Assert.Equal("one\ntwo", editor.Text.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void FocusIsMovedFromCode()
    {
        Entry first = new() { Placeholder = "First" }, second = new() { Placeholder = "Second" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { first, second });
        second.Focus();
        app.Host.Settle();
        Assert.True(second.IsFocused);
        first.Focus();
        app.Host.Settle();
        Assert.True(first.IsFocused);
        Assert.False(second.IsFocused);
        first.Unfocus();
        app.Host.Settle();
        Assert.False(first.IsFocused);
    }

    [Fact]
    public void TogglesAreClicked()
    {
        CheckBox check = new();
        SemanticProperties.SetDescription(check, "Accept");
        Switch toggle = new();
        SemanticProperties.SetDescription(toggle, "Notify");
        RadioButton a = new() { Content = "A", GroupName = "g", IsChecked = true }, b = new() { Content = "B", GroupName = "g" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { check, toggle, a, b });
        app.Click("Accept");
        app.Click("Notify");
        app.Click("B");
        Assert.True(check.IsChecked);
        Assert.True(toggle.IsToggled);
        Assert.Equal((false, true), (a.IsChecked, b.IsChecked));
    }

    [Fact]
    public void ASliderIsDraggedAndAStepperStepped()
    {
        Slider slider = new(0, 100, 0);
        Stepper stepper = new(0, 10, 3, 2);
        using TestApp app = TestApp.Show(new VerticalStackLayout { slider, stepper });
        app.Host.Click(400, (float)slider.Height / 2);
        app.Host.Settle();
        Assert.InRange(slider.Value, 45, 55);
        app.Click("Increase");
        Assert.Equal(5, stepper.Value);
        app.Click("Decrease");
        app.Click("Decrease");
        Assert.Equal(1, stepper.Value);
    }

    [Fact]
    public void APickerChoosesAnItem()
    {
        Picker picker = new() { Title = "Plan", ItemsSource = new[] { "Free", "Team" } };
        using TestApp app = TestApp.Show(new VerticalStackLayout { picker });
        app.Click("Plan");
        app.Click("Team");
        Assert.Equal("Team", picker.SelectedItem);
        Assert.Contains("Team", app.Dump());
    }

    [Fact]
    public void DateAndTimePickersShowTheirValues()
    {
        DatePicker date = new() { Date = new DateTime(2027, 3, 14) };
        TimePicker time = new() { Time = new TimeSpan(9, 30, 0) };
        using TestApp app = TestApp.Show(new VerticalStackLayout { date, time });
        string dump = app.Dump();
        Assert.Contains("2027", dump);
        Assert.Contains("30", dump);
        app.Host.Click(60, (float)date.Height / 2);
        app.Host.Settle();
        app.Click(DayCell(app, 20));
        Assert.Equal(20, date.Date!.Value.Day);
    }

    // A day is named in the machine's own language, so it is found by its number.
    private static string DayCell(TestApp app, int day) => app.Host.Semantics()
        .First(node => node.Role == Role.TableCell && System.Text.RegularExpressions.Regex.IsMatch(node.Name, $@"\b{day}\b")).Name;

    [Fact]
    public void ABindingUpdatesWhatIsDrawn()
    {
        Slider slider = new(0, 10, 4);
        Label label = new();
        label.SetBinding(Label.TextProperty, new Binding(nameof(Slider.Value), source: slider, stringFormat: "Volume {0:F0}"));
        using TestApp app = TestApp.Show(new VerticalStackLayout { slider, label });
        app.Host.Find("Volume 4");
        slider.Value = 7;
        app.Host.Settle();
        app.Host.Find("Volume 7");
    }

    [Fact]
    public void GesturesReachTheirRecognizers()
    {
        int taps = 0;
        double panned = 0;
        BoxView box = new() { Color = Colors.Green, WidthRequest = 100, HeightRequest = 100, HorizontalOptions = LayoutOptions.Start };
        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) => taps++;
        PanGestureRecognizer pan = new();
        pan.PanUpdated += (_, e) => panned = e.StatusType == GestureStatus.Running ? e.TotalX : panned;
        box.GestureRecognizers.Add(tap);
        using TestApp app = TestApp.Show(new VerticalStackLayout { box });
        app.Host.Click(50, 50);
        app.Host.Settle();
        Assert.Equal(1, taps);

        box.GestureRecognizers.Add(pan);
        app.Host.Settle();
        app.Host.PointerMove(50, 50);
        app.Host.PointerDown(50, 50);
        app.Host.PointerMove(90, 50);
        app.Host.PointerMove(130, 50);
        app.Host.PointerUp(130, 50);
        app.Host.Settle();
        Assert.Equal(80, panned, 1.0);
    }

    [Fact]
    public void AnimationsRunOnTheHostsClock()
    {
        BoxView box = new() { Color = Colors.Green, WidthRequest = 100, HeightRequest = 100 };
        using TestApp app = TestApp.Show(box);
        Task<bool> turn = box.RotateToAsync(90, 1000);
        app.Host.Advance(0.5);
        Assert.InRange(box.Rotation, 30, 60);
        app.Host.Advance(1);
        Assert.Equal(90, box.Rotation);
        Assert.True(turn.IsCompleted);
    }

    [Fact]
    public void TimersAndDispatchedWorkRunOnTheHostsClock()
    {
        int ticks = 0;
        using TestApp app = TestApp.Show(new Label { Text = "x" });
        Page page = Application.Current!.Windows[0].Page!;
        page.Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () => ++ticks < 3);
        app.Host.Advance(1.5);
        Assert.Equal(1, ticks);
        app.Host.Advance(5);
        Assert.Equal(3, ticks);

        bool ran = false;
        Task.Run(() => page.Dispatcher.Dispatch(() => ran = true)).Wait();
        app.Host.Settle();
        Assert.True(ran);
    }

    [Fact]
    public void AnUnsupportedViewSaysSo()
    {
        using TestApp app = TestApp.Show(new GraphicsView { HeightRequest = 100, WidthRequest = 300 });
        Assert.Contains("isn't supported", app.Dump());
    }
}

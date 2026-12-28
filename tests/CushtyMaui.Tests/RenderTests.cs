namespace CushtyMaui.Tests;

/// <summary>That the window renders and lays out only when something changed.</summary>
public class RenderTests
{
    private static Shell ShellOf(View content) => new()
    {
        FlyoutBehavior = FlyoutBehavior.Locked,
        Items = { new ShellContent { Title = "Page", Content = new ContentPage { Title = "Page", Content = content } } },
    };

    // A ContentPage under a bar sets its X and Y twice each time it's arranged, which once laid it out for ever.
    [Fact]
    public void APageAtRestIsNotRendered()
    {
        using TestApp app = TestApp.Show(() => ShellOf(new Label { Text = "Still" }));
        int before = app.Host.FramesRendered;
        app.Host.Advance(1);
        Assert.Equal(before, app.Host.FramesRendered);
    }

    [Fact]
    public void AnAnimationLaysNothingOut()
    {
        int measured = 0;
        Counted view = new(() => measured++) { WidthRequest = 50, HeightRequest = 50 };
        using TestApp app = TestApp.Show(() => ShellOf(view));
        Assert.True(measured > 0);
        measured = 0;
        int before = app.Host.FramesRendered;
        _ = view.RotateToAsync(90, 500);
        app.Host.Advance(1);
        Assert.Equal(90, view.Rotation);
        Assert.True(app.Host.FramesRendered - before > 10);
        Assert.Equal(0, measured);
    }

    [Fact]
    public void ScrollingAListLeavesTheRowsInSightAlone()
    {
        int measured = 0;
        CollectionView list = new()
        {
            ItemsSource = Enumerable.Range(0, 1000).ToList(),
            ItemTemplate = new DataTemplate(() => new Counted(() => measured++) { HeightRequest = 50 }),
        };
        using TestApp app = TestApp.Show(() => ShellOf(list));
        Assert.True(measured > 0);
        measured = 0;
        for (int i = 0; i < 100; i++)
        {
            app.Host.Wheel(500, 300, 0, 10);
            app.Host.Advance(1 / 60.0);
        }

        app.Host.Settle();
        Assert.InRange(measured, 1, 100); // some twenty rows come near; measuring every row on each frame takes thousands
    }

    [Fact]
    public void ARowThatChangesSizeInAListIsLaidOutAgain()
    {
        List<Label> rows = [];
        CollectionView list = new()
        {
            ItemsSource = new[] { "One", "Two" },
            ItemTemplate = new DataTemplate(() =>
            {
                Label label = new() { HeightRequest = 40 };
                label.SetBinding(Label.TextProperty, ".");
                rows.Add(label);
                return label;
            }),
        };
        using TestApp app = TestApp.Show(list);
        float before = app.Host.Find("Two").Bounds.Y;
        rows[0].HeightRequest = 100;
        app.Host.Settle();
        Assert.Equal(before + 60, app.Host.Find("Two").Bounds.Y, 1f);
    }

    [Fact]
    public void AChangedBackgroundIsDrawn()
    {
        ContentView view = new() { BackgroundColor = Colors.Red };
        using TestApp app = TestApp.Show(view);
        Assert.Equal(255, app.Host.Capture().Pixel(100, 100)[0]);
        view.BackgroundColor = Colors.Blue;
        app.Host.Settle();
        Assert.Equal(0, app.Host.Capture().Pixel(100, 100)[0]);
        Assert.Equal(255, app.Host.Capture().Pixel(100, 100)[2]);
    }

    private sealed class Counted(Action measured) : ContentView
    {
        protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
        {
            measured();
            return base.MeasureOverride(widthConstraint, heightConstraint);
        }
    }
}

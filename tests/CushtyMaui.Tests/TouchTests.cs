using CushtyApps;

namespace CushtyMaui.Tests;

/// <summary>What CushtyApps makes of a finger on a phone, in an app or in a browser.</summary>
public class TouchTests
{
    [Fact]
    public void AFingerDragsASlider()
    {
        Slider slider = new(0, 100, 0) { WidthRequest = 200, HorizontalOptions = LayoutOptions.Start };
        using TestApp app = TestApp.Show(Tall(slider));
        Swipe(app, (100, 14), (150, 16));
        Assert.InRange(slider.Value, 70, 80);
    }

    [Fact]
    public void AFingerGoingUpOverASliderScrollsThePage()
    {
        Slider slider = new(0, 100, 0) { WidthRequest = 200, HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(0, 300, 0, 0) };
        ScrollView page = Tall(slider);
        using TestApp app = TestApp.Show(page);
        Swipe(app, (100, 314), (104, 214));
        Assert.Equal(0, slider.Value);
        Assert.InRange(page.ScrollY, 80, 400);
    }

    [Theory]
    [InlineData(100, 50, 160, 52, 60, 2)]
    [InlineData(100, 50, 102, 110, 2, 60)]
    public void AFingerPansAView(float fromX, float fromY, float toX, float toY, double x, double y)
    {
        BoxView box = new() { WidthRequest = 200, HeightRequest = 100, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
        List<GestureStatus> seen = [];
        (double X, double Y) panned = default;
        PanGestureRecognizer pan = new();
        pan.PanUpdated += (_, e) =>
        {
            seen.Add(e.StatusType);
            panned = e.StatusType == GestureStatus.Running ? (e.TotalX, e.TotalY) : panned;
        };
        box.GestureRecognizers.Add(pan);
        using TestApp app = TestApp.Show(box);
        Swipe(app, (fromX, fromY), (toX, toY));
        Assert.Equal((x, y), panned);
        Assert.Equal(GestureStatus.Completed, seen[^1]);
    }

    [Fact]
    public void ATouchTheSystemTakesOverGivesUpThePan()
    {
        BoxView box = new() { WidthRequest = 200, HeightRequest = 100, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
        GestureStatus last = default;
        PanGestureRecognizer pan = new();
        pan.PanUpdated += (_, e) => last = e.StatusType;
        box.GestureRecognizers.Add(pan);
        using TestApp app = TestApp.Show(box);
        Swipe(app, (100, 50), (160, 50), PlatformEventKind.TouchCancel);
        Assert.Equal(GestureStatus.Canceled, last);
    }

    [Fact]
    public void ATapStillClicks()
    {
        int clicks = 0;
        Button button = new() { Text = "Go", WidthRequest = 200, HeightRequest = 50, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
        button.Clicked += (_, _) => clicks++;
        using TestApp app = TestApp.Show(button);
        Swipe(app, (100, 25), (102, 26));
        Assert.Equal(1, clicks);
    }

    private static ScrollView Tall(View first) => new()
    {
        Content = new VerticalStackLayout { Children = { first, new BoxView { HeightRequest = 2000 } } },
    };

    private static void Swipe(TestApp app, (float X, float Y) from, (float X, float Y) to, PlatformEventKind end = PlatformEventKind.TouchUp)
    {
        TouchDrag finger = new(app.Host._app, app.Host.Ui);
        void Send(PlatformEventKind kind, float x, float y) =>
            finger.Take(new PlatformEvent { Kind = kind, X = x, Y = y }, made =>
            {
                app.Host.Post(made);
                app.Host.Pump();
            });
        Send(PlatformEventKind.TouchDown, from.X, from.Y);
        for (int step = 1; step <= 5; step++)
        {
            Send(PlatformEventKind.TouchMove, from.X + ((to.X - from.X) * step / 5), from.Y + ((to.Y - from.Y) * step / 5));
        }

        Send(end, to.X, to.Y);
        app.Host.Settle();
    }
}

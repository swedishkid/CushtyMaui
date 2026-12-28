namespace CushtyMaui.Tests;

public class LayoutTests
{
    [Fact]
    public void ViewsAreDrawnWhereMauiArrangedThem()
    {
        Grid grid = new()
        {
            ColumnDefinitions = { new(100), new(GridLength.Star), new(GridLength.Star) },
            RowDefinitions = { new(50), new(GridLength.Star) },
        };
        Button last = new() { Text = "Last" };
        grid.Add(new Button { Text = "First" }, 0, 0);
        grid.Add(last, 2, 1);
        using TestApp app = TestApp.Show(grid);

        Assert.Equal(new Rect(450, 50, 350, 550), last.Frame);
        CushtyUI.RectF drawn = app.Host.Find("Last").Bounds;
        Assert.Equal((450f, 50f, 350f, 550f), (drawn.X, drawn.Y, drawn.Width, drawn.Height));
    }

    [Fact]
    public void ALabelWrapsAndPushesDownWhatFollows()
    {
        Label label = new() { Text = "Some words that need more than one line in this narrow stack" };
        Button below = new() { Text = "Below" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { WidthRequest = 120, Children = { label, below } });
        double wrapped = label.Height;
        Assert.Equal(wrapped, below.Y);

        label.Text = "Short";
        app.Host.Settle();
        Assert.True(label.Height < wrapped / 2, $"{label.Height} after {wrapped}");
        Assert.Equal(label.Height, below.Y);
    }

    [Fact]
    public void AHiddenViewTakesNoRoom()
    {
        Label first = new() { Text = "First" };
        Label second = new() { Text = "Second" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { first, second });
        Assert.True(second.Y > 0);

        first.IsVisible = false;
        app.Host.Settle();
        Assert.Equal(0, second.Y);
        Assert.Empty(app.Host.FindAll("First"));
    }

    [Fact]
    public void ResizingTheWindowLaysThePageOutAgain()
    {
        Button button = new() { Text = "Wide" };
        using TestApp app = TestApp.Show(new VerticalStackLayout { button });
        Assert.Equal(800, button.Width);
        app.Host.Resize(500, 400);
        app.Host.Settle();
        Assert.Equal(500, button.Width);
    }

    [Fact]
    public void AScrollViewScrollsAndReportsIt()
    {
        VerticalStackLayout rows = [];
        for (int i = 0; i < 100; i++)
        {
            rows.Add(new Label { Text = $"Row {i}", HeightRequest = 30 });
        }

        ScrollView scroll = new() { Content = rows };
        using TestApp app = TestApp.Show(scroll);
        Assert.Equal(3000, scroll.ContentSize.Height);

        app.Host.Wheel(400, 300, 0, 120);
        app.Host.Settle();
        Assert.True(scroll.ScrollY > 0, "The wheel did not scroll it");

        _ = scroll.ScrollToAsync(0, 1500, false);
        app.Host.Settle();
        Assert.Equal(1500, scroll.ScrollY, 1.0);
    }

    [Fact]
    public void BordersAndShapesPaintTheirColours()
    {
        Border border = new()
        {
            BackgroundColor = Colors.Red,
            WidthRequest = 100,
            HeightRequest = 100,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle { CornerRadius = 40 },
            StrokeThickness = 0,
        };
        using TestApp app = TestApp.Show(new ContentView { BackgroundColor = Colors.Blue, Content = border });
        CushtyUI.Diagnostics.RgbaImage picture = app.Host.Capture();
        Assert.Equal((255, 0, 0), Pixel(picture, 50, 50));
        Assert.Equal((0, 0, 255), Pixel(picture, 2, 2)); // outside the rounded corner
        Assert.Equal((0, 0, 255), Pixel(picture, 300, 300));
    }

    private static (int R, int G, int B) Pixel(CushtyUI.Diagnostics.RgbaImage picture, int x, int y)
    {
        int at = ((y * picture.Width) + x) * 4;
        return (picture.Pixels[at], picture.Pixels[at + 1], picture.Pixels[at + 2]);
    }
}

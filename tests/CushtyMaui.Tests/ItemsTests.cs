using System.Collections.ObjectModel;

namespace CushtyMaui.Tests;

public class ItemsTests
{
    private static DataTemplate Template(Action? made = null) => new(() =>
    {
        made?.Invoke();
        Label label = new() { HeightRequest = 40 };
        label.SetBinding(Label.TextProperty, ".");
        return label;
    });

    [Fact]
    public void ALongListMakesOnlyTheRowsInSight()
    {
        int made = 0;
        CollectionView list = new()
        {
            ItemsSource = Enumerable.Range(0, 10_000).Select(i => $"Item {i}").ToList(),
            ItemTemplate = Template(() => made++),
        };
        using TestApp app = TestApp.Show(list);
        app.Host.Find("Item 3");
        Assert.InRange(made, 1, 100);

        list.ScrollTo(5000, position: ScrollToPosition.Start, animate: false);
        app.Host.Settle();
        app.Host.Find("Item 5000");
        Assert.InRange(made, 1, 200);
    }

    [Fact]
    public void ItemsAddedAndRemovedAreShown()
    {
        ObservableCollection<string> items = ["One"];
        CollectionView list = new() { ItemsSource = items, ItemTemplate = Template(), EmptyView = "Nothing here" };
        using TestApp app = TestApp.Show(list);
        items.Add("Two");
        app.Host.Settle();
        app.Host.Find("Two");
        items.Clear();
        app.Host.Settle();
        Assert.Empty(app.Host.FindAll("One"));
        app.Host.Find("Nothing here");
    }

    [Fact]
    public void ClickingAnItemSelectsIt()
    {
        CollectionView list = new() { ItemsSource = new[] { "One", "Two", "Three" }, ItemTemplate = Template(), SelectionMode = SelectionMode.Single };
        using TestApp app = TestApp.Show(list);
        app.Click("Two");
        Assert.Equal("Two", list.SelectedItem);

        list.SelectionMode = SelectionMode.Multiple;
        app.Host.Settle();
        list.SelectedItems.Clear();
        app.Click("One");
        app.Click("Three");
        Assert.Equal(["One", "Three"], list.SelectedItems.Cast<string>().Order());
    }

    [Fact]
    public void AGridLayoutPutsItemsSideBySide()
    {
        CollectionView list = new()
        {
            ItemsSource = new[] { "One", "Two", "Three" },
            ItemTemplate = Template(),
            ItemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical),
        };
        using TestApp app = TestApp.Show(list);
        (float oneY, float twoX, float twoY, float threeY) =
            (app.Host.Find("One").Bounds.Y, app.Host.Find("Two").Bounds.X, app.Host.Find("Two").Bounds.Y, app.Host.Find("Three").Bounds.Y);
        Assert.Equal(oneY, twoY);
        Assert.Equal(400, twoX, 1f);
        Assert.True(threeY > oneY);
    }

    [Fact]
    public void ACarouselShowsItsCurrentItem()
    {
        CarouselView carousel = new() { ItemsSource = new[] { "One", "Two", "Three" }, ItemTemplate = Template(), Loop = false };
        using TestApp app = TestApp.Show(carousel);
        app.Host.Find("One");
        carousel.Position = 2;
        app.Host.Settle();
        app.Host.Find("Three");
        Assert.Equal("Three", carousel.CurrentItem);
    }

    [Fact]
    public void ABindableLayoutFollowsItsItems()
    {
        ObservableCollection<string> items = ["One"];
        VerticalStackLayout stack = [];
        BindableLayout.SetItemTemplate(stack, Template());
        BindableLayout.SetItemsSource(stack, items);
        using TestApp app = TestApp.Show(stack);
        items.Add("Two");
        app.Host.Settle();
        app.Host.Find("One");
        app.Host.Find("Two");
    }
}

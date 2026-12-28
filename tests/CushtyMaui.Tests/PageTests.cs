namespace CushtyMaui.Tests;

public class PageTests
{
    private static ContentPage Page(string title) => new() { Title = title, Content = new Label { Text = $"{title} body" } };

    [Fact]
    public void ANavigationPagePushesAndGoesBack()
    {
        List<string> seen = [];
        ContentPage first = Page("First"), second = Page("Second");
        first.Appearing += (_, _) => seen.Add("first");
        second.Appearing += (_, _) => seen.Add("second");
        using TestApp app = TestApp.Show(() => new NavigationPage(first));
        app.Host.Find("First body");

        Task push = first.Navigation.PushAsync(second);
        app.Host.Settle();
        Assert.True(push.IsCompletedSuccessfully);
        app.Host.Find("Second body");
        Assert.Empty(app.Host.FindAll("First body"));

        app.Click("Back");
        app.Host.Find("First body");
        Assert.Single(first.Navigation.NavigationStack);
        Assert.Equal(["first", "second", "first"], seen);
    }

    [Fact]
    public void ATabbedPageSwitchesTabs()
    {
        TabbedPage tabs = new() { Children = { Page("One"), Page("Two") } };
        using TestApp app = TestApp.Show(() => tabs);
        app.Host.Find("One body");
        app.Click("Two");
        app.Host.Find("Two body");
        Assert.Equal("Two", tabs.CurrentPage.Title);
        tabs.CurrentPage = tabs.Children[0];
        app.Host.Settle();
        app.Host.Find("One body");
    }

    [Fact]
    public void AFlyoutPageShowsBothPagesWhenWide()
    {
        FlyoutPage page = new() { Flyout = Page("Menu"), Detail = new NavigationPage(Page("Detail")) };
        using TestApp app = TestApp.Show(() => page);
        app.Host.Resize(1200, 700);
        app.Host.Settle();
        app.Host.Find("Menu body");
        app.Host.Find("Detail body");
        app.Host.Resize(400, 700);
        app.Host.Settle();
        page.IsPresented = false;
        app.Host.Settle();
        Assert.Empty(app.Host.FindAll("Menu body"));
        page.IsPresented = true;
        app.Host.Settle();
        app.Host.Find("Menu body");
    }

    [Fact]
    public void AShellNavigatesByRoute()
    {
        Shell shell = new()
        {
            FlyoutBehavior = FlyoutBehavior.Disabled,
            Items =
            {
                new TabBar
                {
                    Items =
                    {
                        new ShellContent { Title = "Home", Route = "home", Content = Page("Home") },
                        new ShellContent { Title = "News", Route = "news", ContentTemplate = new DataTemplate(() => Page("News")) },
                    },
                },
            },
        };
        using TestApp app = TestApp.Show(() => shell);
        app.Host.Find("Home body");
        _ = shell.GoToAsync("//news");
        app.Host.Settle();
        app.Host.Find("News body");
        app.Click("Home", Role.Tab);
        app.Host.Find("Home body");
        Assert.EndsWith("home", shell.CurrentState.Location.ToString());
    }

    [Fact]
    public void AModalPageCoversTheOneBelow()
    {
        ContentPage page = Page("Below");
        using TestApp app = TestApp.Show(() => page);
        _ = page.Navigation.PushModalAsync(Page("Modal"));
        app.Host.Settle();
        app.Host.Find("Modal body");
        _ = page.Navigation.PopModalAsync();
        app.Host.Settle();
        Assert.Empty(app.Host.FindAll("Modal body"));
        app.Host.Find("Below body");
    }

    [Fact]
    public void DialogsAnswerTheirTasks()
    {
        ContentPage page = Page("Page");
        using TestApp app = TestApp.Show(() => page);

        Task<bool> alert = page.DisplayAlertAsync("Delete?", "It is gone for good.", "Delete", "Keep");
        app.Host.Settle();
        app.Click("Delete", Role.Button);
        Assert.True(alert.IsCompletedSuccessfully && alert.Result);

        Task<string> sheet = page.DisplayActionSheetAsync("Share", "Cancel", null, "Mail", "Link");
        app.Host.Settle();
        app.Click("Link");
        Assert.True(sheet.IsCompletedSuccessfully);
        Assert.Equal("Link", sheet.Result);

        Task<string> prompt = page.DisplayPromptAsync("Rename", "New name", initialValue: "");
        app.Host.Settle();
        app.Host.Type("Ada");
        app.Click("OK");
        Assert.True(prompt.IsCompletedSuccessfully);
        Assert.Equal("Ada", prompt.Result);
    }

    [Fact]
    public void ASecondWindowOpensWithItsOwnPageAndCloses()
    {
        using TestApp app = TestApp.Show(() => Page("Main"));
        Window second = new(Page("Other")) { Title = "Other window" };
        Application.Current!.OpenWindow(second);
        app.Host.Settle();
        Assert.Equal(2, app.Host.Windows.Count);
        app.Host.Activate("Other window").Find("Other body");
        Assert.Equal(2, Application.Current.Windows.Count);

        Application.Current.CloseWindow(second);
        app.Host.Settle();
        Assert.Single(app.Host.Windows);
        Assert.Single(Application.Current.Windows);
    }

    [Fact]
    public void AWindowIsToldOnceEachTimeItGainsOrLosesTheFocus()
    {
        using TestApp app = TestApp.Show(() => Page("Main"));
        List<string> heard = [];
        Window window = Application.Current!.Windows[0];
        window.Activated += (_, _) => heard.Add("on");
        window.Deactivated += (_, _) => heard.Add("off");
        foreach (bool active in (bool[])[false, false, true, true, false, true])
        {
            app.Host.SetWindowActive(active);
            app.Host.Settle();
        }

        Assert.Equal(["off", "on", "off", "on"], heard);
    }

    [Fact]
    public void TheThemeFollowsTheSystemUntilTheAppChooses()
    {
        Label label = new() { Text = "x" };
        label.SetAppThemeColor(Label.TextColorProperty, Colors.Black, Colors.White);
        using TestApp app = TestApp.Show(label);
        app.Host.SetSystemTheme(CushtyUI.SystemTheme.Dark);
        app.Host.Settle();
        Assert.Equal(Colors.White, label.TextColor);
        app.Host.SetSystemTheme(CushtyUI.SystemTheme.Light);
        app.Host.Settle();
        Assert.Equal(Colors.Black, label.TextColor);

        Application.Current!.UserAppTheme = AppTheme.Dark;
        app.Host.Settle();
        app.Host.SetSystemTheme(CushtyUI.SystemTheme.Light);
        app.Host.Settle();
        Assert.Equal(Colors.White, label.TextColor);
    }
}

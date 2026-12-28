using CushtyUI;
using CushtyUI.Text.FreeType;
using Foundation;
using UIKit;

namespace CushtyApps;

/// <summary>Holds the app to run, and gives iOS the scene that shows it.</summary>
[Register("CushtyAppDelegate")]
internal sealed class CushtyAppDelegate : UIApplicationDelegate
{
    internal static Func<AppBase>? MakeApp { get; set; }

    internal static Action<FontLibrary>? AddFonts { get; set; }

    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions) => true;

    public override UISceneConfiguration GetConfiguration(
        UIApplication application, UISceneSession connectingSceneSession, UISceneConnectionOptions options) =>
        new(null, connectingSceneSession.Role) { DelegateType = typeof(CushtySceneDelegate) };
}

/// <summary>Opens the app's screen in its scene.</summary>
[Register("CushtySceneDelegate")]
internal sealed class CushtySceneDelegate : UIResponder, IUIWindowSceneDelegate
{
    [Export("window")]
    public UIWindow? Window { get; set; }

    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions options)
    {
        if (scene is not UIWindowScene windowScene)
        {
            return;
        }

        FontLibrary fonts = FontLibrary.CreateDefault(SystemFonts())
            ?? throw new InvalidOperationException("No font to draw text with was found.");
        CushtyAppDelegate.AddFonts?.Invoke(fonts);
        AppBase app = CushtyAppDelegate.MakeApp!();
        Window = new UIWindow(windowScene) { RootViewController = new CushtyViewController(app, fonts) };
        Window.MakeKeyAndVisible();
    }

    // The system's own font file, which a simulator keeps in its copy of iOS.
    private static UiFontFiles? SystemFonts()
    {
        string root = Environment.GetEnvironmentVariable("SIMULATOR_ROOT") ?? "";
        string[] places = ["/System/Library/Fonts/CoreUI/SFUI.ttf", "/System/Library/Fonts/Core/SFUI.ttf"];
        string? regular = places.Select(place => root + place).FirstOrDefault(File.Exists);
        string italic = regular?.Replace("SFUI.ttf", "SFUIItalic.ttf") ?? "";
        return regular == null ? BundledFont() : new UiFontFiles
        {
            Regular = regular,
            Bold = regular,
            Italic = File.Exists(italic) ? italic : regular,
            BoldItalic = File.Exists(italic) ? italic : regular,
            Weight = 400,
            BoldWeight = 700,
        };
    }

    private static UiFontFiles? BundledFont()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Resources", "Fonts");
        string? file = Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*.ttf").Order().FirstOrDefault() : null;
        return file == null ? null : new UiFontFiles { Regular = file };
    }
}

/// <summary>Keeps the app clear of the status bar, the home indicator and the keyboard.</summary>
internal sealed class CushtyViewController(AppBase app, FontLibrary fonts) : UIViewController
{
    private CushtyScreen? _screen;
    private nfloat _keyboard;

    private bool Dark => TraitCollection.UserInterfaceStyle == UIUserInterfaceStyle.Dark;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        _screen = new CushtyScreen(app, fonts, Dark) { BackgroundShown = color => View!.BackgroundColor = color };
        View!.AddSubview(_screen);
        UIKeyboard.Notifications.ObserveWillChangeFrame((_, change) => MoveFor(change));
        UIApplication.Notifications.ObserveDidBecomeActive((_, _) => _screen.SetActive(true));
        UIApplication.Notifications.ObserveWillResignActive((_, _) => _screen.SetActive(false));
        UIApplication.Notifications.ObserveWillTerminate((_, _) => _screen.Close());
        ((IUITraitChangeObservable)this).RegisterForTraitChanges<UITraitUserInterfaceStyle>((_, _) => _screen.SetDark(Dark));
    }

    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();
        UIEdgeInsets safe = View!.SafeAreaInsets;
        nfloat bottom = (nfloat)Math.Max(safe.Bottom, _keyboard);
        _screen!.Frame = new CoreGraphics.CGRect(safe.Left, safe.Top, View.Bounds.Width - safe.Left - safe.Right,
            View.Bounds.Height - safe.Top - bottom);
    }

    private void MoveFor(UIKeyboardEventArgs change)
    {
        CoreGraphics.CGRect keyboard = View!.ConvertRectFromView(change.FrameEnd, null);
        _keyboard = (nfloat)Math.Max(0, View.Bounds.Height - keyboard.Top);
        View.SetNeedsLayout();
    }
}

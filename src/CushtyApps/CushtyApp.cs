using CushtyUI;
using CushtyUI.Text.FreeType;

namespace CushtyApps;

/// <summary>Runs a CushtyUI app from one line: in a window on the desktop, full screen on iOS.</summary>
public static class CushtyApp
{
    /// <summary>Runs the app until it ends, and returns the process's exit code.</summary>
    public static int Run<TApp>(string title = "App") where TApp : AppBase, new() => Run(title, static () => new TApp());

    /// <summary>As <see cref="Run{TApp}"/>, for an app made some other way, or with fonts of its own to add.</summary>
    public static int Run(string title, Func<AppBase> makeApp, Action<FontLibrary>? addFonts = null)
    {
        ArgumentNullException.ThrowIfNull(makeApp);
#if IOS
        _ = title; // an iOS app's name is in its bundle
        CushtyAppDelegate.MakeApp = makeApp;
        CushtyAppDelegate.AddFonts = addFonts;
        UIKit.UIApplication.Main([], null, typeof(CushtyAppDelegate));
        return 0;
#else
        return CushtyUI.Hosting.DesktopHost.Run(makeApp(), new WindowOptions { Title = title },
            new CushtyUI.Hosting.DesktopOptions { AddFonts = addFonts });
#endif
    }
}

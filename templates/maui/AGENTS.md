# CushtyMaui-App1

A .NET MAUI app drawn by [CushtyUI](https://github.com/Geevo/CushtyUI), through
[CushtyMaui](https://github.com/swedishkid/CushtyMaui). MAUI has the pages, XAML, bindings, layout and navigation;
CushtyUI draws them on the GPU, on Windows, Linux, macOS and iOS. README.md has the commands to run and publish it.

- `CushtyMaui-App1`: the app, and its desktop program (`Program.cs`). Pages and code go here.
<!--#if (ios) -->
- `CushtyMaui-App1.iOS`: runs the same pages on iOS. `NeutralMaui.targets` keeps MAUI's own iOS views out: leave it,
  and keep its versions the same as `Microsoft.Maui.Controls` in the app.
<!--#endif -->
<!--#if (web) -->
- `CushtyMaui-App1.Web`: runs the same pages in a browser, where they are HTML elements and CushtyUI draws nothing.
  Its `wwwroot/index.html` has the page's title and icon.
<!--#endif -->

Write ordinary MAUI. Don't write CushtyUI pages (`App.Render()`, `[Command]`): CushtyUI's calls are only for drawing a
control of your own, below.

## The loop

1. `dotnet run --project CushtyMaui-App1 -- --ask 'check'` builds the app, runs commands in a window you can't see and
   prints their answer. The first ask starts a session that stays open, so ask after every edit;
   `--ask 'restart; check'` starts the app afresh, and `--ask 'quit'` ends the session.
2. Commands go together with `;`: `--ask 'click "Click me" button; expect "Clicked once" present; check'`.
   `check` prints one line a problem. `find "Click me"` says where an element is. `help` is one screen, `help expect
   click` says all those two take.
3. Before you finish: `--ask 'sweep'` checks every size, light and dark, and `--ask 'theme light; shot shot.png'` takes
   a picture: look at it. For a phone, `--ask 'size 390 844; check; shot phone.png'`.
<!--#if (web) -->

## The web

The loop above checks the desktop's drawing, not the website: after changing a page, look at it in a browser too.

- `dotnet run --project CushtyMaui-App1.Web` prints the site's address and keeps running. Open it, and read its console.
- A control of your own (below) shows a note in its place there. Give the web a version made of MAUI's own views, picked
  with `OperatingSystem.IsBrowser()`.
- One thread: never `.Result` or `.Wait()`. Requests go through the browser, so another site has to allow them (CORS).
- Files are kept in memory, and are gone when the page is reloaded.
- Give every binding an `x:DataType`: a published site leaves out properties that are only looked up by name.
<!--#endif -->

## What differs from MAUI on a phone or Windows

- Targets are plain `net11.0`: no `#if ANDROID`, no native handlers, no third-party controls that bring their own.
- MAUI Essentials (`Preferences`, `MainThread`, `Launcher`…) has no implementation. Use the page's `Dispatcher` in place
  of `MainThread`, and files under `Environment.SpecialFolder.ApplicationData` in place of `Preferences`.
- `GraphicsView`, `SwipeView`'s items, menu bars, context flyouts, pinch and drag-and-drop don't work.
- Images are PNG or another bitmap: SVG files aren't converted. Fonts, images and raw files go in
  `CushtyMaui-App1/Resources/Fonts`, `Images` and `Raw`; register fonts with `ConfigureFonts` in `MauiProgram.cs`, the
  bold file under a name of its own.
- Colours need both themes: `{AppThemeBinding Light=…, Dark=…}`. Name what a screen reader meets with
  `SemanticProperties.Description`.
- The whole list: https://github.com/swedishkid/CushtyMaui#limits

## A control of your own

Where MAUI has no control for it, draw one with CushtyUI:

```csharp
using CushtyMaui.Handlers;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace AppNamespace;

public class Meter : View
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(double), typeof(Meter), 0.0);
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
}

public class MeterHandler : CushtyViewHandler<Meter>
{
    protected override Size MeasureContent(double width, double height) => new(120, 24);

    // Runs again whenever a property of the view changes.
    protected override void RenderContent(CushtyUI.Ui<CushtyUI.Command> ui, Size size) =>
        ui.Text($"{VirtualView.Value:0} %").Bold();
}
```

Register it in `MauiProgram.cs`, after `UseCushtyUI()`:
`.ConfigureMauiHandlers(handlers => handlers.AddHandler<Meter, MeterHandler>())`.

CushtyUI's own references are in `docs`, for what `ui` can draw. Search them rather than reading them whole:

- `docs/cushtyui.md`: every layout call, control, colour and headless command (`grep -n "Canvas" docs/cushtyui.md`).
- `docs/calls.txt`: a line for each call, with what it takes (`grep "^Text(" docs/calls.txt`).

The loop above is adapted from CushtyUI's template, and `docs` is copied from its package
(MIT, `docs/CUSHTYUI-LICENSE.txt`).

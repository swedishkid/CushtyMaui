# CushtyMaui

Runs .NET MAUI apps on [CushtyUI](https://github.com/Geevo/CushtyUI): MAUI keeps your pages, XAML, bindings, layout and
navigation, and CushtyUI draws them, in one GPU-rendered look on Windows, Linux and macOS. The same app also runs on
iOS, and as a website.

It is a set of MAUI handlers, so an app targets plain `net11.0` and needs no MAUI workload.

## Start an app

```bash
dotnet new install CushtyMaui.Templates
dotnet new cushtymaui -n MyApp        # a .NET MAUI app: a desktop, an iOS and a web project
dotnet new cushty-file -n MyApp       # a CushtyUI app in a single C# file, for all three
```

Each app has a README with the commands to run and publish it, and an `AGENTS.md` with CushtyUI's references for coding
agents.

## Add it to an app

```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <TargetFramework>net11.0</TargetFramework>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="CushtyMaui" Version="0.1.0" />
  <PackageReference Include="Microsoft.Maui.Controls" Version="11.0.20" />
</ItemGroup>
```

```csharp
using CushtyMaui;

MauiApp app = MauiApp.CreateBuilder()
    .UseMauiApp<App>()
    .UseCushtyUI()
    .ConfigureFonts(fonts => fonts.AddFont("Inter-Regular.ttf", "Inter"))
    .Build();

return CushtyMauiHost.Run(app);
```

Fonts, images and raw files in `Resources/Fonts`, `Resources/Images` and `Resources/Raw` are copied beside the app.

[The sample](https://github.com/swedishkid/CushtyMaui/tree/main/samples/Gallery) is a complete app.

## Try the sample

```bash
dotnet run --project samples/Gallery
```

## Run on iOS

CushtyUI has no iOS support of its own. `src/CushtyApps` adds a host for it, used by a plain CushtyUI app of one file:

```bash
cd samples/files
dotnet run --no-cache counter.cs                  # a window on the desktop
dotnet run --no-cache counter.cs -p:Ios=true      # the iOS simulator
```

Any other `.cs` file in that folder runs the same way: start it with `return CushtyApp.Run<MyApp>("Title");`. Keep
`--no-cache` when changing between the two, or `dotnet run` may start the other one's build.

The MAUI gallery runs on it as well:

```bash
dotnet run --project samples/Gallery.iOS
```

It needs a Mac with Xcode and the `ios` workload. The host reads CushtyUI's internals, so `CushtyApps.csproj` pins
CushtyUI to exactly 0.2.0. It handles one finger at a time, and has no autocorrect, composed input (such as Japanese) or
VoiceOver. It has been run only in the simulator, not on a device.

## Run in a browser

Both kinds of app run as a website, on WebAssembly. It needs no workload and no server of its own: publishing makes a
folder of plain files for any web host. The two are drawn differently:

| | Drawn by | Looks like |
|---|---|---|
| A MAUI app | [Platform.Maui.Web](https://github.com/shinyorg/mauiplatforms), as HTML elements | a web page, not CushtyUI |
| An app of one file | CushtyUI, on a canvas (WebGPU or WebGL 2) | the same as on the desktop |

**A MAUI app** gets a small web project beside it:
[the gallery's](https://github.com/swedishkid/CushtyMaui/tree/main/samples/Gallery.Web) is one.
`MauiProgram.cs` stays as it is: in a browser `UseCushtyUI()` sets up the HTML views. Program.cs is one line:

```csharp
await CushtyMauiWeb.RunAsync(MauiProgram.CreateMauiApp);
```

```bash
dotnet run --project samples/Gallery.Web                         # then open the address it prints
dotnet publish samples/Gallery.Web -c Release -o publish/web     # the site is publish/web/wwwroot
```

**An app of one file** needs no other file than on the desktop:

```bash
cd samples/files
dotnet run --no-cache counter.cs -p:Web=true                     # then open the address it prints
dotnet publish --no-cache counter.cs -p:Web=true -o publish/web  # the site is publish/web/wwwroot
```

What to know:

- Platform.Maui.Web is a prerelease, and calls itself experimental.
- A control drawn with `CushtyViewHandler` isn't drawn in a browser: a note is in its place. Give the web a version made
  of MAUI's own views, picked with `OperatingSystem.IsBrowser()`.
- A published site is trimmed. Use compiled bindings (`x:DataType`): one that finds its property by name at run time may
  find it gone.
- Files an app writes are kept in memory, and are gone when the page is reloaded.
- CushtyUI's package leaves its browser host out, so `CushtyApps` carries a copy of it, from the same version's source.

## Drive an app with no window

CushtyUI's command line works on any CushtyMaui app:

```bash
dotnet run --project samples/Gallery -- --headless -c 'click "Contacts" button; check; shot contacts.png'
```

In a test, use `CushtyMauiHost.CreateHeadless`. Dispatcher timers and MAUI animations run on the host's clock, so
nothing sleeps. MAUI keeps the running app in statics: turn test parallelism off, and create pages inside the app.

```csharp
using HeadlessHost host = CushtyMauiHost.CreateHeadless(app);
host.Click("Create account");
host.Advance(0.5);
host.Settle();
```

## What is supported

| | |
|---|---|
| Pages | `ContentPage`, `NavigationPage`, `TabbedPage`, `FlyoutPage`, `Shell` (flyout, tabs, routes), modal pages, several windows |
| Layout | Every MAUI layout, `ScrollView`, `Border`, `ContentView`, `RefreshView` |
| Text | `Label` with spans, `Entry`, `Editor`, `SearchBar` |
| Controls | `Button`, `ImageButton`, `Image`, `CheckBox`, `Switch`, `RadioButton`, `Slider`, `Stepper`, `ProgressBar`, `ActivityIndicator`, `Picker`, `DatePicker`, `TimePicker`, `WebView`, `BoxView`, shapes |
| Items | `CollectionView` (virtualised when vertical), `CarouselView`, `IndicatorView`, bindable layouts |
| Other | Alerts, action sheets, prompts, tap, pan, swipe and pointer gestures, animations, timers, light and dark themes, semantic descriptions |

## Limits

These are for the desktop and iOS. In a browser, go by
[Platform.Maui.Web's list](https://github.com/shinyorg/mauiplatforms/blob/main/docs/web/readme.md#whats-supported).

- `GraphicsView` shows a note in its place. `SwipeView` shows its content without the swipe items.
- Menu bars, context flyouts, pinch and drag-and-drop gestures aren't there.
- MAUI Essentials (`Preferences`, `MainThread`, `Launcher`…) has no implementation on plain `net11.0`. Use the page's
  `Dispatcher` in place of `MainThread`.
- Platform code (`#if ANDROID`, native handlers) and third-party controls with their own native handlers don't run.
- MAUI's build step that turns SVG images into PNG doesn't run: supply the PNG files.
- A gradient has its first and last colour only. A rectangle with different corners gets its largest radius on all four.
- Right-to-left layouts aren't mirrored.
- A custom font file is one face: register the bold file under its own name.

## Draw a control of your own

Derive from `CushtyViewHandler<TView>`, measure in `MeasureContent`, describe it with CushtyUI in `RenderContent`, and
register it with `ConfigureMauiHandlers` after `UseCushtyUI()`. In a browser a note shows in its place.

## How it works

On the desktop and iOS, CushtyUI describes a window afresh on each render, while MAUI keeps a tree of views with
handlers. A property change on any view asks the window to render. The render first runs MAUI's own measure and arrange, if a size may have changed,
with text measured by the engine that draws it. Each handler then describes its view in the frame MAUI gave it.

## Tests

```bash
dotnet test tests/CushtyMaui.Tests
tests/templates.sh <folder with the packages> <their version>      # makes and builds an app from each template
```

## Releases

Every push to `main` publishes the three packages to nuget.org, with a version GitVersion works out from the commit messages:
`feat:` raises the minor version, `!` or a `BREAKING CHANGE:` footer the major, and anything else the patch.
`+semver: skip` and `+semver: none` are refused, as every commit needs a version of its own.

## License

[MIT](https://github.com/swedishkid/CushtyMaui/blob/main/LICENSE). An app you give to others should also include
[CushtyUI's notices](https://github.com/swedishkid/CushtyMaui/blob/main/THIRD-PARTY-NOTICES.md).

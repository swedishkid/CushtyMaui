# CushtyMaui.Templates

`dotnet new` templates for apps drawn by [CushtyUI](https://github.com/Geevo/CushtyUI) for the desktop, iOS and the web.

```bash
dotnet new install CushtyMaui.Templates
dotnet new cushtymaui -n MyApp        # a .NET MAUI app: a desktop, an iOS and a web project
dotnet new cushty-file -n MyApp       # a CushtyUI app in a single C# file, for all three
```

Each app has a README with the commands to run and publish it, and an `AGENTS.md` with CushtyUI's references for coding
agents. `dotnet new cushtymaui -n MyApp --ios false` leaves out the iOS project, and `--web false` the web one. iOS
needs a Mac with Xcode and the `ios` workload, and has been tried only in the simulator, not on a device.

In a browser the MAUI app is made of HTML elements, by
[Platform.Maui.Web](https://github.com/shinyorg/mauiplatforms), a prerelease. The app of one file is drawn by CushtyUI
there too. Neither needs a workload.

[MIT](https://github.com/swedishkid/CushtyMaui/blob/main/LICENSE)

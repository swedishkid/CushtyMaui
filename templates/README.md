# CushtyMaui.Templates

`dotnet new` templates for apps drawn by [CushtyUI](https://github.com/Geevo/CushtyUI) on the desktop and iOS.

```bash
dotnet new install CushtyMaui.Templates
dotnet new cushtymaui -n MyApp        # a .NET MAUI app: a desktop project and an iOS project
dotnet new cushty-file -n MyApp       # a CushtyUI app in a single C# file, for both
```

Each app has a README with the commands to run and publish it, and an `AGENTS.md` with CushtyUI's references for coding
agents. `dotnet new cushtymaui -n MyApp --ios false` leaves out the iOS
project. iOS needs a Mac with Xcode and the `ios` workload, and has been tried only in the simulator, not on a device.

[MIT](https://github.com/swedishkid/CushtyMaui/blob/main/LICENSE)

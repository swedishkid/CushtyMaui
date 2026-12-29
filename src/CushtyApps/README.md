# CushtyApps

Runs a [CushtyUI](https://github.com/Geevo/CushtyUI) app from a single `.cs` file, in a desktop window, in the iOS
simulator or in a browser.

```csharp
#:package CushtyApps@0.1.0
using CushtyApps;

return CushtyApp.Run<Counter>("Counter");
```

`Counter` is an ordinary CushtyUI `App`. The
[sample](https://github.com/swedishkid/CushtyMaui/tree/main/samples/files) has a complete one, and the build settings
that iOS and the web need. `dotnet new cushty-file`, from `CushtyMaui.Templates`, makes an app with all of it.

The iOS host needs a Mac with Xcode and the `ios` workload. It reads CushtyUI's internals, so this package depends on
exactly CushtyUI 0.2.0. It handles one finger at a time, and has no autocorrect, composed input (such as Japanese) or
VoiceOver. It has been run only in the simulator, not on a device.

A web app needs no workload. CushtyUI draws it on a canvas, with WebGPU or WebGL 2, and `dotnet publish` makes a folder
of plain files for any web host. A file in the app's own `wwwroot` folder is used in place of the package's of the same
name, such as `index.html`. CushtyUI's package leaves its browser host out, so this one carries a copy of it, from
CushtyUI 0.2.0's source.

It works with touch and the on-screen keyboard. That was tried in Safari in the iOS simulator, with Android's way of
typing only imitated. `<CushtyWebResource Include="Resources/**" />` gives a web app files it can open by path, such as
`Resources/data.json`.

## License

[MIT](https://github.com/swedishkid/CushtyMaui/blob/main/LICENSE). An app you give to others should also include
[CushtyUI's notices](https://github.com/swedishkid/CushtyMaui/blob/main/THIRD-PARTY-NOTICES.md).

# CushtyApps

Runs a [CushtyUI](https://github.com/Geevo/CushtyUI) app from a single `.cs` file, in a desktop window or in the iOS
simulator.

```csharp
#:package CushtyApps@0.1.0
using CushtyApps;

return CushtyApp.Run<Counter>("Counter");
```

`Counter` is an ordinary CushtyUI `App`. The
[sample](https://github.com/swedishkid/CushtyMaui/tree/main/samples/files) has a complete one, and the build settings
that iOS needs.

The iOS host needs a Mac with Xcode and the `ios` workload. It reads CushtyUI's internals, so this package depends on
exactly CushtyUI 0.2.0. It handles one finger at a time, and has no autocorrect, composed input (such as Japanese) or
VoiceOver. It has been run only in the simulator, not on a device.

## License

[MIT](https://github.com/swedishkid/CushtyMaui/blob/main/LICENSE). An app you give to others should also include
[CushtyUI's notices](https://github.com/swedishkid/CushtyMaui/blob/main/THIRD-PARTY-NOTICES.md).

# CushtyFile-App1

A [CushtyUI](https://github.com/Geevo/CushtyUI) app of one file, run by
[CushtyApps](https://github.com/swedishkid/CushtyMaui).

```bash
dotnet run --no-cache CushtyFile-App1.cs                  # a window on the desktop
dotnet run --no-cache CushtyFile-App1.cs -p:Ios=true      # the iOS simulator
```

Keep `--no-cache` when changing between the two, or `dotnet run` may start the other one's build. The iOS app needs a
Mac with Xcode, and the workload from `dotnet workload install ios`.

# CushtyFile-App1

A [CushtyUI](https://github.com/Geevo/CushtyUI) app of one file, run by
[CushtyApps](https://github.com/swedishkid/CushtyMaui).

```bash
dotnet run --no-cache CushtyFile-App1.cs                  # a window on the desktop
dotnet run --no-cache CushtyFile-App1.cs -p:Ios=true      # the iOS simulator
```

Keep `--no-cache` when changing between the two, or `dotnet run` may start the other one's build. The iOS app needs a
Mac with Xcode, and the workload from `dotnet workload install ios`.

## Publish it

**For the desktop**, as one executable that needs no .NET on the other computer. Use the system it is for: `win-x64`,
`linux-x64`, `osx-arm64` (Macs with Apple silicon) or `osx-x64`. Any of them can be made on any computer.

```bash
dotnet publish CushtyFile-App1.cs -r osx-arm64 --self-contained -p:PublishSingleFile=true -o publish/mac
```

For a much smaller executable, put `-p:PublishAot=true` in place of the last two settings before `-o`.
That one has to be made on the system it is for, with its C++ build tools (Xcode's on a Mac).

On a Mac, an app that isn't signed and notarized by Apple is stopped when someone else opens it after downloading it.

**For an iPhone or iPad**, on a Mac. It takes a paid Apple developer account, a signing certificate in your keychain and
a provisioning profile for the app's ID. Add the ID to the top of `CushtyFile-App1.cs`, as
`#:property ApplicationId=com.yourname.app`. Then:

```bash
dotnet publish CushtyFile-App1.cs -p:Ios=true -r ios-arm64 -p:CodesignKey="Apple Distribution: Your Name (TEAMID)" \
  -p:CodesignProvision="Your profile's name" -o publish/ios
```

That makes a `.ipa` in `publish/ios`: with an *Apple Distribution* certificate and an App Store profile, send it to
TestFlight or the App Store with Apple's Transporter app, which also asks for an app icon. To see that it builds before
you have a certificate, put `-p:EnableCodeSigning=false` in place of the two `Codesign` settings; that one can't be
installed. Try the app on a real device before you give it to others: CushtyApps has been run only in the simulator.

An app you give to others contains CushtyUI: include its
[notices](https://github.com/Geevo/CushtyUI/blob/main/THIRD-PARTY-NOTICES.md).

## Working on it with an AI agent

`AGENTS.md` tells coding agents how to build and check the app, and `docs` has CushtyUI's references.

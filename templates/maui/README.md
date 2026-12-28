# CushtyMaui-App1

A .NET MAUI app drawn by [CushtyUI](https://github.com/Geevo/CushtyUI), through
[CushtyMaui](https://github.com/swedishkid/CushtyMaui). The pages are in `CushtyMaui-App1`.

```bash
dotnet run --project CushtyMaui-App1        # a window on the desktop
```
<!--#if (ios) -->

```bash
dotnet run --project CushtyMaui-App1.iOS    # the iOS simulator
```

The iOS app needs a Mac with Xcode, and the workload from `dotnet workload install ios`. Change `ApplicationId` in its
project before giving it to others.
<!--#endif -->
<!--#if (web) -->

```bash
dotnet run --project CushtyMaui-App1.Web    # a website: open the address it prints
```

In a browser the pages are HTML elements, made by [Platform.Maui.Web](https://github.com/shinyorg/mauiplatforms), not
drawn by CushtyUI: the look differs a little from the desktop's. That package is a prerelease. The page's title and icon
are set in `CushtyMaui-App1.Web/wwwroot/index.html`.
<!--#endif -->

Fonts, images and raw files go in `CushtyMaui-App1/Resources/Fonts`, `Images` and `Raw`.

## Publish it

**For the desktop**, as one executable that needs no .NET on the other computer. Use the system it is for: `win-x64`,
`linux-x64`, `osx-arm64` (Macs with Apple silicon) or `osx-x64`. Any of them can be made on any computer.

```bash
dotnet publish CushtyMaui-App1 -r osx-arm64 --self-contained -p:PublishSingleFile=true -o publish/mac
```

Give others the whole `publish/mac` folder: the app's fonts and images are beside the executable. The `.pdb` files are
only for debugging.

On a Mac, an app that isn't signed and notarized by Apple is stopped when someone else opens it after downloading it.
<!--#if (ios) -->

**For an iPhone or iPad**, on a Mac. It takes a paid Apple developer account, a signing certificate in your keychain and
a provisioning profile for the app's ID. Set `ApplicationId` in `CushtyMaui-App1.iOS.csproj`
to that ID. Then:

```bash
dotnet publish CushtyMaui-App1.iOS -r ios-arm64 -p:CodesignKey="Apple Distribution: Your Name (TEAMID)" \
  -p:CodesignProvision="Your profile's name" -o publish/ios
```

That makes a `.ipa` in `publish/ios`: with an *Apple Distribution* certificate and an App Store profile, send it to
TestFlight or the App Store with Apple's Transporter app, which also asks for an app icon. To see that it builds before
you have a certificate, put `-p:EnableCodeSigning=false` in place of the two `Codesign` settings; that one can't be
installed. Try the app on a real device before you give it to others: CushtyApps has been run only in the simulator.
<!--#endif -->
<!--#if (web) -->

**For the web**, as a folder of plain files:

```bash
dotnet publish CushtyMaui-App1.Web -o publish/web
```

Put what is in `publish/web/wwwroot` on any web host: it needs no .NET. The host has to send `.wasm` files as
`application/wasm`, and the first visit is much faster if it sends the `.br` or `.gz` files that are beside them. For a
site in a folder of its address (`example.com/myapp/`), add `<base href="/myapp/" />` to the `<head>` of `index.html`.

A published site leaves out code nothing refers to, so give bindings an `x:DataType`: one that looks its property up by
name at run time may not find it.
<!--#endif -->

An app you give to others contains CushtyUI: include its
[notices](https://github.com/Geevo/CushtyUI/blob/main/THIRD-PARTY-NOTICES.md).

## Working on it with an AI agent

`AGENTS.md` tells coding agents how to build and check the app, and `docs` has CushtyUI's references.

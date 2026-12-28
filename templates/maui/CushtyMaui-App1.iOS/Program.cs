using AppNamespace;
using CushtyApps;
using CushtyMaui;
using Microsoft.Maui.Hosting;

MauiApp app = MauiProgram.CreateMauiApp();
return CushtyApp.Run("CushtyMaui-App1", () => CushtyMauiHost.CreateApp(app), fonts => CushtyMauiHost.AddFonts(app, fonts));

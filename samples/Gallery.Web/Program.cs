using CushtyApps;
using CushtyMaui;
using Gallery;
using Microsoft.Maui.Hosting;

MauiApp app = MauiProgram.CreateMauiApp();
return CushtyApp.Run("CushtyMaui Gallery", () => CushtyMauiHost.CreateApp(app), fonts => CushtyMauiHost.AddFonts(app, fonts));

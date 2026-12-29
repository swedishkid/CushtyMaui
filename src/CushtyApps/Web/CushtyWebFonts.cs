using CushtyUI.Text.FreeType;
using CushtyUI.Web.BrowserWasm;

namespace CushtyApps;

/// <summary>Gives the browser the font files an app adds, as it draws the text, under the ids the app knows them by.</summary>
internal static class CushtyWebFonts
{
    // Regular, bold, italic and both, then the same of the monospace font: ids the browser has fonts of its own for.
    private const int BuiltIn = 8;

    public static void Add(Action<FontLibrary> addFonts)
    {
        FontLibrary library = new(); // not disposed: it would let go of the built-in fonts' files, which it has none of
        library._count = BuiltIn;
        addFonts(library);
        for (int id = 0; id < library.Count; id++)
        {
            FontLibrary.FontData font = library[id];
            if (font.Path != null)
            {
                BrowserWasmBridge.AddFont(id, File.ReadAllBytes(font.Path), font.Weight, font.Oblique, font.Fallback);
                font.File.Release();
            }
        }
    }
}

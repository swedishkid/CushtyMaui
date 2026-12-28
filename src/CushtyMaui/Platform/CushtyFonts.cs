using System.Reflection;
using CushtyUI.Text.FreeType;

namespace CushtyMaui.Platform;

/// <summary>The fonts an app names in <c>ConfigureFonts</c>, handed to CushtyUI's font library as the app starts.</summary>
internal sealed class CushtyFonts : IFontRegistrar
{
    private readonly List<(string File, string? Alias, Assembly? Assembly)> _registered = [];
    private readonly Dictionary<string, FontId> _fonts = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string filename, string? alias, Assembly assembly) => _registered.Add((filename, alias, assembly));

    public void Register(string filename, string? alias) => _registered.Add((filename, alias, null));

    public string? GetFont(string font) => _registered.Any(item => Names(item.File, item.Alias).Contains(font)) ? font : null;

    private static IEnumerable<string> Names(string file, string? alias)
    {
        yield return file;
        yield return Path.GetFileNameWithoutExtension(file);
        if (alias != null)
        {
            yield return alias;
        }
    }

    public void AddTo(FontLibrary library)
    {
        _fonts.Clear();
        foreach ((string file, string? alias, Assembly? assembly) in _registered)
        {
            string? path = CushtyFiles.Find(file, "Fonts") ?? Extract(file, assembly);
            if (path == null)
            {
                System.Diagnostics.Trace.TraceWarning($"CushtyMaui: the font '{file}' was not found; text in it uses the default font.");
                continue;
            }

            FontId id = library.Add(path);
            foreach (string name in Names(file, alias))
            {
                _fonts[name] = id;
            }
        }
    }

    // CushtyUI loads fonts by path, so an embedded one is written out first.
    private static string? Extract(string file, Assembly? assembly)
    {
        string? resource = assembly?.GetManifestResourceNames()
            .FirstOrDefault(name => name == file || name.EndsWith("." + file, StringComparison.OrdinalIgnoreCase));
        if (resource == null)
        {
            return null;
        }

        string folder = Directory.CreateTempSubdirectory("cushtymaui-fonts-").FullName;
        string path = Path.Combine(folder, Path.GetFileName(file));
        using Stream source = assembly!.GetManifestResourceStream(resource)!;
        using FileStream target = File.Create(path);
        source.CopyTo(target);
        return path;
    }

    /// <summary>The font for a MAUI font: a registered family has the one face; the default family has four.</summary>
    public FontId Resolve(Microsoft.Maui.Font font)
    {
        bool bold = font.Weight >= FontWeight.Semibold;
        bool italic = font.Slant != FontSlant.Default;
        if (!string.IsNullOrEmpty(font.Family))
        {
            if (_fonts.TryGetValue(font.Family, out FontId id))
            {
                return id;
            }

            if (font.Family.Contains("mono", StringComparison.OrdinalIgnoreCase)
                || font.Family is "Menlo" or "Consolas" or "Courier New" or "Courier")
            {
                return (bold, italic) switch
                {
                    (true, true) => FontId.MonospaceBoldItalic,
                    (true, false) => FontId.MonospaceBold,
                    (false, true) => FontId.MonospaceItalic,
                    _ => FontId.Monospace,
                };
            }
        }

        return (bold, italic) switch
        {
            (true, true) => FontId.BoldItalic,
            (true, false) => FontId.Bold,
            (false, true) => FontId.Italic,
            _ => FontId.Regular,
        };
    }
}

internal static class CushtyFiles
{
    /// <summary>A resource beside the app: as given, or in the folders MAUI's project layout uses.</summary>
    public static string? Find(string file, string kind)
    {
        if (Path.IsPathRooted(file))
        {
            return File.Exists(file) ? file : null;
        }

        string root = AppContext.BaseDirectory;
        string[] candidates = [Path.Combine(root, "Resources", kind, file), Path.Combine(root, kind, file), Path.Combine(root, file)];
        return candidates.FirstOrDefault(File.Exists);
    }
}

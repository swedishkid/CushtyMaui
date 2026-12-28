namespace CushtyMaui.Platform;

/// <summary>Turns MAUI image sources into CushtyUI's, keeping file images for the app's life.</summary>
internal sealed class CushtyImages
{
    private readonly Dictionary<string, CushtyImage> _files = [];
    private static readonly HttpClient Http = new();

    public async Task<CushtyImage?> LoadAsync(IImageSource? source, CancellationToken cancel)
    {
        switch (source)
        {
            case IFileImageSource { File: { Length: > 0 } file }:
                return LoadFile(file);
            case IUriImageSource { Uri: { } uri }:
                return uri.IsFile ? LoadFile(uri.LocalPath) : CushtyImage.FromEncoded(await Http.GetByteArrayAsync(uri, cancel));
            case IStreamImageSource stream:
                using (Stream? data = await stream.GetStreamAsync(cancel))
                {
                    if (data == null)
                    {
                        return null;
                    }

                    using MemoryStream copy = new();
                    await data.CopyToAsync(copy, cancel);
                    return CushtyImage.FromEncoded(copy.ToArray());
                }

            default:
                return null;
        }
    }

    public CushtyImage? LoadFile(string file)
    {
        if (_files.TryGetValue(file, out CushtyImage? known))
        {
            return known;
        }

        // MAUI names an SVG by the PNG its build makes of it; there is no such build here, so say what is missing.
        string? path = CushtyFiles.Find(file, "Images");
        if (path == null)
        {
            System.Diagnostics.Trace.TraceWarning($"CushtyMaui: the image '{file}' was not found in Resources/Images (SVG isn't supported).");
            return null;
        }

        return _files[file] = CushtyImage.Load(path);
    }
}

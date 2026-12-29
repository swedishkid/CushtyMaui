using System.Globalization;
using CushtyUI.Text;

namespace CushtyUI.Web;

/// <summary>
/// Browser Canvas2D / OffscreenCanvas implementation of <see cref="ITextShaper"/> and <see cref="IGlyphRasterizer"/>
/// over <see cref="IWebBridge"/>. Caches font metrics and per-character advances in C# so warm frames allocate nothing
/// and avoid redundant JS interop calls.
/// </summary>
public sealed class WebTextEngine : ITextShaper, IGlyphRasterizer
{
    private readonly IWebBridge _bridge;
    private readonly Dictionary<(FontId Font, int SizeTenths), FontMetrics> _metricsCache = new(32);
    private readonly Dictionary<(FontId Font, int SizeTenths, ushort Glyph), float> _advanceCache = new(256);

    // The browser has no glyph numbers to give, so each character met gets the next one. A Unicode value can't be the
    // number: CushtyUI keeps 16 bits for it (see GlyphIds), and most emoji are above that.
    private const ushort Unknown = 1;
    private readonly List<string> _characters = ["", "\uFFFD"];
    private readonly Dictionary<string, ushort> _glyphs = new(256) { ["\uFFFD"] = Unknown };
    private readonly Dictionary<string, ushort>.AlternateLookup<ReadOnlySpan<char>> _glyphOf;

    public WebTextEngine(IWebBridge bridge)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        _bridge = bridge;
        _glyphOf = _glyphs.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    public int Growths { get; private set; }

    public FontMetrics GetMetrics(FontId font, float size)
    {
        int sizeKey = Math.Max(1, (int)MathF.Round(size * 10f));
        (FontId, int) key = (font, sizeKey);
        if (_metricsCache.TryGetValue(key, out FontMetrics cached))
        {
            return cached;
        }

        FontMetrics measured = _bridge.MeasureFont(font, size);
        _metricsCache[key] = measured;
        return measured;
    }

    public int Shape(ReadOnlySpan<char> text, FontId font, float size, ref ShapedGlyph[] glyphs)
    {
        if (text.IsEmpty)
        {
            return 0;
        }

        int sizeKey = Math.Max(1, (int)MathF.Round(size * 10f));
        int count = 0;
        float penX = 0f;

        for (int index = 0; index < text.Length;)
        {
            int cluster = index;
            int length = CharacterLength(text[index..]);
            ushort glyph = GetGlyph(text.Slice(index, length));
            index += length;

            float advance = GetAdvance(font, size, sizeKey, glyph);
            if (glyphs.Length <= count)
            {
                Array.Resize(ref glyphs, Math.Max(count + 16, glyphs.Length * 2));
                Growths++;
            }

            glyphs[count++] = new ShapedGlyph
            {
                Glyph = glyph,
                X = penX,
                Y = 0f,
                Advance = advance,
                Cluster = cluster,
            };
            penX += advance;
        }

        return count;
    }

    public bool TryRasterize(FontId font, uint glyph, float pixelSize, float subpixelX, out GlyphImage image)
    {
        if (glyph >= _characters.Count
            || _bridge.RasterizeCharacter(font, _characters[(int)glyph], pixelSize, subpixelX, out WebGlyphMetrics metrics)
                is not { } pixels
            || metrics.Width <= 0
            || metrics.Height <= 0)
        {
            image = default;
            return false;
        }

        int pitch = metrics.Width * (metrics.Color ? 4 : 1);
        image = new GlyphImage(
            pixels,
            metrics.Width,
            metrics.Height,
            pitch,
            metrics.Left,
            metrics.Top,
            metrics.Color);
        return true;
    }

    // How much of the text is its first character as a person sees it: a joined emoji is one, and so is a letter with
    // its accents. Plain Latin letters, which nothing joins, are told apart without looking further.
    private static int CharacterLength(ReadOnlySpan<char> text) =>
        text.Length == 1 || (text[0] < 0x300 && text[1] < 0x300) ? 1 : StringInfo.GetNextTextElementLength(text);

    private ushort GetGlyph(ReadOnlySpan<char> character)
    {
        if (_glyphOf.TryGetValue(character, out ushort glyph))
        {
            return glyph;
        }

        if (_characters.Count > ushort.MaxValue)
        {
            return Unknown;
        }

        string added = character.ToString();
        glyph = (ushort)_characters.Count;
        _characters.Add(added);
        _glyphs[added] = glyph;
        return glyph;
    }

    private float GetAdvance(FontId font, float size, int sizeKey, ushort glyph)
    {
        (FontId, int, ushort) key = (font, sizeKey, glyph);
        if (_advanceCache.TryGetValue(key, out float cached))
        {
            return cached;
        }

        float advance = _bridge.MeasureCharacter(font, size, _characters[glyph]);
        _advanceCache[key] = advance;
        return advance;
    }
}

using CushtyUI;
using CushtyUI.Text;
using CushtyUI.Web;

namespace CushtyMaui.Tests;

public class WebTextTests
{
    [Theory]
    [InlineData("a🎉b", "a", "🎉", "b")]
    [InlineData("❤️👩‍💻🇩🇰👍🏽", "❤️", "👩‍💻", "🇩🇰", "👍🏽")]
    [InlineData("e\u0301𠀀中", "e\u0301", "𠀀", "中")]
    public void EachCharacterIsDrawnWhole(string text, params string[] characters)
    {
        Browser browser = new();
        WebTextEngine engine = new(browser);
        ShapedGlyph[] glyphs = [];
        int count = engine.Shape(text, new FontId(0), 16, ref glyphs);

        foreach (ShapedGlyph glyph in glyphs.AsSpan(0, count))
        {
            // CushtyUI takes the bits above these for a font.
            Assert.InRange(glyph.Glyph, 1u, 0xFFFFu);
            Assert.True(engine.TryRasterize(new FontId(0), glyph.Glyph, 16, 0, out _));
        }

        Assert.Equal(characters, browser.Drawn);
        Assert.Equal(characters.Select(character => text.IndexOf(character, StringComparison.Ordinal)),
            glyphs.Take(count).Select(glyph => glyph.Cluster));
    }

    [Fact]
    public void AnEmojiKeepsItsColours()
    {
        WebTextEngine engine = new(new Browser());
        ShapedGlyph[] glyphs = [];
        engine.Shape("a🎉", new FontId(0), 16, ref glyphs);

        Assert.True(engine.TryRasterize(new FontId(0), glyphs[0].Glyph, 16, 0, out GlyphImage letter));
        Assert.Equal((false, 2, 4), (letter.Color, letter.Pitch, letter.Pixels.Length));
        Assert.True(engine.TryRasterize(new FontId(0), glyphs[1].Glyph, 16, 0, out GlyphImage emoji));
        Assert.Equal((true, 8, 16), (emoji.Color, emoji.Pitch, emoji.Pixels.Length));
    }

    // Draws every character as 2 by 2 pixels, in colour if it is an emoji.
    private sealed class Browser : IWebBridge
    {
        public List<string> Drawn { get; } = [];

        public FontMetrics MeasureFont(FontId font, float size) => default;
        public float MeasureCharacter(FontId font, float size, string character) => 10;

        public byte[]? RasterizeCharacter(FontId font, string character, float pixelSize, float subpixelX, out WebGlyphMetrics metrics)
        {
            Drawn.Add(character);
            bool color = character == "🎉";
            metrics = new(2, 2, 0, 2, color);
            return new byte[color ? 16 : 4];
        }

        public double NowSeconds() => 0;
        public void RequestAnimationFrame() { }
        public bool InitWebGpu(int pixelWidth, int pixelHeight, out string adapterName, out string surfaceFormat) => throw new NotSupportedException();
        public void ResizeSurface(int pixelWidth, int pixelHeight) { }
        public void UploadGrayAtlas(int atlasSize, int x, int y, int width, int height, ReadOnlySpan<byte> pixels) { }
        public void UploadColorAtlas(int atlasSize, int x, int y, int width, int height, ReadOnlySpan<byte> pixels) { }
        public void UploadImageAtlas(int atlasSize, int x, int y, int width, int height, ReadOnlySpan<byte> pixels) { }
        public void DrawFrame(int pixelWidth, int pixelHeight, float scale, ColorF clear, int quadCount, ReadOnlySpan<byte> quads,
            int transformCount, ReadOnlySpan<byte> transforms, int glassCount, ReadOnlySpan<byte> glasses, int liquidCount,
            ReadOnlySpan<byte> liquids, int firstGlassQuad) { }
        public void SetCursor(PointerCursor cursor) { }
        public void SetTitle(string title) { }
        public string PreferredLanguages() => "";
        public void SetLanguage(string tag, bool rightToLeft) { }
        public void SetClipboardText(string text) { }
    }
}

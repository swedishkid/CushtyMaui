using CushtyUI.Text;

namespace CushtyMaui.Platform;

/// <summary>Measures text with the shaper and line breaker CushtyUI draws it with.</summary>
internal sealed class TextMeasurer(CushtyWindow window)
{
    private readonly TextLayout _layout = new();

    public Size Measure(string? text, Microsoft.Maui.Font font, double fontSize, double width = double.PositiveInfinity,
        bool wrap = false, double lineHeight = -1, double spacing = 0, ReadOnlySpan<TextRun> runs = default)
    {
        if (window.Context.Shaper is not { } shaper)
        {
            return Size.Zero;
        }

        TextStyle style = new()
        {
            Font = window.Fonts.Resolve(font),
            Size = (float)fontSize * window.TextSizeScale,
            Wrap = wrap && !double.IsInfinity(width),
            LetterSpacing = (float)spacing,
        };
        if (lineHeight > 0)
        {
            style.LineHeight = (float)lineHeight;
        }

        // An empty text is still a line high, as on the other platforms.
        string measured = string.IsNullOrEmpty(text) ? " " : text;
        float room = style.Wrap ? (float)Math.Max(1, width) : float.PositiveInfinity;
        if (runs.IsEmpty)
        {
            _layout.Layout(shaper, measured, style, room);
        }
        else
        {
            _layout.Layout(shaper, measured, style, room, runs);
        }

        double wide = string.IsNullOrEmpty(text) ? 0 : Math.Ceiling(_layout.Width);
        return new Size(wide, Math.Ceiling(_layout.Height));
    }
}

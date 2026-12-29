using CushtyMaui.Platform;
using CushtyUI;
using CushtyUI.Text;

namespace CushtyMaui.Handlers;

/// <summary>A label, with formatted text drawn as one paragraph.</summary>
public class CushtyLabelHandler : CushtyViewHandler<ILabel>
{
    private Label? Control => VirtualView as Label;

    private bool Wraps => Control?.LineBreakMode is null or LineBreakMode.WordWrap or LineBreakMode.CharacterWrap;

    private IList<Span>? Spans => Control?.FormattedText is { Spans.Count: > 0 } formatted ? formatted.Spans : null;

    private string Words => VirtualView.Text ?? "";

    private static string WordsOf(Span span) => span.TextTransform switch
    {
        TextTransform.Uppercase => (span.Text ?? "").ToUpperInvariant(),
        TextTransform.Lowercase => (span.Text ?? "").ToLowerInvariant(),
        _ => span.Text ?? "",
    };

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        Thickness padding = VirtualView.Padding;
        double room = Math.Max(1, width - padding.HorizontalThickness);
        double size = SizeOf(VirtualView.Font);
        Size text;
        if (Spans is { } spans)
        {
            List<TextRun> runs = [];
            int end = 0;
            foreach (Span span in spans)
            {
                string words = WordsOf(span);
                if (words.Length > 0)
                {
                    end += words.Length;
                    runs.Add(new TextRun(end, Window.Fonts.Resolve(FontOf(span)),
                        (float)SpanSize(span) * Window.TextSizeScale));
                }
            }

            text = Window.Text.Measure(string.Concat(spans.Select(WordsOf)), VirtualView.Font, size, room, Wraps,
                VirtualView.LineHeight, VirtualView.CharacterSpacing, [.. runs]);
        }
        else
        {
            text = MeasureText(Words, VirtualView, room, Wraps, VirtualView.LineHeight);
            if (Control is { MaxLines: > 0 } limited)
            {
                double line = MeasureText("X", VirtualView, lineHeight: VirtualView.LineHeight).Height;
                text.Height = Math.Min(text.Height, Math.Ceiling(line * limited.MaxLines));
            }
        }

        return new Size(Math.Min(text.Width, room) + padding.HorizontalThickness, text.Height + padding.VerticalThickness);
    }

    // A span's own family and style, the label's family where it has none.
    private Microsoft.Maui.Font FontOf(Span span) => Microsoft.Maui.Font.OfSize(
        span.FontFamily ?? VirtualView.Font.Family, SpanSize(span),
        span.FontAttributes.HasFlag(FontAttributes.Bold) ? FontWeight.Bold : FontWeight.Regular,
        span.FontAttributes.HasFlag(FontAttributes.Italic) ? FontSlant.Italic : FontSlant.Default);

    private double SpanSize(Span span) => span.FontSize > 0 && span.IsSet(Span.FontSizeProperty)
        ? span.FontSize
        : SizeOf(VirtualView.Font);

    /// <inheritdoc/>
    protected override void StyleBox(CushtyContainer box, Size size)
    {
        Thickness padding = VirtualView.Padding;
        box.Pad(new Edges((float)padding.Left, (float)padding.Top, (float)padding.Right, (float)padding.Bottom))
            .Justify(VirtualView.VerticalTextAlignment.ToJustify())
            .Clip(Control is { MaxLines: > 0 });
    }

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        if (Spans is { } spans)
        {
            using CushtyContainer paragraph = ui.Paragraph().FillWidth().Wrap(Wraps)
                .TextAlign(VirtualView.HorizontalTextAlignment.ToCushty()).Snap();
            if (VirtualView.LineHeight > 0)
            {
                paragraph.LineHeight((float)VirtualView.LineHeight);
            }

            int index = 0;
            foreach (Span span in spans)
            {
                CushtyElement run = ui.Span(WordsOf(span), id: index++)
                    .FontSize((float)SpanSize(span))
                    .Font(Window.Fonts.Resolve(FontOf(span)))
                    .TextColor((span.TextColor ?? VirtualView.TextColor).ToCushtyOrNull())
                    .Decoration(DecorationOf(span.TextDecorations));
                if (span.BackgroundColor is { } back)
                {
                    run.Fill(back.ToCushty());
                }

                if (span.GestureRecognizers.OfType<TapGestureRecognizer>().Any())
                {
                    run.OnClick(Cmd.Of(this, static (handler, tapped) => handler.SpanTapped(tapped), span));
                }
            }

            return;
        }

        CushtyElement text = StyleText(ui.Text(Words), VirtualView).FillWidth()
            .TextAlign(VirtualView.HorizontalTextAlignment.ToCushty())
            .Decoration(DecorationOf(VirtualView.TextDecorations)).Snap();
        if (VirtualView.LineHeight > 0)
        {
            text.LineHeight((float)VirtualView.LineHeight);
        }

        switch (Control?.LineBreakMode)
        {
            case LineBreakMode.TailTruncation:
                text.Ellipsis(EllipsisAt.End);
                break;
            case LineBreakMode.HeadTruncation:
                text.Ellipsis(EllipsisAt.Start);
                break;
            case LineBreakMode.MiddleTruncation:
                text.Ellipsis(EllipsisAt.Middle);
                break;
            case LineBreakMode.NoWrap:
                break;
            default:
                text.Wrap().KeepSize();
                break;
        }

        if (VirtualView is BindableObject bindable
            && SemanticProperties.GetHeadingLevel(bindable) is var level and not SemanticHeadingLevel.None)
        {
            text.Role(Role.Heading).HeadingLevel((byte)level);
        }
    }

    private void SpanTapped(Span span)
    {
        foreach (TapGestureRecognizer tap in span.GestureRecognizers.OfType<TapGestureRecognizer>().ToArray())
        {
            tap.SendTapped(Control!, null);
        }
    }

    private static TextDecoration DecorationOf(TextDecorations decorations) =>
        (decorations.HasFlag(TextDecorations.Underline) ? TextDecoration.Underline : TextDecoration.None)
        | (decorations.HasFlag(TextDecorations.Strikethrough) ? TextDecoration.Strikethrough : TextDecoration.None);
}

/// <summary>What the text inputs share: one CushtyUI editor kept in step with the view's text.</summary>
public abstract class CushtyTextInputHandler<TView> : CushtyViewHandler<TView>
    where TView : class, ITextInput, IView
{
    /// <summary>The text as CushtyUI edits it.</summary>
    protected TextEditor Editor { get; } = new();

    /// <summary>Room round the text, across and down.</summary>
    protected static Size Inset => new(10, 7);

    /// <inheritdoc/>
    protected override bool DrawsBackground => true;

    /// <summary>Whether the text runs over several lines.</summary>
    protected virtual bool Multiline => false;

    /// <inheritdoc/>
    protected override Size MeasureContent(double width, double height)
    {
        string? text = string.IsNullOrEmpty(VirtualView.Text) ? VirtualView.Placeholder : VirtualView.Text;
        Size size = MeasureText(text, VirtualView, Math.Max(1, width - (2 * Inset.Width)), Multiline);
        return new Size(Math.Min(width, Math.Max(size.Width + (2 * Inset.Width) + 2, 80)), size.Height + (2 * Inset.Height));
    }

    private string? _taken;

    /// <summary>
    /// Takes the view's text if it changed. If the editor's did, a screen reader set it: CushtyUI doesn't report that as
    /// it does typing, so the view is told of it here.
    /// </summary>
    protected void Sync()
    {
        Editor.Multiline = Multiline;
        Editor.MaxLength = VirtualView.MaxLength >= 0 ? VirtualView.MaxLength : int.MaxValue;
        string text = VirtualView.Text ?? "";
        if (text == _taken)
        {
            if (!Editor.Text.SequenceEqual(text))
            {
                Window.Post(Cmd.Of(this, static handler => handler.Edited()));
            }

            return;
        }

        _taken = text;
        if (!Editor.Text.SequenceEqual(text))
        {
            Editor.Value = text;
        }
    }

    /// <summary>Styles the field and hears what is typed in it.</summary>
    protected CushtyElement Finish(CushtyElement field, Size size)
    {
        StyleText(field, VirtualView).Size((float)size.Width, (float)size.Height)
            .Fill(Background.ToCushtyColor())
            .ReadOnly(VirtualView.IsReadOnly)
            .Spellcheck(VirtualView.IsSpellCheckEnabled)
            .OnChange(Cmd.Of(this, static handler => handler.Edited()))
            .OnFocusChange(FocusChanged);
        return field;
    }

    /// <summary>What the field is called when nothing else names it.</summary>
    protected string NameOf() => VirtualView.Semantics?.Description ?? VirtualView.Placeholder ?? VirtualView.AutomationId ?? "";

    private void Edited()
    {
        _taken = null; // the view may turn the edit down, and is right again from here
        VirtualView.Text = Editor.Value;
        VirtualView.CursorPosition = Editor.Caret;
    }
}

/// <summary>A one-line entry, or a password's.</summary>
public class CushtyEntryHandler : CushtyTextInputHandler<IEntry>
{
    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Sync();
        CushtyElement field = VirtualView.IsPassword
            ? ui.PasswordField(Editor, VirtualView.Placeholder, id: PlatformView.ControlId, label: NameOf())
            : ui.TextField(Editor, VirtualView.Placeholder, id: PlatformView.ControlId, label: NameOf());
        Finish(field, size).TextAlign(VirtualView.HorizontalTextAlignment.ToCushty())
            .OnKey(Keys.Enter, Cmd.Of(this, static handler => handler.VirtualView.Completed()));
    }
}

/// <summary>A many-line editor.</summary>
public class CushtyEditorHandler : CushtyTextInputHandler<IEditor>
{
    /// <inheritdoc/>
    protected override bool Multiline => true;

    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Sync();
        Finish(ui.TextField(Editor, VirtualView.Placeholder, id: PlatformView.ControlId, label: NameOf()), size).Wrap()
            .Scroll(ScrollMode.Vertical);
    }
}

/// <summary>A search bar: Enter searches.</summary>
public class CushtySearchBarHandler : CushtyTextInputHandler<ISearchBar>
{
    /// <inheritdoc/>
    protected override void RenderContent(CushtyUi ui, Size size)
    {
        Sync();
        Finish(ui.SearchField(Editor, VirtualView.Placeholder, id: PlatformView.ControlId, label: NameOf()), size)
            .OnKey(Keys.Enter, Cmd.Of(this, static handler => handler.VirtualView.SearchButtonPressed()));
    }
}

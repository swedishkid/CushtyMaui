namespace CushtyMaui.Handlers;

/// <summary>
/// The platform view behind each MAUI view: where MAUI's layout put it, and the identity CushtyUI knows it by.
/// Nothing is drawn from here; the handler describes the view each time the window renders.
/// </summary>
public sealed class CushtyView
#if BROWSER
    // CushtyUI doesn't draw in a browser, so there it is an element that says so, and the page round it still shows.
    : Microsoft.Maui.Platform.Web.WebElement
#endif
{
#if BROWSER
    internal CushtyView() : base("div", "maui-view")
    {
        SetStyle("box-sizing", "border-box");
        SetStyle("padding", "8px");
        SetStyle("border", "1px solid #c77700");
        SetStyle("border-radius", "6px");
        SetStyle("font-size", "13px");
    }
#endif

    private static int s_nextId;

    /// <summary>The CushtyUI element id of the box round the view.</summary>
    public int Id { get; } = Interlocked.Add(ref s_nextId, 4);

    /// <summary>The id of the control inside, which takes the keyboard focus.</summary>
    public int ControlId => Id + 1;

    /// <summary>Where the view is in its parent, as MAUI arranged it.</summary>
    public Rect Frame { get; internal set; }
}

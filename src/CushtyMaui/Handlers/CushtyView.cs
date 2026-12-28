namespace CushtyMaui.Handlers;

/// <summary>
/// The platform view behind each MAUI view: where MAUI's layout put it, and the identity CushtyUI knows it by.
/// Nothing is drawn from here; the handler describes the view each time the window renders.
/// </summary>
public sealed class CushtyView
{
    private static int s_nextId;

    /// <summary>The CushtyUI element id of the box round the view.</summary>
    public int Id { get; } = Interlocked.Add(ref s_nextId, 4);

    /// <summary>The id of the control inside, which takes the keyboard focus.</summary>
    public int ControlId => Id + 1;

    /// <summary>Where the view is in its parent, as MAUI arranged it.</summary>
    public Rect Frame { get; internal set; }
}

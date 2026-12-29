#if IOS || BROWSER || TOUCH_TESTS
using CushtyUI;
using CushtyUI.Platform;
using ScrollMode = CushtyUI.ScrollMode;

namespace CushtyApps;

/// <summary>
/// Lets a finger drag what a mouse can: a slider, a divider, a view with a pan or swipe gesture. CushtyUI makes
/// scrolling of every finger that moves. Here one that sets off sideways over such an element, or up or down with
/// nothing around it to scroll that way, becomes a pointer that holds it. Any other finger is left to CushtyUI.
/// </summary>
internal sealed class TouchDrag(AppBase app, UiContext ui)
{
    private readonly List<ElementAction> _actions = [];
    private int _hit = -1; // what the finger went down on; -1 once it's settled what the touch is
    private bool _dragging;
    private float _startX, _startY;

    /// <summary>Hands <paramref name="deliver"/> what the app is to be told of <paramref name="touch"/>.</summary>
    public void Take(in PlatformEvent touch, Action<PlatformEvent> deliver)
    {
        (float x, float y) = (touch.X, touch.Y);
        if (_dragging)
        {
            switch (touch.Kind)
            {
                case PlatformEventKind.TouchMove:
                    deliver(Pointer(PlatformEventKind.PointerMove, x, y));
                    return;
                case PlatformEventKind.TouchCancel:
                    _dragging = false;
                    deliver(new PlatformEvent { Kind = PlatformEventKind.KeyDown, Key = Keys.Escape }); // gives a drag up
                    deliver(Pointer(PlatformEventKind.PointerUp, x, y));
                    return;
                default:
                    _dragging = false;
                    deliver(Pointer(PlatformEventKind.PointerMove, x, y));
                    deliver(Pointer(PlatformEventKind.PointerUp, x, y));
                    return;
            }
        }

        if (touch.Kind == PlatformEventKind.TouchDown)
        {
            (_startX, _startY) = (x, y);
            _hit = ui.HitTest(x, y);
        }
        else if (touch.Kind == PlatformEventKind.TouchMove && _hit >= 0)
        {
            float awayX = Math.Abs(x - _startX), awayY = Math.Abs(y - _startY);
            if ((awayX * awayX) + (awayY * awayY) >= TouchGestures.Slop * TouchGestures.Slop)
            {
                _dragging = Drags(_hit, sideways: awayX >= awayY);
                _hit = -1;
                if (_dragging)
                {
                    deliver(new PlatformEvent { Kind = PlatformEventKind.TouchCancel, X = x, Y = y });
                    deliver(Pointer(PlatformEventKind.PointerMove, _startX, _startY));
                    deliver(Pointer(PlatformEventKind.PointerDown, _startX, _startY));
                    deliver(Pointer(PlatformEventKind.PointerMove, x, y));
                    return;
                }
            }
        }

        deliver(touch);
    }

    private static PlatformEvent Pointer(PlatformEventKind kind, float x, float y) => new()
    {
        Kind = kind,
        X = x,
        Y = y,
        Button = kind == PlatformEventKind.PointerMove ? default : PointerButton.Left,
        Clicks = kind == PlatformEventKind.PointerMove ? default : (byte)1,
    };

    // Whether a press there would hold an element that is dragged, as ElementTree.HandlerAbove finds it, and no scroller
    // has a better claim: one inside that element does, and one around it to a finger going up or down.
    private bool Drags(int hit, bool sideways)
    {
        if ((app as IInspected)?.Elements is not { } elements)
        {
            return false;
        }

        bool found = false;
        int id = elements.ElementOfVisual(hit);
        while (elements.TryInspect(id, out ElementInfo info))
        {
            if ((info.Flags & ElementFlags.Disabled) != 0)
            {
                return found;
            }

            if ((!found || !sideways) && Scrolls(elements, in info, sideways))
            {
                return false;
            }

            if (!found)
            {
                found = HasDrag(elements, id);
                if (!found && ((info.Flags & (ElementFlags.Clickable | ElementFlags.Draggable)) != 0
                    || (elements.TryInspect(info.Parent, out ElementInfo around) && around.Role == Role.List)))
                {
                    return false; // a button or a list's row in what is dragged: the press is its own
                }
            }

            if ((info.Flags & ElementFlags.Popup) != 0)
            {
                break;
            }

            id = info.Parent;
        }

        return found;
    }

    private bool HasDrag(IElementInspector elements, int id)
    {
        _actions.Clear();
        elements.InspectActions(id, _actions);
        foreach (ElementAction action in _actions)
        {
            if (action.From == id && action.Input == "drag")
            {
                return true;
            }
        }

        return false;
    }

    // Whether it scrolls that way and holds more than it shows.
    private static bool Scrolls(IElementInspector elements, in ElementInfo info, bool sideways)
    {
        if ((info.Layout.Scroll & (sideways ? ScrollMode.Horizontal : ScrollMode.Vertical)) == 0)
        {
            return false;
        }

        if ((info.Flags & ElementFlags.Virtual) != 0)
        {
            return true;
        }

        for (int child = elements.InspectFirstChild(info.Id); child >= 0; child = elements.InspectNextSibling(child))
        {
            if (elements.TryInspect(child, out ElementInfo inside) && (sideways
                ? inside.Bounds.X < info.Bounds.X - 1 || inside.Bounds.Right > info.Bounds.Right + 1
                : inside.Bounds.Y < info.Bounds.Y - 1 || inside.Bounds.Bottom > info.Bounds.Bottom + 1))
            {
                return true;
            }
        }

        return false;
    }
}
#endif

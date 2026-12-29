using Microsoft.Maui.Platform.Web;

namespace CushtyMaui;

/// <summary>Stands in an HTML page for a control that only CushtyUI can draw, and says so.</summary>
internal sealed class NoteHandler() : ViewHandler<IView, WebElement>(new PropertyMapper<IView, IViewHandler>())
{
    protected override WebElement CreatePlatformView()
    {
        WebElement note = new("div", "maui-view");
        note.SetStyle("box-sizing", "border-box");
        note.SetStyle("padding", "8px");
        note.SetStyle("border", "1px solid #c77700");
        note.SetStyle("border-radius", "6px");
        note.SetStyle("font-size", "13px");
        return note;
    }

    public override void SetVirtualView(IView view)
    {
        base.SetVirtualView(view);
        PlatformView.SetText($"{view.GetType().Name} is drawn by CushtyUI, which an HTML page doesn't have");
    }

    public override void Invoke(string command, object? args) =>
        (args as RetrievePlatformValueRequest<bool>)?.TrySetResult(false);

    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
        IView view = VirtualView;
        Size content = PlatformView.Measure(
            double.IsNaN(view.Width) ? widthConstraint : view.Width, double.IsNaN(view.Height) ? heightConstraint : view.Height);
        return new Size(double.IsNaN(view.Width) ? content.Width : view.Width, double.IsNaN(view.Height) ? content.Height : view.Height);
    }

    public override void PlatformArrange(Rect rect) => PlatformView.SetFrame(rect);
}

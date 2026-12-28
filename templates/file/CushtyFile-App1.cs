#:package CushtyApps@CUSHTY_VERSION
using CushtyApps;

return CushtyApp.Run<AppClass>("CushtyFile-App1");

public sealed partial class AppClass : App
{
    private readonly TextEditor _name = new();
    private int _count;

    protected override void Render()
    {
        using (Content("Home").Pad(24).Gap(16))
        {
            Text("One file, drawn by CushtyUI").Title().Bold().Wrap();
            TextField(_name, "Your name");
            if (_name.Value.Length > 0)
            {
                Text($"Hello, {_name.Value}!");
            }
            else
            {
                Text("Nobody yet").Muted();
            }

            using (Row().Gap(12).ItemsCenter())
            {
                Button("Less", AddCommand(-1));
                Text($"{_count}").FontSize(32).Bold();
                Button("More", AddCommand(1), ButtonKind.Primary);
            }
        }
    }

    [Command]
    private void Add(int by) => _count += by;
}

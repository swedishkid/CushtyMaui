// dotnet run --no-cache counter.cs                  a window on the desktop
// dotnet run --no-cache counter.cs -p:Ios=true      the iOS simulator
// dotnet run --no-cache counter.cs -p:Web=true      a page in a browser
return CushtyApp.Run<Counter>("Counter");

public sealed partial class Counter : App
{
    private readonly TextEditor _name = new();
    private int _count;
    private bool _big;

    protected override void Render()
    {
        using (Content("Counter").Pad(24).Gap(16))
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
                Text($"{_count}").FontSize(_big ? 64 : 32).Bold();
                Button("More", AddCommand(1), ButtonKind.Primary);
            }

            Switch(_big, ToggleCommand, label: "Big");
            using (Column().Grow().Gap(8).ScrollY())
            {
                for (int i = 1; i <= 40; i++)
                {
                    using (Row(id: i).Pad(12).Fill(Colors.Surface).Radius(10))
                    {
                        Text($"Row {i}");
                    }
                }
            }
        }
    }

    [Command]
    private void Add(int by) => _count += by;

    [Command]
    private void Toggle() => _big = !_big;
}

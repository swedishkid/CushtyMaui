# CushtyFile-App1

An app on [CushtyUI](https://github.com/Geevo/CushtyUI): drawn on the GPU, all of it in `CushtyFile-App1.cs`, run in a
window on the desktop, on iOS or in a browser by [CushtyApps](https://github.com/swedishkid/CushtyMaui). README.md has the commands
to run and publish it.

CushtyUI's own references are in `docs`. Search them rather than reading them whole:

- `docs/cushtyui.md`: every layout call, control, colour and headless command (`grep -n "Table" docs/cushtyui.md`).
- `docs/calls.txt`: a line for each call, with what it takes (`grep "^Button(" docs/calls.txt`, `grep "^Scroll"
  docs/calls.txt` for a setting chained after an element).

Where they differ from this file, go by this file: they describe a CushtyUI project, and this app has no project file.
Its entry point is `CushtyApp.Run<AppClass>("title")`, in place of `DesktopHost.Run`. Packages and build settings go at
the top of the `.cs` file (`#:package Name@1.0.0`, `#:property Name=value`), or in `Directory.Build.targets`.

## The loop

1. `dotnet run CushtyFile-App1.cs -- --headless -c 'check'` builds the app, runs commands in a window you can't see and
   prints their answer. Do it after every edit. The references write `--ask` for this; an app of one file doesn't have
   it. A `CUSHTYnnn` error says what to write instead: do that. After an iOS or web build, add `--no-cache` before the file.
2. Commands go together with `;`: `-c 'click "More" button; typeinto "Your name" "Ada"; expect "Hello, Ada!" present'`.
   `check` prints one line a problem with `file:line` and the fix. `find "More"` says where an element is and which line
   made it. `help` is one screen, `help expect click` says all those two take.
3. Before you finish: `-c 'sweep'` checks every size, light and dark, and `-c 'theme light; shot shot.png'` takes a
   picture: look at it. For a phone, start with its size: `-c 'size 390 844; check; shot phone.png'`.

## A page

```csharp
public sealed partial class AppClass : App          // partial: [Command] methods become AddCommand, RemoveCommand(id)
{
    private readonly TextEditor _name = new();       // a control's state lives in a field
    private readonly List<Item> _items = [];

    protected override void Render()                 // describes the window from state; runs again after a command
    {
        using (Content("Shopping").Pad(24).Gap(12))  // what the window shows, and its title
        {
            Text($"{_items.Count} in the list").Muted();   // values in $"" cost nothing a frame
            foreach (Item item in _items)
            {
                using (Row(id: item.Id).Gap(8).ItemsCenter())   // a loop's rows take an id
                {
                    Checkbox(item.Name, item.Done, ToggleCommand(item.Id)).Grow();
                    Button("Remove", RemoveCommand(item.Id), ButtonKind.Link, label: $"Remove {item.Name}");
                }
            }
        }
    }

    [Command] private void Toggle(int id) { ... }    // change state; the window renders after
}
```

- A container (`Row Column Card Field Content`) holds its children in a `using`; a leaf (`Text Button Box`) doesn't.
- What an element is goes in the call (content, `id:`, `role:`, `label:`); layout, then look, then input chain after:
  `.Gap(8).Pad(12).Grow().Fill(Colors.Surface).Radius(8).OnKey(Keys.Enter, AddCommand)`.
- Colours from `Colors` (`Surface Border Text MutedText Accent Error Success`), sizes from `.Small() .Heading()
  .Title()`. No literal colours, no `IsDark ? a : b`.
- `.Grow()` takes spare room, `.Share()` gives equal columns, `.FillWidth()` widens a button in a column.
- Name what a screen reader meets: an icon button `label: "Close"`, a name with a value `label: $"Remove {name}"`.
- Work that waits: `[Command] async void Load()`, or the first load in `protected override async void
  Started(UiContext ui)`; never in the constructor, never `.Result` or `.Wait()`.
- A form field with an error: `using (Field("Email", _emailError)) { TextField(_email); }`. A tick with its label,
  `Checkbox(name, done, ToggleCommand(id))`; a count in a pill, `Badge(text, NoticeKind.Success)`.
- A question: `Confirm("Remove Milk?", "It can't be undone.", "Remove", RemoveCommand, CancelCommand)`, whose other
  button says Cancel; `docs/cushtyui.md` has a dialog with buttons of your own (`grep -n "DialogTitle"`).
- A word that changes with a count: `Format($"{days} {(days == 1 ? "day" : "days")}")` where one text goes.
- From a command: `Focus("id")`, `SetClipboard(text)`, `Now` for the time.
- Saving data: System.Text.Json with a source-generated context, as a published app needs
  (`[JsonSerializable(typeof(MyData))] partial class MyJson : JsonSerializerContext;`, then
  `JsonSerializer.Serialize(data, MyJson.Default.MyData)`), in
  `Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CushtyFile-App1")`. Let an
  environment variable move that folder, so headless runs keep their data out of the real one.

## The web

- `dotnet run --no-cache CushtyFile-App1.cs -p:Web=true` prints the site's address and keeps running. The same `Render()`
  is drawn there the same way, so step 1's checks hold for it. Open the page once at the end, and read its console.
- Files are kept in memory, and are gone when the page is reloaded. Requests go through the browser, so another site
  has to allow them (CORS).
- One thread: never `.Result` or `.Wait()`, and no long work in a command without an `await`.
- File dialogs, web views and several windows are for the desktop. Text is in the browser's own fonts.

## iOS

- The same `Render()` runs on a phone: let rows wrap or stack, and put long content in a `.Grow().ScrollY()` column.
- One finger at a time: no hover, right click or keyboard shortcuts to rely on. No autocorrect, composed input (such as
  Japanese) or VoiceOver.
- File dialogs, menus and several windows are for the desktop.
- Don't put the app under `/tmp`: there .NET makes an iOS app with nothing in it.

The loop and the page above are adapted from CushtyUI's template, and `docs` is copied from its package
(MIT, `docs/CUSHTYUI-LICENSE.txt`).

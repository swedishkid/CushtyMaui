using CushtyUI;
using CushtyUI.Text;
using Microsoft.Maui.Controls.Internals;
using Microsoft.Maui.Controls.Platform;

namespace CushtyMaui;

/// <summary>
/// The window's alerts, action sheets and prompts (<c>DisplayAlertAsync</c> and the rest), shown one at a time as
/// CushtyUI dialogs.
/// </summary>
internal sealed class DialogQueue(CushtyWindow window) : IAlertManagerSubscription
{
    private readonly List<object> _waiting = [];
    private TextEditor? _prompt;

    public void OnAlertRequested(Page sender, AlertArguments arguments) => Add(arguments, arguments.Result.Task);

    public void OnActionSheetRequested(Page sender, ActionSheetArguments arguments) => Add(arguments, arguments.Result.Task);

    public void OnPromptRequested(Page sender, PromptArguments arguments) => Add(arguments, arguments.Result.Task);

    public void OnPageBusy(Page sender, bool enabled) => window.Invalidate();

    private void Add(object dialog, Task answer)
    {
        // Says the command that asked is waiting for a person, not stuck: a script or test goes on to answer it.
        _ = window.WaitingOnUser(answer);
        _waiting.Add(dialog);
        window.Invalidate();
    }

    public void Render(CushtyUi ui)
    {
        switch (_waiting.FirstOrDefault())
        {
            case AlertArguments { Accept: null or "" } alert:
                Show(ui, alert.Title, alert.Message, null, alert.Cancel ?? "OK", Answer(alert, false), default);
                break;
            case AlertArguments alert:
                Show(ui, alert.Title, alert.Message, alert.Cancel, alert.Accept, Answer(alert, true), Answer(alert, false));
                break;
            case PromptArguments prompt:
                _prompt ??= new TextEditor(prompt.InitialValue ?? "")
                {
                    MaxLength = prompt.MaxLength > 0 ? prompt.MaxLength : int.MaxValue,
                };
                Show(ui, prompt.Title, prompt.Message, prompt.Cancel, prompt.Accept,
                    Cmd.Of(this, static queue => queue.EndPrompt(true)), Cmd.Of(this, static queue => queue.EndPrompt(false)),
                    prompt.Placeholder);
                break;
            case ActionSheetArguments sheet:
                RenderSheet(ui, sheet);
                break;
        }
    }

    private void Show(CushtyUi ui, string? title, string? message, string? cancel, string accept, Cmd yes, Cmd no,
        string? placeholder = null)
    {
        using CushtyContainer dialog = ui.Dialog(id: "cushtymaui-dialog", label: title ?? message ?? "")
            .Width(380).Pad(20).Gap(12).OnDismiss(no.IsSet ? no : yes);
        if (!string.IsNullOrEmpty(title))
        {
            ui.Text(title, role: Role.Heading).Heading().Bold().Wrap();
        }

        if (!string.IsNullOrEmpty(message))
        {
            ui.Text(message).Wrap();
        }

        if (_prompt != null)
        {
            ui.TextField(_prompt, placeholder, id: "cushtymaui-prompt", label: message ?? title ?? "").FillWidth()
                .OnKey(Keys.Enter, yes);
        }

        using (ui.Row().Gap(8).JustifyEnd().PadTop(4))
        {
            if (!string.IsNullOrEmpty(cancel))
            {
                ui.Button(cancel, no);
            }

            ui.Button(accept, yes, ButtonKind.Primary);
        }
    }

    private void RenderSheet(CushtyUi ui, ActionSheetArguments sheet)
    {
        Cmd cancel = Cmd.Of(this, static (queue, answer) => queue.EndSheet(answer), sheet.Cancel ?? "");
        using CushtyContainer dialog = ui.Dialog(id: "cushtymaui-dialog", label: sheet.Title ?? "").Width(340).Pad(16).Gap(8)
            .OnDismiss(cancel);
        if (!string.IsNullOrEmpty(sheet.Title))
        {
            ui.Text(sheet.Title, role: Role.Heading).Heading().Bold().Wrap();
        }

        int index = 0;
        foreach (string choice in sheet.Buttons.Where(choice => choice != null))
        {
            ui.Button(choice, Cmd.Of(this, static (queue, answer) => queue.EndSheet(answer), choice), id: index++).FillWidth();
        }

        if (!string.IsNullOrEmpty(sheet.Destruction))
        {
            ui.Button(sheet.Destruction, Cmd.Of(this, static (queue, answer) => queue.EndSheet(answer), sheet.Destruction),
                ButtonKind.Destructive).FillWidth();
        }

        if (!string.IsNullOrEmpty(sheet.Cancel))
        {
            ui.Button(sheet.Cancel, cancel, ButtonKind.Ghost).FillWidth();
        }
    }

    private Cmd Answer(AlertArguments alert, bool accepted) => accepted
        ? Cmd.Of(this, static (queue, dialog) => queue.End(() => dialog.SetResult(true)), alert)
        : Cmd.Of(this, static (queue, dialog) => queue.End(() => dialog.SetResult(false)), alert);

    private void EndPrompt(bool accepted)
    {
        string? answer = accepted ? _prompt?.Value ?? "" : null;
        _prompt = null;
        if (_waiting.FirstOrDefault() is PromptArguments prompt)
        {
            End(() => prompt.SetResult(answer));
        }
    }

    private void EndSheet(string answer)
    {
        if (_waiting.FirstOrDefault() is ActionSheetArguments sheet)
        {
            End(() => sheet.SetResult(answer));
        }
    }

    private void End(Action answer)
    {
        _waiting.RemoveAt(0);
        answer();
        window.Invalidate();
    }
}

/// <summary>Finds the dialog queue of the window a page is in.</summary>
internal sealed class CushtyAlerts : IAlertManagerSubscription
{
    private static DialogQueue? QueueOf(Page page) => (page.Window?.Handler?.MauiContext as CushtyMauiContext)?.Window?.Dialogs;

    public void OnAlertRequested(Page sender, AlertArguments arguments) => QueueOf(sender)?.OnAlertRequested(sender, arguments);

    public void OnActionSheetRequested(Page sender, ActionSheetArguments arguments) =>
        QueueOf(sender)?.OnActionSheetRequested(sender, arguments);

    public void OnPromptRequested(Page sender, PromptArguments arguments) => QueueOf(sender)?.OnPromptRequested(sender, arguments);

    public void OnPageBusy(Page sender, bool enabled) => QueueOf(sender)?.OnPageBusy(sender, enabled);
}

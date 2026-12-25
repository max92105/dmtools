using DMTools.App.Services;
using DMTools.Presentation.Dialogs;

namespace DMTools.App.Dialogs;

/// <summary>The dialogs of <see cref="IDialogService"/>, as <see cref="DialogWindow"/>s over the main window.</summary>
internal sealed class DialogService(AppWindows windows) : IDialogService
{
    private const string UnsavedChangesTitle = "Unsaved changes";

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText) =>
        await AskAsync(title, message,
            new DialogButton(confirmText, DialogButton.Amber, IsDefault: true),
            new DialogButton("Cancel", DialogButton.Ghost, IsCancel: true)) == 0;

    public Task ShowMessageAsync(string title, string message) =>
        AskAsync(title, message, new DialogButton("OK", DialogButton.Amber, IsDefault: true, IsCancel: true));

    public async Task<UnsavedChangesAnswer> AskAboutUnsavedChangesAsync(string subject) =>
        await AskAsync(UnsavedChangesTitle, subject + " has changes that are not saved.",
            new DialogButton("Save", DialogButton.Amber, IsDefault: true),
            new DialogButton("Discard changes", DialogButton.Danger),
            new DialogButton("Stay", DialogButton.Ghost, IsCancel: true)) switch
        {
            0 => UnsavedChangesAnswer.Save,
            1 => UnsavedChangesAnswer.Discard,
            _ => UnsavedChangesAnswer.Stay,
        };

    public Task<bool> ShowFormAsync(IDialogForm form) => FormDialogWindow.ShowAsync(windows.RequireMain(), form);

    private Task<int> AskAsync(string title, string message, params DialogButton[] buttons) =>
        DialogWindow.AskAsync(windows.RequireMain(), title, message, buttons);
}

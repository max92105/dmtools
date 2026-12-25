namespace DMTools.Presentation.Dialogs;

/// <summary>Questions and messages shown to the user in a dialog window, waiting for an answer.</summary>
public interface IDialogService
{
    /// <summary>Asks to confirm an action ("Delete this monster?").</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="message">What happens if the user confirms.</param>
    /// <param name="confirmText">The confirming button ("Delete"); the other one cancels.</param>
    /// <returns>Whether the user confirmed.</returns>
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    Task ShowMessageAsync(string title, string message);

    /// <summary>Asks what to do with unsaved changes before leaving a page or closing the window.</summary>
    /// <param name="subject">What was changed ("Goblin Boss").</param>
    Task<UnsavedChangesAnswer> AskAboutUnsavedChangesAsync(string subject);

    /// <summary>Shows a form until it is accepted or cancelled.</summary>
    /// <returns>Whether the form was accepted.</returns>
    Task<bool> ShowFormAsync(IDialogForm form);
}

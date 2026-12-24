namespace DMTools.Presentation.Dialogs;

/// <summary>The question every editor asks before unsaved changes are lost: save, discard or stay.</summary>
public static class UnsavedChanges
{
    /// <summary>Whether the editor may be left; asks first when there are changes.</summary>
    /// <param name="dialogs">Asks the question.</param>
    /// <param name="subject">What is edited ("Goblin Boss").</param>
    /// <param name="isDirty">There are unsaved changes.</param>
    /// <param name="problems">What stops a save: answering "Save" shows them and stays.</param>
    /// <param name="save">Saves.</param>
    public static async Task<bool> CanLeaveAsync(
        IDialogService dialogs, string subject, bool isDirty, IReadOnlyList<string> problems, Action save)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(problems);
        ArgumentNullException.ThrowIfNull(save);
        if (!isDirty)
        {
            return true;
        }

        switch (await dialogs.AskAboutUnsavedChangesAsync(subject))
        {
            case UnsavedChangesAnswer.Discard:
                return true;
            case UnsavedChangesAnswer.Save when problems.Count > 0:
                await dialogs.ShowMessageAsync("Not saved", string.Join(Environment.NewLine, problems));
                return false;
            case UnsavedChangesAnswer.Save:
                save();
                return true;
            default:
                return false;
        }
    }
}

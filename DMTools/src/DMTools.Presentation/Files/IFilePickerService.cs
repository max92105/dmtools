namespace DMTools.Presentation.Files;

/// <summary>The system's file dialogs.</summary>
public interface IFilePickerService
{
    /// <summary>Asks where to save a new file, then creates it.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="suggestedName">The file name proposed, with its extension.</param>
    /// <param name="kind">What the file is (its name in the dialog and its extension).</param>
    /// <returns>The new, empty file to write; null when the user cancels.</returns>
    Task<Stream?> CreateFileAsync(string title, string suggestedName, FileKind kind);
}

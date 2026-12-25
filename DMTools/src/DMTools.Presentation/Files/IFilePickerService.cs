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

    /// <summary>Asks for a file to open, of one kind.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="kind">What the file is (its name in the dialog and its extension).</param>
    /// <returns>The file to read; null when the user cancels.</returns>
    Task<Stream?> OpenFileAsync(string title, FileKind kind);

    /// <summary>
    /// Asks where to save a new file, for a program that writes files itself (the browser that prints a PDF). The file is
    /// not created.
    /// </summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="suggestedName">The file name proposed, with its extension.</param>
    /// <param name="kind">What the file is (its name in the dialog and its extension).</param>
    /// <returns>The path of the file on this computer; null when the user cancels.</returns>
    /// <exception cref="NotSupportedException">The system chose a place that is not a folder of this computer.</exception>
    Task<string?> ChooseNewFileAsync(string title, string suggestedName, FileKind kind);
}

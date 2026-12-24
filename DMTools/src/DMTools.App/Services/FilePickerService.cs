using Avalonia.Platform.Storage;
using DMTools.Presentation.Files;

namespace DMTools.App.Services;

/// <summary>The file dialogs of <see cref="IFilePickerService"/>: the system's own, opened over the main window.</summary>
internal sealed class FilePickerService(AppWindows windows) : IFilePickerService
{
    public async Task<Stream?> CreateFileAsync(string title, string suggestedName, FileKind kind)
    {
        IStorageProvider storage = windows.RequireMain().StorageProvider;
        IStorageFile? file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            // Not the folder the program was started from, which a dialog shows by default on Linux.
            SuggestedStartLocation = await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Documents),
            SuggestedFileName = suggestedName,
            DefaultExtension = kind.Extension.TrimStart('.'),
            ShowOverwritePrompt = true,
            FileTypeChoices = [new FilePickerFileType(kind.Name) { Patterns = ["*" + kind.Extension] }],
        });
        return file is null ? null : new PickedFileStream(await file.OpenWriteAsync(), file);
    }
}

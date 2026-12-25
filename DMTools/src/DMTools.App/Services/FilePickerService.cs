using Avalonia.Platform.Storage;
using DMTools.Presentation.Files;

namespace DMTools.App.Services;

/// <summary>The file dialogs of <see cref="IFilePickerService"/>: the system's own, opened over the main window.</summary>
internal sealed class FilePickerService(AppWindows windows) : IFilePickerService
{
    public async Task<Stream?> CreateFileAsync(string title, string suggestedName, FileKind kind)
    {
        IStorageFile? file = await PickAsync(title, suggestedName, kind);
        return file is null ? null : new PickedFileStream(await file.OpenWriteAsync(), file);
    }

    public async Task<Stream?> OpenFileAsync(string title, FileKind kind)
    {
        IStorageProvider storage = windows.RequireMain().StorageProvider;
        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            SuggestedStartLocation = await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Documents),
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType(kind.Name) { Patterns = ["*" + kind.Extension] }],
        });
        return files.Count == 0 ? null : new PickedFileStream(await files[0].OpenReadAsync(), files[0]);
    }

    public async Task<string?> ChooseNewFileAsync(string title, string suggestedName, FileKind kind)
    {
        // Released at once: DM Tools is not sandboxed, so the path stays writable without the access the dialog gave.
        using IStorageFile? file = await PickAsync(title, suggestedName, kind);
        if (file is null)
        {
            return null;
        }

        return file.TryGetLocalPath()
            ?? throw new NotSupportedException("The system chose a place that is not a folder of this computer: choose a folder on this computer.");
    }

    private async Task<IStorageFile?> PickAsync(string title, string suggestedName, FileKind kind)
    {
        IStorageProvider storage = windows.RequireMain().StorageProvider;
        return await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            // Not the folder the program was started from, which a dialog shows by default on Linux.
            SuggestedStartLocation = await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Documents),
            SuggestedFileName = suggestedName,
            DefaultExtension = kind.Extension.TrimStart('.'),
            ShowOverwritePrompt = true,
            FileTypeChoices = [new FilePickerFileType(kind.Name) { Patterns = ["*" + kind.Extension] }],
        });
    }
}

using DMTools.Core;
using DMTools.Persistence;

namespace DMTools.App.Hosting;

/// <summary>
/// Until the new app replaces the Windows app (plan, phase 7), it is a preview with its own DM Tools folder
/// (<c>%LocalAppData%\DMTools\Preview</c>, the same under the user's data folder on macOS and Linux): its own database,
/// log and web view data. The two apps never open the same database, so neither can overwrite what the other saved.
/// </summary>
internal static class PreviewFolders
{
    private const string FolderName = "Preview";

    public static UserFolders ForCurrentUser() => new(Path.Combine(UserFolders.ForCurrentUser().Root, FolderName));

    /// <summary>The preview's database; its first launch copies the user's own database, else the shipped one.</summary>
    public static DatabaseLocation Database(UserFolders previewFolders) => DatabaseLocation.InFolder(
        previewFolders,
        AppContext.BaseDirectory,
        firstCopySourcePath: DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory).DatabasePath);
}

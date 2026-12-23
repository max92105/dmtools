namespace DMTools.TestKit;

/// <summary>
/// Compares an output with its approved version, kept in the test project's <c>Approved</c> folder
/// (<c>name.approved.extension</c>, copied next to the tests). On a difference, the output is written beside it as
/// <c>name.received.extension</c> and the test fails; if the change is intended, the received file replaces the
/// approved one.
/// </summary>
public static class ApprovedFile
{
    private const string FolderName = "Approved";

    public static void Verify(string actual, string name, string extension)
    {
        string approvedPath = PathOf(name, "approved", extension);
        string normalizedActual = NormalizeLineEndings(actual);

        if (File.Exists(approvedPath) && NormalizeLineEndings(File.ReadAllText(approvedPath)) == normalizedActual)
        {
            return;
        }

        string receivedPath = PathOf(name, "received", extension);
        File.WriteAllText(receivedPath, normalizedActual);
        throw new ApprovedFileMismatchException(approvedPath, receivedPath);
    }

    private static string PathOf(string name, string kind, string extension)
        => Path.Combine(AppContext.BaseDirectory, FolderName, $"{name}.{kind}.{extension}");

    /// <summary>Git may check text files out with Windows line endings: compare the text, not the line endings.</summary>
    private static string NormalizeLineEndings(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);
}

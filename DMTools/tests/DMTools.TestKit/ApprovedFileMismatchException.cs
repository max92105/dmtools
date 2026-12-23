namespace DMTools.TestKit;

/// <summary>An output differs from its approved file (see <see cref="ApprovedFile"/>).</summary>
public sealed class ApprovedFileMismatchException(string approvedPath, string receivedPath)
    : Exception($"The output differs from the approved file {approvedPath}. It was written to {receivedPath}: compare "
        + "them, and if the change is intended, copy the received file over the approved one in the test project.")
{
    public string ApprovedPath { get; } = approvedPath;

    public string ReceivedPath { get; } = receivedPath;
}

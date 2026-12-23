using System.Diagnostics;

namespace DMTools.Helpers
{
    /// <summary>Opens files with the application Windows associates with them (a PDF in the PDF reader...).</summary>
    public static class DefaultApplication
    {
        public static void Open(string path)
        {
            // On .NET (Core), Process.Start no longer goes through the shell by default: without UseShellExecute, a
            // document is run as a program and fails.
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
    }
}

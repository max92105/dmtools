using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Prints an HTML page to PDF with Microsoft Edge in headless mode (Edge ships with Windows 10 and 11),
    /// so no PDF library is needed and the page looks exactly as Edge renders it.
    /// </summary>
    public static class EdgePdfPrinter
    {
        private const int DefaultTimeoutMs = 120000;

        /// <summary>Path of msedge.exe, or null when Edge is not installed.</summary>
        public static string FindEdge()
        {
            const string appPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe";
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                using (var key = hive.OpenSubKey(appPath))
                {
                    if (key?.GetValue(null) is string path && File.Exists(path)) return path;
                }
            }

            return new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            }
            .Where(root => !string.IsNullOrEmpty(root))
            .Select(root => Path.Combine(root, "Microsoft", "Edge", "Application", "msedge.exe"))
            .FirstOrDefault(File.Exists);
        }

        /// <summary>Writes <paramref name="html"/> to a temporary page and prints it to <paramref name="pdfPath"/>.</summary>
        /// <param name="timeoutMs">How long Edge may take: more for a long book (every class: a few hundred pages).</param>
        public static void Print(string html, string pdfPath, int timeoutMs = DefaultTimeoutMs)
        {
            string edge = FindEdge();
            if (edge == null)
                throw new InvalidOperationException("Microsoft Edge was not found. It is needed to create the PDF.");

            string work = Path.Combine(Path.GetTempPath(), "DMTools-pdf-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                string htmlPath = Path.Combine(work, "document.html");
                string tempPdf = Path.Combine(work, "document.pdf");
                File.WriteAllText(htmlPath, html, new UTF8Encoding(false));

                string args = string.Join(" ",
                    "--headless",
                    "--disable-gpu",
                    "--no-first-run",
                    "--no-default-browser-check",
                    "--disable-extensions",
                    "--disable-sync",
                    "--user-data-dir=" + Quote(Path.Combine(work, "profile")),
                    "--no-pdf-header-footer",
                    "--virtual-time-budget=30000",
                    "--print-to-pdf=" + Quote(tempPdf),
                    Quote(new Uri(htmlPath).AbsoluteUri));

                var errors = new StringBuilder();
                var psi = new ProcessStartInfo(edge, args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                };
                using (var process = new Process { StartInfo = psi })
                {
                    process.ErrorDataReceived += (s, e) => { if (e.Data != null) errors.AppendLine(e.Data); };
                    process.OutputDataReceived += (s, e) => { };
                    process.Start();
                    process.BeginErrorReadLine();
                    process.BeginOutputReadLine();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try { process.Kill(); } catch { }
                        throw new TimeoutException("Edge took too long to create the PDF.");
                    }
                    process.WaitForExit(); // flush the redirected output
                }

                if (!File.Exists(tempPdf) || new FileInfo(tempPdf).Length == 0)
                    throw new InvalidOperationException("Edge did not create the PDF." + Environment.NewLine + LastLines(errors.ToString(), 8));

                try
                {
                    File.Copy(tempPdf, pdfPath, overwrite: true);
                }
                catch (IOException ex)
                {
                    throw new IOException("Could not write " + pdfPath + ". If it is open in a PDF viewer, close it and try again.", ex);
                }
            }
            finally
            {
                TryDeleteFolder(work);
            }
        }

        private static string Quote(string s) => "\"" + s + "\"";

        private static string LastLines(string text, int count)
            => string.Join(Environment.NewLine, text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Reverse().Take(count).Reverse());

        private static void TryDeleteFolder(string folder)
        {
            // Edge can hold its profile files for a moment after it exits.
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
                    return;
                }
                catch (IOException) { System.Threading.Thread.Sleep(300); }
                catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(300); }
            }
        }
    }
}

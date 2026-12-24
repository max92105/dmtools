using System.Runtime.Versioning;
using Microsoft.Win32;

namespace DMTools.Infrastructure.Pdf;

/// <summary>Finds a Chromium browser that prints PDF documents (<see cref="ChromiumCandidates"/>).</summary>
public sealed class ChromiumLocator
{
    private const int ScriptHeaderLength = 4096;

    private readonly Func<IReadOnlyList<string>> _candidates;
    private readonly Func<string, bool> _isUsable;

    /// <summary>A locator for the system DM Tools runs on.</summary>
    public ChromiumLocator()
        : this(CandidatesOfThisSystem, IsUsableBrowser)
    {
    }

    internal ChromiumLocator(Func<IReadOnlyList<string>> candidates, Func<string, bool> isUsable)
    {
        _candidates = candidates;
        _isUsable = isUsable;
    }

    /// <summary>The browser's executable, or null when no browser is installed.</summary>
    public string? Find() => _candidates().FirstOrDefault(_isUsable);

    private static IReadOnlyList<string> CandidatesOfThisSystem()
    {
        if (OperatingSystem.IsWindows())
        {
            return
            [
                .. RegisteredApplication("msedge.exe"),
                .. RegisteredApplication("chrome.exe"),
                .. ChromiumCandidates.Windows(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            ];
        }

        return OperatingSystem.IsMacOS()
            ? ChromiumCandidates.MacOS(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
            : ChromiumCandidates.Linux(Environment.GetEnvironmentVariable("PATH") ?? "");
    }

    /// <summary>Where Windows says the browser is installed (App Paths), for the computer then the user.</summary>
    [SupportedOSPlatform("windows")]
    private static IEnumerable<string> RegisteredApplication(string executable)
    {
        string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + executable;
        foreach (RegistryKey hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            using RegistryKey? appPath = hive.OpenSubKey(key);
            if (appPath?.GetValue(null) is string path)
            {
                yield return path;
            }
        }
    }

    /// <summary>An existing file that is not a snap package (on Ubuntu, /usr/bin/chromium-browser can start one).</summary>
    private static bool IsUsableBrowser(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        if (OperatingSystem.IsWindows())
        {
            return true;
        }

        string? target = new FileInfo(path).ResolveLinkTarget(returnFinalTarget: true)?.FullName;
        return target is null ? !IsScriptStartingASnap(path) : !ChromiumCandidates.IsSnapFolder(Path.GetDirectoryName(target) ?? "");
    }

    private static bool IsScriptStartingASnap(string path)
    {
        using FileStream file = File.OpenRead(path);
        byte[] header = new byte[ScriptHeaderLength];
        int read = file.Read(header, 0, header.Length);
        string text = System.Text.Encoding.UTF8.GetString(header, 0, read);
        return text.StartsWith("#!", StringComparison.Ordinal) && text.Contains("snap", StringComparison.Ordinal);
    }
}

namespace DMTools.Infrastructure.Linux;

/// <summary>
/// What a friend types to install WebKitGTK 4.1 (the web view of the previews on Linux), for the distribution
/// <c>os-release</c> describes: its <c>ID</c> first, then the distributions it is like (<c>ID_LIKE</c>).
/// </summary>
public static class LinuxPackageCommand
{
    /// <summary>For a distribution not known, or one whose system cannot take packages this way.</summary>
    public const string General = "Install WebKitGTK 4.1 with your distribution's package manager.";

    // The standard places of os-release, in order.
    private static readonly string[] OsReleasePaths = ["/etc/os-release", "/usr/lib/os-release"];

    // Systems whose base is read only: their usual package manager cannot install it.
    private static readonly string[] ReadOnlySystems = ["silverblue", "kinoite", "steamos"];

    // Present on every rpm-ostree system (Silverblue, Bazzite, Bluefin...): dnf cannot install there.
    private const string OstreeMarker = "/run/ostree-booted";

    private static readonly (string Distribution, string Command)[] Commands =
    [
        ("debian", "sudo apt install libwebkit2gtk-4.1-0"),
        ("ubuntu", "sudo apt install libwebkit2gtk-4.1-0"),
        ("fedora", "sudo dnf install webkit2gtk4.1"),
        ("rhel", "sudo dnf install webkit2gtk4.1"),
        ("arch", "sudo pacman -S webkit2gtk-4.1"),
        ("opensuse", "sudo zypper install libwebkit2gtk-4_1-0"),
        ("suse", "sudo zypper install libwebkit2gtk-4_1-0"),
    ];

    /// <summary>The command for this computer; null when it is not Linux, or when only <see cref="General"/> applies.</summary>
    public static string? ForThisComputer()
    {
        if (!OperatingSystem.IsLinux() || File.Exists(OstreeMarker))
        {
            return null;
        }

        try
        {
            string? osRelease = OsReleasePaths.Where(File.Exists).Select(File.ReadAllText).FirstOrDefault();
            return osRelease is null ? null : ForWebKitGtk(osRelease);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <param name="osRelease">The content of <c>os-release</c>.</param>
    /// <returns>The command; null for a distribution not known or read only (then <see cref="General"/> applies).</returns>
    public static string? ForWebKitGtk(string osRelease)
    {
        ArgumentNullException.ThrowIfNull(osRelease);
        Dictionary<string, string> fields = Fields(osRelease);
        string id = fields.GetValueOrDefault("ID", "");
        string variant = fields.GetValueOrDefault("VARIANT_ID", "");
        if (ReadOnlySystems.Any(system => system.Equals(id, StringComparison.OrdinalIgnoreCase) || system.Equals(variant, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        IEnumerable<string> distributions = new[] { id }
            .Concat(fields.GetValueOrDefault("ID_LIKE", "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return distributions
            .Select(distribution => Commands.FirstOrDefault(known => distribution.StartsWith(known.Distribution, StringComparison.OrdinalIgnoreCase)).Command)
            .FirstOrDefault(command => command is not null);
    }

    // KEY=value lines; values may be quoted.
    private static Dictionary<string, string> Fields(string osRelease) =>
        osRelease.Split('\n')
            .Select(line => line.Trim().Split('=', 2))
            .Where(parts => parts.Length == 2)
            .GroupBy(parts => parts[0], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First()[1].Trim('"', '\''), StringComparer.Ordinal);
}

using System.Reflection;

namespace DMTools.Core;

/// <summary>
/// The version of DM Tools as it is released ("1.2.0", "1.2.0-beta.1"), written in the log and shown on the main menu.
/// </summary>
public static class AppVersion
{
    /// <summary>
    /// The version an assembly was built with, prerelease label included (the assembly version keeps only the numbers:
    /// "1.2.0-beta.1" would read "1.2.0.0").
    /// </summary>
    /// <param name="assembly">The assembly of the program (its version is the one given to the build).</param>
    public static string Of(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "";
        return WithoutBuildMetadata(version);
    }

    /// <summary>
    /// The version without what follows "+": the commit the .NET build adds ("1.2.0+3f2c…"), which tells nothing to a
    /// friend reading the log.
    /// </summary>
    internal static string WithoutBuildMetadata(string version)
    {
        int metadataStart = version.IndexOf('+', StringComparison.Ordinal);
        return metadataStart < 0 ? version : version[..metadataStart];
    }
}

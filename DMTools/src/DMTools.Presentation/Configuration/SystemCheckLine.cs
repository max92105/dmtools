using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.Configuration;

/// <summary>A line of the system check: what is checked, how it stands, the detail, and what to do about it.</summary>
/// <param name="Name">"Web view".</param>
/// <param name="Status">Fine or a warning.</param>
/// <param name="Detail">A path, a version, or what to install.</param>
/// <param name="ActionText">The action's button ("Open", "Copy command"); null when there is none.</param>
/// <param name="Action">The action; null when there is none.</param>
public sealed record SystemCheckLine(string Name, CheckStatus Status, string Detail, string? ActionText = null, IAsyncRelayCommand? Action = null)
{
    public bool IsWarning => Status == CheckStatus.Warning;

    public bool HasAction => Action is not null;

    /// <summary>The line in the report a friend sends.</summary>
    public string ReportLine => (IsWarning ? "[!] " : "") + Name + ": " + Detail;
}

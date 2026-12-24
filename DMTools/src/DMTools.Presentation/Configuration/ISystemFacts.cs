namespace DMTools.Presentation.Configuration;

/// <summary>What the app knows of the computer it runs on, for the system check.</summary>
public interface ISystemFacts
{
    /// <summary>"1.2.0".</summary>
    string Version { get; }

    /// <summary>"Microsoft Windows 10.0.26300 (X64)".</summary>
    string OperatingSystem { get; }

    string DatabasePath { get; }

    string LogFolder { get; }

    WebViewFacts WebView { get; }
}

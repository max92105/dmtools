using Avalonia;

namespace DMTools.App;

/// <summary>Where the new DM Tools app starts.</summary>
public static class Program
{
    /// <returns>0, or the exit code of a CI smoke run (<c>--smoke</c>, Hosting/SmokeRun).</returns>
    [STAThread]
    public static int Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>The Avalonia app on the system it runs on (also used by Avalonia's previewer).</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
}

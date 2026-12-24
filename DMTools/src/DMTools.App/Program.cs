using Avalonia;

namespace DMTools.App;

/// <summary>Where the new DM Tools app starts.</summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>The Avalonia app on the system it runs on (also used by Avalonia's previewer).</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
}

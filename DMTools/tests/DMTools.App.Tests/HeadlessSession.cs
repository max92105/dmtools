using Avalonia;
using Avalonia.Headless;

[assembly: AssemblyFixture(typeof(DMTools.App.Tests.HeadlessSession))]

namespace DMTools.App.Tests;

/// <summary>
/// The Avalonia app on the headless platform (no screen), one for the whole test assembly. Code that touches controls
/// runs through <c>RunAsync</c>, on Avalonia's UI thread. Text is drawn with Skia, so fonts really load.
/// </summary>
public sealed class HeadlessSession : IAsyncDisposable
{
    // One app for the assembly (the default, one per test, never finishes disposing in Avalonia 12.2.2).
    private readonly HeadlessUnitTestSession _session =
        HeadlessUnitTestSession.StartNew(typeof(HeadlessSession), AvaloniaTestIsolationLevel.PerAssembly);

    /// <summary>Avalonia calls this, by its name, to build the app (the app of DMTools.App, headless).</summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont();

    public Task RunAsync(Action action) => _session.Dispatch(action, TestContext.Current.CancellationToken);

    public async Task RunAsync(Func<Task> action) => await await _session.Dispatch(action, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}

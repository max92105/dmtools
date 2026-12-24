using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Hosting;

/// <summary>
/// The CI check of the real app on macOS and Linux (<c>--smoke</c>): opens the editor on the first monster, waits for its
/// stat block preview, reports which web view engine showed it, stays open a moment for a screenshot, and exits with 0,
/// or with 1 when something failed.
/// </summary>
internal static class SmokeRun
{
    public const string Option = "--smoke";

    /// <summary>The line CI waits for before taking its screenshot.</summary>
    public const string PreviewShown = "SMOKE: preview shown by ";

    /// <summary>The line written when the check fails; CI stops waiting on it.</summary>
    public const string Failed = "SMOKE FAILED: ";

    private static readonly TimeSpan PreviewTimeLimit = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan StayOpen = TimeSpan.FromSeconds(10);

    public static bool IsRequested(IEnumerable<string>? arguments) => arguments?.Contains(Option) == true;

    /// <summary>DM Tools could not start: the check fails at once instead of waiting on the error window.</summary>
    public static void FailAtStart(IClassicDesktopStyleApplicationLifetime desktop, Exception exception)
    {
        Console.WriteLine(Failed + exception.Message);
        Dispatcher.UIThread.Post(() => desktop.Shutdown(1));
    }

    public static async Task RunAsync(Window window, IServiceProvider services, IClassicDesktopStyleApplicationLifetime desktop)
    {
        int exitCode = 1;
        try
        {
            IReadOnlyList<Monster> monsters = services.GetRequiredService<IMonsterRepository>().GetAll();
            Monster first = monsters.Count > 0 ? monsters[0] : throw new InvalidOperationException("The database has no monster.");
            await services.GetRequiredService<ShellViewModel>().Navigation
                .NavigateToAsync<MonsterEditorViewModel>(editor => editor.Open(first.Id));
            HtmlPreview preview = await FindPreviewAsync(window);
            string engine = await preview.WaitForFirstPageAsync(PreviewTimeLimit);
            Console.WriteLine(PreviewShown + engine);
            await Task.Delay(StayOpen);
            exitCode = 0;
        }
        catch (Exception exception) // The check reports any failure through its exit code.
        {
            Console.WriteLine(Failed + exception.Message);
        }

        desktop.Shutdown(exitCode);
    }

    // The editor's view is created by the next layout pass.
    private static async Task<HtmlPreview> FindPreviewAsync(Window window)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            if (window.GetVisualDescendants().OfType<HtmlPreview>().FirstOrDefault() is { } preview)
            {
                return preview;
            }

            await Task.Delay(100);
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }

        throw new InvalidOperationException("The monster editor did not open.");
    }
}

using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Feats;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Feats;
using DMTools.Presentation.Files;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Feats;

/// <summary>The feat pages with real navigation on in-memory feats, scripted dialogs and a PDF renderer that writes a small file.</summary>
internal sealed class FeatsHarness : IDisposable
{
    private readonly ServiceProvider _services;

    public FeatsHarness(params Feat[] feats)
        : this(new InMemoryFeatRepository())
    {
        foreach (Feat feat in feats)
        {
            Feats.Save(feat);
        }

        // Shown again: the list read the feats before they were saved.
        Navigation.ShowStartPage<FeatListViewModel>();
    }

    /// <param name="repository">The feats: in memory, or a copy of the shipped database.</param>
    public FeatsHarness(IFeatRepository repository)
    {
        Repository = repository;
        _services = new ServiceCollection()
            .AddSingleton(repository)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IFilePickerService>(Files)
            .AddSingleton<ILauncherService>(Outside)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton(new BookExporter(Renderer))
            .AddTransient<BookPdfExport>()
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<FeatListViewModel>();
    }

    public IFeatRepository Repository { get; }

    /// <summary>The feats in memory (the harness made without a repository).</summary>
    public InMemoryFeatRepository Feats => (InMemoryFeatRepository)Repository;

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public ChosenFiles Files { get; } = new();

    public RecordedOutside Outside { get; } = new();

    public RecordedPdfRenderer Renderer { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public FeatListViewModel List => (FeatListViewModel)Navigation.CurrentPage!;

    public FeatEditorViewModel Editor => (FeatEditorViewModel)Navigation.CurrentPage!;

    public static Feat Feat(string name, string source = "PHB", string prerequisite = "", string increase = "", string description = "A benefit.") =>
        new() { Name = name, Source = source, Prerequisite = prerequisite, AbilityIncrease = increase, Description = description };

    public void Dispose() => _services.Dispose();
}

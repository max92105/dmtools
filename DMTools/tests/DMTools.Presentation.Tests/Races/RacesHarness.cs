using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Races;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Races;
using DMTools.Presentation.Services;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Races;

/// <summary>
/// The race pages with real navigation on in-memory races (Elf, then Dwarf) and traits, scripted dialogs and a PDF
/// renderer that writes a small file.
/// </summary>
internal sealed class RacesHarness : IDisposable
{
    private readonly ServiceProvider _services;

    /// <param name="repository">The races: those of the test (null), or a copy of the shipped database.</param>
    public RacesHarness(IRaceRepository? repository = null)
    {
        Repository = repository ?? Sample();
        _services = new ServiceCollection()
            .AddSingleton(Repository)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IFilePickerService>(Files)
            .AddSingleton<ILauncherService>(Outside)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton(new BookExporter(Renderer))
            .AddTransient<BookPdfExport>()
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<RacesViewModel>();
    }

    public static Race Elf { get; } = new() { Name = "Elf", Description = "Graceful and long-lived.", SortOrder = 0 };

    public static Race Dwarf { get; } = new() { Name = "Dwarf", SortOrder = 1 };

    public IRaceRepository Repository { get; }

    /// <summary>The races in memory (the harness made without a repository).</summary>
    public InMemoryRaceRepository Races => (InMemoryRaceRepository)Repository;

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public ChosenFiles Files { get; } = new();

    public RecordedOutside Outside { get; } = new();

    public RecordedPdfRenderer Renderer { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public RacesViewModel Page => (RacesViewModel)Navigation.CurrentPage!;

    public RaceEditorViewModel RaceEditor => (RaceEditorViewModel)Navigation.CurrentPage!;

    public RaceTraitEditorViewModel TraitEditor => (RaceTraitEditorViewModel)Navigation.CurrentPage!;

    public static RaceTrait Trait(string name, Race? race, int cost, int sortOrder, string description = "A benefit.") =>
        new() { Name = name, RaceId = race?.Id ?? Guid.Empty, Cost = cost, SortOrder = sortOrder, Description = description };

    public void ShowRace(string name) => Page.SelectedRace = Page.RaceEntries.Single(entry => entry.Name == name);

    public void Dispose() => _services.Dispose();

    /// <summary>Common: Tough (2), Lucky (3); Elf: Darkvision (2), Trance (1), Frail (−2); Dwarf: none.</summary>
    private static InMemoryRaceRepository Sample()
    {
        var races = new InMemoryRaceRepository();
        races.SaveRace(Elf);
        races.SaveRace(Dwarf);
        races.SaveTrait(Trait("Tough", null, 2, 0, "Your hit point maximum increases by 2."));
        races.SaveTrait(Trait("Lucky", null, 3, 1));
        races.SaveTrait(Trait("Darkvision", Elf, 2, 0, "You can see in dim light within 60 feet of you."));
        races.SaveTrait(Trait("Trance", Elf, 1, 1));
        races.SaveTrait(Trait("Frail", Elf, -2, 2, "Your hit point maximum decreases by 1."));
        return races;
    }
}

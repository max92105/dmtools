using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DMTools.App.Hosting;
using DMTools.App.Views;
using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Presentation;
using DMTools.Presentation.Configuration;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

/// <summary>The app's main window on in-memory data, and helpers to find and press its controls.</summary>
internal static class TestWindows
{
    public static ServiceProvider Services(
        InMemoryMonsterRepository? monsters = null, InMemoryHouseRuleRepository? rules = null, InMemoryFeatRepository? feats = null, InMemoryRaceRepository? races = null,
        InMemoryCharacterClassRepository? classes = null, InMemoryLootStore? loot = null, InMemoryPlayerCharacterRepository? characters = null,
        InMemoryEncounterRepository? encounters = null, InMemoryInitiativeRepository? fight = null) =>
        new ServiceCollection()
        .AddSingleton<IMonsterRepository>(monsters ?? new InMemoryMonsterRepository())
        .AddSingleton<IMonsterTypeRepository>(new InMemoryMonsterTypeRepository())
        .AddSingleton<IHouseRuleRepository>(rules ?? new InMemoryHouseRuleRepository())
        .AddSingleton<IFeatRepository>(feats ?? new InMemoryFeatRepository())
        .AddSingleton<IRaceRepository>(races ?? new InMemoryRaceRepository())
        .AddSingleton<ICharacterClassRepository>(classes ?? new InMemoryCharacterClassRepository())
        .AddSingleton<IItemRepository>(loot ?? new InMemoryLootStore())
        .AddSingleton<ILootTableRepository>(provider => (ILootTableRepository)provider.GetRequiredService<IItemRepository>())
        .AddSingleton<IPlayerCharacterRepository>(characters ?? new InMemoryPlayerCharacterRepository())
        .AddSingleton<IEncounterRepository>(encounters ?? new InMemoryEncounterRepository())
        .AddSingleton<IInitiativeRepository>(fight ?? new InMemoryInitiativeRepository())
        .AddSingleton<ISpellRepository>(new FixedReferenceData())
        .AddSingleton<ITreasureTableRepository>(new FixedReferenceData())
        .AddSingleton(new BookExporter(new RecordedPdfRenderer()))
        .AddPresentation()
        .AddAppServices()
        // Last, so it replaces the app's: the facts of a computer chosen by the test.
        .AddSingleton<ISystemFacts>(new TestSystemFacts())
        .BuildServiceProvider();

    public static MainWindow OpenMainWindow(IServiceProvider services)
    {
        MainWindow window = MainWindow.Create(services);
        window.Show();
        Settle();
        return window;
    }

    /// <summary>Lets bindings, layout and posted work run.</summary>
    public static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    public static IEnumerable<Button> Buttons(this Control root) => root.GetVisualDescendants().OfType<Button>();

    public static Button Button(this Control root, string text) =>
        root.Buttons().Single(button => Equals(button.Content, text));
}

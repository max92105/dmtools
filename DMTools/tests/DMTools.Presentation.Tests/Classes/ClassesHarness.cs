using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Presentation.Books;
using DMTools.Presentation.Classes;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Classes;

/// <summary>
/// The class pages with real navigation on in-memory classes (Barbarian and Wizard of the PHB, a homebrew Witch) and
/// subclasses, scripted dialogs and a PDF renderer that writes a small file.
/// </summary>
internal sealed class ClassesHarness : IDisposable
{
    private readonly ServiceProvider _services;

    /// <param name="repository">The classes: those of the test (null), or a copy of the shipped database.</param>
    public ClassesHarness(ICharacterClassRepository? repository = null)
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
        Navigation.ShowStartPage<ClassesViewModel>();
    }

    public static CharacterClass Barbarian { get; } = new()
    {
        Name = "Barbarian",
        Source = "PHB",
        HitDie = 12,
        SubclassTitle = "Primal Path",
        ArmorProficiencies = "light, medium, shields",
        Description = "A fierce warrior.",
        Columns = [new ClassTableColumn { Name = "Rages", Values = ["2", "2", "3"] }],
        Features =
        [
            new ClassFeature { Level = 1, Name = "Rage", Description = "You rage." },
            new ClassFeature { Level = 3, Name = "Primal Path", Description = "Choose a path.", GainsSubclassFeature = true },
            new ClassFeature { Level = 2, Name = "Reckless Attack", Description = "You attack recklessly." },
        ],
    };

    public static CharacterClass Wizard { get; } = new() { Name = "Wizard", Source = "PHB", HitDie = 6, SubclassTitle = "Arcane Tradition" };

    public static CharacterClass Witch { get; } = new() { Name = "Witch", Source = "Homebrew", HitDie = 8 };

    public static Subclass Zealot { get; } = new() { ClassId = Barbarian.Id, Name = "Path of the Zealot", Source = "XGE", Description = "Divine fury." };

    public static Subclass Berserker { get; } = new() { ClassId = Barbarian.Id, Name = "Path of the Berserker", Source = "PHB" };

    public static Subclass Storm { get; } = new() { ClassId = Barbarian.Id, Name = "Path of the Storm Herald", Source = "UA2017" };

    public static Subclass Evocation { get; } = new() { ClassId = Wizard.Id, Name = "School of Evocation", Source = "PHB" };

    public ICharacterClassRepository Repository { get; }

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public ChosenFiles Files { get; } = new();

    public RecordedOutside Outside { get; } = new();

    public RecordedPdfRenderer Renderer { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public ClassesViewModel Page => (ClassesViewModel)Navigation.CurrentPage!;

    public ClassEditorViewModel Editor => (ClassEditorViewModel)Navigation.CurrentPage!;

    public void ShowClass(string name) => Page.SelectedClass = Page.ClassList.Single(found => found.Name == name);

    public void ShowSubclass(string name) => Page.SelectedSubclass = Page.Subclasses.Single(found => found.Name == name);

    public void Dispose() => _services.Dispose();

    private static InMemoryCharacterClassRepository Sample()
    {
        var classes = new InMemoryCharacterClassRepository();
        foreach (CharacterClass characterClass in new[] { Barbarian, Wizard, Witch })
        {
            classes.SaveClass(characterClass);
        }

        foreach (Subclass subclass in new[] { Zealot, Berserker, Storm, Evocation })
        {
            classes.SaveSubclass(subclass);
        }

        return classes;
    }
}

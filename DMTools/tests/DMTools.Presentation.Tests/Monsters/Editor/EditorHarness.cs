using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Monsters.Editor;

/// <summary>The monster editor with real navigation on in-memory monsters, scripted dialogs and a fake clock.</summary>
internal sealed class EditorHarness : IDisposable
{
    private readonly ServiceProvider _services;

    public EditorHarness(IMonsterRepository? monsters = null)
    {
        Monsters = monsters ?? new InMemoryMonsterRepository();
        _services = new ServiceCollection()
            .AddSingleton(Monsters)
            .AddSingleton<IMonsterTypeRepository>(Types)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IFilePickerService>(Files)
            .AddTransient<MonsterArchive>()
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton<INavigationService, NavigationService>()
            .AddTransient<MonsterListViewModel>()
            .AddTransient<MonsterEditorViewModel>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<MonsterListViewModel>();
    }

    public IMonsterRepository Monsters { get; }

    public InMemoryMonsterTypeRepository Types { get; } = new();

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public ChosenFiles Files { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public MonsterEditorViewModel Editor => (MonsterEditorViewModel)Navigation.CurrentPage!;

    public MonsterListViewModel List => (MonsterListViewModel)Navigation.CurrentPage!;

    /// <summary>Saves the monster, then opens it in the editor (from the list, as a user would).</summary>
    public async Task<MonsterEditorViewModel> OpenAsync(MonsterStatBlock statBlock)
    {
        Monsters.Save(statBlock);
        await Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.Open(statBlock.Monster.Id));
        return Editor;
    }

    public async Task<MonsterEditorViewModel> StartNewAsync()
    {
        await Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());
        return Editor;
    }

    public MonsterStatBlock Saved(Guid monsterId) => Monsters.FindStatBlock(monsterId)!;

    public void Dispose() => _services.Dispose();
}

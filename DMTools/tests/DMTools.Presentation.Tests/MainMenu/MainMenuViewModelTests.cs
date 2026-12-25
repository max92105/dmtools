using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Navigation;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.MainMenu;

public sealed class MainMenuViewModelTests
{
    [Fact]
    public void It_lists_the_ten_screens_of_the_Windows_app() =>
        Assert.Equal(10, new MainMenuViewModel(new NavigationService(new ServiceCollection().BuildServiceProvider())).Entries.Count);

    [Fact]
    public async Task The_Monster_Manager_opens_the_monster_list()
    {
        ServiceProvider services = new ServiceCollection()
            .AddSingleton<TimeProvider>(new FakeTimeProvider())
            .AddSingleton<DMTools.Core.Persistence.IMonsterRepository>(new InMemoryMonsterRepository())
            .AddSingleton<DMTools.Core.Persistence.IMonsterTypeRepository>(new InMemoryMonsterTypeRepository())
            .AddSingleton<DMTools.Presentation.Dialogs.IDialogService>(new Fakes.ScriptedDialogs())
            .AddSingleton<DMTools.Presentation.Files.IFilePickerService>(new Fakes.ChosenFiles())
            .AddSingleton<DMTools.Presentation.Notices.INoticeService>(new Fakes.RecordedNotices())
            .AddTransient<DMTools.Core.Monsters.MonsterArchive>()
            .AddSingleton<INavigationService, NavigationService>()
            .AddTransient<MonsterListViewModel>()
            .BuildServiceProvider();
        INavigationService navigation = services.GetRequiredService<INavigationService>();
        var menu = new MainMenuViewModel(navigation);

        MainMenuEntry monsters = menu.Entries.Single(entry => entry.Title == "Monster Manager");
        await monsters.Open!.ExecuteAsync(null);

        Assert.IsType<MonsterListViewModel>(navigation.CurrentPage);
    }
}

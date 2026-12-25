using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class EncounterBuilderViewTests(HeadlessSession session)
{
    [Fact]
    public Task A_monster_added_with_Enter_is_saved_in_an_encounter() => session.RunAsync(async () =>
    {
        var monsters = new InMemoryMonsterRepository();
        monsters.Save(new MonsterStatBlock(new Monster { Name = "Goblin", Type = "Humanoid" }));
        var encounters = new InMemoryEncounterRepository();
        using ServiceProvider services = TestWindows.Services(monsters, encounters: encounters);
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<EncounterBuilderViewModel>();
        TestWindows.Settle();
        var builder = (EncounterBuilderViewModel)shell.Navigation.CurrentPage!;

        ListBox monsterList = window.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "MonsterList");
        monsterList.SelectedIndex = 0;
        monsterList.Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestWindows.Settle();
        builder.EncounterName = "Ambush";
        TestWindows.Settle();
        window.Button("Save").Command!.Execute(null);
        TestWindows.Settle();

        Assert.Equal("Ambush", Assert.Single(encounters.GetAll()).Name);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Ambush");
        window.Close();
    });
}

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Combat;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class InitiativeManagerViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_arrows_move_the_turn_but_not_while_typing_and_enter_in_the_amount_box_deals_damage() => session.RunAsync(async () =>
    {
        var fight = new InMemoryInitiativeRepository();
        fight.Save(
        [
            new InitiativeEntry { PlayerCharacterId = Guid.NewGuid(), Name = "Aria", Initiative = 15, HitPoints = 38, MaxHitPoints = 38 },
            new InitiativeEntry { PlayerCharacterId = Guid.NewGuid(), Name = "Brom", Initiative = 8, HitPoints = 31, MaxHitPoints = 31 },
        ]);
        using ServiceProvider services = TestWindows.Services(fight: fight);
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<InitiativeManagerViewModel>();
        TestWindows.Settle();
        var page = (InitiativeManagerViewModel)shell.Navigation.CurrentPage!;
        window.GetVisualDescendants().OfType<UserControl>().Single(view => view.DataContext == page && view.Focusable).Focus();

        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        TestWindows.Settle();
        Assert.Equal("Brom", page.CurrentRow?.Name);

        TextBox amount = window.GetVisualDescendants().OfType<TextBox>().First(box => Equals(box.Tag, "amount"));
        amount.Focus();
        amount.Text = "5";
        TestWindows.Settle();
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        TestWindows.Settle();
        Assert.Equal("Brom", page.CurrentRow?.Name);

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestWindows.Settle();

        Assert.Equal("33 / 38", page.Combatants.Single(row => row.Name == "Aria").HitPointsText);
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        TestWindows.Settle();
        Assert.Equal("Aria", page.CurrentRow?.Name);
        window.Close();
    });
}

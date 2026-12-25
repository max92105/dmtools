using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using DMTools.App.Views;
using DMTools.Domain.Characters;
using DMTools.Domain.Combat;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Shell;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Tests;

public sealed class InitiativeManagerViewTests(HeadlessSession session)
{
    [Fact]
    public Task The_arrows_move_the_turn_from_the_start_but_not_while_typing_and_enter_in_the_amount_box_deals_damage() => session.RunAsync(async () =>
    {
        (MainWindow window, InitiativeManagerViewModel page, ServiceProvider services) = await OpenAsync();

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
        services.Dispose();
    });

    [Fact]
    public Task A_click_after_typing_an_initiative_is_not_lost_and_the_keys_work_after_a_row_button() => session.RunAsync(async () =>
    {
        (MainWindow window, InitiativeManagerViewModel page, ServiceProvider services) = await OpenAsync();
        TextBox initiative = window.GetVisualDescendants().OfType<TextBox>().First(box => Equals(box.Tag, "initiative") && box.DataContext is CombatantRow { Name: "Brom" });
        initiative.Focus();
        initiative.Text = "20";
        TestWindows.Settle();

        Click(window, RowButton(window, "Aria", "Remove Aria"));

        Assert.Equal(["Brom"], page.Combatants.Select(row => row.Name));
        Assert.Equal(20, page.Combatants[0].Entry.Initiative);

        // The initiative was committed after the click: Ctrl+Z takes it back first, then the removal.
        window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
        TestWindows.Settle();
        Assert.Equal(8, page.Combatants.Single().Entry.Initiative);
        window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
        TestWindows.Settle();
        Assert.Equal(["Aria", "Brom"], page.Combatants.Select(row => row.Name));
        window.Close();
        services.Dispose();
    });

    [Fact]
    public Task Enter_in_a_player_initiative_box_does_not_open_the_character_dialog() => session.RunAsync(async () =>
    {
        (MainWindow window, InitiativeManagerViewModel page, ServiceProvider services) = await OpenAsync();
        page.ShowPlayersCommand.Execute(null);
        TestWindows.Settle();
        page.SelectedPlayer = page.Players[0];
        TestWindows.Settle();
        NumericUpDown box = window.GetVisualDescendants().OfType<NumericUpDown>().First(found => found.DataContext is PlayerRow);
        box.Focus();
        box.Text = "17";

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestWindows.Settle();

        Assert.Empty(window.OwnedWindows);
        window.Close();
        services.Dispose();
    });

    private static async Task<(MainWindow Window, InitiativeManagerViewModel Page, ServiceProvider Services)> OpenAsync()
    {
        var fight = new InMemoryInitiativeRepository();
        fight.Save(
        [
            new InitiativeEntry { PlayerCharacterId = Guid.NewGuid(), Name = "Aria", Initiative = 15, HitPoints = 38, MaxHitPoints = 38 },
            new InitiativeEntry { PlayerCharacterId = Guid.NewGuid(), Name = "Brom", Initiative = 8, HitPoints = 31, MaxHitPoints = 31 },
        ]);
        var characters = new InMemoryPlayerCharacterRepository();
        characters.Save(new PlayerCharacter { Name = "Cora", MaxHp = 20 });
        ServiceProvider services = TestWindows.Services(characters: characters, fight: fight);
        MainWindow window = TestWindows.OpenMainWindow(services);
        var shell = (ShellViewModel)window.DataContext!;
        await shell.Navigation.NavigateToAsync<InitiativeManagerViewModel>();
        TestWindows.Settle();
        return (window, (InitiativeManagerViewModel)shell.Navigation.CurrentPage!, services);
    }

    private static Button RowButton(MainWindow window, string row, string name) =>
        window.GetVisualDescendants().OfType<Button>()
            .First(button => button.DataContext is CombatantRow combatant && combatant.Name == row && AutomationNameOf(button) == name);

    private static string? AutomationNameOf(Button button) => Avalonia.Automation.AutomationProperties.GetName(button);

    private static void Click(MainWindow window, Button button)
    {
        Point center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        TestWindows.Settle();
    }
}

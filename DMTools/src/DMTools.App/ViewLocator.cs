using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DMTools.App.Views;
using DMTools.App.Views.Characters;
using DMTools.App.Views.Classes;
using DMTools.App.Views.Combat;
using DMTools.App.Views.Configuration;
using DMTools.App.Views.Encounters;
using DMTools.App.Views.Feats;
using DMTools.App.Views.HouseRules;
using DMTools.App.Views.Loot;
using DMTools.App.Views.Monsters;
using DMTools.App.Views.Races;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Classes;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Feats;
using DMTools.Presentation.HouseRules;
using DMTools.Presentation.Loot;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Races;

namespace DMTools.App;

/// <summary>
/// Finds the view of a page's view model (navigation is view model first). Every page is listed here, so a missing view
/// is found by a test, not by a user.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    private static readonly Dictionary<Type, Func<Control>> Views = new()
    {
        [typeof(MainMenuViewModel)] = () => new MainMenuView(),
        [typeof(MonsterListViewModel)] = () => new MonsterListView(),
        [typeof(MonsterEditorViewModel)] = () => new MonsterEditorView(),
        [typeof(PcListViewModel)] = () => new PcListView(),
        [typeof(EncounterBuilderViewModel)] = () => new EncounterBuilderView(),
        [typeof(InitiativeManagerViewModel)] = () => new InitiativeManagerView(),
        [typeof(ConfigurationViewModel)] = () => new ConfigurationView(),
        [typeof(HouseRulesViewModel)] = () => new HouseRulesView(),
        [typeof(HouseRuleEditorViewModel)] = () => new HouseRuleEditorView(),
        [typeof(FeatListViewModel)] = () => new FeatListView(),
        [typeof(FeatEditorViewModel)] = () => new FeatEditorView(),
        [typeof(RacesViewModel)] = () => new RacesView(),
        [typeof(RaceEditorViewModel)] = () => new RaceEditorView(),
        [typeof(RaceTraitEditorViewModel)] = () => new RaceTraitEditorView(),
        [typeof(ClassesViewModel)] = () => new ClassesView(),
        [typeof(ClassEditorViewModel)] = () => new ClassEditorView(),
        [typeof(LootGeneratorViewModel)] = () => new LootGeneratorView(),
        [typeof(ItemEditorViewModel)] = () => new ItemEditorView(),
    };

    /// <summary>The view models that have a view.</summary>
    public static IReadOnlyCollection<Type> ViewModelTypes => Views.Keys;

    public Control Build(object? param) =>
        param is not null && Views.TryGetValue(param.GetType(), out Func<Control>? create)
            ? create()
            : new TextBlock { Text = "No view for " + param?.GetType().Name };

    public bool Match(object? data) => data is PageViewModel;
}

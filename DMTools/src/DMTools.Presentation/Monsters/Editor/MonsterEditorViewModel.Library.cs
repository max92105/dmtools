using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;
using DMTools.Presentation.Monsters.Library;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>
/// The libraries of actions and traits (another monster's, applied to this one) and "Generate" (an action's text written
/// from its fields), as DM Tools 1.x has them. They use the monster as it is being edited: its name, scores and
/// challenge rating, saved or not.
/// </summary>
public sealed partial class MonsterEditorViewModel
{
    public const string ActionLibraryTitle = "Actions library";
    public const string TraitLibraryTitle = "Special abilities library";

    /// <summary>Replaces the action's fields with an action of the library.</summary>
    [RelayCommand]
    private async Task ActionFromLibraryAsync(ActionRow row)
    {
        if (await ChooseActionAsync(row.AttackAbility) is { } action)
        {
            row.TakeFrom(action);
        }
    }

    /// <summary>Adds an action of the library.</summary>
    [RelayCommand]
    private async Task AddActionFromLibraryAsync()
    {
        if (await ChooseActionAsync("") is { } action)
        {
            Actions.Append(new ActionRow(action, AttackBonusFor));
        }
    }

    /// <summary>Replaces the trait's fields with a trait of the library.</summary>
    [RelayCommand]
    private async Task TraitFromLibraryAsync(TraitRow row)
    {
        if (await ChooseTraitAsync() is { } trait)
        {
            row.TakeFrom(trait);
        }
    }

    /// <summary>Adds a trait of the library.</summary>
    [RelayCommand]
    private async Task AddTraitFromLibraryAsync()
    {
        if (await ChooseTraitAsync() is { } trait)
        {
            Traits.Append(new TraitRow(trait));
        }
    }

    /// <summary>Writes the action's description from its fields; a description already there is replaced if the user agrees.</summary>
    [RelayCommand]
    private async Task GenerateDescriptionAsync(ActionRow row)
    {
        string generated = ActionDescription.Generate(row.FactsFor(Name));
        if (row.Description.Trim().Length > 0
            && row.Description.Trim() != generated
            && !await _dialogs.ConfirmAsync("Generate description", "Replace the description of " + NameOrAction(row) + " with one written from its fields?", "Replace"))
        {
            return;
        }

        row.Description = generated;
    }

    private Task<MonsterAction?> ChooseActionAsync(string startAbility) =>
        ChooseAsync(
            ActionLibraryTitle,
            _monsters.GetActionLibrary(),
            new PartLibraryRules<MonsterAction>(action => action.Name, action => action.Description, ApplyAction),
            startAbility);

    private Task<MonsterTrait?> ChooseTraitAsync() =>
        ChooseAsync(
            TraitLibraryTitle,
            _monsters.GetTraitLibrary(),
            new PartLibraryRules<MonsterTrait>(trait => trait.Name, trait => trait.Description, ApplyTrait),
            "");

    private async Task<TPart?> ChooseAsync<TPart>(string title, IReadOnlyList<LibraryEntry<TPart>> library, PartLibraryRules<TPart> rules, string startAbility)
        where TPart : class
    {
        using var form = new PartLibraryForm<TPart>(title, library, rules, AbilityChoices(), startAbility, _time);
        return await _dialogs.ShowFormAsync(form) ? form.Applied : null;
    }

    private MonsterAction ApplyAction(LibraryEntry<MonsterAction> entry, AbilityChoice? ability) =>
        PartLibrary.ApplyAction(entry, Name, ability, ProficiencyBonusNow());

    private MonsterTrait ApplyTrait(LibraryEntry<MonsterTrait> entry, AbilityChoice? ability) =>
        PartLibrary.ApplyTrait(entry, Name, ability, ProficiencyBonusNow());

    /// <summary>The monster's abilities with their modifiers, as edited.</summary>
    private List<AbilityChoice> AbilityChoices() =>
        [.. Abilities.All.Select(ability => new AbilityChoice(ability.Abbreviation, AbilityModifier.For(ScoreOf(ability))))];

    private static string NameOrAction(ActionRow row) => row.Name.Trim().Length > 0 ? row.Name.Trim() : "this action";
}

using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Characters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Characters;

/// <summary>
/// The player character dialog, as 1.x's PC edition window: name, level and fight numbers; Save is refused until the
/// character has a name. The numbers take what 1.x took, so opening a character never changes one.
/// </summary>
public sealed partial class PcEditorForm : ObservableObject, IDialogForm
{
    public const string NoName = "Give the character a name.";
    public const int MinLevel = 1;
    public const int MaxLevel = 20;
    public const int MinNumber = short.MinValue;
    public const int MaxNumber = short.MaxValue;

    private readonly PlayerCharacter _loaded;

    /// <param name="character">The character to edit (the form changes a copy), or a new one (<see cref="NewCharacter"/>).</param>
    /// <param name="isNew">Not saved yet.</param>
    public PcEditorForm(PlayerCharacter character, bool isNew)
    {
        ArgumentNullException.ThrowIfNull(character);
        _loaded = Copies.Of(character);
        IsNew = isNew;
        Title = isNew ? "New Player Character" : "Edit " + character.Name;
        CharacterName = character.Name;
        Level = character.Level;
        ArmorClass = character.ArmorClass;
        InitiativeBonus = character.InitiativeBonus;
        PassivePerception = character.PassivePerception;
        MaxHp = character.MaxHp;
    }

    public string Title { get; }

    public string AcceptText => "Save";

    public bool IsNew { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAccept), nameof(Problem))]
    public partial string CharacterName { get; set; }

    [ObservableProperty]
    public partial int Level { get; set; }

    [ObservableProperty]
    public partial int ArmorClass { get; set; }

    [ObservableProperty]
    public partial int InitiativeBonus { get; set; }

    [ObservableProperty]
    public partial int PassivePerception { get; set; }

    [ObservableProperty]
    public partial int MaxHp { get; set; }

    public bool CanAccept => CharacterName.Trim().Length > 0;

    /// <summary>Why the form cannot be saved; empty when it can.</summary>
    public string Problem => CanAccept ? "" : NoName;

    /// <summary>A new character with 1.x's numbers: level 1, armor class 10, initiative +0, max HP 10, passive perception 10.</summary>
    public static PlayerCharacter NewCharacter() =>
        new() { Name = "", Level = MinLevel, ArmorClass = 10, InitiativeBonus = 0, MaxHp = 10, PassivePerception = 10 };

    /// <summary>The character as it will be saved: the name trimmed, the numbers within what 1.x took.</summary>
    public PlayerCharacter ToCharacter()
    {
        PlayerCharacter character = Copies.Of(_loaded);
        character.Name = CharacterName.Trim();
        character.Level = Math.Clamp(Level, MinLevel, MaxLevel);
        character.ArmorClass = Math.Clamp(ArmorClass, MinNumber, MaxNumber);
        character.InitiativeBonus = Math.Clamp(InitiativeBonus, MinNumber, MaxNumber);
        character.PassivePerception = Math.Clamp(PassivePerception, MinNumber, MaxNumber);
        character.MaxHp = Math.Clamp(MaxHp, 0, MaxNumber);
        return character;
    }
}

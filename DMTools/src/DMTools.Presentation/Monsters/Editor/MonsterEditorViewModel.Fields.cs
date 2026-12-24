using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Monsters.Editor;

// The fields of the editor and their suggestions.
public sealed partial class MonsterEditorViewModel
{
    private static readonly string[] AttackAbilities = ["", .. Abilities.All.Select(ability => ability.Abbreviation)];

    /// <summary>The properties that show the editor's state: they change because of edits, they are not edits.</summary>
    private static readonly HashSet<string> StateProperties =
    [
        nameof(Title), nameof(IsNew), nameof(IsDirty), nameof(Problems), nameof(PreviewHtml), nameof(AbilityScores),
        nameof(Skills), nameof(SizeChoices), nameof(TypeChoices), nameof(SubtypeChoices), nameof(AlignmentChoices),
        nameof(ChallengeRatingChoices),
    ];

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Size { get; set; }

    [ObservableProperty]
    public partial string Type { get; set; }

    [ObservableProperty]
    public partial string Subtype { get; set; }

    [ObservableProperty]
    public partial string Alignment { get; set; }

    [ObservableProperty]
    public partial int HitPoints { get; set; }

    /// <summary>"2d6", "18d10 + 36".</summary>
    [ObservableProperty]
    public partial string HitDice { get; set; }

    [ObservableProperty]
    public partial ChallengeRatingChoice? ChallengeRating { get; set; }

    /// <summary>0: the one of the challenge rating.</summary>
    [ObservableProperty]
    public partial int ProficiencyBonus { get; set; }

    /// <summary>"Common, Draconic": free text.</summary>
    [ObservableProperty]
    public partial string Languages { get; set; }

    /// <summary>"Charmed, Frightened": free text.</summary>
    [ObservableProperty]
    public partial string ConditionImmunities { get; set; }

    /// <summary>0: the usual 3.</summary>
    [ObservableProperty]
    public partial int LegendaryActionCount { get; set; }

    [ObservableProperty]
    public partial string LairActionsIntro { get; set; }

    /// <summary>One effect per line.</summary>
    [ObservableProperty]
    public partial string RegionalEffects { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<AbilityScoreRow> AbilityScores { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<SkillRow> Skills { get; private set; }

    public EditableList<ArmorClassRow> ArmorClasses { get; }

    public EditableList<SpeedRow> Speeds { get; }

    public EditableList<SenseRow> Senses { get; }

    public EditableList<DamageModifierRow> DamageModifiers { get; }

    public EditableList<TraitRow> Traits { get; }

    public EditableList<ActionRow> Actions { get; }

    /// <summary>Not saved yet (a new monster, or a copy).</summary>
    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    /// <summary>There are changes that are not saved.</summary>
    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    /// <summary>What stops the monster from being saved; empty when it can be.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Problems { get; private set; }

    /// <summary>The stat block as edited, as an HTML page.</summary>
    [ObservableProperty]
    public partial string PreviewHtml { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> SizeChoices { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> TypeChoices { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> SubtypeChoices { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> AlignmentChoices { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<ChallengeRatingChoice> ChallengeRatingChoices { get; private set; }

    public static IReadOnlyList<string> SpeedTypeChoices => SpeedTypes.All;

    public static IReadOnlyList<string> SenseTypeChoices => SenseTypes.All;

    public static IReadOnlyList<string> DamageTypeChoices => DamageTypes.All;

    public static IReadOnlyList<string> DamageModifierTypeChoices => DamageModifierTypes.All;

    public static IReadOnlyList<string> AttackAbilityChoices => AttackAbilities;

    private static bool IsStateProperty(string propertyName) => StateProperties.Contains(propertyName);

    private void InitializeFields()
    {
        _loading = true;
        Name = Size = Type = Subtype = Alignment = HitDice = Languages = ConditionImmunities = "";
        LairActionsIntro = RegionalEffects = PreviewHtml = "";
        AbilityScores = [];
        Skills = [];
        Problems = [];
        SizeChoices = TypeChoices = SubtypeChoices = AlignmentChoices = [];
        ChallengeRatingChoices = [];
        _loading = false;
    }

    private void LoadChoices(Monster monster)
    {
        SizeChoices = Choices.With(MonsterSizes.All, monster.Size);
        TypeChoices = Choices.With(_monsterTypes.GetTypes().Select(type => type.Name).Order(StringComparer.OrdinalIgnoreCase), monster.Type);
        SubtypeChoices = Choices.With(_monsterTypes.GetSubtypes().Select(subtype => subtype.Name).Order(StringComparer.OrdinalIgnoreCase), monster.Subtype);
        AlignmentChoices = Choices.With(Alignments.All, monster.Alignment);
        ChallengeRatingChoices = ChallengeRatingChoice.With(monster.ChallengeRating);
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Presentation.Books;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Classes;

/// <summary>The fields of the class editor, its choices and its state.</summary>
public sealed partial class ClassEditorViewModel
{
    public const int GeneralTab = 0;
    public const int TableTab = 1;
    public const int FeaturesTab = 2;

    /// <summary>The usual hit dice; another number can be typed.</summary>
    public static IReadOnlyList<string> HitDieChoices { get; } = ["d6", "d8", "d10", "d12"];

    /// <summary>The spellcasting abilities; empty for a class that casts no spells.</summary>
    public static IReadOnlyList<string> AbilityChoices { get; } = ["", "Intelligence", "Wisdom", "Charisma", "Strength", "Dexterity", "Constitution"];

    /// <summary>Full (wizard), 1/2 (paladin), 1/3 (eldritch knight), Pact (warlock); empty for none.</summary>
    public static IReadOnlyList<string> ProgressionChoices { get; } = ["", "Full", "1/2", "1/3", "Pact"];

    /// <summary>How to write the texts of a class so they print properly.</summary>
    public static IReadOnlyList<string> Guide { get; } =
    [
        "One paragraph per line. A line \u201C## Title\u201D starts a section, \u201C### Title\u201D a smaller one.",
        "Titles: start a line with a short title and a period, e.g. \u201CRage. In battle, you fight with primal ferocity.\u201D",
        "Lists: start each line with \u201C• \u201D (Bullet button). Tables: cells separated by \u201C | \u201D (Table button).",
        "Sidebar: \u201CSidebar: Title\u201D, then its lines up to a blank line. Quote: \u201C> \u201D, then \u201C> — author\u201D.",
        "Spells and book titles between asterisks: *fireball* prints in italics (Italic button).",
    ];

    /// <summary>A subclass is edited (else a class).</summary>
    [ObservableProperty]
    public partial bool IsSubclass { get; private set; }

    [ObservableProperty]
    public partial string EntryName { get; set; }

    /// <summary>A subclass's short name ("Berserker"); its name when left empty.</summary>
    [ObservableProperty]
    public partial string ShortName { get; set; }

    /// <summary>A book code (PHB, XGE...) or anything; "Homebrew" when left empty.</summary>
    [ObservableProperty]
    public partial string Source { get; set; }

    /// <summary>"d10"; the number is what counts; empty for a class without a hit die.</summary>
    [ObservableProperty]
    public partial string HitDie { get; set; }

    /// <summary>"Primal Path".</summary>
    [ObservableProperty]
    public partial string SubclassTitle { get; set; }

    [ObservableProperty]
    public partial string SavingThrows { get; set; }

    [ObservableProperty]
    public partial string ArmorProficiencies { get; set; }

    [ObservableProperty]
    public partial string WeaponProficiencies { get; set; }

    [ObservableProperty]
    public partial string ToolProficiencies { get; set; }

    /// <summary>"Choose 2 from Athletics, Perception...".</summary>
    [ObservableProperty]
    public partial string Skills { get; set; }

    [ObservableProperty]
    public partial string SpellcastingAbility { get; set; }

    [ObservableProperty]
    public partial string CasterProgression { get; set; }

    /// <summary>A class's starting equipment (printed as book text: bullets, options).</summary>
    public FormattedText StartingEquipment { get; } = new();

    /// <summary>A class's multiclassing rules (printed as book text).</summary>
    public FormattedText Multiclassing { get; } = new();

    public FormattedText Description { get; } = new();

    /// <summary>A subclass's class: "Barbarian (PHB)".</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ClassOption> ClassChoices { get; private set; }

    [ObservableProperty]
    public partial ClassOption? SelectedClass { get; set; }

    /// <summary>Every source of the classes and subclasses, with "Homebrew".</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> SourceChoices { get; private set; }

    public ClassTableEditor Table { get; }

    /// <summary>The features, kept in level order.</summary>
    public ObservableCollection<FeatureRow> Features { get; } = [];

    [ObservableProperty]
    public partial FeatureRow? SelectedFeature { get; set; }

    /// <summary>General, table or features: the preview shows the part of the open tab.</summary>
    [ObservableProperty]
    public partial int SelectedTab { get; set; }

    /// <summary>"CLASS TABLE", or "EXTRA TABLE COLUMNS" for a subclass.</summary>
    public string TableTabTitle => IsSubclass ? "EXTRA TABLE COLUMNS" : "CLASS TABLE";

    public LivePreview Preview { get; }

    [ObservableProperty]
    public partial PrintChecks Checks { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial bool IsGuideVisible { get; set; }
}

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Classes;

/// <summary>A feature of the class editor: its level (1 to 20), name, description and whether the subclass grants features then.</summary>
public sealed partial class FeatureRow : ObservableObject
{
    public const string DefaultName = "Feature";

    public FeatureRow(ClassFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        Level = feature.Level;
        Name = feature.Name;
        Description.Text = feature.Description;
        GainsSubclassFeature = feature.GainsSubclassFeature;
        Description.TextChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Anything of the feature changed.</summary>
    public event EventHandler? Changed;

    /// <summary>The level it is gained at: a value out of 1 to 20 is brought back in range.</summary>
    [ObservableProperty]
    public partial int Level { get; set; }

    [ObservableProperty]
    public partial string Name { get; set; }

    public FormattedText Description { get; } = new();

    /// <summary>For a class: the subclass grants its features at this level.</summary>
    [ObservableProperty]
    public partial bool GainsSubclassFeature { get; set; }

    /// <summary>"3rd".</summary>
    public string LevelText => Ordinal.Of(Level);

    /// <summary>The feature to store, trimmed: a name left empty is "Feature".</summary>
    public ClassFeature ToFeature() => new()
    {
        Level = Level,
        Name = string.IsNullOrWhiteSpace(Name) ? DefaultName : Name.Trim(),
        Description = Description.Text.Trim(),
        GainsSubclassFeature = GainsSubclassFeature,
    };

    /// <summary>The feature as typed, for comparing with what was loaded.</summary>
    public ClassFeature AsTyped() => new() { Level = Level, Name = Name, Description = Description.Text, GainsSubclassFeature = GainsSubclassFeature };

    partial void OnLevelChanged(int value)
    {
        int inRange = Math.Clamp(value, 1, ClassTableColumn.Levels);
        if (inRange != value)
        {
            Level = inRange;
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(Level))
        {
            OnPropertyChanged(nameof(LevelText));
        }

        if (e.PropertyName is nameof(Level) or nameof(Name) or nameof(GainsSubclassFeature))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}

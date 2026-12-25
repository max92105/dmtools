using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using DMTools.App.Controls;

namespace DMTools.App.Views.Monsters;

/// <summary>The monsters to choose from; a double click or Enter on one runs <see cref="ChooseCommand"/> (Add).</summary>
internal sealed partial class MonsterPickerView : UserControl
{
    public static readonly StyledProperty<ICommand?> ChooseCommandProperty = AvaloniaProperty.Register<MonsterPickerView, ICommand?>(nameof(ChooseCommand));

    public MonsterPickerView()
    {
        InitializeComponent();
        ListKeys.Attach(MonsterList, () => ChooseCommand, () => null);
    }

    /// <summary>What a double click or Enter on a monster does.</summary>
    public ICommand? ChooseCommand
    {
        get => GetValue(ChooseCommandProperty);
        set => SetValue(ChooseCommandProperty, value);
    }
}

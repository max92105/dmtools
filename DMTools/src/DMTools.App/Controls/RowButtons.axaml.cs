using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DMTools.Presentation.Editing;

namespace DMTools.App.Controls;

/// <summary>Move up, move down and remove, for the row this control sits in (its data context).</summary>
internal sealed partial class RowButtons : UserControl
{
    public static readonly StyledProperty<IEditableRows?> RowsProperty = AvaloniaProperty.Register<RowButtons, IEditableRows?>(nameof(Rows));

    public RowButtons() => InitializeComponent();

    /// <summary>The list the row belongs to.</summary>
    public IEditableRows? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    private void MoveUp(object? sender, RoutedEventArgs e) => Rows?.MoveRowUpCommand.Execute(DataContext);

    private void MoveDown(object? sender, RoutedEventArgs e) => Rows?.MoveRowDownCommand.Execute(DataContext);

    private void Remove(object? sender, RoutedEventArgs e) => Rows?.RemoveRowCommand.Execute(DataContext);
}

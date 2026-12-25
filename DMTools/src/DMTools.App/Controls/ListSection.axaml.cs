using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DMTools.Presentation.Editing;

namespace DMTools.App.Controls;

/// <summary>
/// An editor's section for one list (armor classes, speeds, actions...), written once for all of them. A row added with
/// its button gets the focus.
/// </summary>
internal sealed partial class ListSection : UserControl
{
    public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<ListSection, string>(nameof(Title), "");

    public static readonly StyledProperty<string> AddTextProperty = AvaloniaProperty.Register<ListSection, string>(nameof(AddText), "+ Add");

    public static readonly StyledProperty<IEditableRows?> RowsProperty = AvaloniaProperty.Register<ListSection, IEditableRows?>(nameof(Rows));

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvaloniaProperty.Register<ListSection, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvaloniaProperty.Register<ListSection, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<object?> ExtraButtonProperty = AvaloniaProperty.Register<ListSection, object?>(nameof(ExtraButton));

    public ListSection() => InitializeComponent();

    /// <summary>A button beside the adding one ("+ From library"); null for none.</summary>
    public object? ExtraButton
    {
        get => GetValue(ExtraButtonProperty);
        set => SetValue(ExtraButtonProperty, value);
    }

    /// <summary>"ARMOR CLASS".</summary>
    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>"+ Add speed".</summary>
    public string AddText
    {
        get => GetValue(AddTextProperty);
        set => SetValue(AddTextProperty, value);
    }

    /// <summary>The list's commands (its rows' buttons use them through <see cref="RowButtons"/>).</summary>
    public IEditableRows? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>How a row looks.</summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RowsProperty)
        {
            if (change.OldValue is IEditableRows oldRows)
            {
                oldRows.PropertyChanged -= OnRowsChanged;
            }

            if (change.NewValue is IEditableRows newRows)
            {
                newRows.PropertyChanged += OnRowsChanged;
            }
        }
    }

    private void OnRowsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IEditableRows.AddedRow) && Rows?.AddedRow is { } row)
        {
            // The row's controls exist after the next layout.
            Dispatcher.UIThread.Post(() => FocusFirstField(row), DispatcherPriority.Background);
        }
    }

    private void FocusFirstField(object row) =>
        RowItems.ContainerFromItem(row)?.GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(control => control is TextBox or ComboBox or NumericUpDown)?.Focus();
}

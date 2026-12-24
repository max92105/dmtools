using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DMTools.Presentation.Editing;

namespace DMTools.App.Controls;

/// <summary>An editor's section for one list (armor classes, speeds, actions...), written once for all of them.</summary>
internal sealed partial class ListSection : UserControl
{
    public static readonly StyledProperty<string> TitleProperty = AvaloniaProperty.Register<ListSection, string>(nameof(Title), "");

    public static readonly StyledProperty<string> AddTextProperty = AvaloniaProperty.Register<ListSection, string>(nameof(AddText), "+ Add");

    public static readonly StyledProperty<IEditableRows?> RowsProperty = AvaloniaProperty.Register<ListSection, IEditableRows?>(nameof(Rows));

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvaloniaProperty.Register<ListSection, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvaloniaProperty.Register<ListSection, IDataTemplate?>(nameof(ItemTemplate));

    public ListSection() => InitializeComponent();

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
}

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DMTools.App.Controls;
using DMTools.Presentation.Classes;

namespace DMTools.App.Views.Classes;

/// <summary>
/// The classes and subclasses. Choosing the class shown again, while one of its subclasses is shown, shows the class (a
/// list does not report the same selection twice). A double click or Enter edits, the Delete key deletes: in the classes
/// list the class, in the subclasses list the subclass.
/// </summary>
internal sealed partial class ClassesView : UserControl
{
    public ClassesView()
    {
        InitializeComponent();
        ClassList.AddHandler(PointerReleasedEvent, OnClassClicked, RoutingStrategies.Bubble, handledEventsToo: true);
        ListKeys.Attach(ClassList, () => Page?.EditClassCommand, () => Page?.DeleteClassCommand);
        ListKeys.Attach(SubclassList, () => Page?.EditCommand, () => Page?.DeleteCommand);
    }

    private ClassesViewModel? Page => DataContext as ClassesViewModel;

    private void OnClassClicked(object? sender, PointerReleasedEventArgs e)
    {
        if (Page is { SelectedSubclass: not null } classes
            && (e.Source as Control)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext == classes.SelectedClass)
        {
            classes.ShowClassCommand.Execute(null);
        }
    }
}

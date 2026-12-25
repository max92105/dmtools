namespace DMTools.Presentation.Dialogs;

/// <summary>A form that needs room (a list to choose from): its dialog has this size and may be resized.</summary>
public interface ISizedDialogForm : IDialogForm
{
    double Width { get; }

    double Height { get; }
}

using Avalonia.Controls;

namespace DMTools.App.Controls;

/// <summary>The progress of a page's PDF export (its data context is the page's BookPdfExport).</summary>
internal sealed partial class ExportProgressView : UserControl
{
    public ExportProgressView() => InitializeComponent();
}

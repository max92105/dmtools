using System.Windows;

namespace DMTools.Pages
{
    /// <summary>Asks for the title, footer and introduction of a book-style PDF export.</summary>
    public partial class BookExportWindow : DMTools.Helpers.DarkWindow
    {
        public string BookTitle { get; private set; }
        public string Footer { get; private set; }
        public string Intro { get; private set; }

        /// <summary>True when the optional scope check box (e.g. "Only the Elf traits") is ticked.</summary>
        public bool ScopeChecked { get; private set; }

        /// <param name="summary">What will be exported, e.g. "37 feats, in alphabetical order".</param>
        /// <param name="defaultIntro">Introduction filled in, which the user can change or clear.</param>
        /// <param name="scopeLabel">Text of an optional check box that changes what is exported; null to hide it.</param>
        /// <param name="defaultFooter">Footer filled in; the title when null.</param>
        /// <param name="scopeChecked">Whether the scope check box starts ticked.</param>
        public BookExportWindow(string defaultTitle, string summary, string defaultIntro = null, string scopeLabel = null,
            string defaultFooter = null, bool scopeChecked = false)
        {
            InitializeComponent();
            txtTitle.Text = defaultTitle;
            txtFooter.Text = defaultFooter ?? defaultTitle;
            tbSummary.Text = summary;
            txtIntro.Text = defaultIntro ?? "";
            if (scopeLabel != null)
            {
                chkScope.Content = scopeLabel;
                chkScope.IsChecked = scopeChecked;
                chkScope.Visibility = Visibility.Visible;
            }
            Loaded += (s, e) => { txtTitle.Focus(); txtTitle.SelectAll(); };
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            string title = (txtTitle.Text ?? "").Trim();
            if (title.Length == 0)
            {
                MessageBox.Show("The document needs a title.", "Export to PDF", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTitle.Focus();
                return;
            }

            BookTitle = title;
            Footer = (txtFooter.Text ?? "").Trim();
            Intro = (txtIntro.Text ?? "").Trim();
            ScopeChecked = chkScope.IsChecked == true;
            DialogResult = true;
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

using System.Windows;

namespace DMTools.Pages
{
    /// <summary>Creates or renames a race of the Race Points system.</summary>
    public partial class RaceEditWindow : DMTools.Helpers.DarkWindow
    {
        public string RaceName { get; private set; }
        public string RaceDescription { get; private set; }

        /// <param name="name">Current name, or null to create a race.</param>
        public RaceEditWindow(string name, string description)
        {
            InitializeComponent();
            Title = tbHeader.Text = name == null ? "New Race" : "Edit Race — " + name;
            txtName.Text = name;
            txtDescription.Text = description;
            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); };
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = (txtName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("The race needs a name.", "Race", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }
            RaceName = name;
            string description = (txtDescription.Text ?? "").Trim();
            RaceDescription = description.Length == 0 ? null : description;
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

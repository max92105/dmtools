using Data.Objects;
using DMTools.Helpers;
using System.Windows;
using System.Windows.Controls;

namespace DMTools.Pages
{
    /// <summary>Creates or edits a house rule, with a live preview of the text.</summary>
    public partial class HouseRuleEditWindow : DMTools.Helpers.DarkWindow
    {
        public string RuleTitle { get; private set; }
        public string RuleContent { get; private set; }

        /// <param name="rule">Rule to edit, or null to create one.</param>
        public HouseRuleEditWindow(HouseRule rule)
        {
            InitializeComponent();
            Title = tbHeader.Text = rule == null ? "New House Rule" : "Edit House Rule — " + rule.Title;
            txtTitle.Text = rule?.Title;
            txtContent.Text = rule?.Content ?? "";
            Loaded += (s, e) => { txtTitle.Focus(); txtTitle.SelectAll(); };
        }

        private void txtContent_TextChanged(object sender, TextChangedEventArgs e)
        {
            spPreview.Children.Clear();
            RuleTextRenderer.Render(txtContent.Text, spPreview);
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string title = (txtTitle.Text ?? "").Trim();
            if (title.Length == 0)
            {
                MessageBox.Show("The rule needs a title.", "House rule", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTitle.Focus();
                return;
            }
            RuleTitle = title;
            RuleContent = txtContent.Text ?? "";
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

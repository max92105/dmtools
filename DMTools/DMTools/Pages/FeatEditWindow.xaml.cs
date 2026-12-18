using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace DMTools.Pages
{
    /// <summary>Creates or edits a feat.</summary>
    public partial class FeatEditWindow : DMTools.Helpers.DarkWindow
    {
        public const string Homebrew = "Homebrew";

        private readonly Feat _original;

        /// <summary>The saved feat (a new object; the caller applies it). Null when cancelled.</summary>
        public Feat Result { get; private set; }

        /// <param name="feat">Feat to edit, or null to create one.</param>
        /// <param name="asHomebrewCopy">Create a new homebrew feat filled from <paramref name="feat"/> (which is left unchanged).</param>
        public FeatEditWindow(Feat feat, IEnumerable<string> sources, bool asHomebrewCopy = false)
        {
            InitializeComponent();
            _original = asHomebrewCopy ? null : feat;

            cboSource.ItemsSource = sources.Concat(new[] { Homebrew })
                .Where(s => !string.IsNullOrEmpty(s)).Distinct().OrderBy(s => s).ToList();

            if (feat == null)
            {
                Title = tbHeader.Text = "New Feat";
                cboSource.Text = Homebrew;
            }
            else
            {
                Title = tbHeader.Text = asHomebrewCopy ? "New Homebrew Feat (from " + feat.Name + ")" : "Edit Feat";
                txtName.Text = feat.Name;
                cboSource.Text = asHomebrewCopy ? Homebrew : feat.Source;
                txtPrerequisite.Text = feat.Prerequisite;
                txtAbility.Text = feat.AbilityIncrease;
                txtDescription.Text = feat.Description;
            }

            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); };
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = (txtName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("The feat needs a name.", "Feat", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }

            Result = new Feat
            {
                Id = _original?.Id ?? Guid.NewGuid(),
                Name = name,
                Source = NullIfEmpty(cboSource.Text) ?? Homebrew,
                Prerequisite = NullIfEmpty(txtPrerequisite.Text),
                AbilityIncrease = NullIfEmpty(txtAbility.Text),
                Description = NullIfEmpty(txtDescription.Text),
            };

            DialogResult = true;
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static string NullIfEmpty(string s)
        {
            s = (s ?? "").Trim();
            return s.Length == 0 ? null : s;
        }
    }
}

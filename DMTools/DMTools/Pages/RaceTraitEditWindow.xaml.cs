using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace DMTools.Pages
{
    /// <summary>Creates or edits a Race Points trait.</summary>
    public partial class RaceTraitEditWindow : DMTools.Helpers.DarkWindow
    {
        private readonly RaceTrait _original;

        /// <summary>The saved trait (a new object; the caller stores it). Null when cancelled.</summary>
        public RaceTrait Result { get; private set; }

        /// <param name="trait">Trait to edit, or null to create one.</param>
        /// <param name="races">Race id → name; Guid.Empty is the common traits.</param>
        public RaceTraitEditWindow(RaceTrait trait, IList<KeyValuePair<Guid, string>> races, Guid raceId)
        {
            InitializeComponent();
            _original = trait;
            Title = tbHeader.Text = trait == null ? "New Trait" : "Edit Trait — " + trait.Name;

            cboRace.ItemsSource = races;
            cboRace.SelectedItem = races.FirstOrDefault(r => r.Key == raceId);
            if (cboRace.SelectedIndex < 0) cboRace.SelectedIndex = 0;

            txtName.Text = trait?.Name;
            txtCost.Text = (trait?.Cost ?? 2).ToString();
            txtDescription.Text = trait?.Description;
            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); };
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string name = (txtName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("The trait needs a name.", "Trait", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }
            if (!int.TryParse((txtCost.Text ?? "").Trim().Replace("+", ""), out int cost))
            {
                MessageBox.Show("The cost must be a whole number of Race Points (e.g. 3, or -2 for a drawback).", "Trait",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtCost.Focus();
                return;
            }

            Result = new RaceTrait
            {
                Id = _original?.Id ?? Guid.NewGuid(),
                RaceId = ((KeyValuePair<Guid, string>)cboRace.SelectedItem).Key,
                Name = name,
                Cost = cost,
                Description = (txtDescription.Text ?? "").Trim(),
                SortOrder = _original?.SortOrder ?? 0,
            };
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

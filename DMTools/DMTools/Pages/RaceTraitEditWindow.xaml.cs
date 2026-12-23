using Data.Objects;
using DMTools.Helpers.Book;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DMTools.Pages
{
    /// <summary>
    /// Creates or edits a Race Points trait. A live preview shows the trait's row in its race's table as the PDF
    /// export prints it, with wording problems; the text is tidied on save.
    /// </summary>
    public partial class RaceTraitEditWindow : DMTools.Helpers.DarkWindow
    {
        private readonly RaceTrait _original;
        private readonly IList<Race> _races;
        private readonly BookPreview _preview;

        /// <summary>The saved trait (a new object; the caller stores it). Null when cancelled.</summary>
        public RaceTrait Result { get; private set; }

        /// <param name="trait">Trait to edit, or null to create one.</param>
        /// <param name="races">Race id → name; Guid.Empty is the common traits.</param>
        /// <param name="raceDetails">The races, for the header of the preview (name and description).</param>
        public RaceTraitEditWindow(RaceTrait trait, IList<KeyValuePair<Guid, string>> races, Guid raceId, IList<Race> raceDetails = null)
        {
            InitializeComponent();
            _original = trait;
            _races = raceDetails ?? new List<Race>();
            Title = tbHeader.Text = trait == null ? "New Trait" : "Edit Trait — " + trait.Name;

            // Items that show their name: the combo box style ignores DisplayMemberPath in its selection box.
            var choices = races.Select(r => new RaceChoice(r.Key, r.Value)).ToList();
            cboRace.ItemsSource = choices;
            cboRace.SelectedItem = choices.FirstOrDefault(r => r.Id == raceId);
            if (cboRace.SelectedIndex < 0) cboRace.SelectedIndex = 0;

            txtName.Text = trait?.Name;
            txtCost.Text = (trait?.Cost ?? 2).ToString();
            txtDescription.Text = trait?.Description;

            _preview = new BookPreview(gridPreview, tbPreviewMessage, PreviewHtml);
            _preview.Refreshing += UpdateChecks;
            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); _preview.Start(); };
            Closed += (s, e) => _preview.Dispose();
        }

        // ── Preview ──────────────────────────────────────────────────────────

        private void Field_Changed(object sender, TextChangedEventArgs e) => _preview?.Schedule();

        private void cboRace_SelectionChanged(object sender, SelectionChangedEventArgs e) => _preview?.Schedule();

        private Guid SelectedRaceId => (cboRace.SelectedItem as RaceChoice)?.Id ?? Guid.Empty;

        private class RaceChoice
        {
            public RaceChoice(Guid id, string name) { Id = id; Name = name; }
            public Guid Id { get; }
            public string Name { get; }
            public override string ToString() => Name;
        }

        /// <summary>The race's header, then the table with this trait's row.</summary>
        private string PreviewHtml()
        {
            var trait = CurrentTrait() ?? new RaceTrait();
            if (string.IsNullOrWhiteSpace(trait.Name)) trait.Name = "Trait Name";
            var race = _races.FirstOrDefault(r => r.Id == SelectedRaceId);
            string title = race == null ? RaceBookExporter.CommonTitle : race.Name + " Traits";
            return string.Join("\n", RaceBookExporter.SectionBlocks(race, title, new[] { trait }));
        }

        private void UpdateChecks()
        {
            var problems = new List<string>();
            if (!TryCost(out _)) problems.Add("The cost must be a whole number of Race Points, e.g. 3, or -2 for a drawback.");
            problems.AddRange(RaceBookExporter.Check(new RaceTrait { Description = FeatTextCleaner.Description(txtDescription.Text) }));
            icChecks.ItemsSource = problems;
            tbChecksOk.Visibility = problems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>The trait as typed, tidied the way Save tidies it (the cost is 0 while it isn't a number).</summary>
        private RaceTrait CurrentTrait()
        {
            TryCost(out int cost);
            string description = FeatTextCleaner.Description(txtDescription.Text);
            return new RaceTrait
            {
                Id = _original?.Id ?? Guid.NewGuid(),
                RaceId = SelectedRaceId,
                Name = FeatTextCleaner.Name(txtName.Text),
                Cost = cost,
                // One table cell: the lines become one paragraph.
                Description = description == null ? null : RaceBookExporter.Effect(description),
                SortOrder = _original?.SortOrder ?? 0,
            };
        }

        /// <summary>Accepts "3", "+3", "-2" and "−2" (a typographic minus).</summary>
        private bool TryCost(out int cost)
            => int.TryParse((txtCost.Text ?? "").Trim().Replace("+", "").Replace('\u2212', '-'), out cost);

        // ── Save ─────────────────────────────────────────────────────────────

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var trait = CurrentTrait();
            if (string.IsNullOrEmpty(trait.Name))
            {
                MessageBox.Show("The trait needs a name.", "Trait", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }
            if (!TryCost(out _))
            {
                MessageBox.Show("The cost must be a whole number of Race Points (e.g. 3, or -2 for a drawback).", "Trait",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtCost.Focus();
                return;
            }

            // The joined lines are what prints, so that note isn't a reason to ask.
            var problems = RaceBookExporter.Check(new RaceTrait { Description = FeatTextCleaner.Description(txtDescription.Text) })
                .Where(p => !p.StartsWith("The effect is on several lines")).ToList();
            if (problems.Count > 0 &&
                MessageBox.Show("This trait may not print the way you mean:\n\n• " + string.Join("\n• ", problems) + "\n\nSave it anyway?",
                    "Trait", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            Result = trait;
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

using Data.Objects;
using DMTools.Core.Books;
using DMTools.Helpers;
using DMTools.Helpers.Book;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DMTools.Pages
{
    /// <summary>Creates or renames a race of the Race Points system, with a live preview of its section of the PDF.</summary>
    public partial class RaceEditWindow : DMTools.Helpers.DarkWindow
    {
        private readonly List<RaceTrait> _traits;
        private readonly BookPreview _preview;

        public string RaceName { get; private set; }
        public string RaceDescription { get; private set; }

        /// <param name="name">Current name, or null to create a race.</param>
        /// <param name="traits">The race's traits, shown in the preview.</param>
        public RaceEditWindow(string name, string description, IEnumerable<RaceTrait> traits = null)
        {
            InitializeComponent();
            _traits = (traits ?? Enumerable.Empty<RaceTrait>()).ToList();
            Title = tbHeader.Text = name == null ? "New Race" : "Edit Race — " + name;
            txtName.Text = name;
            txtDescription.Text = description;

            _preview = new BookPreview(gridPreview, tbPreviewMessage, PreviewHtml);
            _preview.Refreshing += UpdateChecks;
            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); _preview.Start(); };
            Closed += (s, e) => _preview.Dispose();
        }

        private void Field_Changed(object sender, TextChangedEventArgs e) => _preview?.Schedule();

        private Race CurrentRace() => new Race
        {
            Name = EntryTextCleaner.Name(txtName.Text),
            Description = EntryTextCleaner.Description(txtDescription.Text),
        };

        private string PreviewHtml()
        {
            var race = CurrentRace();
            if (string.IsNullOrEmpty(race.Name)) race.Name = "Race";
            return string.Join("\n", RaceBook.SectionBlocks(new RaceBookSection(LegacyCopies.Of(race), LegacyCopies.Of(_traits))));
        }

        private void UpdateChecks()
        {
            var problems = StyleHints.Check(txtDescription.Text).ToList();
            if (EntryTextCleaner.Name(txtName.Text).Length == 0) problems.Insert(0, "The race needs a name.");
            icChecks.ItemsSource = problems;
            tbChecksOk.Visibility = problems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var race = CurrentRace();
            if (string.IsNullOrEmpty(race.Name))
            {
                MessageBox.Show("The race needs a name.", "Race", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }
            RaceName = race.Name;
            RaceDescription = race.Description;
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

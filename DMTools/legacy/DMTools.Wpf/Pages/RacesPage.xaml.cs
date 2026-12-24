using Controllers.Controllers;
using Data.Objects;
using DMTools.Helpers;
using DMTools.Core.Books;
using DMTools.Helpers.Book;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DMTools.Pages
{
    /// <summary>
    /// Race Points: the common traits and the traits of each race, with their cost. Create, edit and delete
    /// races and traits.
    /// </summary>
    public partial class RacesPage : Page
    {
        public const string CommonName = "Common Traits";
        private static readonly string[] SortOptions = { "Book order", "Name", "Cost" };

        private List<Race> _races = new List<Race>();
        private List<RaceTrait> _traits = new List<RaceTrait>();
        private Guid? _selectedRaceId; // Guid.Empty = common traits
        private bool _loaded;

        public RacesPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            cmbSort.ItemsSource = SortOptions;
            cmbSort.SelectedIndex = 0;
            _loaded = true;
            Reload(Guid.Empty);
        }

        private void Reload(Guid? selectRace = null)
        {
            try
            {
                _races = RacesDataController.LoadRaces();
                _traits = RacesDataController.LoadTraits();
                if (selectRace.HasValue) _selectedRaceId = selectRace;
                RefreshRaces();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string RaceName(Guid raceId) => raceId == Guid.Empty ? "Common" : _races.FirstOrDefault(r => r.Id == raceId)?.Name ?? "?";

        // ── Races ────────────────────────────────────────────────────────────

        private void RefreshRaces()
        {
            var entries = new List<RaceEntry> { new RaceEntry(null, CommonName, _traits.Count(t => t.RaceId == Guid.Empty)) };
            entries.AddRange(_races.Select(r => new RaceEntry(r, r.Name, _traits.Count(t => t.RaceId == r.Id))));
            lbRaces.ItemsSource = entries;
            lbRaces.SelectedItem = entries.FirstOrDefault(e => e.Id == _selectedRaceId) ?? entries[0];
        }

        private RaceEntry SelectedEntry => lbRaces.SelectedItem as RaceEntry;

        private void lbRaces_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var entry = SelectedEntry;
            if (entry == null) return;
            _selectedRaceId = entry.Id;
            tbRaceTitle.Text = entry.IsCommon ? CommonName + " — available to all" : entry.Name + " Traits";
            tbRaceDescription.Text = entry.Race?.Description ?? "";
            tbRaceDescription.Visibility = string.IsNullOrEmpty(tbRaceDescription.Text) ? Visibility.Collapsed : Visibility.Visible;
            btnEditRace.IsEnabled = btnDeleteRace.IsEnabled = !entry.IsCommon;
            RefreshTraits();
        }

        private void btnNewRace_Click(object sender, RoutedEventArgs e) => EditRace(null);

        private void btnEditRace_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedEntry?.Race != null) EditRace(SelectedEntry.Race);
        }

        private void EditRace(Race existing)
        {
            try
            {
                var window = new RaceEditWindow(existing?.Name, existing?.Description,
                    existing == null ? null : _traits.Where(t => t.RaceId == existing.Id).OrderBy(t => t.SortOrder)) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() != true) return;

                var race = existing ?? new Race { Id = Guid.NewGuid(), SortOrder = _races.Count == 0 ? 0 : _races.Max(r => r.SortOrder) + 1 };
                race.Name = window.RaceName;
                race.Description = window.RaceDescription;
                RacesDataController.SaveRace(race);
                Reload(race.Id);
                NotificationHelper.NewNotification("Race", $"{race.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnDeleteRace_Click(object sender, RoutedEventArgs e)
        {
            var race = SelectedEntry?.Race;
            if (race == null) return;
            int count = _traits.Count(t => t.RaceId == race.Id);
            if (MessageBox.Show($"Delete the race \"{race.Name}\"" + (count > 0 ? $" and its {count} trait{(count == 1 ? "" : "s")}" : "") + "?",
                    "Delete race", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            RacesDataController.DeleteRace(race.Id);
            Reload(Guid.Empty);
        }

        // ── Traits ───────────────────────────────────────────────────────────

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (_loaded) RefreshTraits();
        }

        /// <summary>The selected race's traits; while searching, the matching traits of every race.</summary>
        private void RefreshTraits()
        {
            string search = (txtSearch.Text ?? "").Trim();
            bool global = search.Length > 0;
            var traits = global
                ? _traits.Where(t => (t.Name ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     (t.Description ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                : _traits.Where(t => t.RaceId == (_selectedRaceId ?? Guid.Empty));

            switch (cmbSort.SelectedIndex)
            {
                case 1: traits = traits.OrderBy(t => t.Name); break;
                case 2: traits = traits.OrderBy(t => t.Cost).ThenBy(t => t.Name); break;
                default: traits = global ? traits.OrderBy(t => RaceOrder(t.RaceId)).ThenBy(t => t.SortOrder) : traits.OrderBy(t => t.SortOrder); break;
            }

            var views = traits.Select(t => new TraitView(t, RaceName(t.RaceId), global)).ToList();
            lbTraits.ItemsSource = views;
            if (global) tbRaceTitle.Text = $"{views.Count} trait{(views.Count == 1 ? "" : "s")} matching \"{search}\"";
            else if (SelectedEntry != null) tbRaceTitle.Text = SelectedEntry.IsCommon ? CommonName + " — available to all" : SelectedEntry.Name + " Traits";

            tbNoTraits.Visibility = views.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            tbNoTraits.Text = global ? "No trait matches the search."
                : _traits.Count == 0 && _races.Count == 0 ? "No traits yet. Create races and traits with + New Race and + New Trait."
                : "No traits for this race yet — add some with + New Trait.";
        }

        private int RaceOrder(Guid raceId) => raceId == Guid.Empty ? -1 : _races.FindIndex(r => r.Id == raceId);

        private void btnNewTrait_Click(object sender, RoutedEventArgs e) => EditTrait(null);

        private void btnEditTrait_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is TraitView view) EditTrait(view.Trait);
        }

        private void lbTraits_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lbTraits.SelectedItem is TraitView view) EditTrait(view.Trait);
        }

        private void EditTrait(RaceTrait existing)
        {
            try
            {
                var choices = new List<KeyValuePair<Guid, string>> { new KeyValuePair<Guid, string>(Guid.Empty, "Common (all races)") };
                choices.AddRange(_races.Select(r => new KeyValuePair<Guid, string>(r.Id, r.Name)));

                var window = new RaceTraitEditWindow(existing, choices, existing?.RaceId ?? _selectedRaceId ?? Guid.Empty, _races)
                {
                    Owner = Window.GetWindow(this)
                };
                if (window.ShowDialog() != true || window.Result == null) return;

                var trait = window.Result;
                if (existing == null || existing.RaceId != trait.RaceId)
                    trait.SortOrder = _traits.Where(t => t.RaceId == trait.RaceId).Select(t => t.SortOrder).DefaultIfEmpty(-1).Max() + 1;
                RacesDataController.SaveTrait(trait);
                Reload(trait.RaceId);
                NotificationHelper.NewNotification("Trait", $"{trait.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnDeleteTrait_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as Button)?.Tag is TraitView view)) return;
            if (MessageBox.Show($"Delete the trait \"{view.Name}\" ({view.RaceName})?", "Delete trait",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            RacesDataController.DeleteTrait(view.Trait.Id);
            Reload();
        }

        // ── Export ───────────────────────────────────────────────────────────

        private const string DefaultIntro =
            "Instead of choosing a race with fixed traits, you build your character's ancestry with Race Points (RP). " +
            "Spend them on the common traits, open to every character, and on the traits of your race's tag (Elf, Dwarf...), " +
            "which only that race can take. A trait with a negative cost is a drawback that gives points back. " +
            "Ask your DM how many Race Points you have.";

        /// <summary>The common traits, then each race in the list's order, each with its traits in book order.</summary>
        private List<RaceBookSection> Sections(Guid? onlyRace)
        {
            var sections = new List<RaceBookSection>();
            var groups = new List<Race> { null };
            groups.AddRange(_races);
            foreach (var race in groups)
            {
                Guid id = race?.Id ?? Guid.Empty;
                if (onlyRace.HasValue && onlyRace.Value != id) continue;
                var traits = _traits.Where(t => t.RaceId == id).OrderBy(t => t.SortOrder).ToList();
                if (traits.Count > 0 || race != null) sections.Add(new RaceBookSection(LegacyCopies.Of(race), LegacyCopies.Of(traits)));
            }
            return sections;
        }

        private async void btnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            if (_traits.Count == 0)
            {
                MessageBox.Show("There are no traits to export yet.", "Export to PDF", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var owner = Window.GetWindow(this);
            var entry = SelectedEntry;
            string scope = entry == null ? null : entry.IsCommon ? "Only the common traits" : $"Only the {entry.Name} traits";
            string summary = $"{_traits.Count} traits: the common traits, then {_races.Count} race{(_races.Count == 1 ? "" : "s")}, each in a table.";

            var options = new BookExportWindow("Race Points", summary, DefaultIntro, scope) { Owner = owner };
            if (options.ShowDialog() != true) return;

            var sections = Sections(options.ScopeChecked ? entry?.Id : null);
            string title = options.BookTitle;
            var save = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export to PDF",
                Filter = "PDF document (*.pdf)|*.pdf",
                DefaultExt = ".pdf",
                FileName = SafeFileName(options.ScopeChecked && entry != null && !entry.IsCommon ? entry.Name + " Traits" : title) + ".pdf",
            };
            if (save.ShowDialog(owner) != true) return;

            btnExportPdf.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                string path = save.FileName;
                await Task.Run(() => EdgePdfPrinter.Print(RaceBook.Build(sections, new BookOptions(title, options.Footer, options.Intro)).ToHtml(), path));
                int count = sections.Sum(s => s.Traits.Count);
                NotificationHelper.NewNotification("Export to PDF", $"{count} traits exported", Notifications.Wpf.NotificationType.Success);
                DefaultApplication.Open(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Export to PDF", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                btnExportPdf.IsEnabled = true;
            }
        }

        private static string SafeFileName(string name)
        {
            string safe = new string((name ?? "").Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
            return safe.Length == 0 ? "Race Points" : safe;
        }

        // ── View models ──────────────────────────────────────────────────────

        public class RaceEntry
        {
            public RaceEntry(Race race, string name, int count) { Race = race; Name = name; Count = count; }
            public Race Race { get; }
            public Guid Id => Race?.Id ?? Guid.Empty;
            public bool IsCommon => Race == null;
            public string Name { get; }
            public int Count { get; }
        }

        public class TraitView
        {
            public TraitView(RaceTrait trait, string raceName, bool showRace) { Trait = trait; RaceName = raceName; ShowRace = showRace; }
            public RaceTrait Trait { get; }
            public string Name => Trait.Name;
            public int Cost => Trait.Cost;
            public bool IsDrawback => Trait.Cost < 0;
            public string Description => Trait.Description;
            public string RaceName { get; }
            public bool ShowRace { get; }
        }
    }
}

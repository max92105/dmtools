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
using System.Windows.Threading;

namespace DMTools.Pages
{
    /// <summary>Feats: browse / filter the imported feats, and create, edit or delete your own.</summary>
    public partial class FeatsPage : Page
    {
        private const string AllOption = "All";
        private const string AnyOption = "Any";
        private const string NoneOption = "None";
        private const string HasOption = "Has one";

        private List<Feat> _allFeats = new List<Feat>();
        private List<Feat> _filtered = new List<Feat>();
        private Feat _current;
        private readonly DispatcherTimer _filterTimer;
        private bool _suppressFilter;

        public FeatsPage()
        {
            InitializeComponent();
            _filterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _filterTimer.Tick += (s, e) => { _filterTimer.Stop(); ApplyFilter(); };
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_allFeats.Count > 0) return; // coming back to the page: keep the state

                _allFeats = FeatsDataController.LoadFeats();
                _suppressFilter = true;
                cmbPrerequisite.ItemsSource = new[] { AnyOption, NoneOption, HasOption };
                cmbPrerequisite.SelectedIndex = 0;
                cmbAbility.ItemsSource = new[] { AnyOption, NoneOption, HasOption };
                cmbAbility.SelectedIndex = 0;
                _suppressFilter = false;
                RefreshSources();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Filters ──────────────────────────────────────────────────────────

        private void RefreshSources()
        {
            _suppressFilter = true;
            string selected = cmbSource.SelectedItem as string;
            var sources = new List<string> { AllOption };
            sources.AddRange(_allFeats.Select(f => f.Source).Where(s => !string.IsNullOrEmpty(s)).Distinct().OrderBy(s => s));
            cmbSource.ItemsSource = sources;
            cmbSource.SelectedItem = sources.Contains(selected) ? selected : AllOption;
            _suppressFilter = false;
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (_suppressFilter) return;
            _filterTimer.Stop();
            _filterTimer.Start();
        }

        private void ApplyFilter()
        {
            string search = (txtSearch.Text ?? "").Trim();
            string source = cmbSource.SelectedItem as string;
            string prerequisite = cmbPrerequisite.SelectedItem as string;
            string ability = cmbAbility.SelectedItem as string;

            _filtered = _allFeats.Where(f =>
                (string.IsNullOrEmpty(source) || source == AllOption || f.Source == source) &&
                Matches(prerequisite, f.Prerequisite) &&
                Matches(ability, f.AbilityIncrease) &&
                sourceFilter.Shows(f.Source) &&
                (search.Length == 0 ||
                 Contains(f.Name, search) || Contains(f.Prerequisite, search) ||
                 (search.Length >= 3 && Contains(f.Description, search)))
            ).ToList();

            lbFeats.ItemsSource = _filtered;
            tbCount.Text = _allFeats.Count == 0
                ? "No feats yet — run the database tool (option 1) to import them, or create your own."
                : $"{_filtered.Count} feat{(_filtered.Count == 1 ? "" : "s")}";

            if (_current != null && _filtered.Contains(_current)) lbFeats.SelectedItem = _current;
        }

        private static bool Matches(string option, string value)
            => option == NoneOption ? string.IsNullOrEmpty(value)
             : option == HasOption ? !string.IsNullOrEmpty(value)
             : true;

        private static bool Contains(string text, string search)
            => (text ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void btnClearFilters_Click(object sender, RoutedEventArgs e)
        {
            _suppressFilter = true;
            txtSearch.Text = "";
            cmbSource.SelectedIndex = 0;
            cmbPrerequisite.SelectedIndex = 0;
            cmbAbility.SelectedIndex = 0;
            sourceFilter.ShowAll();
            _suppressFilter = false;
            ApplyFilter();
        }

        // ── Details ──────────────────────────────────────────────────────────

        private void lbFeats_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbFeats.SelectedItem is Feat feat) ShowDetails(feat);
        }

        private void lbFeats_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lbFeats.SelectedItem is Feat feat) EditFeat(feat);
        }

        private void ShowDetails(Feat feat)
        {
            _current = feat;
            pnlDetails.Visibility = feat != null ? Visibility.Visible : Visibility.Collapsed;
            tbDetailsEmpty.Visibility = feat != null ? Visibility.Collapsed : Visibility.Visible;
            if (feat == null) return;

            tbDetailName.Text = feat.Name;
            tbDetailSource.Text = feat.Source ?? "";
            tbDetailPrerequisite.Text = feat.Prerequisite ?? "";
            pnlPrerequisite.Visibility = string.IsNullOrEmpty(feat.Prerequisite) ? Visibility.Collapsed : Visibility.Visible;
            tbDetailAbility.Text = feat.AbilityIncrease ?? "";
            pnlAbility.Visibility = string.IsNullOrEmpty(feat.AbilityIncrease) ? Visibility.Collapsed : Visibility.Visible;
            tbDetailDescription.Text = string.IsNullOrEmpty(feat.Description) ? "No description." : feat.Description;
        }

        // ── Create / edit / delete ───────────────────────────────────────────

        private void btnNewFeat_Click(object sender, RoutedEventArgs e) => EditFeat(null);

        private void btnEditFeat_Click(object sender, RoutedEventArgs e)
        {
            if (_current != null) EditFeat(_current);
        }

        private void btnCopyFeat_Click(object sender, RoutedEventArgs e)
        {
            if (_current != null) EditFeat(_current, asHomebrewCopy: true);
        }

        private void EditFeat(Feat existing, bool asHomebrewCopy = false)
        {
            try
            {
                var window = new FeatEditWindow(existing, _allFeats.Select(f => f.Source), asHomebrewCopy)
                {
                    Owner = Window.GetWindow(this)
                };
                if (window.ShowDialog() != true || window.Result == null) return;

                var saved = window.Result;
                FeatsDataController.SaveFeat(saved);

                Feat shown;
                if (existing == null || asHomebrewCopy)
                {
                    _allFeats.Add(saved);
                    shown = saved;
                }
                else
                {
                    // Update in place so the list keeps the same object.
                    existing.Name = saved.Name;
                    existing.Source = saved.Source;
                    existing.Prerequisite = saved.Prerequisite;
                    existing.AbilityIncrease = saved.AbilityIncrease;
                    existing.Description = saved.Description;
                    shown = existing;
                }
                _allFeats.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

                _current = shown;
                RefreshSources();
                ApplyFilter(); // new list: an edited feat shows its new name
                if (_filtered.Contains(shown)) { lbFeats.SelectedItem = shown; lbFeats.ScrollIntoView(shown); }
                ShowDetails(shown);

                NotificationHelper.NewNotification("Feat", $"{shown.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Export ───────────────────────────────────────────────────────────

        /// <summary>Exports the feats of the list, as filtered, to a PDF that looks like the Player's Handbook.</summary>
        private async void btnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var feats = _filtered.ToList();
            if (feats.Count == 0)
            {
                MessageBox.Show("There are no feats in the list to export. Change the filters first.", "Export to PDF",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var owner = Window.GetWindow(this);
            bool homebrew = feats.All(f => string.Equals(f.Source, FeatEditWindow.Homebrew, StringComparison.OrdinalIgnoreCase));
            string summary = $"{feats.Count} feat{(feats.Count == 1 ? "" : "s")} — the list as it is filtered now, in alphabetical order.";

            var options = new BookExportWindow(homebrew ? "Homebrew Feats" : "Feats", summary) { Owner = owner };
            if (options.ShowDialog() != true) return;

            var save = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export to PDF",
                Filter = "PDF document (*.pdf)|*.pdf",
                DefaultExt = ".pdf",
                FileName = SafeFileName(options.BookTitle) + ".pdf",
            };
            if (save.ShowDialog(owner) != true) return;

            btnExportPdf.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                string path = save.FileName;
                await Task.Run(() => EdgePdfPrinter.Print(FeatBook.Build(LegacyCopies.Of(feats), new BookOptions(options.BookTitle, options.Footer, options.Intro)).ToHtml(), path));
                NotificationHelper.NewNotification("Export to PDF", $"{feats.Count} feats exported", Notifications.Wpf.NotificationType.Success);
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
            return safe.Length == 0 ? "Feats" : safe;
        }

        private void btnDeleteFeat_Click(object sender, RoutedEventArgs e)
        {
            var feat = _current;
            if (feat == null) return;
            if (MessageBox.Show($"Delete the feat \"{feat.Name}\"?", "Delete feat",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                FeatsDataController.DeleteFeat(feat.Id);
                _allFeats.Remove(feat);
                _current = null;
                RefreshSources();
                ApplyFilter();
                ShowDetails(null);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

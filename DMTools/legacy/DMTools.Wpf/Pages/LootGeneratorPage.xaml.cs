using Controllers.Controllers;
using Data.Objects;
using DMTools.Core.Loot;
using DMTools.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace DMTools.Pages
{
    /// <summary>
    /// Loot generator: browse / filter the item library, build loot tables and roll on them.
    /// </summary>
    public partial class LootGeneratorPage : Page
    {
        private static readonly string[] RarityOrder =
            { "Common", "Uncommon", "Rare", "Very Rare", "Legendary", "Artifact", "Varies", "Mundane" };

        private const string AllOption = "All";
        private const string AnyAttunement = "Any";
        private const string RequiresAttunement = "Requires attunement";
        private const string NoAttunement = "No attunement";

        private List<Item> _allItems = new List<Item>();
        private Dictionary<Guid, Item> _itemsById = new Dictionary<Guid, Item>();
        private List<Item> _filteredItems = new List<Item>();
        private List<LootTable> _tables = new List<LootTable>();
        private LootTable _currentTable;
        private readonly ObservableCollection<EntryView> _entries = new ObservableCollection<EntryView>();
        private readonly ObservableCollection<ResultView> _results = new ObservableCollection<ResultView>();
        private readonly List<ToggleButton> _rarityChips = new List<ToggleButton>();
        private readonly DispatcherTimer _filterTimer;
        private bool _suppressFilter;
        private Item _detailsItem; // item shown in the details panel
        private List<Domain.Spells.Spell> _spells = new List<Domain.Spells.Spell>();
        private readonly IDiceRoller _dice = new RandomDiceRoller();
        private List<TreasureTable> _treasureTables = new List<TreasureTable>();

        private const string AnyClass = "Any class";

        public LootGeneratorPage()
        {
            InitializeComponent();
            _filterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _filterTimer.Tick += (s, e) => { _filterTimer.Stop(); ApplyFilter(); };
            lbEntries.ItemsSource = _entries;
            lbResults.ItemsSource = _results;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_allItems.Count > 0) return; // coming back to the page: keep the state

                _allItems = LootGeneratorDataController.LoadItems();
                _itemsById = _allItems.ToDictionary(i => i.Id);
                BuildFilters();
                ApplyFilter();
                LoadTables();
                LoadTreasureData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Mode ─────────────────────────────────────────────────────────────

        private enum Mode { Items, Tables, Treasure }

        private void tbItemsMode_Click(object sender, RoutedEventArgs e) => SetMode(Mode.Items);
        private void tbTablesMode_Click(object sender, RoutedEventArgs e) => SetMode(Mode.Tables);
        private void tbTreasureMode_Click(object sender, RoutedEventArgs e) => SetMode(Mode.Treasure);

        private void SetMode(Mode mode)
        {
            tbItemsMode.IsChecked = mode == Mode.Items;
            tbTablesMode.IsChecked = mode == Mode.Tables;
            tbTreasureMode.IsChecked = mode == Mode.Treasure;
            panelFilters.Visibility = mode == Mode.Items ? Visibility.Visible : Visibility.Collapsed;
            panelItems.Visibility = mode == Mode.Items ? Visibility.Visible : Visibility.Collapsed;
            panelTables.Visibility = mode == Mode.Tables ? Visibility.Visible : Visibility.Collapsed;
            panelEntries.Visibility = mode == Mode.Tables ? Visibility.Visible : Visibility.Collapsed;
            panelTreasure.Visibility = mode == Mode.Treasure ? Visibility.Visible : Visibility.Collapsed;
            panelTreasureLog.Visibility = mode == Mode.Treasure ? Visibility.Visible : Visibility.Collapsed;
            if (mode == Mode.Tables && lbTables.SelectedItem == null && _tables.Count > 0) lbTables.SelectedIndex = 0;
        }

        // ── Filters ──────────────────────────────────────────────────────────

        private void BuildFilters()
        {
            _suppressFilter = true;

            wpRarity.Children.Clear();
            _rarityChips.Clear();
            foreach (string rarity in RarityOrder)
            {
                var chip = new ToggleButton { Content = rarity, Tag = rarity, Style = (Style)FindResource("Chip") };
                chip.Click += Filter_Changed;
                wpRarity.Children.Add(chip);
                _rarityChips.Add(chip);
            }

            cmbAttunement.ItemsSource = new[] { AnyAttunement, RequiresAttunement, NoAttunement };
            cmbAttunement.SelectedIndex = 0;

            _suppressFilter = false;
            RefreshCategoryAndSourceLists();
        }

        /// <summary>(Re)fills the category / source dropdowns from the items, keeping the current choice.</summary>
        private void RefreshCategoryAndSourceLists()
        {
            _suppressFilter = true;

            string category = cmbCategory.SelectedItem as string;
            var categories = new List<string> { AllOption };
            categories.AddRange(_allItems.Select(i => i.Category).Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c));
            cmbCategory.ItemsSource = categories;
            cmbCategory.SelectedItem = categories.Contains(category) ? category : AllOption;

            string source = cmbSource.SelectedItem as string;
            var sources = new List<string> { AllOption };
            sources.AddRange(_allItems.Select(i => i.Source).Where(s => !string.IsNullOrEmpty(s)).Distinct().OrderBy(s => s));
            cmbSource.ItemsSource = sources;
            cmbSource.SelectedItem = sources.Contains(source) ? source : AllOption;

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
            var rarities = new HashSet<string>(_rarityChips.Where(c => c.IsChecked == true).Select(c => (string)c.Tag));
            string category = cmbCategory.SelectedItem as string;
            string attunement = cmbAttunement.SelectedItem as string;
            string source = cmbSource.SelectedItem as string;
            bool magicOnly = chkMagicOnly.IsChecked == true;

            _filteredItems = _allItems.Where(i =>
                (!magicOnly || i.IsMagic) &&
                (rarities.Count == 0 || rarities.Contains(i.Rarity)) &&
                (string.IsNullOrEmpty(category) || category == AllOption || i.Category == category) &&
                (string.IsNullOrEmpty(source) || source == AllOption || i.Source == source) &&
                (attunement != RequiresAttunement || i.RequiresAttunement) &&
                (attunement != NoAttunement || !i.RequiresAttunement) &&
                (search.Length == 0 ||
                 (i.Name ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 (search.Length >= 3 && (i.Description ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
            ).ToList();

            lbItems.ItemsSource = _filteredItems;
            tbItemCount.Text = _allItems.Count == 0
                ? "No items yet — run the database tool (option 1) to import them."
                : $"{_filteredItems.Count} item{(_filteredItems.Count == 1 ? "" : "s")}";
        }

        private void btnClearFilters_Click(object sender, RoutedEventArgs e)
        {
            _suppressFilter = true;
            txtSearch.Text = "";
            foreach (var chip in _rarityChips) chip.IsChecked = false;
            cmbCategory.SelectedIndex = 0;
            cmbAttunement.SelectedIndex = 0;
            cmbSource.SelectedIndex = 0;
            chkMagicOnly.IsChecked = true;
            _suppressFilter = false;
            ApplyFilter();
        }

        // ── Item details ─────────────────────────────────────────────────────

        private void lbItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => ShowDetails(lbItems.SelectedItem as Item, allowAddToTable: true);

        private void lbItems_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lbItems.SelectedItem is Item) AddSelectedItemToTable();
        }

        private void ShowDetails(Item item, bool allowAddToTable)
        {
            _detailsItem = item;
            tbDetailsEmpty.Text = "Select an item to see its details.";
            pnlDetails.Visibility = item != null ? Visibility.Visible : Visibility.Collapsed;
            tbDetailsEmpty.Visibility = item != null ? Visibility.Collapsed : Visibility.Visible;
            pnlAddToTable.Visibility = item != null && allowAddToTable ? Visibility.Visible : Visibility.Collapsed;
            if (item == null) return;

            pnlItemButtons.Visibility = Visibility.Visible;
            pnlDetails.DataContext = null; // re-evaluate the rarity colour even for the same (edited) item
            pnlDetails.DataContext = item;
            tbDetailName.Text = item.Name;
            tbDetailRarity.Text = item.Rarity + (item.RequiresAttunement
                ? " (requires attunement" + (string.IsNullOrEmpty(item.AttunementNote) ? "" : " " + item.AttunementNote) + ")"
                : "");

            var meta = new List<string> { item.Category, item.Source };
            if (item.ValueGp.HasValue) meta.Add(FormatGp(item.ValueGp.Value));
            if (item.Weight.HasValue) meta.Add(item.Weight.Value.ToString("0.##", CultureInfo.InvariantCulture) + " lb.");
            tbDetailMeta.Text = string.Join(" · ", meta.Where(m => !string.IsNullOrEmpty(m)));

            tbDetailProperties.Text = item.Properties ?? "";
            tbDetailProperties.Visibility = string.IsNullOrEmpty(item.Properties) ? Visibility.Collapsed : Visibility.Visible;
            tbDetailDescription.Text = string.IsNullOrEmpty(item.Description) ? "No description." : item.Description;
        }

        private void ShowNameOnly(string name)
        {
            ShowDetails(null, false);
            tbDetailsEmpty.Text = name + " — not in the item list (no details).";
        }

        /// <summary>The spell of a rolled spell scroll.</summary>
        private void ShowSpell(Domain.Spells.Spell spell, Item scroll)
        {
            _detailsItem = null;
            pnlDetails.Visibility = Visibility.Visible;
            tbDetailsEmpty.Visibility = Visibility.Collapsed;
            pnlAddToTable.Visibility = Visibility.Collapsed;
            pnlItemButtons.Visibility = Visibility.Collapsed;

            pnlDetails.DataContext = null;
            tbDetailName.Text = spell.Name;
            tbDetailRarity.Text = spell.LevelAndSchoolText();

            var meta = new List<string> { scroll?.Name ?? SpellScrolls.NameOf(spell.Level), spell.Classes, spell.Source };
            tbDetailMeta.Text = string.Join(" · ", meta.Where(m => !string.IsNullOrEmpty(m)));

            tbDetailProperties.Text = string.Join("\n", new[]
            {
                "Casting time: " + spell.CastingTime,
                "Range: " + spell.Range,
                "Components: " + spell.Components,
                "Duration: " + spell.Duration,
            });
            tbDetailProperties.Visibility = Visibility.Visible;
            tbDetailDescription.Text = string.IsNullOrEmpty(spell.Description) ? "No description." : spell.Description;
        }

        // ── Create / edit / delete items ─────────────────────────────────────

        private void btnNewItem_Click(object sender, RoutedEventArgs e) => EditItem(null);

        private void btnEditItem_Click(object sender, RoutedEventArgs e)
        {
            if (_detailsItem != null) EditItem(_detailsItem);
        }

        /// <summary>A new homebrew item that starts as a copy of the one shown.</summary>
        private void btnCopyItem_Click(object sender, RoutedEventArgs e)
        {
            if (_detailsItem != null) EditItem(_detailsItem, asHomebrewCopy: true);
        }

        private void EditItem(Item existing, bool asHomebrewCopy = false)
        {
            try
            {
                var window = new ItemEditWindow(existing, _allItems.Select(i => i.Category), _allItems.Select(i => i.Source), asHomebrewCopy)
                {
                    Owner = Window.GetWindow(this)
                };
                if (window.ShowDialog() != true || window.Result == null) return;

                var saved = window.Result;
                LootGeneratorDataController.SaveItem(saved);

                if (asHomebrewCopy) existing = null; // the copy is a new item: the original stays as it was

                Item shown;
                if (existing == null)
                {
                    _allItems.Add(saved);
                    _allItems.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
                    _itemsById[saved.Id] = saved;
                    shown = saved;
                }
                else
                {
                    // Update the object in place: table entries and rolled loot keep pointing at it.
                    CopyItem(saved, existing);
                    _allItems.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
                    shown = existing;
                }

                RefreshCategoryAndSourceLists();
                ApplyFilter();
                if (_filteredItems.Contains(shown)) { lbItems.SelectedItem = shown; lbItems.ScrollIntoView(shown); }
                ShowDetails(shown, allowAddToTable: true);
                if (_currentTable != null) LoadEntries(); // renamed items show their new name in tables

                NotificationHelper.NewNotification("Item", $"{shown.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnDeleteItem_Click(object sender, RoutedEventArgs e)
        {
            var item = _detailsItem;
            if (item == null) return;
            if (MessageBox.Show($"Delete \"{item.Name}\" from the item list?\n\nLoot tables that contain it keep the line, as a name-only entry.",
                    "Delete item", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                LootGeneratorDataController.DeleteItem(item.Id);
                _allItems.Remove(item);
                _itemsById.Remove(item.Id);
                RefreshCategoryAndSourceLists();
                ApplyFilter();
                ShowDetails(null, false);
                if (_currentTable != null) LoadEntries();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void CopyItem(Item from, Item to)
        {
            to.Name = from.Name;
            to.Category = from.Category;
            to.Rarity = from.Rarity;
            to.IsMagic = from.IsMagic;
            to.Source = from.Source;
            to.ValueGp = from.ValueGp;
            to.Weight = from.Weight;
            to.RequiresAttunement = from.RequiresAttunement;
            to.AttunementNote = from.AttunementNote;
            to.Properties = from.Properties;
            to.Description = from.Description;
        }

        // ── Add to table ─────────────────────────────────────────────────────

        private void btnAddToTable_Click(object sender, RoutedEventArgs e) => AddSelectedItemToTable();

        private void AddSelectedItemToTable()
        {
            try
            {
                var item = lbItems.SelectedItem as Item;
                var table = cmbAddToTable.SelectedItem as LootTable;
                if (item == null) return;
                if (table == null)
                {
                    MessageBox.Show("Create a loot table first (LOOT TABLES tab → + New Table).", "No loot table",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var existing = LootGeneratorDataController.LoadEntries(table.Id);
                var entry = new LootTableEntry
                {
                    Id = Guid.NewGuid(),
                    LootTableId = table.Id,
                    ItemId = item.Id,
                    Name = item.Name,
                    Weight = 1,
                    Quantity = "1",
                    SortOrder = existing.Count == 0 ? 0 : existing.Max(x => x.SortOrder) + 1
                };
                LootGeneratorDataController.SaveEntry(entry);
                if (_currentTable?.Id == table.Id) LoadEntries();

                NotificationHelper.NewNotification("Loot table", $"{item.Name} added to {table.Name}", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Loot tables ──────────────────────────────────────────────────────

        private void LoadTables(Guid? select = null)
        {
            _tables = LootGeneratorDataController.LoadTables();
            lbTables.ItemsSource = _tables;
            cmbAddToTable.ItemsSource = _tables;

            var target = select.HasValue ? _tables.FirstOrDefault(t => t.Id == select.Value) : null;
            target = target ?? (_currentTable != null ? _tables.FirstOrDefault(t => t.Id == _currentTable.Id) : null);
            lbTables.SelectedItem = target;
            cmbAddToTable.SelectedItem = target ?? _tables.FirstOrDefault(t => string.IsNullOrEmpty(t.Source)) ?? _tables.FirstOrDefault();
        }

        private void lbTables_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _currentTable = lbTables.SelectedItem as LootTable;
            txtTableName.Text = _currentTable?.Name ?? "";
            tbTableTitle.Text = _currentTable?.Name ?? "Select or create a loot table";
            tbTableDescription.Text = _currentTable?.Description ?? "";
            if (_currentTable != null) cmbAddToTable.SelectedItem = _currentTable;
            LoadEntries();
        }

        private void LoadEntries()
        {
            _entries.Clear();
            if (_currentTable == null) return;
            foreach (var entry in LootGeneratorDataController.LoadEntries(_currentTable.Id))
            {
                _itemsById.TryGetValue(entry.ItemId, out Item item);
                _entries.Add(new EntryView(entry, item));
            }
            UpdateChances();
        }

        private void UpdateChances()
        {
            int total = _entries.Sum(e => Math.Max(0, e.Weight));
            foreach (var e in _entries)
                e.ChanceText = total > 0 ? (100.0 * Math.Max(0, e.Weight) / total).ToString("0.#", CultureInfo.InvariantCulture) + " %" : "—";
        }

        private void btnNewTable_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var table = new LootTable { Id = Guid.NewGuid(), Name = "New loot table", Description = "" };
                LootGeneratorDataController.SaveTable(table);
                LoadTables(table.Id);
                txtTableName.Focus();
                txtTableName.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void txtTableName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) RenameCurrentTable();
        }

        private void txtTableName_LostFocus(object sender, RoutedEventArgs e) => RenameCurrentTable();

        private void RenameCurrentTable()
        {
            string name = (txtTableName.Text ?? "").Trim();
            if (_currentTable == null || name.Length == 0 || name == _currentTable.Name) return;
            _currentTable.Name = name;
            LootGeneratorDataController.SaveTable(_currentTable);
            LoadTables(_currentTable.Id);
        }

        private void btnDeleteTable_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTable == null) return;
            if (MessageBox.Show($"Delete the loot table \"{_currentTable.Name}\"?", "Delete loot table",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            LootGeneratorDataController.DeleteTable(_currentTable.Id);
            _currentTable = null;
            LoadTables();
            if (_tables.Count > 0) lbTables.SelectedIndex = 0;
        }

        // ── Entries ──────────────────────────────────────────────────────────

        private void lbEntries_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(lbEntries.SelectedItem is EntryView entry)) return;
            if (entry.Item != null) ShowDetails(entry.Item, allowAddToTable: false);
            else ShowNameOnly(entry.Name);
        }

        private void EntryField_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!((sender as FrameworkElement)?.DataContext is EntryView entry)) return;
            if (!DiceExpression.IsValid(entry.Quantity ?? "")) entry.Quantity = "1";
            LootGeneratorDataController.SaveEntry(entry.Entry);
            UpdateChances();
        }

        private void btnRemoveEntry_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as Button)?.Tag is EntryView entry)) return;
            LootGeneratorDataController.DeleteEntry(entry.Entry.Id);
            _entries.Remove(entry);
            UpdateChances();
        }

        private void txtNewEntry_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddTextEntry();
        }

        private void btnAddTextEntry_Click(object sender, RoutedEventArgs e) => AddTextEntry();

        private void AddTextEntry()
        {
            string name = (txtNewEntry.Text ?? "").Trim();
            if (_currentTable == null || name.Length == 0) return;

            // Link to an item when the name matches one exactly.
            var item = _allItems.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
            var entry = new LootTableEntry
            {
                Id = Guid.NewGuid(),
                LootTableId = _currentTable.Id,
                ItemId = item?.Id ?? Guid.Empty,
                Name = item?.Name ?? name,
                Weight = 1,
                Quantity = "1",
                SortOrder = _entries.Count == 0 ? 0 : _entries.Max(x => x.Entry.SortOrder) + 1
            };
            LootGeneratorDataController.SaveEntry(entry);
            _entries.Add(new EntryView(entry, item));
            UpdateChances();
            txtNewEntry.Text = "";
        }

        // ── Rolling ──────────────────────────────────────────────────────────

        private void btnRollFromFilter_Click(object sender, RoutedEventArgs e)
        {
            if (_filteredItems.Count == 0) return;
            int count = ParseCount(txtFilterRollCount);
            foreach (var item in RandomPicks.PickDistinct(_filteredItems, count, _dice))
                AddResult(new RolledLoot { Name = item.Name, Item = LegacyCopies.Of(item), Quantity = 1 });
            UpdateResultsTotal();
        }

        private void btnRollTable_Click(object sender, RoutedEventArgs e)
        {
            var entries = _entries.Select(x => LegacyCopies.Of(x.Entry)).ToList();
            if (_currentTable == null || entries.Count == 0) return;

            int rolls = ParseCount(txtTableRollCount);
            var log = new List<string> { $"{rolls} roll{(rolls == 1 ? "" : "s")} on {_currentTable.Name}" };
            var loot = CreateGenerator().RollEntries(entries, rolls, log);
            AppendLog(log);
            foreach (var r in loot) AddResult(r);
            UpdateResultsTotal();
        }

        private static int ParseCount(TextBox box)
        {
            if (!int.TryParse((box.Text ?? "").Trim(), out int n) || n < 1) n = 1;
            n = Math.Min(n, 100);
            box.Text = n.ToString();
            return n;
        }

        /// <summary>Adds to the rolled loot, merging identical results. Coins stay on top, pp first.</summary>
        private void AddResult(RolledLoot loot)
        {
            if (loot == null || loot.Quantity <= 0) return;

            var existing = _results.FirstOrDefault(r => r.IsSameAs(loot));
            if (existing != null)
            {
                existing.Quantity += loot.Quantity;
                return;
            }

            var view = new ResultView(loot, LegacyItem(loot));
            if (!loot.IsCoins())
            {
                _results.Add(view);
                return;
            }
            int order = Coins.PositionOf(loot.Coin);
            int index = _results.Count(r => r.Coin != null && Coins.PositionOf(r.Coin) < order);
            _results.Insert(index, view);
        }

        private void UpdateResultsTotal()
        {
            decimal total = _results.Sum(r => r.TotalValueGp ?? 0);
            decimal coins = _results.Where(r => r.Coin != null).Sum(r => r.TotalValueGp ?? 0);
            int count = _results.Where(r => r.Coin == null).Sum(r => r.Quantity);

            var parts = new List<string>();
            if (count > 0) parts.Add($"{count} item{(count == 1 ? "" : "s")}");
            if (coins > 0) parts.Add($"coins worth {FormatGp(coins)}");
            if (total > coins) parts.Add($"known value {FormatGp(total)}");
            tbResultsTotal.Text = string.Join(" · ", parts);
        }

        private void lbResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(lbResults.SelectedItem is ResultView result)) return;
            if (result.Spell != null) ShowSpell(result.Spell, result.Item);
            else if (result.Item != null) ShowDetails(result.Item, allowAddToTable: false);
            else if (result.Coin != null)
            {
                ShowDetails(null, false);
                tbDetailsEmpty.Text = $"{result.QuantityText} ({result.Name}) — worth {FormatGp(result.TotalValueGp ?? 0)}.";
            }
            else ShowNameOnly(result.Name);
        }

        // ── Treasure: DMG tables, coins, spell scrolls ───────────────────────

        private void LoadTreasureData()
        {
            _spells = LootGeneratorDataController.LoadSpells().Select(LegacyCopies.Of).ToList();
            _treasureTables = LootGeneratorDataController.LoadTreasureTables();

            cmbCoin.ItemsSource = Coins.All;
            cmbCoin.SelectedItem = Coins.Gold;

            cmbScrollLevel.ItemsSource = Enumerable.Range(0, 10).Select(Spell.GetLevelText).ToList();
            cmbScrollLevel.SelectedIndex = 1;

            var classes = new List<string> { AnyClass };
            classes.AddRange(CreateGenerator().SpellClasses());
            cmbScrollClass.ItemsSource = classes;
            cmbScrollClass.SelectedIndex = 0;

            tbSpellsMissing.Visibility = _spells.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            tbTreasureMissing.Visibility = _treasureTables.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RefreshTreasureTables();
        }

        private TreasureRoller CreateGenerator()
            => new TreasureRoller(new ScreenLootCatalog(_itemsById, _spells, _tables), _dice);

        /// <summary>The screen's own item for a rolled one (its details and edit buttons work on it).</summary>
        private Item LegacyItem(RolledLoot loot)
            => loot.Item != null && _itemsById.TryGetValue(loot.Item.Id, out Item item) ? item : null;

        private bool IsHoard => tbHoard.IsChecked == true;

        private void TreasureKind_Click(object sender, RoutedEventArgs e)
        {
            bool hoard = sender == tbHoard;
            tbHoard.IsChecked = hoard;
            tbIndividual.IsChecked = !hoard;
            tbTreasureCountLabel.Text = hoard ? "HOARDS" : "CREATURES";
            RefreshTreasureTables();
        }

        /// <summary>Fills the challenge rating list for the chosen kind, keeping the same CR band.</summary>
        private void RefreshTreasureTables()
        {
            int? minCr = (cmbTreasureCr.SelectedItem as TreasureTable)?.MinCr;
            string kind = IsHoard ? TreasureTable.HoardKind : TreasureTable.IndividualKind;
            var tables = _treasureTables.Where(t => t.Kind == kind).OrderBy(t => t.MinCr).ToList();
            cmbTreasureCr.ItemsSource = tables;
            cmbTreasureCr.SelectedItem = tables.FirstOrDefault(t => t.MinCr == minCr) ?? tables.FirstOrDefault();
        }

        private void btnRollTreasure_Click(object sender, RoutedEventArgs e)
        {
            if (!(cmbTreasureCr.SelectedItem is TreasureTable table)) return;
            int count = ParseCount(txtTreasureCount);
            var log = new List<string>();
            var loot = CreateGenerator().RollTreasure(LegacyCopies.Of(table), count, log);
            AppendLog(log);
            foreach (var r in loot) AddResult(r);
            UpdateResultsTotal();
        }

        private void txtCoinDice_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) btnRollCoins_Click(sender, e);
        }

        private void btnRollCoins_Click(object sender, RoutedEventArgs e)
        {
            string dice = (txtCoinDice.Text ?? "").Trim();
            if (!DiceExpression.IsValid(dice))
            {
                MessageBox.Show("Enter a number or dice, e.g. 150, 2d6, 4d6*100.", "Coins", MessageBoxButton.OK, MessageBoxImage.Information);
                txtCoinDice.Focus();
                return;
            }
            var log = new List<string>();
            AddResult(CreateGenerator().RollCoins(dice, cmbCoin.SelectedItem as string ?? Coins.Gold, log));
            AppendLog(log);
            UpdateResultsTotal();
        }

        private void btnRollScroll_Click(object sender, RoutedEventArgs e)
        {
            int level = Math.Max(0, cmbScrollLevel.SelectedIndex);
            string cls = cmbScrollClass.SelectedItem as string;
            if (cls == null || cls == AnyClass) cls = "";
            int count = ParseCount(txtScrollCount);

            var generator = CreateGenerator();
            var log = new List<string>();
            for (int i = 0; i < count; i++)
            {
                var scroll = generator.SpellScroll(level, cls, log);
                if (scroll.Spell != null) log.Add(scroll.Name);
                AddResult(scroll);
            }
            AppendLog(log);
            UpdateResultsTotal();
        }

        private void AppendLog(List<string> lines)
        {
            if (lines == null || lines.Count == 0) return;
            string text = string.Join(Environment.NewLine, lines);
            txtTreasureLog.Text = txtTreasureLog.Text.Length == 0 ? text : txtTreasureLog.Text + Environment.NewLine + Environment.NewLine + text;
            txtTreasureLog.ScrollToEnd();
        }

        private void btnClearLog_Click(object sender, RoutedEventArgs e) => txtTreasureLog.Clear();

        private void btnClearResults_Click(object sender, RoutedEventArgs e)
        {
            _results.Clear();
            UpdateResultsTotal();
        }

        private void btnCopyResults_Click(object sender, RoutedEventArgs e)
        {
            if (_results.Count == 0) return;
            var sb = new StringBuilder();
            foreach (var r in _results)
            {
                if (r.Coin != null)
                {
                    sb.AppendLine(r.QuantityText);
                    continue;
                }
                sb.Append(r.Quantity > 1 ? r.Quantity + " × " : "").Append(r.Name);
                var extra = new List<string>();
                if (r.Item != null && r.Item.IsMagic) extra.Add(r.Item.Rarity + (r.Item.RequiresAttunement ? ", attunement" : ""));
                if (r.TotalValueGp != null) extra.Add(FormatGp(r.TotalValueGp.Value));
                if (extra.Count > 0) sb.Append(" (").Append(string.Join(", ", extra)).Append(")");
                sb.AppendLine();
            }
            if (!string.IsNullOrEmpty(tbResultsTotal.Text)) sb.AppendLine(tbResultsTotal.Text);
            try
            {
                Clipboard.SetText(sb.ToString());
                NotificationHelper.NewNotification("Loot", "Copied to the clipboard", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not copy: " + ex.Message, "Clipboard", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static string FormatGp(decimal gp) => gp.ToString("#,0.##", CultureInfo.InvariantCulture) + " gp";

        // ── View models ──────────────────────────────────────────────────────

        public abstract class Notifier : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public class EntryView : Notifier
        {
            private string _chanceText;

            public EntryView(LootTableEntry entry, Item item) { Entry = entry; Item = item; }

            public LootTableEntry Entry { get; }
            public Item Item { get; }
            public string Name => Entry.Name;
            public string Rarity => Item != null && Item.IsMagic ? Item.Rarity : "";

            public int Weight
            {
                get => Entry.Weight;
                set { Entry.Weight = Math.Max(0, value); OnChanged(nameof(Weight)); }
            }

            public string Quantity
            {
                get => Entry.Quantity;
                set { Entry.Quantity = string.IsNullOrWhiteSpace(value) ? "1" : value.Trim(); OnChanged(nameof(Quantity)); }
            }

            public string ChanceText
            {
                get => _chanceText;
                set { _chanceText = value; OnChanged(nameof(ChanceText)); }
            }
        }

        public class ResultView : Notifier
        {
            private int _quantity;

            /// <param name="item">The screen's own item for the rolled one.</param>
            public ResultView(RolledLoot loot, Item item)
            {
                Name = loot.Name;
                Item = item;
                Spell = loot.Spell;
                Coin = loot.IsCoins() ? loot.Coin : null;
                UnitValueGp = loot.UnitValueGp ?? loot.Item?.ValueGp;
                _quantity = loot.Quantity;
            }

            public string Name { get; }
            public Item Item { get; }
            public Domain.Spells.Spell Spell { get; }
            public string Coin { get; }
            public decimal? UnitValueGp { get; }
            public string Rarity => Item != null && Item.IsMagic ? Item.Rarity : "";

            /// <summary>Same coin, same spell on the same scroll, or same item / name and value.</summary>
            public bool IsSameAs(RolledLoot loot)
            {
                if (Coin != null || loot.IsCoins()) return Coin == (loot.IsCoins() ? loot.Coin : null);
                if (Spell?.Id != loot.Spell?.Id) return false;
                if (UnitValueGp != (loot.UnitValueGp ?? loot.Item?.ValueGp)) return false;
                return Item != null || loot.Item != null ? Item?.Id == loot.Item?.Id && Name == loot.Name : Name == loot.Name;
            }

            public int Quantity
            {
                get => _quantity;
                set
                {
                    _quantity = value;
                    OnChanged(nameof(Quantity));
                    OnChanged(nameof(QuantityText));
                    OnChanged(nameof(ValueText));
                }
            }

            public decimal? TotalValueGp => UnitValueGp * _quantity;

            public string QuantityText => Coin != null ? _quantity.ToString("#,0", CultureInfo.InvariantCulture) + " " + Coin : _quantity + "×";

            /// <summary>Gold pieces need no "= x gp".</summary>
            public string ValueText => TotalValueGp != null && Coin != "gp" ? FormatGp(TotalValueGp.Value) : "";
        }
    }
}

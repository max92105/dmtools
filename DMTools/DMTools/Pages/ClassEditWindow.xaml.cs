using Data.Objects;
using DMTools.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace DMTools.Pages
{
    /// <summary>
    /// Creates or edits a class or a subclass: general information, the class table (columns per level,
    /// spell slots) and the features. Works on copies: Cancel changes nothing.
    /// </summary>
    public partial class ClassEditWindow : DMTools.Helpers.DarkWindow
    {
        public const string Homebrew = "Homebrew";

        private static readonly string[] HitDice = { "d6", "d8", "d10", "d12" };
        private static readonly string[] Abilities = { "", "Intelligence", "Wisdom", "Charisma", "Strength", "Dexterity", "Constitution" };
        private static readonly string[] Progressions = { "", "Full", "1/2", "1/3", "Pact" };

        private readonly bool _isSubclass;
        private readonly Guid _id;
        private readonly List<ClassTableColumn> _columns;
        private readonly ObservableCollection<FeatureView> _features;
        private DataTable _table;

        /// <summary>The saved class (a new object; the caller stores it). Null when cancelled or for a subclass.</summary>
        public CharacterClass ResultClass { get; private set; }

        /// <summary>The saved subclass. Null when cancelled or for a class.</summary>
        public Subclass ResultSubclass { get; private set; }

        /// <summary>Edits a class (null to create one). With <paramref name="asHomebrewCopy"/>, creates a homebrew copy of it.</summary>
        public ClassEditWindow(CharacterClass cls, IEnumerable<string> sources, bool asHomebrewCopy = false)
            : this(false, sources)
        {
            _id = cls == null || asHomebrewCopy ? Guid.NewGuid() : cls.Id;
            Title = tbHeader.Text = cls == null ? "New Class" : asHomebrewCopy ? $"New Homebrew Class (from {cls.Name})" : $"Edit Class — {cls.Name}";

            var c = cls ?? new CharacterClass { HitDie = 8 };
            txtName.Text = c.Name;
            cboSource.Text = cls == null || asHomebrewCopy ? Homebrew : c.Source;
            cboHitDie.Text = c.HitDie > 0 ? "d" + c.HitDie : "";
            txtSubclassTitle.Text = c.SubclassTitle;
            txtSaves.Text = c.SavingThrows;
            txtArmor.Text = c.ArmorProficiencies;
            txtWeapons.Text = c.WeaponProficiencies;
            txtTools.Text = c.ToolProficiencies;
            txtSkills.Text = c.Skills;
            cboSpellAbility.Text = c.SpellcastingAbility;
            cboProgression.Text = c.CasterProgression;
            txtEquipment.Text = c.StartingEquipment;
            txtMulticlass.Text = c.Multiclassing;
            txtDescription.Text = c.Description;

            _columns.AddRange(ClassTableHelper.CopyColumns(c.Columns));
            foreach (var f in ClassTableHelper.CopyFeatures(c.Features)) _features.Add(new FeatureView(f));
            Initialize();
        }

        /// <summary>Edits a subclass (null to create one for <paramref name="classId"/>).</summary>
        public ClassEditWindow(Subclass sub, IList<CharacterClass> classes, Guid classId, IEnumerable<string> sources, bool asHomebrewCopy = false)
            : this(true, sources)
        {
            _id = sub == null || asHomebrewCopy ? Guid.NewGuid() : sub.Id;
            Title = tbHeader.Text = sub == null ? "New Subclass" : asHomebrewCopy ? $"New Homebrew Subclass (from {sub.Name})" : $"Edit Subclass — {sub.Name}";

            var choices = classes.Select(c => new ClassChoice(c)).ToList();
            cboClass.ItemsSource = choices;
            cboClass.SelectedItem = choices.FirstOrDefault(c => c.Class.Id == (sub?.ClassId ?? classId)) ?? choices.FirstOrDefault();

            var s = sub ?? new Subclass();
            txtName.Text = s.Name;
            txtShortName.Text = s.ShortName;
            cboSource.Text = sub == null || asHomebrewCopy ? Homebrew : s.Source;
            cboSpellAbility.Text = s.SpellcastingAbility;
            cboProgression.Text = s.CasterProgression;
            txtDescription.Text = s.Description;

            _columns.AddRange(ClassTableHelper.CopyColumns(s.Columns));
            foreach (var f in ClassTableHelper.CopyFeatures(s.Features)) _features.Add(new FeatureView(f));
            Initialize();
        }

        private ClassEditWindow(bool isSubclass, IEnumerable<string> sources)
        {
            InitializeComponent();
            _isSubclass = isSubclass;
            _columns = new List<ClassTableColumn>();
            _features = new ObservableCollection<FeatureView>();

            cboSource.ItemsSource = sources.Concat(new[] { Homebrew }).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x).ToList();
            cboHitDie.ItemsSource = HitDice;
            cboSpellAbility.ItemsSource = Abilities;
            cboProgression.ItemsSource = Progressions;

            pnlShortName.Visibility = isSubclass ? Visibility.Visible : Visibility.Collapsed;
            colShortName.Width = isSubclass ? new GridLength(200) : new GridLength(0);
            pnlHitDie.Visibility = isSubclass ? Visibility.Collapsed : Visibility.Visible;
            colHitDie.Width = isSubclass ? new GridLength(0) : new GridLength(110);
            pnlClassFields.Visibility = isSubclass ? Visibility.Collapsed : Visibility.Visible;
            pnlClassTexts.Visibility = isSubclass ? Visibility.Collapsed : Visibility.Visible;
            pnlSubclassFields.Visibility = isSubclass ? Visibility.Visible : Visibility.Collapsed;
            chkGainsSubclass.Visibility = isSubclass ? Visibility.Collapsed : Visibility.Visible;
            tabTable.Content = isSubclass ? "EXTRA TABLE COLUMNS" : "CLASS TABLE";
        }

        private void Initialize()
        {
            SortFeatures();
            lbFeatures.ItemsSource = _features;
            RebuildGrid();
            Loaded += (s, e) => { txtName.Focus(); txtName.SelectAll(); };
        }

        // ── Tabs ─────────────────────────────────────────────────────────────

        private void Tab_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid();
            tabGeneral.IsChecked = sender == tabGeneral;
            tabTable.IsChecked = sender == tabTable;
            tabFeatures.IsChecked = sender == tabFeatures;
            panelGeneral.Visibility = sender == tabGeneral ? Visibility.Visible : Visibility.Collapsed;
            panelTable.Visibility = sender == tabTable ? Visibility.Visible : Visibility.Collapsed;
            panelFeatures.Visibility = sender == tabFeatures ? Visibility.Visible : Visibility.Collapsed;
            if (sender == tabFeatures && lbFeatures.SelectedItem == null && _features.Count > 0) lbFeatures.SelectedIndex = 0;
        }

        // ── Class table ──────────────────────────────────────────────────────

        /// <summary>Ends a cell edit in progress and copies the grid values into the columns.</summary>
        private void CommitGrid()
        {
            if (_table == null) return;
            gridTable.CommitEdit(DataGridEditingUnit.Row, true);
            ClassTableHelper.ReadBack(_table, _columns);
        }

        private void RebuildGrid(int selectColumn = -1)
        {
            _table = ClassTableHelper.Fill(gridTable, _columns, null, (Style)FindResource("GridEditBox"));
            cboColumn.ItemsSource = _columns.Select((c, i) => $"{i + 1}. {c.Name}").ToList();
            cboColumn.SelectedIndex = selectColumn >= 0 && selectColumn < _columns.Count ? selectColumn : -1;
        }

        private void cboColumn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cboColumn.SelectedIndex >= 0) txtColumnName.Text = _columns[cboColumn.SelectedIndex].Name;
        }

        private string NewColumnName()
        {
            string name = (txtColumnName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Type the column name first.", "Class table", MessageBoxButton.OK, MessageBoxImage.Information);
                txtColumnName.Focus();
            }
            return name;
        }

        private void btnAddColumn_Click(object sender, RoutedEventArgs e)
        {
            string name = NewColumnName();
            if (name.Length == 0) return;
            CommitGrid();

            // New columns go before the spell slots, which stay at the end of the table.
            int index = _columns.FindIndex(c => c.Group == ClassTableColumn.SpellSlotsGroup);
            if (index < 0) index = _columns.Count;
            _columns.Insert(index, new ClassTableColumn { Name = name, Values = Enumerable.Repeat("—", ClassTableColumn.Levels).ToList() });
            RebuildGrid(index);
        }

        private void btnRenameColumn_Click(object sender, RoutedEventArgs e)
        {
            int index = cboColumn.SelectedIndex;
            if (index < 0) return;
            string name = NewColumnName();
            if (name.Length == 0) return;
            CommitGrid();
            _columns[index].Name = name;
            RebuildGrid(index);
        }

        private void btnRemoveColumn_Click(object sender, RoutedEventArgs e)
        {
            int index = cboColumn.SelectedIndex;
            if (index < 0) return;
            if (MessageBox.Show($"Remove the column \"{_columns[index].Name}\"?", "Class table",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            CommitGrid();
            _columns.RemoveAt(index);
            RebuildGrid();
        }

        private void btnAddSlots_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid();
            var existing = new HashSet<string>(_columns.Where(c => c.Group == ClassTableColumn.SpellSlotsGroup).Select(c => c.Name));
            foreach (string level in ClassTableHelper.SlotLevels.Where(l => !existing.Contains(l)))
                _columns.Add(new ClassTableColumn
                {
                    Name = level, Group = ClassTableColumn.SpellSlotsGroup,
                    Values = Enumerable.Repeat("—", ClassTableColumn.Levels).ToList()
                });

            // Keep the slot columns in level order.
            var slots = _columns.Where(c => c.Group == ClassTableColumn.SpellSlotsGroup)
                                .OrderBy(c => Array.IndexOf(ClassTableHelper.SlotLevels, c.Name)).ToList();
            _columns.RemoveAll(c => c.Group == ClassTableColumn.SpellSlotsGroup);
            _columns.AddRange(slots);
            RebuildGrid();
        }

        // ── Features ─────────────────────────────────────────────────────────

        private void lbFeatures_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var feature = lbFeatures.SelectedItem as FeatureView;
            pnlFeatureEditor.DataContext = feature;
            pnlFeatureEditor.IsEnabled = feature != null;
        }

        private void btnAddFeature_Click(object sender, RoutedEventArgs e)
        {
            int level = (lbFeatures.SelectedItem as FeatureView)?.Level ?? 1;
            var feature = new FeatureView(new ClassFeature { Level = level, Name = "New feature", Description = "" });
            _features.Add(feature);
            SortFeatures();
            lbFeatures.SelectedItem = feature;
            lbFeatures.ScrollIntoView(feature);
            txtFeatureName.Focus();
            txtFeatureName.SelectAll();
        }

        private void btnDeleteFeature_Click(object sender, RoutedEventArgs e)
        {
            if (!(lbFeatures.SelectedItem is FeatureView feature)) return;
            int index = lbFeatures.SelectedIndex;
            _features.Remove(feature);
            if (_features.Count > 0) lbFeatures.SelectedIndex = Math.Min(index, _features.Count - 1);
        }

        private void txtFeatureLevel_LostFocus(object sender, RoutedEventArgs e)
        {
            var selected = lbFeatures.SelectedItem;
            SortFeatures();
            lbFeatures.SelectedItem = selected;
        }

        /// <summary>Keeps the list in level order (stable: features of a level keep their order).</summary>
        private void SortFeatures()
        {
            var sorted = _features.Select((f, i) => new { f, i }).OrderBy(x => x.f.Level).ThenBy(x => x.i).Select(x => x.f).ToList();
            for (int i = 0; i < sorted.Count; i++)
            {
                int current = _features.IndexOf(sorted[i]);
                if (current != i) _features.Move(current, i);
            }
        }

        // ── Save ─────────────────────────────────────────────────────────────

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            CommitGrid();
            string name = (txtName.Text ?? "").Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("The name is required.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                Tab_Click(tabGeneral, null);
                txtName.Focus();
                return;
            }

            var features = _features.Select(f => f.ToFeature()).ToList();

            if (_isSubclass)
            {
                if (!(cboClass.SelectedItem is ClassChoice choice))
                {
                    MessageBox.Show("Choose the class this subclass belongs to.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    Tab_Click(tabGeneral, null);
                    return;
                }
                ResultSubclass = new Subclass
                {
                    Id = _id, ClassId = choice.Class.Id, Name = name,
                    ShortName = NullIfEmpty(txtShortName.Text) ?? name,
                    Source = NullIfEmpty(cboSource.Text) ?? Homebrew,
                    SpellcastingAbility = NullIfEmpty(cboSpellAbility.Text),
                    CasterProgression = NullIfEmpty(cboProgression.Text),
                    Description = NullIfEmpty(txtDescription.Text),
                    Columns = ClassTableHelper.CopyColumns(_columns), Features = features,
                };
            }
            else
            {
                var die = Regex.Match(cboHitDie.Text ?? "", @"\d+");
                ResultClass = new CharacterClass
                {
                    Id = _id, Name = name,
                    Source = NullIfEmpty(cboSource.Text) ?? Homebrew,
                    HitDie = die.Success ? int.Parse(die.Value) : 0,
                    SubclassTitle = NullIfEmpty(txtSubclassTitle.Text),
                    SavingThrows = NullIfEmpty(txtSaves.Text),
                    ArmorProficiencies = NullIfEmpty(txtArmor.Text),
                    WeaponProficiencies = NullIfEmpty(txtWeapons.Text),
                    ToolProficiencies = NullIfEmpty(txtTools.Text),
                    Skills = NullIfEmpty(txtSkills.Text),
                    SpellcastingAbility = NullIfEmpty(cboSpellAbility.Text),
                    CasterProgression = NullIfEmpty(cboProgression.Text),
                    StartingEquipment = NullIfEmpty(txtEquipment.Text),
                    Multiclassing = NullIfEmpty(txtMulticlass.Text),
                    Description = NullIfEmpty(txtDescription.Text),
                    Columns = ClassTableHelper.CopyColumns(_columns), Features = features,
                };
            }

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

        // ── View models ──────────────────────────────────────────────────────

        /// <summary>"Barbarian (PHB)" in the class choice.</summary>
        private class ClassChoice
        {
            public ClassChoice(CharacterClass c) { Class = c; }
            public CharacterClass Class { get; }
            public override string ToString() => $"{Class.Name} ({Class.Source})";
        }

        public class FeatureView : INotifyPropertyChanged
        {
            private int _level;
            private string _name;

            public FeatureView(ClassFeature f)
            {
                _level = Math.Max(1, Math.Min(ClassTableColumn.Levels, f.Level));
                _name = f.Name;
                Description = f.Description;
                GainsSubclassFeature = f.GainsSubclassFeature;
            }

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnChanged(string n) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

            /// <summary>1 to 20 (out-of-range values are brought back in range).</summary>
            public int Level
            {
                get => _level;
                set { _level = Math.Max(1, Math.Min(ClassTableColumn.Levels, value)); OnChanged(nameof(Level)); OnChanged(nameof(LevelText)); }
            }

            public string Name
            {
                get => _name;
                set { _name = value; OnChanged(nameof(Name)); }
            }

            public string Description { get; set; }
            public bool GainsSubclassFeature { get; set; }
            public string LevelText => Spell.Ordinal(_level);

            public ClassFeature ToFeature() => new ClassFeature
            {
                Level = _level,
                Name = string.IsNullOrWhiteSpace(_name) ? "Feature" : _name.Trim(),
                Description = Description,
                GainsSubclassFeature = GainsSubclassFeature,
            };
        }
    }
}

using Controllers.Controllers;
using Data.Objects;
using DMTools.Controls;
using DMTools.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DMTools.Pages
{
    /// <summary>
    /// Classes and subclasses: browse them like the rules (information, class table, features by level),
    /// and create, edit, copy or delete any of them.
    /// </summary>
    public partial class ClassesPage : Page
    {
        private static readonly Brush Amber = Brush("#FFE69A28");
        private static readonly Brush AmberSoft = Brush("#CCE69A28");
        private static readonly Brush Text = Brush("#E6DCCB");
        private static readonly Brush Muted = Brush("#99E6D3B8");
        private static readonly Brush Rule = Brush("#33E69A28");

        private List<CharacterClass> _classes = new List<CharacterClass>();
        private List<Subclass> _subclasses = new List<Subclass>();
        private CharacterClass _currentClass;
        private Subclass _currentSubclass; // set when a subclass is shown, else null
        private readonly DispatcherTimer _filterTimer;
        private bool _loaded;

        public ClassesPage()
        {
            InitializeComponent();
            _filterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _filterTimer.Tick += (s, e) => { _filterTimer.Stop(); ApplyFilter(); };
        }

        private static Brush Brush(string hex) => (Brush)new BrushConverter().ConvertFromString(hex);

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return; // coming back to the page: keep the state
            _loaded = true;
            Reload();
        }

        /// <summary>Reads everything again and selects the given class / subclass.</summary>
        private void Reload(Guid? classId = null, Guid? subclassId = null)
        {
            try
            {
                _classes = ClassesDataController.LoadClasses();
                _subclasses = ClassesDataController.LoadSubclasses();
                _currentClass = classId.HasValue ? _classes.FirstOrDefault(c => c.Id == classId) : null;
                ApplyFilter();
                if (subclassId.HasValue)
                {
                    var sub = (lbSubclasses.ItemsSource as IEnumerable<Subclass>)?.FirstOrDefault(s => s.Id == subclassId);
                    if (sub != null) { lbSubclasses.SelectedItem = sub; lbSubclasses.ScrollIntoView(sub); }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Lists & filter ───────────────────────────────────────────────────

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_loaded) return;
            _filterTimer.Stop();
            _filterTimer.Start();
        }

        private bool Visible(string source) => sourceFilter.Shows(source);

        private static bool Matches(string text, string search) => (text ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>A class is listed when its name, or one of its subclasses, matches the search.</summary>
        private void ApplyFilter()
        {
            string search = (txtSearch.Text ?? "").Trim();
            var list = _classes.Where(c => Visible(c.Source) &&
                (search.Length == 0 || Matches(c.Name, search) ||
                 _subclasses.Any(s => s.ClassId == c.Id && Visible(s.Source) && Matches(s.Name, search)))).ToList();

            var keep = _currentClass;
            lbClasses.ItemsSource = list;
            if (list.Count == 0) { ShowNothing(_classes.Count == 0 ? "No classes yet — run the database tool (option 1) to import them, or create one." : "No class matches the search."); RefreshSubclasses(); return; }

            var target = keep != null ? list.FirstOrDefault(c => c.Id == keep.Id) : null;
            lbClasses.SelectedItem = target ?? list[0];
            RefreshSubclasses();
        }

        private void RefreshSubclasses()
        {
            var cls = lbClasses.SelectedItem as CharacterClass;
            string search = (txtSearch.Text ?? "").Trim();
            var subs = cls == null ? new List<Subclass>() : _subclasses.Where(s => s.ClassId == cls.Id && Visible(s.Source)).ToList();
            // While searching, a class found through its subclasses lists only those.
            if (search.Length > 0 && cls != null && !Matches(cls.Name, search)) subs = subs.Where(s => Matches(s.Name, search)).ToList();

            lbSubclasses.ItemsSource = subs;
            tbSubclassesLabel.Text = cls == null ? "SUBCLASSES"
                : (string.IsNullOrEmpty(cls.SubclassTitle) ? "SUBCLASSES" : cls.SubclassTitle.ToUpperInvariant()) + $"  ({subs.Count})";
            btnNewSubclass.IsEnabled = cls != null;
        }

        private void lbClasses_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(lbClasses.SelectedItem is CharacterClass cls)) return;
            bool changed = _currentClass?.Id != cls.Id;
            _currentClass = cls;
            if (changed || _currentSubclass == null) ShowClass(cls);
            RefreshSubclasses();
        }

        /// <summary>Clicking the selected class again (while a subclass is shown) goes back to the class.</summary>
        private void lbClasses_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var item = ItemsControl.ContainerFromElement(lbClasses, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (item?.DataContext is CharacterClass cls && cls == _currentClass && _currentSubclass != null) ShowClass(cls);
        }

        private void lbSubclasses_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbSubclasses.SelectedItem is Subclass sub) ShowSubclass(sub);
        }

        // ── Details ──────────────────────────────────────────────────────────

        private void ShowNothing(string message)
        {
            _currentSubclass = null;
            pnlDetails.Visibility = Visibility.Collapsed;
            tbEmpty.Visibility = Visibility.Visible;
            tbEmpty.Text = message;
        }

        private void ShowClass(CharacterClass c)
        {
            _currentSubclass = null;
            lbSubclasses.SelectedItem = null;
            BeginDetails(c.Name);
            int subCount = _subclasses.Count(s => s.ClassId == c.Id);
            tbMeta.Text = string.Join(" · ", new[] { c.Source, c.HitDie > 0 ? $"d{c.HitDie} hit die" : null,
                $"{subCount} {(string.IsNullOrEmpty(c.SubclassTitle) ? "subclass" : c.SubclassTitle.ToLowerInvariant())}{(subCount == 1 ? "" : "s")}" }
                .Where(x => !string.IsNullOrEmpty(x)));

            string lower = (c.Name ?? "").ToLowerInvariant();
            if (c.HitDie > 0)
            {
                Heading("Hit Points");
                Field("Hit Dice", $"1d{c.HitDie} per {lower} level");
                Field("Hit Points at 1st Level", $"{c.HitDie} + your Constitution modifier");
                Field("Hit Points at Higher Levels", $"1d{c.HitDie} (or {c.HitDie / 2 + 1}) + your Constitution modifier per {lower} level after 1st");
            }

            Heading("Proficiencies");
            Field("Armor", c.ArmorProficiencies ?? "None");
            Field("Weapons", c.WeaponProficiencies ?? "None");
            Field("Tools", c.ToolProficiencies ?? "None");
            Field("Saving Throws", c.SavingThrows ?? "None");
            Field("Skills", c.Skills ?? "None");

            Spellcasting(c.SpellcastingAbility, c.CasterProgression);

            if (!string.IsNullOrEmpty(c.StartingEquipment)) { Heading("Equipment"); Paragraph(c.StartingEquipment); }
            if (!string.IsNullOrEmpty(c.Multiclassing)) { Heading("Multiclassing"); Paragraph(c.Multiclassing); }

            Heading("The " + c.Name);
            Table(c.Columns, c.Features);

            Features("Class Features", c.Features);

            if (!string.IsNullOrEmpty(c.Description)) { Heading("About the " + c.Name); Paragraph(c.Description, italic: true); }
        }

        private void ShowSubclass(Subclass s)
        {
            _currentSubclass = s;
            var cls = _classes.FirstOrDefault(c => c.Id == s.ClassId);
            BeginDetails(s.Name);
            tbMeta.Text = string.Join(" · ", new[] { s.Source,
                cls != null ? $"{cls.Name} {(string.IsNullOrEmpty(cls.SubclassTitle) ? "subclass" : cls.SubclassTitle.ToLowerInvariant())}" : null }
                .Where(x => !string.IsNullOrEmpty(x)));

            if (!string.IsNullOrEmpty(s.Description)) { Heading("Description"); Paragraph(s.Description); }
            Spellcasting(s.SpellcastingAbility, s.CasterProgression);

            if (s.Columns.Count > 0)
            {
                Heading("Table");
                Table(s.Columns, s.Features);
            }

            Features("Subclass Features", s.Features);
        }

        private void BeginDetails(string name)
        {
            tbEmpty.Visibility = Visibility.Collapsed;
            pnlDetails.Visibility = Visibility.Visible;
            tbName.Text = name;
            spBody.Children.Clear();
            svDetails.ScrollToTop();
        }

        private void Spellcasting(string ability, string progression)
        {
            if (string.IsNullOrEmpty(ability) && string.IsNullOrEmpty(progression)) return;
            Heading("Spellcasting");
            if (!string.IsNullOrEmpty(ability)) Field("Spellcasting Ability", ability);
            if (!string.IsNullOrEmpty(progression)) Field("Caster Progression", progression);
        }

        private void Features(string title, List<ClassFeature> features)
        {
            Heading(title);
            if (features.Count == 0) { Paragraph("No features yet.", italic: true); return; }

            foreach (var f in features.OrderBy(f => f.Level))
            {
                var head = new TextBlock { FontFamily = new FontFamily("Georgia"), FontSize = 13, Margin = new Thickness(0, 12, 0, 3), TextWrapping = TextWrapping.Wrap };
                head.Inlines.Add(new Run(Spell.Ordinal(f.Level) + " level  ") { Foreground = Muted, FontSize = 11 });
                head.Inlines.Add(new Run(f.Name) { Foreground = Amber, FontWeight = FontWeights.Bold });
                if (f.GainsSubclassFeature) head.Inlines.Add(new Run("  · subclass feature") { Foreground = Muted, FontStyle = FontStyles.Italic, FontSize = 11 });
                spBody.Children.Add(head);
                if (!string.IsNullOrEmpty(f.Description)) Paragraph(f.Description);
            }
        }

        private void Table(List<ClassTableColumn> columns, List<ClassFeature> features)
        {
            var grid = new DataGrid
            {
                Style = (Style)FindResource("DarkGrid"),
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(0, 2, 0, 4),
            };
            // The page scrolls, not the table.
            grid.PreviewMouseWheel += (s, e) =>
            {
                e.Handled = true;
                svDetails.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = grid });
            };
            ClassTableHelper.Fill(grid, columns, features);
            spBody.Children.Add(grid);
        }

        private void Heading(string text)
        {
            spBody.Children.Add(new TextBlock
            {
                Text = text, FontFamily = new FontFamily("Georgia"), FontSize = 16, FontStyle = FontStyles.Italic,
                Foreground = Amber, Margin = new Thickness(0, 20, 0, 4),
            });
            spBody.Children.Add(new Border { Height = 1, Background = Rule, Margin = new Thickness(0, 0, 0, 6) });
        }

        private void Field(string label, string value)
        {
            var tb = new TextBlock { Style = (Style)FindResource("BodyText"), Margin = new Thickness(0, 1, 0, 1) };
            tb.Inlines.Add(new Run(label + ": ") { Foreground = AmberSoft, FontWeight = FontWeights.Bold });
            tb.Inlines.Add(new Run(value));
            spBody.Children.Add(tb);
        }

        /// <summary>
        /// Shows a description written in the book's text conventions (see BookText): "## " headings, "Sidebar:" boxes,
        /// "&gt; " quotes, bullets, tables and *italics*.
        /// </summary>
        private void Paragraph(string text, bool italic = false)
        {
            var blocks = DMTools.Core.Books.BookText.Parse(text);
            Panel target = spBody;
            foreach (var block in blocks) AddBlock(target, block, italic);
        }

        private void AddBlock(Panel target, DMTools.Core.Books.BookBlock block, bool italic)
        {
            switch (block.Kind)
            {
                case DMTools.Core.Books.BookBlockKind.Heading:
                    target.Children.Add(new TextBlock
                    {
                        Text = block.Text, FontFamily = new FontFamily("Georgia"), FontSize = block.Level == 1 ? 14 : 12.5,
                        FontWeight = FontWeights.Bold, Foreground = AmberSoft, Margin = new Thickness(0, 12, 0, 2), TextWrapping = TextWrapping.Wrap,
                    });
                    break;

                case DMTools.Core.Books.BookBlockKind.Quote:
                {
                    var quote = RichBlock(string.Join("\n", block.Lines), true);
                    quote.Margin = new Thickness(18, 6, 18, 0);
                    target.Children.Add(quote);
                    if (!string.IsNullOrEmpty(block.By))
                    {
                        var by = RichBlock("— " + block.By, true);
                        by.HorizontalAlignment = HorizontalAlignment.Right;
                        by.Margin = new Thickness(18, 2, 18, 6);
                        target.Children.Add(by);
                    }
                    break;
                }

                case DMTools.Core.Books.BookBlockKind.Note:
                {
                    var inner = new StackPanel();
                    string title = block.IsSidebar ? block.Text : "Note";
                    if (!string.IsNullOrEmpty(title))
                        inner.Children.Add(new TextBlock { Text = title, FontFamily = new FontFamily("Georgia"), FontWeight = FontWeights.Bold, Foreground = AmberSoft, Margin = new Thickness(0, 0, 0, 3), TextWrapping = TextWrapping.Wrap });
                    foreach (var b in DMTools.Core.Books.BookText.Parse(string.Join("\n", block.Lines))) AddBlock(inner, b, italic);
                    target.Children.Add(new Border
                    {
                        Child = inner, Background = Brush("#14E69A28"), BorderBrush = Rule, BorderThickness = new Thickness(2, 0, 0, 0),
                        Padding = new Thickness(10, 6, 10, 8), Margin = new Thickness(0, 6, 0, 6),
                    });
                    break;
                }

                case DMTools.Core.Books.BookBlockKind.Table:
                {
                    var lines = new List<string>();
                    if (!string.IsNullOrEmpty(block.Text)) lines.Add(block.Text);
                    lines.AddRange(block.Lines);
                    target.Children.Add(RichBlock(string.Join("\n", lines), italic));
                    break;
                }

                case DMTools.Core.Books.BookBlockKind.Bullet:
                case DMTools.Core.Books.BookBlockKind.Option:
                {
                    var tb = RichBlock("• " + block.Text, italic);
                    tb.Margin = new Thickness(block.Kind == DMTools.Core.Books.BookBlockKind.Option ? 28 : 12, 1, 0, 1);
                    target.Children.Add(tb);
                    break;
                }

                default:
                    target.Children.Add(RichBlock(block.Text, italic));
                    break;
            }
        }

        /// <summary>A paragraph whose *words between asterisks* are in italics.</summary>
        private TextBlock RichBlock(string text, bool italic)
        {
            var tb = new TextBlock
            {
                Style = (Style)FindResource("BodyText"), Foreground = italic ? Muted : Text,
                FontStyle = italic ? FontStyles.Italic : FontStyles.Normal, LineHeight = 18,
            };
            var parts = System.Text.RegularExpressions.Regex.Split(text ?? "", @"\*([^*\n]+?)\*");
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                var run = new Run(parts[i]);
                if (i % 2 == 1) run.FontStyle = FontStyles.Italic;
                tb.Inlines.Add(run);
            }
            return tb;
        }

        // ── Create / edit / copy / delete ────────────────────────────────────

        private IEnumerable<string> Sources() => _classes.Select(c => c.Source).Concat(_subclasses.Select(s => s.Source));

        private void btnNewClass_Click(object sender, RoutedEventArgs e) => EditClass(null, copy: false);

        private void btnNewSubclass_Click(object sender, RoutedEventArgs e)
        {
            if (_currentClass != null) EditSubclass(null, copy: false);
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSubclass != null) EditSubclass(_currentSubclass, copy: false);
            else if (_currentClass != null) EditClass(_currentClass, copy: false);
        }

        private void btnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (_currentSubclass != null) EditSubclass(_currentSubclass, copy: true);
            else if (_currentClass != null) EditClass(_currentClass, copy: true);
        }

        private void EditClass(CharacterClass existing, bool copy)
        {
            try
            {
                var window = new ClassEditWindow(existing, Sources(), copy) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() != true || window.ResultClass == null) return;

                var saved = window.ResultClass;
                ClassesDataController.SaveClass(saved);

                // A homebrew copy of a class can take its subclasses along.
                int subCount = copy ? _subclasses.Count(s => s.ClassId == existing.Id) : 0;
                if (subCount > 0 && MessageBox.Show($"Also copy the {subCount} subclass{(subCount == 1 ? "" : "es")} of {existing.Name} to {saved.Name}?",
                        "Copy class", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    foreach (var s in _subclasses.Where(s => s.ClassId == existing.Id).ToList())
                        ClassesDataController.SaveSubclass(ClassTableHelper.Copy(s, Guid.NewGuid(), saved.Id));
                }

                _currentSubclass = null;
                Reload(saved.Id);
                NotificationHelper.NewNotification("Class", $"{saved.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditSubclass(Subclass existing, bool copy)
        {
            try
            {
                var window = new ClassEditWindow(existing, _classes, _currentClass.Id, Sources(), copy) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() != true || window.ResultSubclass == null) return;

                var saved = window.ResultSubclass;
                ClassesDataController.SaveSubclass(saved);
                Reload(saved.ClassId, saved.Id);
                NotificationHelper.NewNotification("Subclass", $"{saved.Name} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Export to PDF ────────────────────────────────────────────────────

        /// <summary>
        /// The class's subclasses the list shows (the source boxes), in the order the book prints them: the Player's
        /// Handbook ones, the other books, then homebrew, Unearthed Arcana, tweets and streams.
        /// </summary>
        private List<Subclass> SubclassesToPrint(CharacterClass cls)
            => _subclasses.Where(s => s.ClassId == cls.Id && Visible(s.Source))
                .OrderBy(s => s.Source == "PHB" ? -1 : (int)SourceKinds.Of(s.Source))
                .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

        private static string Count(int n, string word) => n + " " + word + (n == 1 ? "" : word.EndsWith("s") ? "es" : "s");

        private async void btnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var cls = _currentClass;
            if (cls == null) return;
            var owner = Window.GetWindow(this);

            var subclasses = SubclassesToPrint(cls);
            string subTitle = string.IsNullOrWhiteSpace(cls.SubclassTitle) ? "subclass" : cls.SubclassTitle.ToLowerInvariant();
            string summary = $"{cls.Name}: its lore, the class table and features, then its {Count(subclasses.Count, subTitle)} one after another"
                + $" ({sourceFilter.Description}: the source boxes of the page choose which)."
                + " The opening of the lore starts the document; an introduction typed here comes before it instead.";

            var options = new BookExportWindow(cls.Name, summary, null, null, "Part 1 | Classes") { Owner = owner };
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
                string path = save.FileName, title = options.BookTitle, footer = options.Footer, intro = options.Intro;
                await System.Threading.Tasks.Task.Run(() => DMTools.Helpers.Book.EdgePdfPrinter.Print(DMTools.Core.Books.ClassBook.Build(new DMTools.Core.Books.ClassChapter(LegacyCopies.Of(cls), LegacyCopies.Of(subclasses)), new DMTools.Core.Books.BookOptions(title, footer, intro)).ToHtml(), path));
                NotificationHelper.NewNotification("Export to PDF", $"{cls.Name} and {subclasses.Count} {subTitle}{(subclasses.Count == 1 ? "" : "s")} exported",
                    Notifications.Wpf.NotificationType.Success);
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

        /// <summary>Every class (in the list's order) with its subclasses, in one PDF.</summary>
        private async void btnExportAllPdf_Click(object sender, RoutedEventArgs e)
        {
            if (_classes.Count == 0) return;
            var owner = Window.GetWindow(this);

            // What the list shows: the classes of the ticked sources, each with its subclasses of the ticked sources.
            var chapters = _classes
                .Where(c => Visible(c.Source))
                .Select(c => new DMTools.Core.Books.ClassChapter(LegacyCopies.Of(c), LegacyCopies.Of(SubclassesToPrint(c))))
                .ToList();
            if (chapters.Count == 0)
            {
                MessageBox.Show("No class matches the source boxes: tick at least one.", "Export to PDF", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string summary = $"{Count(chapters.Count, "class")} and their {Count(chapters.Sum(c => c.Subclasses.Count), "subclass")}"
                + $" ({sourceFilter.Description}: the source boxes of the page choose which), each class starting a new page:"
                + " its lore, table and features, then its subclasses. This is a long document: creating it takes a minute or two.";

            var options = new BookExportWindow("Classes", summary, null, null, "Part 1 | Classes") { Owner = owner };
            if (options.ShowDialog() != true) return;

            var save = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export to PDF",
                Filter = "PDF document (*.pdf)|*.pdf",
                DefaultExt = ".pdf",
                FileName = SafeFileName(options.BookTitle) + ".pdf",
            };
            if (save.ShowDialog(owner) != true) return;

            btnExportAllPdf.IsEnabled = false;
            btnExportPdf.IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                string path = save.FileName, title = options.BookTitle, footer = options.Footer, intro = options.Intro;
                await System.Threading.Tasks.Task.Run(() => DMTools.Helpers.Book.EdgePdfPrinter.Print(DMTools.Core.Books.ClassBook.BuildAll(chapters, new DMTools.Core.Books.BookOptions(title, footer, intro)).ToHtml(), path, timeoutMs: 15 * 60 * 1000));
                NotificationHelper.NewNotification("Export to PDF", $"{chapters.Count} classes and {chapters.Sum(c => c.Subclasses.Count)} subclasses exported",
                    Notifications.Wpf.NotificationType.Success);
                DefaultApplication.Open(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Export to PDF", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                btnExportAllPdf.IsEnabled = true;
                btnExportPdf.IsEnabled = true;
            }
        }

        private static string SafeFileName(string name)
        {
            string safe = new string((name ?? "").Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
            return safe.Length == 0 ? "Class" : safe;
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentSubclass != null)
                {
                    var sub = _currentSubclass;
                    if (MessageBox.Show($"Delete the subclass \"{sub.Name}\"?", "Delete subclass",
                            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    ClassesDataController.DeleteSubclass(sub.Id);
                    _currentSubclass = null;
                    Reload(sub.ClassId);
                }
                else if (_currentClass != null)
                {
                    var cls = _currentClass;
                    int subCount = _subclasses.Count(s => s.ClassId == cls.Id);
                    string extra = subCount > 0 ? $"\n\nIts {subCount} subclass{(subCount == 1 ? "" : "es")} will be deleted too." : "";
                    if (MessageBox.Show($"Delete the class \"{cls.Name}\" ({cls.Source})?{extra}", "Delete class",
                            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    ClassesDataController.DeleteClass(cls.Id);
                    _currentClass = null;
                    Reload();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

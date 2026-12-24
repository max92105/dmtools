using Data.Objects;
using DMTools.Core.Books;
using DMTools.Helpers;
using DMTools.Helpers.Book;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace DMTools.Pages
{
    /// <summary>
    /// Creates or edits a feat. A live preview shows the feat exactly as the PDF export prints it, with the
    /// problems that would make it print differently from what is meant; the text is tidied on save.
    /// </summary>
    public partial class FeatEditWindow : DMTools.Helpers.DarkWindow
    {
        public const string Homebrew = "Homebrew";

        private readonly Feat _original;
        private readonly BookPreview _preview;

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

            _preview = new BookPreview(gridPreview, tbPreviewMessage, PreviewHtml);
            _preview.Refreshing += UpdateChecks;
            cboSource.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(Field_Changed));
            cboSource.SelectionChanged += (s, e) => SchedulePreview();

            Loaded += (s, e) =>
            {
                txtName.Focus();
                txtName.SelectAll();
                _preview.Start();
            };
            Closed += (s, e) => _preview.Dispose();
        }

        // ── Preview ──────────────────────────────────────────────────────────

        private void Field_Changed(object sender, TextChangedEventArgs e) => SchedulePreview();

        private void SchedulePreview() => _preview?.Schedule();

        /// <summary>The feat as it prints (a placeholder name while it has none).</summary>
        private string PreviewHtml()
        {
            var feat = CurrentFeat();
            if (string.IsNullOrWhiteSpace(feat.Name)) feat.Name = "Feat Name";
            return string.Join("\n", FeatBook.EntryBlocks(LegacyCopies.Of(feat)));
        }

        /// <summary>Shows what the ability score increase prints as, and the problems found in the feat.</summary>
        private void UpdateChecks()
        {
            var feat = CurrentFeat();
            var problems = FeatBook.Check(LegacyCopies.Of(feat)).Where(p => !p.StartsWith("The feat needs a name")).ToList();
            icChecks.ItemsSource = problems;
            tbChecksOk.Visibility = problems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            var increases = FeatBook.DescribeIncrease(feat.AbilityIncrease, official: !IsHomebrew(feat));
            tbAbilityHint.Text = increases.Count == 0
                ? "e.g. +1 Strength  ·  +1 to Strength or Dexterity  ·  +1 to any ability score  ·  +2 Wisdom (max 22)"
                : "Prints as: " + string.Join(" ", increases);
        }

        /// <summary>The feat as typed, tidied the way Save tidies it.</summary>
        private Feat CurrentFeat()
        {
            return new Feat
            {
                Id = _original?.Id ?? Guid.Empty,
                Name = EntryTextCleaner.Name(txtName.Text),
                Source = string.IsNullOrWhiteSpace(cboSource.Text) ? Homebrew : cboSource.Text.Trim(),
                Prerequisite = EntryTextCleaner.Prerequisite(txtPrerequisite.Text),
                AbilityIncrease = EntryTextCleaner.AbilityIncrease(txtAbility.Text),
                Description = EntryTextCleaner.Description(txtDescription.Text),
            };
        }

        private static bool IsHomebrew(Feat feat) => string.Equals(feat.Source, Homebrew, StringComparison.OrdinalIgnoreCase);

        // ── Formatting buttons ───────────────────────────────────────────────

        /// <summary>Adds "• " to the selected lines (or the line of the caret), or removes it when they all have it.</summary>
        private void btnBullet_Click(object sender, RoutedEventArgs e)
        {
            var box = txtDescription;
            string text = box.Text ?? "";
            int selStart = box.SelectionStart, selEnd = selStart + box.SelectionLength;
            int from = selStart == 0 ? 0 : text.LastIndexOf('\n', selStart - 1) + 1;
            int to = text.IndexOf('\n', selEnd > selStart && selEnd > 0 && text[selEnd - 1] == '\n' ? selEnd - 1 : selEnd);
            if (to < 0) to = text.Length;

            var lines = text.Substring(from, to - from).Split('\n');
            bool allBullets = lines.Where(l => l.Trim().Length > 0).All(l => BookText.IsBulletLine(l.Trim()));
            var changed = lines.Select(l =>
            {
                string t = l.Trim();
                if (t.Length == 0) return l;
                return allBullets ? t.Substring(1).TrimStart() : "• " + t;
            });
            string block = string.Join("\n", changed);
            box.Text = text.Substring(0, from) + block + text.Substring(to);
            box.Select(from, block.Length);
            box.Focus();
        }

        private void btnOptions_Click(object sender, RoutedEventArgs e)
            => InsertOnOwnLines("Choose one of the following:\n• \n• ", "Choose one of the following:\n• ".Length);

        private void btnTable_Click(object sender, RoutedEventArgs e)
            => InsertOnOwnLines("Table Title\nd6 | Effect\n1 | \n2 | ", 0, selectLength: "Table Title".Length);

        /// <summary>Adds the Note sidebar at the end, after a blank line, and puts the caret in it.</summary>
        private void btnNote_Click(object sender, RoutedEventArgs e)
        {
            string text = (txtDescription.Text ?? "").TrimEnd();
            txtDescription.Text = (text.Length == 0 ? "" : text + "\n\n") + "Note: ";
            txtDescription.CaretIndex = txtDescription.Text.Length;
            txtDescription.Focus();
        }

        /// <summary>Inserts lines at the caret, on lines of their own.</summary>
        private void InsertOnOwnLines(string insert, int caretOffset, int selectLength = 0)
        {
            var box = txtDescription;
            string text = box.Text ?? "";
            int at = box.SelectionStart + box.SelectionLength;
            string before = text.Substring(0, at), after = text.Substring(at);
            if (before.Length > 0 && !before.EndsWith("\n")) insert = "\n" + insert;
            if (after.Length > 0 && !after.StartsWith("\n")) insert += "\n";
            int start = before.Length + (insert.StartsWith("\n") ? 1 : 0);
            box.Text = before + insert + after;
            box.Select(start + caretOffset, selectLength);
            box.Focus();
        }

        private void btnGuide_Click(object sender, RoutedEventArgs e)
            => bdGuide.Visibility = bdGuide.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;

        // ── Save ─────────────────────────────────────────────────────────────

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var feat = CurrentFeat();
            if (string.IsNullOrEmpty(feat.Name))
            {
                MessageBox.Show("The feat needs a name.", "Feat", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtName.Focus();
                return;
            }

            var problems = FeatBook.Check(LegacyCopies.Of(feat));
            if (problems.Count > 0 &&
                MessageBox.Show("This feat may not print the way you mean:\n\n• " + string.Join("\n• ", problems) + "\n\nSave it anyway?",
                    "Feat", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            feat.Id = _original?.Id ?? Guid.NewGuid();
            Result = feat;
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

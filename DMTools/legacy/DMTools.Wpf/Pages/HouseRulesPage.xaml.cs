using Controllers.Controllers;
using Data.Objects;
using DMTools.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DMTools.Pages
{
    /// <summary>House rules: your own rules as reference text, with tables, editable and in the order you choose.</summary>
    public partial class HouseRulesPage : Page
    {
        private List<HouseRule> _rules = new List<HouseRule>();
        private HouseRule _current;
        private bool _loaded;

        public HouseRulesPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            Reload();
        }

        private void Reload(Guid? select = null)
        {
            try
            {
                _rules = HouseRulesDataController.LoadRules();
                if (select.HasValue) _current = _rules.FirstOrDefault(r => r.Id == select.Value);
                else if (_current != null) _current = _rules.FirstOrDefault(r => r.Id == _current.Id);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_loaded) ApplyFilter();
        }

        private void ApplyFilter()
        {
            string search = (txtSearch.Text ?? "").Trim();
            var list = _rules.Where(r => search.Length == 0 ||
                (r.Title ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (r.Content ?? "").IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            lbRules.ItemsSource = list;
            lbRules.SelectedItem = _current != null && list.Contains(_current) ? _current : list.FirstOrDefault();
            if (lbRules.SelectedItem == null) Show(null);
        }

        private void lbRules_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lbRules.SelectedItem is HouseRule rule) Show(rule);
        }

        private void lbRules_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lbRules.SelectedItem is HouseRule rule) Edit(rule);
        }

        private void Show(HouseRule rule)
        {
            _current = rule;
            pnlRule.Visibility = rule != null ? Visibility.Visible : Visibility.Collapsed;
            tbEmpty.Visibility = rule != null ? Visibility.Collapsed : Visibility.Visible;
            if (rule == null) return;

            tbTitle.Text = rule.Title;
            spContent.Children.Clear();
            RuleTextRenderer.Render(rule.Content, spContent);
            svRule.ScrollToTop();
        }

        // ── Create / edit / delete / order ───────────────────────────────────

        private void btnNew_Click(object sender, RoutedEventArgs e) => Edit(null);

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_current != null) Edit(_current);
        }

        private void Edit(HouseRule existing)
        {
            try
            {
                var window = new HouseRuleEditWindow(existing) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() != true) return;

                var rule = existing ?? new HouseRule { Id = Guid.NewGuid(), SortOrder = _rules.Count == 0 ? 0 : _rules.Max(r => r.SortOrder) + 1 };
                rule.Title = window.RuleTitle;
                rule.Content = window.RuleContent;
                HouseRulesDataController.SaveRule(rule);
                Reload(rule.Id);
                NotificationHelper.NewNotification("House rule", $"{rule.Title} saved", Notifications.Wpf.NotificationType.Success);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var rule = _current;
            if (rule == null) return;
            if (MessageBox.Show($"Delete the house rule \"{rule.Title}\"?", "Delete house rule",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            HouseRulesDataController.DeleteRule(rule.Id);
            _current = null;
            Reload();
        }

        private void btnUp_Click(object sender, RoutedEventArgs e) => Move(-1);
        private void btnDown_Click(object sender, RoutedEventArgs e) => Move(+1);

        private void Move(int delta)
        {
            if (_current == null) return;
            int index = _rules.IndexOf(_current), target = index + delta;
            if (index < 0 || target < 0 || target >= _rules.Count) return;
            _rules.RemoveAt(index);
            _rules.Insert(target, _current);
            HouseRulesDataController.SaveOrder(_rules);
            ApplyFilter();
        }
    }
}

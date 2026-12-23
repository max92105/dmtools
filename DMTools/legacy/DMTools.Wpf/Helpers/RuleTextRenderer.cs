using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DMTools.Helpers
{
    /// <summary>
    /// Shows house rule text: "## Title" lines are sub-headings, consecutive lines containing "|" are a table
    /// (first line = header), other lines are paragraphs. Empty lines separate blocks.
    /// </summary>
    public static class RuleTextRenderer
    {
        private static readonly Brush Amber = Make("#FFE69A28");
        private static readonly Brush AmberSoft = Make("#CCE69A28");
        private static readonly Brush Text = Make("#E6DCCB");
        private static readonly Brush Rule = Make("#33E69A28");
        private static readonly Brush HeaderBack = Make("#F50A0000");
        private static readonly Brush AltRow = Make("#0CFFFFFF");
        private static readonly FontFamily Georgia = new FontFamily("Georgia");

        private static Brush Make(string hex) => (Brush)new BrushConverter().ConvertFromString(hex);

        public static void Render(string text, Panel target)
        {
            var lines = (text ?? "").Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;

                if (line.StartsWith("##"))
                {
                    target.Children.Add(new TextBlock
                    {
                        Text = line.TrimStart('#').Trim(), FontFamily = Georgia, FontSize = 15, FontWeight = FontWeights.Bold,
                        Foreground = Amber, Margin = new Thickness(0, 16, 0, 6), TextWrapping = TextWrapping.Wrap,
                    });
                    continue;
                }

                if (IsTableLine(line))
                {
                    var rows = new List<string[]>();
                    while (i < lines.Length && IsTableLine(lines[i].Trim()))
                        rows.Add(lines[i++].Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray());
                    i--;
                    target.Children.Add(Table(rows));
                    continue;
                }

                target.Children.Add(new TextBlock
                {
                    Text = line, FontFamily = Georgia, FontSize = 13, Foreground = Text,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4), LineHeight = 19,
                });
            }
        }

        private static bool IsTableLine(string line) => line.Contains("|");

        private static FrameworkElement Table(List<string[]> rows)
        {
            int columns = rows.Max(r => r.Length);
            var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 260 };
            for (int c = 0; c < columns; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 110 });

            for (int r = 0; r < rows.Count; r++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                bool header = r == 0;
                for (int c = 0; c < columns; c++)
                {
                    var cell = new Border
                    {
                        Background = header ? HeaderBack : (r % 2 == 0 ? AltRow : Brushes.Transparent),
                        BorderBrush = Rule, BorderThickness = new Thickness(0, 0, c < columns - 1 ? 1 : 0, 1),
                        Padding = new Thickness(12, 5, 12, 5),
                        Child = new TextBlock
                        {
                            Text = c < rows[r].Length ? rows[r][c] : "",
                            FontFamily = Georgia, FontSize = header ? 11 : 13,
                            FontWeight = header ? FontWeights.Bold : FontWeights.Normal,
                            Foreground = header ? AmberSoft : Text,
                            TextWrapping = TextWrapping.Wrap,
                        },
                    };
                    Grid.SetRow(cell, r);
                    Grid.SetColumn(cell, c);
                    grid.Children.Add(cell);
                }
            }

            return new Border { BorderBrush = Rule, BorderThickness = new Thickness(1), Margin = new Thickness(0, 6, 0, 10), Child = grid, HorizontalAlignment = HorizontalAlignment.Left };
        }
    }
}

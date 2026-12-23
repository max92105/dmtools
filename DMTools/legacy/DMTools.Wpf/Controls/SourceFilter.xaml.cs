using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DMTools.Controls
{
    /// <summary>The kinds of sources: a book, homebrew, Unearthed Arcana playtest, or a tweet / stream.</summary>
    public enum SourceKind { Official, Homebrew, UnearthedArcana, TweetsAndStreams }

    public static class SourceKinds
    {
        public const string Homebrew = "Homebrew";

        /// <summary>"PHB", "XGE"... → Official; "Homebrew"; "UA..." → Unearthed Arcana; "Twitter", "Stream" → tweets and streams.</summary>
        public static SourceKind Of(string source)
        {
            string s = (source ?? "").Trim();
            if (s.Equals(Homebrew, StringComparison.OrdinalIgnoreCase)) return SourceKind.Homebrew;
            if (s.StartsWith("UA", StringComparison.OrdinalIgnoreCase)) return SourceKind.UnearthedArcana;
            if (s.Equals("Twitter", StringComparison.OrdinalIgnoreCase) || s.Equals("Stream", StringComparison.OrdinalIgnoreCase))
                return SourceKind.TweetsAndStreams;
            return SourceKind.Official;
        }

        public static string Label(SourceKind kind)
        {
            switch (kind)
            {
                case SourceKind.Homebrew: return "homebrew";
                case SourceKind.UnearthedArcana: return "Unearthed Arcana";
                case SourceKind.TweetsAndStreams: return "tweets & streams";
                default: return "official";
            }
        }
    }

    /// <summary>
    /// Check boxes choosing the kinds of sources a list shows (official, homebrew, Unearthed Arcana, tweets and streams),
    /// each on its own. The pages export what their list shows, so these choose what a PDF contains too.
    /// </summary>
    public partial class SourceFilter : UserControl
    {
        /// <summary>Raised when a box is ticked or unticked.</summary>
        public event RoutedEventHandler FilterChanged;

        public SourceFilter()
        {
            InitializeComponent();
        }

        /// <summary>Vertical in a filter sidebar, horizontal (the default) in a header.</summary>
        public Orientation Orientation
        {
            get => panel.Orientation;
            set => panel.Orientation = value;
        }

        public bool Shows(string source) => Shows(SourceKinds.Of(source));

        public bool Shows(SourceKind kind)
        {
            switch (kind)
            {
                case SourceKind.Homebrew: return chkHomebrew.IsChecked == true;
                case SourceKind.UnearthedArcana: return chkUa.IsChecked == true;
                case SourceKind.TweetsAndStreams: return chkTweets.IsChecked == true;
                default: return chkOfficial.IsChecked == true;
            }
        }

        /// <summary>The kinds shown, e.g. "official, homebrew and Unearthed Arcana".</summary>
        public string Description
        {
            get
            {
                var shown = Enum.GetValues(typeof(SourceKind)).Cast<SourceKind>().Where(Shows).Select(SourceKinds.Label).ToList();
                if (shown.Count == 0) return "no source";
                return shown.Count == 1 ? shown[0] : string.Join(", ", shown.Take(shown.Count - 1)) + " and " + shown.Last();
            }
        }

        /// <summary>Ticks every box (Clear Filters).</summary>
        public void ShowAll()
        {
            foreach (var box in new[] { chkOfficial, chkHomebrew, chkUa, chkTweets }) box.IsChecked = true;
        }

        private void Changed(object sender, RoutedEventArgs e) => FilterChanged?.Invoke(this, e);
    }
}

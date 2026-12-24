using DMTools.Core.Books;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// The live print preview of the editors: an Edge (WebView2) view showing blocks of book HTML on a parchment
    /// sheet one book column wide (<see cref="BookDocument.PreviewShellHtml"/>). Call <see cref="Schedule"/> when the
    /// text changes; the preview asks for its HTML a moment later. When WebView2 is missing, a message replaces it and
    /// the editor keeps working.
    /// </summary>
    public class BookPreview
    {
        private readonly Panel _host;
        private readonly TextBlock _message;
        private readonly Func<string> _html;
        private readonly DispatcherTimer _timer;
        private WebView2 _view;
        private bool _ready;

        /// <summary>Raised on every refresh, before the HTML is asked for (to update checks shown next to the preview).</summary>
        public event Action Refreshing;

        /// <param name="host">Where the view goes.</param>
        /// <param name="message">Shown while loading, or instead of the preview when it can't work.</param>
        /// <param name="html">Gives the HTML of the blocks to show.</param>
        public BookPreview(Panel host, TextBlock message, Func<string> html)
        {
            _host = host;
            _message = message;
            _html = html;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _timer.Tick += (s, e) => { _timer.Stop(); Refresh(); };
        }

        /// <summary>Creates the view (call from the window's Loaded event).</summary>
        public async void Start()
        {
            Refreshing?.Invoke();
            try { await StartAsync(); }
            catch (Exception ex) { ShowMessage("The preview isn't available on this computer (" + ex.Message + "). Saving and exporting still work."); }
        }

        /// <summary>Created in code so a missing WebView2 runtime only disables the preview.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private async Task StartAsync()
        {
            string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DMTools", "WebView2");
            var environment = await CoreWebView2Environment.CreateAsync(null, dataFolder);

            _view = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x1B, 0x13, 0x0E) };
            _host.Children.Add(_view);
            _view.SizeChanged += (s, e) => Fit();
            await _view.EnsureCoreWebView2Async(environment);

            var settings = _view.CoreWebView2.Settings;
            settings.AreDefaultContextMenusEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.IsZoomControlEnabled = false;
            settings.IsStatusBarEnabled = false;

            _view.NavigationCompleted += (s, e) =>
            {
                _ready = e.IsSuccess;
                if (!e.IsSuccess) { ShowMessage("The preview couldn't be loaded."); return; }
                _message.Visibility = Visibility.Collapsed;
                Fit();
                Refresh();
            };
            _view.NavigateToString(BookDocument.PreviewShellHtml());
        }

        /// <summary>Refreshes a moment after the last change, so typing stays smooth.</summary>
        public void Schedule()
        {
            _timer.Stop();
            _timer.Start();
        }

        public async void Refresh()
        {
            Refreshing?.Invoke();
            if (!_ready) return;
            try
            {
                await _view.CoreWebView2.ExecuteScriptAsync("setPreview(" + JsonConvert.SerializeObject(_html()) + ")");
            }
            catch (Exception ex)
            {
                ShowMessage("The preview stopped working (" + ex.Message + ").");
            }
        }

        public void Dispose() => _view?.Dispose();

        /// <summary>Scales the sheet (one book column wide) to the width of the pane.</summary>
        private void Fit()
        {
            if (_view == null || _view.ActualWidth <= 0) return;
            double zoom = (_view.ActualWidth - 28) / BookDocument.PreviewSheetWidth;
            _view.ZoomFactor = Math.Max(0.5, Math.Min(2.5, zoom));
        }

        private void ShowMessage(string text)
        {
            _message.Text = text;
            _message.Visibility = Visibility.Visible;
            if (_view != null) _view.Visibility = Visibility.Collapsed;
        }
    }
}

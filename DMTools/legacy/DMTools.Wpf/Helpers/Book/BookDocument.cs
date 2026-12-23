using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// A document in the style of the 5e books: a title, then blocks of HTML laid out on parchment pages in two
    /// columns (Html/Book/book.css and book.js). <see cref="ToHtml"/> gives one self-contained page (styles,
    /// fonts and scripts inlined) that <see cref="EdgePdfPrinter"/> prints to PDF.
    /// </summary>
    public class BookDocument
    {
        private readonly StringBuilder _blocks = new StringBuilder();

        /// <summary>Shown on top of the first page.</summary>
        public string Title { get; set; }

        /// <summary>Chapter name printed in the footer of every page.</summary>
        public string Footer { get; set; }

        /// <summary>Folder of book.css, book.js and their fonts and images (Html/Book next to the program).</summary>
        public static string TemplateFolder { get; set; } = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Html", "Book");

        /// <summary>Adds a block: an element that book.js places as a whole (a paragraph may be split between pages).</summary>
        public void Add(string html) => _blocks.Append(html).Append('\n');

        /// <summary>
        /// Adds the introduction under the title, as one block: the first paragraph gets the decorative drop cap,
        /// and the block is at least as tall as the drop cap so a short introduction does not leave it hanging.
        /// </summary>
        public void AddIntro(string text)
        {
            var html = new StringBuilder("<div class=\"intro\">");
            bool first = true;
            foreach (var block in BookText.Parse(text))
            {
                if (first && block.Kind == BookBlockKind.Paragraph)
                    html.Append("<p class=\"drop-cap\">").Append(BookText.Rich(block.Text)).Append("</p>");
                else
                    html.Append(BookText.Render(block));
                first = false;
            }
            Add(html.Append("</div>").ToString());
        }

        public string ToHtml()
        {
            string folder = TemplateFolder;
            string css = InlineUrls(File.ReadAllText(Path.Combine(folder, "book.css")), folder);
            string js = File.ReadAllText(Path.Combine(folder, "book.js"));

            return new StringBuilder()
                .Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n")
                .Append("<title>").Append(BookText.Encode(Title)).Append("</title>\n")
                .Append("<style>\n").Append(css).Append("\n</style>\n</head>\n<body>\n")
                .Append("<div id=\"book\"></div>\n")
                .Append("<div id=\"source\" data-title=\"").Append(BookText.Encode(Title))
                .Append("\" data-footer=\"").Append(BookText.Encode(Footer)).Append("\">\n")
                .Append(_blocks)
                .Append("</div>\n<script>\n").Append(js).Append("\n</script>\n</body>\n</html>\n")
                .ToString();
        }

        /// <summary>Width of the preview sheet in device-independent pixels: one book column (8.445 cm) and its margins.</summary>
        public const double PreviewSheetWidth = 9.645 / 2.54 * 96;

        /// <summary>
        /// A page showing one entry on a parchment sheet exactly one book column wide, so lines break where they
        /// will in the PDF. The feat editor loads it once, then calls <c>setPreview(html)</c> with the entry's blocks.
        /// </summary>
        public static string PreviewShellHtml()
        {
            string folder = TemplateFolder;
            string css = InlineUrls(File.ReadAllText(Path.Combine(folder, "book.css")), folder);
            return new StringBuilder()
                .Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n")
                .Append("<style>\n").Append(css).Append("\n</style>\n</head>\n<body class=\"preview-body\">\n")
                .Append("<div id=\"preview\" class=\"preview-sheet\"></div>\n")
                .Append("<script>\nfunction setPreview(html) { document.getElementById('preview').innerHTML = html; }\n")
                .Append("document.addEventListener('contextmenu', function (e) { e.preventDefault(); });\n</script>\n")
                .Append("</body>\n</html>\n")
                .ToString();
        }

        /// <summary>Replaces url('file') with a data: URI, so the page needs no other file.</summary>
        private static string InlineUrls(string css, string folder)
        {
            return Regex.Replace(css, @"url\(\s*['""]?([^'"")]+?)['""]?\s*\)", m =>
            {
                string relative = m.Groups[1].Value;
                if (relative.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return m.Value;
                string path = Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path)) return m.Value;
                return "url('data:" + MimeType(path) + ";base64," + Convert.ToBase64String(File.ReadAllBytes(path)) + "')";
            });
        }

        private static string MimeType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".woff2": return "font/woff2";
                case ".woff": return "font/woff";
                case ".ttf": return "font/ttf";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".png": return "image/png";
                case ".svg": return "image/svg+xml";
                default: return "application/octet-stream";
            }
        }
    }
}

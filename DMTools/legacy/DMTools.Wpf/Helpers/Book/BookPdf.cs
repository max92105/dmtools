using DMTools.Core.Books;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace DMTools.Helpers.Book
{
    /// <summary>Runs a book export of DMTools.Core's BookExporter away from the screen's thread.</summary>
    public static class BookPdf
    {
        public static Task ExportAsync(Func<BookExporter, Task> export)
            => Task.Run(() => export(App.Services.GetRequiredService<BookExporter>()));
    }
}

using DMTools.Core.Books;
using DMTools.Infrastructure.Pdf;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Infrastructure;

/// <summary>Registers what DM Tools needs from the operating system.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Adds the PDF printing (a Chromium browser) and the book exporter that uses it.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<ChromiumLocator>();
        services.AddSingleton<IPdfRenderer, ChromiumPdfRenderer>();
        services.AddSingleton<BookExporter>();
        return services;
    }
}

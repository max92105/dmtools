using DMTools.Infrastructure.Logging;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DMTools.Infrastructure.Tests.Logging;

public partial class LogFileTests
{
    [Fact]
    public void Messages_are_written_to_a_file_of_the_logs_folder()
    {
        using TemporaryFolder folder = TemporaryFolder.Create();

        using (ServiceProvider services = new ServiceCollection().AddLogging(logging => logging.AddLogFile(folder.Path)).BuildServiceProvider())
        {
            ILogger logger = services.GetRequiredService<ILogger<LogFileTests>>();
            LogSomething(logger);
        }

        string file = Assert.Single(Directory.GetFiles(folder.Path, "dmtools-*.log"));
        Assert.Contains("Something happened", File.ReadAllText(file), StringComparison.Ordinal);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Something happened")]
    private static partial void LogSomething(ILogger logger);
}

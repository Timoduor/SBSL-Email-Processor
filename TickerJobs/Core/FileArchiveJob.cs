using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.Core;

public class FileArchiveJob
{
    private readonly ILogger<FileArchiveJob> _logger;

    public FileArchiveJob(ILogger<FileArchiveJob> logger)
    {
        _logger = logger;
    }

    [TickerFunction(functionName: "FileArchiveExecutor", TickerTaskPriority.Normal)]
    public Task ArchiveFiles()
    {
        return Task.CompletedTask;
    }
}
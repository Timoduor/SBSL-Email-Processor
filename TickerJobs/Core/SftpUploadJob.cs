using SBSL.EmailFilesProcessor.Core.Interfaces;

using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.Core;

public class SftpUploadJob
{
    private readonly ISftpUploaderManager _sftpUploaderManager;
    private readonly ILogger<SftpUploadJob> _logger;

    public SftpUploadJob(ISftpUploaderManager sftpUploaderManager, ILogger<SftpUploadJob> logger)
    {
        _sftpUploaderManager = sftpUploaderManager;
        _logger = logger;
    }

    [TickerFunction(functionName: "SftpUploadExecutor", TickerTaskPriority.High)]
    public Task UploadFilesToSftp()
    {
        return Task.CompletedTask;
    }
}
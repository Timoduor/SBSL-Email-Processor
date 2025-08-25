using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.Core;

public class EmailProcessorJob
{
    private readonly ILogger<EmailProcessorJob> _logger;

    public EmailProcessorJob(ILogger<EmailProcessorJob> logger)
    {
        _logger = logger;
    }

    [TickerFunction(functionName: "EmailProcessorExecutor", TickerTaskPriority.High)]
    public Task ProcessEmails()
    {
        return Task.CompletedTask;
    }
}
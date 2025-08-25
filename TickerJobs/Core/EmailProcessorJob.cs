using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Models;

using TickerQ.Utilities.Base;
using TickerQ.Utilities.Enums;

namespace SBSL.EmailFilesProcessor.TickerJobs.Core;

public class EmailProcessorJob
{
    private readonly ILogger<EmailProcessorJob> _logger;
    private readonly IAttachmentManager _attachmentManager;

    public EmailProcessorJob(ILogger<EmailProcessorJob> logger, IAttachmentManager attachmentManager)
    {
        _logger = logger;
        _attachmentManager = attachmentManager;
    }

    [TickerFunction(functionName: "EmailProcessorExecutor", cronExpression: "*/10 * * * *", TickerTaskPriority.High)]
    public async Task ProcessEmails()
    {
        List<EmailFile> attachments = (await _attachmentManager.DownloadAttachments())?.ToList() ?? new List<EmailFile>();

        if (!attachments.Any())
        {
            _logger.LogInformation("No attachments found to process.");
            return;
        }

        // Step 2: Validate all attachments
        await _attachmentManager.ValidateAttachments(attachments);

        // Step 3: Notify for invalid attachments
        List<EmailFile> invalidAttachments = attachments
            .Where(a => a.FileIsValidated && !a.FileIsValid && !a.InvalidNotificationSent)
            .ToList();

        if (invalidAttachments.Any())
        {
            await _attachmentManager.SendNotificationsForInvalidAttachments(invalidAttachments);
        }

        // Step 4: Upload valid attachments
        List<EmailFile> validAttachments = attachments
            .Where(a => a.FileIsValidated && a.FileIsValid && !a.Uploaded)
            .ToList();

        _logger.LogInformation("Email processing completed. {ValidCount} valid, {InvalidCount} invalid attachments processed.",
            validAttachments.Count, invalidAttachments.Count);

        await _attachmentManager.UploadValidAttachments();

        _logger.LogInformation("Valid attachments uploaded!");
    }
}
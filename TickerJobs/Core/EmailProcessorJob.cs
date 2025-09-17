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

    [TickerFunction(functionName: "EmailProcessorExecutor", TickerTaskPriority.High)]
    public async Task ProcessEmails()
    {
        List<EmailFile> attachments = (await _attachmentManager.DownloadAttachments())?.ToList() ?? new List<EmailFile>();

        if (!attachments.Any())
        {
            return;
        }

        // Step 2: Validate all attachments
        await _attachmentManager.ValidateAttachments(attachments);

        // ✅ For UI: all invalid files
        List<EmailFile> invalidAttachments = attachments
            .Where(a => a.FileIsValidated && !a.FileIsValid)
            .ToList();

        // ✅ For notifications: only those not yet notified
        List<EmailFile> toNotify = invalidAttachments
            .Where(a => !a.InvalidNotificationSent)
            .ToList();

        if (toNotify.Any())
        {
            await _attachmentManager.SendNotificationsForInvalidAttachments(toNotify);
        }

        // ✅ For valid uploads
        List<EmailFile> validAttachments = attachments
            .Where(a => a.FileIsValidated && a.FileIsValid && !a.Uploaded)
            .ToList();

        // Logging/UI numbers now correct
        _logger.LogInformation("Email processing completed. {ValidCount} valid, {InvalidCount} invalid attachments processed.",
            validAttachments.Count, invalidAttachments.Count);

    }
}
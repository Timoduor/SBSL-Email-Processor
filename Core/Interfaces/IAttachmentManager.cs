using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

/// <summary>
/// This would contain all the orchestration logic for processing attachments from email.
/// </summary>
public interface IAttachmentManager
{
    Task<IEnumerable<EmailFile>> DownloadAttachments();

    Task ValidateAttachment(EmailFile attachment);

    Task SendNotificationsForInvalidAttachments(IEnumerable<EmailFile> invalidAttachments);

    Task UploadValidAttachment(EmailFile attachment);

    Task SaveAttachmentDetails(EmailFile attachment);
}
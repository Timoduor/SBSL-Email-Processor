using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

/// <summary>
/// This would contain all the orchestration logic for processing attachments from email.
/// </summary>
public interface IAttachmentManager
{
    Task<IEnumerable<EmailFile>> DownloadAttachments(CancellationToken cancellationToken = default);
    Task SaveAttachments(IEnumerable<EmailFile> downloadedAttachments, CancellationToken cancellationToken = default);

    Task ValidateAttachments(IEnumerable<EmailFile> attachment, CancellationToken cancellationToken = default);

    Task SendNotificationsForInvalidAttachments(IEnumerable<EmailFile> invalidAttachments, CancellationToken cancellationToken = default);

    Task UploadValidAttachments(CancellationToken cancellationToken = default);
}
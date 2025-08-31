using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface INotificationManager
{
    /// <summary>
    /// Sends alerts or logs for invalid attachments.
    /// </summary>
    Task NotifyInvalidAttachment(EmailFile attachment, ValidationResult result, CancellationToken cancellationToken = default);

}
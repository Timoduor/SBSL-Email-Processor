using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IDbStorageManager
{
    Task<IEnumerable<EmailFile>> GetAttachments(AttachmentType attachmentType);

    Task CreateAttachment(EmailFile attachment);

    Task<int> UpdatedAttachmentDetails(EmailFile attachment);
}
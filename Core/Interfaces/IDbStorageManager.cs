using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IDbStorageManager
{
    Task<List<EmailFile>> GetAttachments(AttachmentType attachmentType, CancellationToken cancellationToken = default);

    Task<int> CreateAttachment(EmailFile attachment, CancellationToken cancellationToken = default);

    Task<int> UpdatedAttachmentDetails(EmailFile attachment, CancellationToken cancellationToken = default);

    Task<List<Configuration>> GetConfigurations(ConfigType configType, CancellationToken cancellationToken = default);
}
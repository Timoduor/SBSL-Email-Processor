using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IDbStorageManager
{
    Task<List<EmailFile>> GetAttachments(AttachmentType attachmentType);

    Task<int> CreateAttachment(EmailFile attachment);

    Task<int> UpdatedAttachmentDetails(EmailFile attachment);

    Task<List<Configuration>> GetConfigurations(ConfigType configType);
}
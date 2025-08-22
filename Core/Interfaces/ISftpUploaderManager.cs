using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface ISftpUploaderManager
{
    void Upload(EmailFile attachment);
}
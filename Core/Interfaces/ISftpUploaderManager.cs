namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface ISftpUploaderManager
{
    Task UploadValidFiles(CancellationToken cancellationToken = default);
}
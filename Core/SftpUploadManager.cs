using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Infrastructure;

namespace SBSL.EmailFilesProcessor.Core;

public class SftpUploadManager : ISftpUploaderManager
{
    private readonly ILogger<SftpUploadManager> _logger;
    private readonly SftpFileUploadManager _fileUploader;

    // Optionally inject configuration or db manager for SFTP settings
    public SftpUploadManager(ILogger<SftpUploadManager> logger, SftpFileUploadManager fileUploader)
    {
        _logger = logger;
        _fileUploader = fileUploader;
    }

    public async Task UploadValidFiles(CancellationToken cancellationToken = default)
    {
        await _fileUploader.UploadLatestFiles(cancellationToken);

        _logger.LogInformation("SftpUploadManager: Uploaded Valid Files!.");
    }
}
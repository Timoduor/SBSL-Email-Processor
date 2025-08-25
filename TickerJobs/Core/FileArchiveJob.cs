using Microsoft.CodeAnalysis;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Infrastructure.Helpers;

using TickerQ.Utilities.Base;

namespace SBSL.EmailFilesProcessor.TickerJobs.Core;

public class FileArchiveJob
{
    private readonly ILogger<FileArchiveJob> _logger;
    private readonly IDbStorageManager _dbStorageManager;

    public FileArchiveJob(ILogger<FileArchiveJob> logger, IDbStorageManager dbStorageManager)
    {
        _logger = logger;
        _dbStorageManager = dbStorageManager;
    }

    [TickerFunction(functionName: "FileArchiveExecutor", cronExpression: "0 0,12 * * *")]
    public async Task ArchiveFiles()
    {
        // 1. Get archive days from configuration
        List<Configuration> configs = await _dbStorageManager.GetConfigurations(ConfigType.AppSetting);

        Configuration? daysConfig = configs.FirstOrDefault(c => c.Key == "ArchiveFilesOlderThanDays");

        if (daysConfig == null || !int.TryParse(daysConfig.Value, out int archiveDays))
        {
            _logger.LogWarning("ArchiveFiles: Configuration 'ArchiveFilesOlderThanDays' not found or invalid.");
            archiveDays = 30; // default to 30 days if not configured
        }

        List<EmailFile> allFiles = await _dbStorageManager.GetAttachments(AttachmentType.All);

        DateTime cutoff = DateTime.UtcNow.AddDays(-archiveDays);

        List<EmailFile> oldFiles = allFiles.Where(f => f.DownloadedAt < cutoff && !string.IsNullOrEmpty(f.FilePath) && f.IsArchived == false).ToList();

        if (!oldFiles.Any())
        {
            _logger.LogInformation("ArchiveFiles: No files to archive.");
            return;
        }

        // 3. Archive each file
        Configuration? archiveFolder = configs.FirstOrDefault(c => c.Key == "ArchivePath");

        string archivePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SBSL_Emails_ETL", "archivedFiles");

        _ = Directory.CreateDirectory(archivePath);

        if (archiveFolder != null && !string.IsNullOrEmpty(archiveFolder.Value))
        {
            archivePath = archiveFolder.Value;
        }

        foreach (EmailFile? file in oldFiles)
        {
            try
            {
                bool archived = FileHelpers.ArchiveOldFile(file.FilePath, archivePath);

                if (archived)
                {
                    file.IsArchived = true;
                    _ = await _dbStorageManager.UpdatedAttachmentDetails(file);

                    _logger.LogInformation($"Archived file: {file.FilePath} -> {archivePath}");
                }
                else
                {
                    _logger.LogWarning($"File not found for archiving: {file.FilePath}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error archiving file: {file.FilePath}");
            }
        }
    }
}
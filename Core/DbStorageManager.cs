using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core;

public class DbStorageManager : IDbStorageManager
{
    private readonly ApplicationDbContext _dbContext;

    public DbStorageManager(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<EmailFile>> GetAttachments(AttachmentType attachmentType)
    {
        List<EmailFile> emailFiles = new List<EmailFile>();

        return attachmentType switch
        {
            AttachmentType.All => await _dbContext.EmailFiles.ToListAsync(),
            AttachmentType.Valid => await _dbContext.EmailFiles.Where(e => e.FileIsValid == true).ToListAsync(),
            AttachmentType.Invalid => await _dbContext.EmailFiles.Where(e => e.FileIsValid == false).ToListAsync(),
            AttachmentType.Uploaded => await _dbContext.EmailFiles.Where(e => e.Uploaded == true).ToListAsync(),
            AttachmentType.NotUploaded => await _dbContext.EmailFiles.Where(e => e.Uploaded == false).ToListAsync(),
            _ => emailFiles,
        };
    }

    public async Task<int> CreateAttachment(EmailFile attachment)
    {
        _ = await _dbContext.EmailFiles.AddAsync(attachment);

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<int> UpdatedAttachmentDetails(EmailFile attachment)
    {
        EmailFile? existing = await _dbContext.EmailFiles.FindAsync(attachment.Id);

        if (existing == null)
        {
            return 0;
        }

        // Update properties
        _dbContext.Entry(existing).CurrentValues.SetValues(attachment);

        return await _dbContext.SaveChangesAsync();
    }

    public Task<List<Configuration>> GetConfigurations(ConfigType configType)
    {
        return _dbContext.Configurations.Where(c => c.ConfigType == configType).ToListAsync();
    }
}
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

    public async Task<List<EmailFile>> GetAttachments(AttachmentType attachmentType, CancellationToken cancellationToken = default)
    {
        List<EmailFile> emailFiles = new List<EmailFile>();

        return attachmentType switch
        {
            AttachmentType.All => await _dbContext.EmailFiles.ToListAsync(cancellationToken),
            AttachmentType.Valid => await _dbContext.EmailFiles.Where(e => e.FileIsValid == true).ToListAsync(cancellationToken),
            AttachmentType.Invalid => await _dbContext.EmailFiles.Where(e => e.FileIsValid == false).ToListAsync(cancellationToken),
            AttachmentType.Uploaded => await _dbContext.EmailFiles.Where(e => e.Uploaded == true).ToListAsync(cancellationToken),
            AttachmentType.NotUploaded => await _dbContext.EmailFiles.Where(e => e.Uploaded == false).ToListAsync(cancellationToken),
            _ => emailFiles,
        };
    }

    public async Task<int> CreateAttachment(EmailFile attachment, CancellationToken cancellationToken = default)
    {
        _ = await _dbContext.EmailFiles.AddAsync(attachment, cancellationToken);

        return await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> UpdatedAttachmentDetails(EmailFile attachment, CancellationToken cancellationToken = default)
    {
        EmailFile? existing = await _dbContext.EmailFiles.FindAsync(attachment.Id);

        if (existing == null)
        {
            return 0;
        }

        // Update properties
        _dbContext.Entry(existing).CurrentValues.SetValues(attachment);

        return await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<List<Configuration>> GetConfigurations(ConfigType configType, CancellationToken cancellationToken = default)
    {
        return _dbContext.Configurations.Where(c => c.ConfigType == configType).ToListAsync(cancellationToken);
    }
}
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Core;

public class AttachmentManager : IAttachmentManager
{
    private readonly ILogger<AttachmentManager> _logger;
    private readonly IEmailManager _emailManager;
    private readonly INotificationManager _notificationManager;
    private readonly IDbStorageManager _dbStorageManager;
    private readonly IValidationManager _validationManager;
    private readonly ISftpUploaderManager _sftpUploaderManager;


    public AttachmentManager(ILogger<AttachmentManager> logger, IEmailManager emailManager, INotificationManager notificationManager, IDbStorageManager dbStorageManager, IValidationManager validationManager, ISftpUploaderManager sftpUploaderManager)
    {
        _logger = logger;
        _emailManager = emailManager;
        _notificationManager = notificationManager;
        _dbStorageManager = dbStorageManager;
        _validationManager = validationManager;
        _sftpUploaderManager = sftpUploaderManager;
    }

    public async Task<IEnumerable<EmailFile>> DownloadAttachments(CancellationToken cancellationToken = default)
    {
        // Read new email attachments from the email source
        List<Configuration> configurations = await _dbStorageManager.GetConfigurations(ConfigType.Imap, cancellationToken);

        IncomingEmailConnectionType connectionType = (IncomingEmailConnectionType)Enum.Parse(typeof(IncomingEmailConnectionType), configurations.First(c => c.Key == "ImapConnectionType").Value);

        List<EmailFile> emailFiles = new List<EmailFile>();

        switch (connectionType)
        {
            case IncomingEmailConnectionType.Imap:
                emailFiles = await _emailManager.ReadEmailWithImapAsync(cancellationToken);
                break;
            case IncomingEmailConnectionType.Graph:
                emailFiles = await _emailManager.ReadEmailsWithGraphAsync(cancellationToken);
                break;
        }

        if (emailFiles.Count == 0)
        {
            _logger.LogInformation("No new email attachments found.");
            return emailFiles;
        }

        List<EmailFile> savedFiles = new List<EmailFile>();

        foreach (EmailFile emailFile in emailFiles)
        {
            // Save each attachment details to the database
            _ = await _dbStorageManager.CreateAttachment(emailFile, cancellationToken);

            savedFiles.Add(emailFile);
        }

        _logger.LogInformation("{Count} attachments downloaded and saved.", savedFiles.Count);

        return savedFiles;
    }

    public async Task ValidateAttachments(IEnumerable<EmailFile> attachments, CancellationToken cancellationToken = default)
    {
        if (attachments == null)
        {
            throw new ArgumentNullException(nameof(attachments));
        }

        foreach (EmailFile attachment in attachments)
        {
            // Validate the attachment using the validation manager
            ValidationResult validationResult = await _validationManager.ValidateEmailFile(attachment, cancellationToken);

            attachment.FileIsValidated = true;
            attachment.ValidatedAt = DateTime.UtcNow;

            if (validationResult.IsValid)
            {
                attachment.FileIsValid = true;
                attachment.ValidationError = null;
            }
            else
            {
                attachment.FileIsValid = false;
                attachment.ValidationError = validationResult.Errors.Count > 0
                    ? string.Join("; ", validationResult.Errors)
                    : "Unknown validation error";
            }

            // Update the attachment details in the database
            _ = await _dbStorageManager.UpdatedAttachmentDetails(attachment, cancellationToken);

            _logger.LogInformation("Attachment {FileName} validated. IsValid: {IsValid}", attachment.FileName, attachment.FileIsValid);
        }
    }

    public async Task SendNotificationsForInvalidAttachments(IEnumerable<EmailFile> invalidAttachments, CancellationToken cancellationToken = default)
    {
        if (invalidAttachments == null)
        {
            throw new ArgumentNullException(nameof(invalidAttachments));
        }

        foreach (EmailFile attachment in invalidAttachments)
        {
            // Only notify if not already notified and the file is invalid
            if (!attachment.FileIsValid && !attachment.InvalidNotificationSent)
            {
                // Prepare a ValidationResult for the notification
                ValidationResult validationResult = new ValidationResult
                {
                    IsValid = false,
                    Errors = !string.IsNullOrWhiteSpace(attachment.ValidationError)
                        ? attachment.ValidationError.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
                        : new List<string> { "Unknown validation error" }
                };

                await _notificationManager.NotifyInvalidAttachment(attachment, validationResult);

                // Mark as notified and update in the database
                attachment.InvalidNotificationSent = true;
                _ = await _dbStorageManager.UpdatedAttachmentDetails(attachment, cancellationToken);

                _logger.LogInformation("Invalid attachment notification sent for {FileName}.", attachment.FileName);
            }
        }
    }

    public async Task UploadValidAttachments(CancellationToken cancellationToken = default)
    {
        await _sftpUploaderManager.UploadValidFiles(cancellationToken);
    }

}
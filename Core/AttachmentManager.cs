using Microsoft.Extensions.Options;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using SBSL.EmailFilesProcessor.Infrastructure.Configuration; // ✅ Added for FilePathSettings

namespace SBSL.EmailFilesProcessor.Core;

public class AttachmentManager : IAttachmentManager
{
    private readonly ILogger<AttachmentManager> _logger;
    private readonly IEmailManager _emailManager;
    private readonly INotificationManager _notificationManager;
    private readonly IDbStorageManager _dbStorageManager;
    private readonly IValidationManager _validationManager;
    private readonly ISftpUploaderManager _sftpUploaderManager;
    private readonly FilePathSettings _filePathSettings; // ✅ Added


    public AttachmentManager(
     ILogger<AttachmentManager> logger,
     IEmailManager emailManager,
     INotificationManager notificationManager,
     IDbStorageManager dbStorageManager,
     IValidationManager validationManager,
     ISftpUploaderManager sftpUploaderManager,
     IOptions<FilePathSettings> filePathOptions) // only FilePathSettings here
    {
        _logger = logger;
        _emailManager = emailManager;
        _notificationManager = notificationManager;
        _dbStorageManager = dbStorageManager;
        _validationManager = validationManager;
        _sftpUploaderManager = sftpUploaderManager;

        _filePathSettings = filePathOptions.Value;
    }



    public async Task<IEnumerable<EmailFile>> DownloadAttachments(CancellationToken cancellationToken = default)
    {
        // Read new email attachments from the email source
        List<Configuration> configurations =
            await _dbStorageManager.GetConfigurations(ConfigType.Imap, cancellationToken);

        // Add this logging block here:
        foreach (var config in configurations)
        {
            //  _logger.LogInformation("Config: Key={Key}, Value={Value}, Type={Type}", config.Key, config.Value, config.ConfigType);
        }

        var connectionTypeConfig = configurations.FirstOrDefault(c => c.Key == "ImapConnectionType");
        if (connectionTypeConfig == null || string.IsNullOrWhiteSpace(connectionTypeConfig.Value))
        {
            // _logger.LogError("❌ Missing config: ImapConnectionType");
            return new List<EmailFile>();
        }

        IncomingEmailConnectionType connectionType;
        if (!Enum.TryParse(connectionTypeConfig.Value, out connectionType))
        {
            //  _logger.LogError("❌ Invalid ImapConnectionType value: {Value}", connectionTypeConfig.Value);
            return new List<EmailFile>();
        }

        List<EmailFile> emailFiles = new();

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
            // _logger.LogInformation("No new email attachments found.");
            return emailFiles;
        }

        List<EmailFile> savedFiles = new();

        foreach (EmailFile emailFile in emailFiles)
        {
            // Save each attachment details to the database
            var created = await _dbStorageManager.CreateAttachment(emailFile, cancellationToken);
            _logger.LogInformation(
                "💾 DB: Attachment {FileName} saved with UniqueId={UniqueId}",
                 emailFile.FileName,
                 emailFile.UniqueId);

            savedFiles.Add(emailFile);
        }

        _logger.LogInformation("{Count} attachments downloaded and saved.", savedFiles.Count);

        // 🔥 Save attachments to disk here
        await SaveAttachments(savedFiles, cancellationToken);

        //  Validate them
        await ValidateAttachments(savedFiles, cancellationToken);

        //  Notify invalid ones
        var invalidFiles = savedFiles.Where(f => f.FileIsValidated && !f.FileIsValid);
        await SendNotificationsForInvalidAttachments(invalidFiles, cancellationToken);

        //  Upload valid ones
        await UploadValidAttachments(cancellationToken);

        return savedFiles;
    }

    public async Task ValidateAttachments(IEnumerable<EmailFile> attachments, CancellationToken cancellationToken = default)
    {
        if (attachments == null)
            throw new ArgumentNullException(nameof(attachments));

        foreach (EmailFile attachment in attachments)
        {
            ValidationResult validationResult = await _validationManager.ValidateEmailFile(attachment, cancellationToken);

            attachment.FileIsValidated = true;
            attachment.ValidatedAt = DateTime.UtcNow;

            if (validationResult.IsValid)
            {
                attachment.FileIsValid = true;
                attachment.ValidationError = null;

                try
                {
                    // --- Resolve validated folder absolute path ---
                    // FilePathSettings.ValidatedPath is expected to be a folder name like "Validated" (or a relative path).
                    string configuredValidated = string.IsNullOrWhiteSpace(_filePathSettings.ValidatedPath)
                        ? "Validated"
                        : _filePathSettings.ValidatedPath.Trim();

                    // If validated path is absolute, use it. Otherwise, make it a child of attachmentsRootAbs.
                    string attachmentsRootName = string.IsNullOrWhiteSpace(_filePathSettings.AttachmentsRoot)
                        ? "attachments"
                        : _filePathSettings.AttachmentsRoot.Trim();

                    string attachmentsRootAbs = Path.IsPathRooted(attachmentsRootName)
                        ? Path.GetFullPath(attachmentsRootName)
                        : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, attachmentsRootName));

                    string validatedFolder = Path.IsPathRooted(configuredValidated)
                        ? Path.GetFullPath(configuredValidated)
                        : Path.GetFullPath(Path.Combine(attachmentsRootAbs, configuredValidated));

                    // Ensure validated folder exists
                    Directory.CreateDirectory(validatedFolder);


                    string validatedFilePath = Path.Combine(validatedFolder, Path.GetFileName(attachment.FilePath));

                    if (!File.Exists(validatedFilePath))
                    {
                        File.Copy(attachment.FilePath, validatedFilePath);
                    }

                    attachment.FilePath = validatedFilePath;
                    _logger.LogInformation("📂 File {FileName} copied to validated folder: {ValidatedFilePath}",
                        attachment.FileName, validatedFilePath);
                }
                catch (Exception ex)
                {
                    //  _logger.LogError(ex, "❌ Failed moving {FileName} to validated folder", attachment.FileName);
                }
            }
            else
            {
                attachment.FileIsValid = false;
                attachment.ValidationError = validationResult.Errors.Count > 0
                    ? string.Join("; ", validationResult.Errors)
                    : "Unknown validation error";
            }

            await _dbStorageManager.UpdatedAttachmentDetails(attachment, cancellationToken);
            _logger.LogInformation("Attachment {FileName} validated. IsValid: {IsValid}",
                attachment.FileName, attachment.FileIsValid);
        }
    }

    public async Task SendNotificationsForInvalidAttachments(IEnumerable<EmailFile> invalidAttachments, CancellationToken cancellationToken = default)
    {
        if (invalidAttachments == null)
            throw new ArgumentNullException(nameof(invalidAttachments));

        foreach (EmailFile attachment in invalidAttachments)
        {
            if (!attachment.FileIsValid && !attachment.InvalidNotificationSent)
            {
                ValidationResult validationResult = new ValidationResult
                {
                    IsValid = false,
                    Errors = !string.IsNullOrWhiteSpace(attachment.ValidationError)
                        ? attachment.ValidationError.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
                        : new List<string> { "Unknown validation error" }
                };

                await _notificationManager.NotifyInvalidAttachment(attachment, validationResult);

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

    public async Task SaveAttachments(IEnumerable<EmailFile> downloadedAttachments, CancellationToken cancellationToken = default)
    {
        if (downloadedAttachments == null)
            throw new ArgumentNullException(nameof(downloadedAttachments));

        List<EmailFile> savedFiles = new();

        foreach (var emailFile in downloadedAttachments)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (emailFile.Content == null || emailFile.Content.Length == 0)
                {
                    _logger.LogWarning("⚠️ Attachment {FileName} from {Sender} has no content. Skipping.",
                        emailFile.FileName ?? "(no name)",
                        emailFile.EmailSender ?? "(unknown sender)");
                    continue;
                }

                // --- Derive folder name from sender email ---
                string senderPrefix = "UnknownSender";
                if (!string.IsNullOrWhiteSpace(emailFile.EmailSender) && emailFile.EmailSender.Contains("@"))
                {
                    senderPrefix = emailFile.EmailSender.Split('@')[0];
                }

                // --- Resolve absolute attachments base path (always under app root) ---
                // _filePathSettings.AttachmentsRoot should normally be "attachments"
                string configuredAttachments = string.IsNullOrWhiteSpace(_filePathSettings.AttachmentsRoot)
                    ? "attachments"
                    : _filePathSettings.AttachmentsRoot.Trim();

                // If it's already absolute use it, otherwise treat it as relative to AppContext.BaseDirectory
                string attachmentsRootAbs = Path.IsPathRooted(configuredAttachments)
                    ? Path.GetFullPath(configuredAttachments)
                    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredAttachments));

                // Ensure base exists
                Directory.CreateDirectory(attachmentsRootAbs);


                // _logger.LogInformation("Saving to base path: {BasePath}", basePath);

                string folderPath = Path.Combine(attachmentsRootAbs, SanitizeName(senderPrefix));
                Directory.CreateDirectory(folderPath);


                // --- Ensure filename is safe + unique ---
                string rawFileName = string.IsNullOrWhiteSpace(emailFile.FileName)
                    ? $"Attachment_{Guid.NewGuid()}.bin"
                    : SanitizeName(emailFile.FileName);

                string filePath = Path.Combine(folderPath, rawFileName);

                if (File.Exists(filePath))
                {
                    string uniqueName = $"{Path.GetFileNameWithoutExtension(rawFileName)}_{Guid.NewGuid()}{Path.GetExtension(rawFileName)}";
                    filePath = Path.Combine(folderPath, uniqueName);
                }

                // _logger.LogInformation("Saving file: {FileName} to {FilePath}", emailFile.FileName, filePath);

                await using (var fs = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await fs.WriteAsync(emailFile.Content, 0, emailFile.Content.Length, cancellationToken);
                }

                // --- Update metadata ---
                emailFile.FilePath = filePath;
                emailFile.DownloadedAt = DateTime.UtcNow;
                emailFile.FileName = Path.GetFileName(filePath);

                // 🔥 Update DB with file path
                await _dbStorageManager.UpdatedAttachmentDetails(emailFile, cancellationToken);

                savedFiles.Add(emailFile);

                _logger.LogInformation("✅ Saved attachment {FileName} from {Sender} → {Path} ({Size} bytes)",
                    emailFile.FileName,
                    emailFile.EmailSender ?? "(unknown sender)",
                    filePath,
                    emailFile.Content.Length);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("⚠️ SaveAttachments operation was canceled.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error saving attachment {FileName} from {Sender}",
                    emailFile.FileName ?? "(no name)",
                    emailFile.EmailSender ?? "(unknown sender)");
            }
        }

        // _logger.LogInformation("📂 Completed saving {Count} attachments.", savedFiles.Count);
    }

    private static string SanitizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Unknown";

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return name.Trim();
    }
}

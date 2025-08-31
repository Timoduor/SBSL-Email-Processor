namespace SBSL.EmailFilesProcessor.Data.Models;

public class EmailFile : BaseModel
{
    public required string EmailMessageId { get; set; }

    public byte[]? Content { get; set; }

    public string UniqueId { get; set; }

    public string? MimeType { get; set; }

    public DateTime EmailReceivedDate { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string? EmailSender { get; set; }

    public string? EmailRecipient { get; set; }

    public string? EmailSubject { get; set; }

    public string FilePath { get; set; } = string.Empty;

    public bool FileIsValidated { get; set; }

    public bool FileIsValid { get; set; }

    public bool InvalidNotificationSent { get; set; }

    public DateTime? ValidatedAt { get; set; }

    public string? ValidationError { get; set; }

    public string? ContentType { get; set; }

    public long Size { get; set; }

    public DateTime DownloadedAt { get; set; }

    public bool Uploaded { get; set; }

    public DateTime UploadedAt { get; set; }

    public string Md5 { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

}
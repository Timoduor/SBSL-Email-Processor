namespace SBSL.EmailFilesProcessor.Data.Models;

public class EmailFile : BaseModel
{
    public string FileName { get; set; } = string.Empty;

    public string EmailSender { get; set; }

    public string EmailRecipient { get; set; }

    public string FilePath { get; set; } = string.Empty;

    public bool Validated { get; set; }

    public DateTime? ValidatedAt { get; set; }

    public string? ValidationError { get; set; }

    public string? ContentType { get; set; }

    public long Size { get; set; }

    public DateTime DowloadedAt { get; set; }

    public bool Uploaded { get; set; }

    public DateTime UploadedAt { get; set; }

    public string Md5 { get; set; } = string.Empty;
}
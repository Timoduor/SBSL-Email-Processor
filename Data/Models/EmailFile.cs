namespace SBSL.EmailFilesProcessor.Data.Models;

public class EmailFile : BaseModel
{
    public string FileName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public string? ContentType { get; set; }

    public long Size { get; set; }

    public DateTime DowloadedAt { get; set; }

    public DateTime UploadedAt { get; set; }

    public bool IsProcessed { get; set; } = false;

    public DateTime? ProcessedAt { get; set; }
}
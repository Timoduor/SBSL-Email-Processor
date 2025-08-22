namespace SBSL.EmailFilesProcessor.Data.ViewModels
{
    public class ValidationResult
    {
        public bool IsValid { get; set; }

        public List<string> Errors { get; set; } = new();
    }

}

namespace SBSL.EmailFilesProcessor.Data.ViewModels
{
    public class Log
    {
        public long Id { get; set; }

        public DateTime Timestamp { get; set; }

        public LogLevel LogLevel { get; set; }

        public string? Exception { get; set; }

        public string? Message { get; set; }

        public string? MessageTemplate { get; set; }

        public string? LogEvent { get; set; }

        public string? Properties { get; set; }
    }
}

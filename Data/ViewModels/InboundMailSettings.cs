namespace SBSL.EmailFilesProcessor.Config
{
    public class InboundMailSettings
    {
        // Connection basics
        public string Host { get; set; } = "";
        public int Port { get; set; } = 993;
        public bool UseSsl { get; set; } = true;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";

        // Mailbox handling
        public string Mailbox { get; set; } = "INBOX";
        public bool MarkSeen { get; set; } = true;
        public string? MoveOnSuccess { get; set; }
        public string? MoveOnFailure { get; set; }

        // File filtering
        public string AllowedExtensions { get; set; } = ".csv,.xlsx";

        // Background job behavior
        public int PollIntervalSeconds { get; set; } = 60;
    }
}


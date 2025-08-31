using System.Net.Mail;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Core
{
    public class NotificationManager : INotificationManager
    {
        private readonly IEmailManager _emailManager;
        private readonly ILogger<NotificationManager> _logger;
        private readonly IWebHostEnvironment _env;

        public NotificationManager(IEmailManager emailManager, ILogger<NotificationManager> logger, IWebHostEnvironment env)
        {
            _emailManager = emailManager;
            _logger = logger;
            _env = env;
        }

        public async Task NotifyInvalidAttachment(EmailFile attachment, ValidationResult result, CancellationToken cancellationToken = default)
        {
            // Only notify if sender is available
            if (string.IsNullOrWhiteSpace(attachment.EmailSender))
            {
                _logger.LogWarning($"Cannot send notification for attachment {attachment.FileName} as sender email is missing.");
                return;
            }

            string name = attachment.EmailSender.Split('@')[0];
            string sampleFilePath = Path.Combine(_env.ContentRootPath, "STATEMENT_TEMPLATE.ods");

            string subject = $"Attachment Validation Failed: {attachment.FileName}";
            string body = $"Dear Client {name},\n\n" +
                       $"Your attachment \"{attachment.FileName}\" (received {attachment.EmailReceivedDate:u}) failed validation.\n\n" +
                       $"Validation errors:\n" +
                       $"{string.Join("\n", result.Errors)}\n\n" +
                       $"Please review and resend a valid file using the attached sample if necessary.\n\n" +
                       $"--\nAutomated Notification";

            MailMessage message = new MailMessage
            {
                Subject = subject,
                Body = body,
                IsBodyHtml = false,
                Attachments =
                {
                    new Attachment(new FileStream(sampleFilePath, FileMode.Open, FileAccess.Read), "STATEMENT_TEMPLATE.ods", "application/vnd.oasis.opendocument.spreadsheet")
                }
            };

            message.To.Add(attachment.EmailSender);

            if (!string.IsNullOrEmpty(attachment.EmailRecipient))
            {
                message.From = new MailAddress(attachment.EmailRecipient);
            }

            await _emailManager.SendEmailAsync(message, cancellationToken);

            _logger.LogInformation($"Sent invalid attachment notification to {attachment.EmailSender} for file {attachment.FileName}.");
        }
    }
}

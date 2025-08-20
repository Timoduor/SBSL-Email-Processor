namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IEmailSender
{
    Task SendEmailAsync(string subject, string content, IEnumerable<string>? recipients = null,
        bool isHtml = false, IEnumerable<string> filePaths = null);
}
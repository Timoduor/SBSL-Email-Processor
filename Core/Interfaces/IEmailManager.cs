using System.Net.Mail;

using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IEmailManager
{
    Task<List<EmailFile>> ReadEmailWithImapAsync(CancellationToken cancellationToken = default);

    Task<List<EmailFile>> ReadEmailsWithGraphAsync(CancellationToken cancellationToken = default);

    Task SendEmailAsync(MailMessage message, CancellationToken cancellationToken = default);
}
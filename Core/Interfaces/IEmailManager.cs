using System.Net.Mail;

using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IEmailManager
{
    Task<List<EmailFile>> ReadEmailAsync();

    Task SendEmailAsync(MailMessage message);
}
using System.Net.Mail;

using MailKit.Net.Imap;

using SBSL.EmailFilesProcessor.Data.Enums;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IEmailManager
{
    Task<ImapClient> GetImapClient(ImapClientType clientType);

    Task<MailMessage> ReadEmailAsync(ImapClient incomingClient);

    Task SendEmailAsync(ImapClient outgoingClient, MailMessage message);
}

using System.Net;
using System.Net.Mail;

using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;

using MimeKit;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core;

public class EmailManager : IEmailManager
{
    private readonly ILogger<EmailManager> _logger;
    private readonly IDbStorageManager _dbStorageManager;

    public EmailManager(ILogger<EmailManager> logger, IDbStorageManager dbStorageManager)
    {
        _logger = logger;
        _dbStorageManager = dbStorageManager;
    }


    public async Task<List<EmailFile>> ReadEmailAsync()
    {
        ImapClient incomingClient = await GetImapIncomingClient();

        IMailFolder inbox = incomingClient.Inbox;

        _ = await inbox.OpenAsync(FolderAccess.ReadWrite);

        IList<UniqueId> uids = await inbox.SearchAsync(SearchQuery.NotSeen);

        _logger.LogInformation($"Found {uids.Count} new unseen emails.");

        if (uids.Count == 0)
        {
            return new List<EmailFile>();
        }

        List<EmailFile> unprocessedEmailFiles = new List<EmailFile>();

        foreach (UniqueId uid in uids)
        {
            MimeMessage message = await inbox.GetMessageAsync(uid);

            // Download and save attachments
            foreach (MimeEntity? attachment in message.Attachments)
            {
                if (attachment is MimePart mimePart)
                {
                    using MemoryStream memoryStream = new MemoryStream();
                    await mimePart.Content.DecodeToAsync(memoryStream);

                    EmailFile emailFile = new EmailFile
                    {
                        EmailMessageId = message.MessageId,
                        UniqueId = uid.ToString(),
                        Content = memoryStream.ToArray(),
                        MimeType = mimePart.ContentType.MimeType,
                        FileName = mimePart.FileName,
                        EmailSender = message.From.Mailboxes.FirstOrDefault()?.Address ?? "",
                        EmailRecipient = string.Join(";", message.To.Mailboxes.Select(m => m.Address)),
                        EmailReceivedDate = message.Date.UtcDateTime,
                        ContentType = attachment.ContentType.ToString(),
                        Size = memoryStream.Length,
                        DownloadedAt = DateTime.UtcNow,
                        Md5 = BitConverter.ToString(System.Security.Cryptography.MD5.HashData(memoryStream.ToArray())).Replace("-", "").ToLower()
                    };

                    //might add a check to skip already processed MessageIds or UniqueIds

                    _ = await _dbStorageManager.CreateAttachment(emailFile);

                    unprocessedEmailFiles.Add(emailFile);
                }
            }

            // Optionally mark as seen
            await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true);
        }

        _logger.LogInformation($"Fetched {unprocessedEmailFiles.Count} new email attachments.");

        return unprocessedEmailFiles;
    }

    public async Task SendEmailAsync(MailMessage message)
    {
        SmtpClient outgoingClient = await GetSmtpOutgoingClient();

        await outgoingClient.SendMailAsync(message);

        _logger.LogInformation($"Sent email to {message.To}.");
    }


    private async Task<ImapClient> GetImapIncomingClient()
    {
        List<Configuration> configurations = await _dbStorageManager.GetConfigurations(ConfigType.Imap);

        string ImapHost = configurations.First(c => c.Key == "ImapHost").Value;
        int ImapPort = int.Parse(configurations.First(c => c.Key == "ImapPort").Value);
        string EmailUser = configurations.First(c => c.Key == "ImapEmailUser").Value;
        string EmailPass = configurations.First(c => c.Key == "ImapEmailPass").Value;

        ImapClient client = new ImapClient();
        await client.ConnectAsync(ImapHost, ImapPort, SecureSocketOptions.SslOnConnect);
        await client.AuthenticateAsync(EmailUser, EmailPass);
        return client;
    }

    private async Task<SmtpClient> GetSmtpOutgoingClient()
    {
        List<Configuration> configurations = await _dbStorageManager.GetConfigurations(ConfigType.Smtp);

        string SmtpHost = configurations.First(c => c.Key == "SmtpHost").Value;
        int SmtpPort = int.Parse(configurations.First(c => c.Key == "SmtpPort").Value);
        string EmailUser = configurations.First(c => c.Key == "SmtpEmailUser").Value;
        string EmailPass = configurations.First(c => c.Key == "SmtpEmailPass").Value;

        SmtpClient client = new SmtpClient(SmtpHost, SmtpPort);
        client.Credentials = new NetworkCredential(EmailUser, EmailPass);

        return client;
    }
}
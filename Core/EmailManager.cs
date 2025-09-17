
using System.Net;
using System.Net.Mail;
using System.Security;

using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;

using Microsoft.Identity.Client;

using MimeKit;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;

using Task = System.Threading.Tasks.Task;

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


    public async Task<List<EmailFile>> ReadEmailWithImapAsync(CancellationToken cancellationToken = default)
    {
        List<Configuration> configurations = await _dbStorageManager.GetConfigurations(ConfigType.Imap, cancellationToken);

        string imapHost = configurations.FirstOrDefault(c => c.Key == "ImapHost").Value;
        // int imapPort = int.Parse(configurations.FirstOrDefault(c => c.Key == "ImapPort").Value);
        string imapPortString = configurations.FirstOrDefault(c => c.Key == "ImapPort")?.Value;
        string emailUser = configurations.FirstOrDefault(c => c.Key == "ImapEmailUser").Value;
        string emailPass = configurations.FirstOrDefault(c => c.Key == "ImapEmailPass").Value;
        string tenantId = configurations.FirstOrDefault(c => c.Key == "ImapTenantId").Value;
        string clientId = configurations.FirstOrDefault(c => c.Key == "ImapClientId").Value;

        if (string.IsNullOrWhiteSpace(imapHost) || string.IsNullOrWhiteSpace(imapPortString) &&
        string.IsNullOrWhiteSpace(emailUser) || string.IsNullOrWhiteSpace(emailPass))
        {
            _logger.LogError("❌ Missing critical IMAP configuration values.");
            return new List<EmailFile>();
        }

        int imapPort = int.Parse(imapPortString);

        string[] scopes = new[] { "https://outlook.office.com/IMAP.AccessAsUser.All" }; // Example scopes

        string authority = $"https://login.microsoftonline.com/{tenantId}";


        CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

        IPublicClientApplication app = PublicClientApplicationBuilder.Create(clientId)
            .WithAuthority(authority)
            .Build();

        IEnumerable<IAccount> accounts = await app.GetAccountsAsync();

        AuthenticationResult result = null;
        if (accounts.Any())
        {
            result = await app.AcquireTokenSilent(scopes, accounts.FirstOrDefault())
                .ExecuteAsync(cts.Token);
        }
        else
        {
            SecureString securePassword = new SecureString();
            foreach (char c in emailPass)        // you should fetch the password keystroke
            {
                securePassword.AppendChar(c);  // by keystroke
            }
            
            result = await app.AcquireTokenByUsernamePassword(scopes,
                    emailUser,
                    securePassword)
                .ExecuteAsync(cts.Token);
        }

        ImapClient incomingClient = new ImapClient();
        await incomingClient.ConnectAsync(imapHost, imapPort, SecureSocketOptions.SslOnConnect, cancellationToken);
        await incomingClient.AuthenticateAsync(new SaslMechanismOAuth2(emailUser, result.AccessToken), cancellationToken);

        IMailFolder inbox = incomingClient.Inbox;

        _ = await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);

        IList<UniqueId> uids = await inbox.SearchAsync(SearchQuery.NotSeen, cancellationToken);

        // 🔥 Added debug log to confirm IMAP is working
        _logger.LogInformation("📥 IMAP Search found {Count} unseen messages.", uids.Count);

        _logger.LogInformation($"Found {uids.Count} new unseen emails.");

        if (uids.Count == 0)
        {
            _logger.LogInformation("📭 No unseen emails found. Skipping attachment download.");
            return new List<EmailFile>();
        }

        List<EmailFile> unprocessedEmailFiles = new List<EmailFile>();

        foreach (UniqueId uid in uids)
        {
            MimeMessage message = await inbox.GetMessageAsync(uid, cancellationToken);

            // Download and save attachments
            foreach (MimeEntity? attachment in message.Attachments)
            {
                if (attachment is MimePart mimePart)
                {
                    using MemoryStream memoryStream = new MemoryStream();
                    await mimePart.Content.DecodeToAsync(memoryStream, cancellationToken);

                    EmailFile emailFile = new EmailFile
                    {
                        EmailMessageId = message.MessageId,
                        EmailSubject = message.Subject,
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
                        Md5 = BitConverter.ToString(System.Security.Cryptography.MD5.HashData(memoryStream.ToArray())).Replace("-", "").ToLowerInvariant()
                    };

                    //might add a check to skip already processed MessageIds or UniqueIds

                    unprocessedEmailFiles.Add(emailFile);
                }
            }

            // Optionally mark as seen
            await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);
        }

      //  _logger.LogInformation($"Fetched {unprocessedEmailFiles.Count} new email attachments.");

        return unprocessedEmailFiles;
    }

    public Task<List<EmailFile>> ReadEmailsWithGraphAsync(CancellationToken cancellationToken = default)
    {
        //https://learn.microsoft.com/en-us/graph/api/resources/mail-api-overview?view=graph-rest-1.0
        throw new NotImplementedException();
    }

    public async Task SendEmailAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        SmtpClient outgoingClient = await GetSmtpOutgoingClient(cancellationToken);

        await outgoingClient.SendMailAsync(message, cancellationToken);

       // _logger.LogInformation($"Sent email to {message.To}.");
    }

    private async Task<SmtpClient> GetSmtpOutgoingClient(CancellationToken cancellationToken = default)
    {
        List<Configuration> configurations = await _dbStorageManager.GetConfigurations(ConfigType.Smtp, cancellationToken);

        string smtpHost = configurations.First(c => c.Key == "SmtpHost").Value;
        int smtpPort = int.Parse(configurations.First(c => c.Key == "SmtpPort").Value);
        string emailUser = configurations.First(c => c.Key == "SmtpEmailUser").Value;
        string emailPass = configurations.First(c => c.Key == "SmtpEmailPass").Value;

        var client = new SmtpClient(smtpHost, smtpPort)
        {
            Credentials = new NetworkCredential(emailUser, emailPass),
            EnableSsl = true   // 🔥 this forces STARTTLS
        };

        return client;
    }

}
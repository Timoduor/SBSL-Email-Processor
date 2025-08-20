using System.Net;
using System.Net.Mail;
using System.Net.Mime;

using MimeKit;

using Polly;
using Polly.Retry;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

using ContentType = MimeKit.ContentType;

namespace SBSL.EmailFilesProcessor.Infrastructure.Messaging
{
    public class EmailSender : IEmailSender
    {
        private SmtpConfigModel _emailConfig;
        private readonly ILogger<EmailSender> _logger;

        private readonly AsyncRetryPolicy _retryPolicy;

        public EmailSender(IServiceScopeFactory serviceScopeFactory, ILogger<EmailSender> logger)
        {
            _logger = logger;

            GetSmtpSettingsFromDb(serviceScopeFactory);

            _retryPolicy = Policy.Handle<WebException>()
                .Or<Exception>()
                .RetryAsync(5, onRetryAsync: async (exception, retryCount, context) =>
                {
                    _logger.LogWarning($"Sending email retry #{retryCount} : Reason: {exception}");

                    await Task.Delay(TimeSpan.FromSeconds(10));
                });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="recipients">If no recipients are specified default list is picked from configurations</param>
        /// <param name="subject"></param>
        /// <param name="content"></param>
        /// <param name="isHtml"></param>
        /// <param name="filePaths"></param>
        /// <returns></returns>
        public async Task SendEmailAsync(string subject, string content, IEnumerable<string>? recipients = null,
            bool isHtml = false, IEnumerable<string> filePaths = null)
        {
            try
            {
                await _retryPolicy.ExecuteAsync(() =>
                {
                    string[] configRecipients = _emailConfig.DefaultRecipients.Split(new[] { ',', '\n', '\r' },
                        StringSplitOptions.RemoveEmptyEntries);

                    if (recipients == null || !recipients.Any())
                    {
                        recipients = configRecipients;
                    }
                    else
                    {
                        recipients.ToList().AddRange(configRecipients);
                    }

                    Message message = new Message(recipients, subject, content, filePaths);

                    (MimeMessage, Message) mimeMessage = CreateEmailMessage(message, isHtml);

                    return Send(mimeMessage);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email after retrying. Check SMTP settings!");
            }
        }

        private (MimeMessage, Message) CreateEmailMessage(Message message, bool isHtml = false)
        {
            MimeMessage emailMessage = new MimeMessage();

            emailMessage.From.Add(new MailboxAddress(_emailConfig.Name, _emailConfig.EmailAddress));

            emailMessage.To.AddRange(message.To);

            emailMessage.Subject = message.Subject;

            BodyBuilder builder = new BodyBuilder();

            if (isHtml)
            {
                builder.HtmlBody = message.Content; //html content string
            }
            else
            {
                builder.TextBody = message.Content;
            }

            if (message?.FilePaths != null)
            {
                foreach (string file in message.FilePaths)
                {
                    string mediaType = GetMediaType(file);

                    ContentType contentType = new ContentType(mediaType.Split('/')[0], mediaType.Split('/')[1]);

                    _ = builder.Attachments.Add(Path.GetFileName(file), File.OpenRead(file), contentType);
                }
            }

            emailMessage.Body = builder.ToMessageBody();

            return (emailMessage, message);
        }

        private async Task Send((MimeMessage, Message) mailMessage)
        {
            if (_emailConfig.UseDefaultCredentials)
            {
                using (SmtpClient client = new SmtpClient(_emailConfig.SmtpServer, _emailConfig.Port))
                {
                    client.UseDefaultCredentials = _emailConfig.UseDefaultCredentials;
                    client.EnableSsl = _emailConfig.UseSsl;

                    MailMessage message = new MailMessage
                    {
                        From = new MailAddress(_emailConfig.EmailAddress, _emailConfig.Name),
                        Body = mailMessage.Item2.Content,
                        Subject = mailMessage.Item2.Subject
                    };

                    foreach (MailboxAddress email in mailMessage.Item2.To)
                    {
                        if (!string.IsNullOrEmpty(email.Address))
                        {
                            message.To.Add(email.Address);
                        }
                    }

                    if (mailMessage.Item2.FilePaths != null)
                    {
                        foreach (string file in mailMessage.Item2.FilePaths)
                        {
                            Attachment data = new Attachment(file, MediaTypeNames.Application.Octet);

                            System.Net.Mime.ContentDisposition disposition = data.ContentDisposition;
                            disposition.CreationDate = File.GetCreationTime(file);
                            disposition.ModificationDate = File.GetLastWriteTime(file);
                            disposition.ReadDate = File.GetLastAccessTime(file);

                            message.Attachments.Add(data);
                        }
                    }

                    client.Send(message);
                }
            }
            else
            {
                using (MailKit.Net.Smtp.SmtpClient client = new MailKit.Net.Smtp.SmtpClient())
                {
                    await client.ConnectAsync(_emailConfig.SmtpServer, _emailConfig.Port, _emailConfig.UseSsl);

                    _ = client.AuthenticationMechanisms.Remove("XOAUTH2");

                    await client.AuthenticateAsync(_emailConfig.UserName, _emailConfig.Password);

                    _ = await client.SendAsync(mailMessage.Item1);

                    client.Disconnect(true);
                }
            }
        }

        private static string GetMediaType(string file)
        {
            string extension = Path.GetExtension(file)?.ToLower();
            string mediaType = extension switch
            {
                ".txt" => "text/plain",
                ".csv" => "text/csv",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "text/plain",
            };
            return mediaType;
        }

        private void GetSmtpSettingsFromDb(IServiceScopeFactory serviceScopeFactory)
        {
            try
            {
                //get values from dbcontext to populate the email configuration
                using (IServiceScope scope = serviceScopeFactory.CreateScope())
                {
                    ApplicationDbContext dbContext = scope.ServiceProvider.GetService<ApplicationDbContext>();

                    List<Configuration> configurations = dbContext.Configurations.Where(c => c.ConfigType == ConfigType.Smtp)
                        .ToList();

                    bool useDefaultCreds = Convert.ToBoolean(configurations.FirstOrDefault(c =>
                        c.Key == nameof(SmtpConfigModel.UseDefaultCredentials) && c.ConfigType == ConfigType.Smtp)?.Value);

                    _emailConfig = new SmtpConfigModel
                    {
                        Port = Convert.ToInt32(configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.Port))?.Value),
                        UserName = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.UserName))?.Value,
                        Password = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.Password))?.Value ?? "#",
                        EmailAddress = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.EmailAddress))?.Value,
                        SmtpServer = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.SmtpServer))?.Value ?? "127.0.0.1",
                        Name = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.Name))?.Value,
                        DefaultRecipients = configurations.FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.DefaultRecipients))?.Value,
                        UseSsl = Convert.ToBoolean(configurations
                            .FirstOrDefault(c => c.Key == nameof(SmtpConfigModel.UseSsl) && c.ConfigType == ConfigType.Smtp)?.Value),
                        UseDefaultCredentials = Convert.ToBoolean(configurations.FirstOrDefault(c =>
                            c.Key == nameof(SmtpConfigModel.UseDefaultCredentials) && c.ConfigType == ConfigType.Smtp)?.Value)
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
            }
        }
    }

}

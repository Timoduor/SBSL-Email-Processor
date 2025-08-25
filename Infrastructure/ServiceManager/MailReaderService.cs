using MailKit.Net.Imap;
using MailKit.Search;
using MailKit;
using MimeKit;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using SBSL.EmailFilesProcessor.Config;



namespace SBSL.EmailFilesProcessor.Services
{
    public class MailReaderService : IEmailReader
    {
        private readonly InboundMailSettings _config;
        private readonly ILogger<MailReaderService> _logger;

        public MailReaderService(InboundMailSettings config, ILogger<MailReaderService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<IReadOnlyList<EmailAttachmentResult>> DownloadNewAttachmentsAsync(CancellationToken ct = default)
        {
            var results = new List<EmailAttachmentResult>();

            try
            {
                using var client = new ImapClient();
                await client.ConnectAsync(_config.Host, _config.Port, _config.UseSsl, ct);
                await client.AuthenticateAsync(_config.Username, _config.Password, ct);

                var inbox = client.Inbox;
                await inbox.OpenAsync(FolderAccess.ReadWrite, ct);

                // Search unseen messages
                var uids = await inbox.SearchAsync(SearchQuery.NotSeen, ct);

                foreach (var uid in uids)
                {
                    var message = await inbox.GetMessageAsync(uid, ct);

                    foreach (var attachment in message.Attachments.OfType<MimePart>())
                    {
                        var ext = Path.GetExtension(attachment.FileName).ToLowerInvariant();

                        if (!_config.AllowedExtensions
                                .Split(',')
                                .Select(x => x.Trim().ToLowerInvariant())
                                .Contains(ext))
                        {
                            _logger.LogInformation("Skipping attachment {FileName} (not allowed)", attachment.FileName);
                            continue;
                        }

                        var downloadsDir = Path.Combine(AppContext.BaseDirectory, "Downloads");
                        Directory.CreateDirectory(downloadsDir);

                        var filePath = Path.Combine(downloadsDir, attachment.FileName);

                        try
                        {
                            using (var stream = File.Create(filePath))
                            {
                                await attachment.Content.DecodeToAsync(stream, ct);
                            }

                            // Compute MD5
                            string md5Hash;
                            using (var md5 = MD5.Create())
                            using (var stream = File.OpenRead(filePath))
                            {
                                var hashBytes = md5.ComputeHash(stream);
                                md5Hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                            }

                            results.Add(new EmailAttachmentResult
                            {
                                FileName = attachment.FileName,
                                Sender = message.From.ToString(),
                                Recipient = message.To.ToString(),
                                ContentType = attachment.ContentType.MimeType,
                                SizeBytes = attachment.ContentDisposition?.Size ?? 0,
                                SavedPath = filePath,
                                Md5 = md5Hash,
                                DownloadedAtUtc = DateTime.UtcNow,
                                Success = true
                            });

                            _logger.LogInformation("Saved attachment: {FilePath}", filePath);
                        }
                        catch (Exception ex)
                        {
                            results.Add(new EmailAttachmentResult
                            {
                                FileName = attachment.FileName,
                                Sender = message.From.ToString(),
                                Recipient = message.To.ToString(),
                                ContentType = attachment.ContentType.MimeType,
                                SizeBytes = 0,
                                SavedPath = filePath,
                                Md5 = "",
                                DownloadedAtUtc = DateTime.UtcNow,
                                Success = false,
                                Error = ex.Message
                            });

                            _logger.LogError(ex, "Failed saving attachment {FileName}", attachment.FileName);
                        }
                    }

                    // Post-processing: mark seen or move
                    if (_config.MarkSeen)
                        await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, ct);

                    if (!string.IsNullOrEmpty(_config.MoveOnSuccess))
                    {
                        var target = await client.GetFolderAsync(_config.MoveOnSuccess, ct);
                        await inbox.MoveToAsync(uid, target, ct);
                    }
                }

                await client.DisconnectAsync(true, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading emails");

                if (!string.IsNullOrEmpty(_config.MoveOnFailure))
                {
                    try
                    {
                        using var client = new ImapClient();
                        await client.ConnectAsync(_config.Host, _config.Port, _config.UseSsl, ct);
                        await client.AuthenticateAsync(_config.Username, _config.Password, ct);

                        // TODO: add retry/move logic here
                    }
                    catch (Exception moveEx)
                    {
                        _logger.LogError(moveEx, "Error moving failed mail");
                    }
                }
            }

            return results;
        }
    }
}

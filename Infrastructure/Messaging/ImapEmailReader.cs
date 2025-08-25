using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Renci.SshNet.Messages;
using SBSL.EmailFilesProcessor.Config;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;


namespace SBSL.EmailFilesProcessor.Infrastructure.Messaging
{
    public class ImapEmailReader : IEmailReader
    {
        private readonly ApplicationDbContext _db;
        private readonly InboundMailSettings _cfg;
        private readonly ILogger<ImapEmailReader> _logger;

        public ImapEmailReader(
            ApplicationDbContext db,
            IOptions<InboundMailSettings> cfg,
            ILogger<ImapEmailReader> logger)
        {
            _db = db;
            _cfg = cfg.Value;
            _logger = logger;
        }

        public async Task<IReadOnlyList<EmailAttachmentResult>> DownloadNewAttachmentsAsync(CancellationToken ct = default)
        {
            var results = new List<EmailAttachmentResult>();


            using var client = new ImapClient();

            try
            {
                await client.ConnectAsync(_cfg.Host, _cfg.Port, _cfg.UseSsl, ct);
                await client.AuthenticateAsync(_cfg.Username, _cfg.Password, ct);

                var folder = await client.GetFolderAsync(_cfg.Mailbox ?? "INBOX", ct);
                await folder.OpenAsync(FolderAccess.ReadWrite, ct);

                var uids = await folder.SearchAsync(SearchQuery.NotSeen, ct);
                _logger.LogInformation("📥 Found {Count} unread messages in {Mailbox}", uids.Count, _cfg.Mailbox ?? "INBOX");

                foreach (var uid in uids)
                {
                    try
                    {
                        var message = await folder.GetMessageAsync(uid, ct);
                        var sender = message.From.Mailboxes.FirstOrDefault()?.Address ?? "";
                        var recipient = message.To.Mailboxes.FirstOrDefault()?.Address ?? "";

                        bool anyAttachmentSucceeded = false;

                        foreach (var attachment in message.Attachments)
                        {
                            if (attachment is not MimePart part) continue;

                            var originalName = part.FileName ?? "attachment.bin";
                            var ext = Path.GetExtension(originalName)?.ToLowerInvariant() ?? "";

                            if (!IsAllowedExtension(ext))
                            {
                                _logger.LogDebug("⏩ Skipping attachment {Name} (ext {Ext} not allowed)", originalName, ext);
                                continue;
                            }

                            using var ms = new MemoryStream();
                            await part.Content.DecodeToAsync(ms, ct);

                            var md5 = ComputeMd5(ms);

                            if (await _db.EmailFiles.AnyAsync(e => e.Md5 == md5, ct))
                            {
                                _logger.LogInformation("🔁 Duplicate skipped: {Name} (md5 {Md5})", originalName, md5);

                                results.Add(new EmailAttachmentResult
                                {
                                    FileName = originalName,
                                    Sender = sender,
                                    Recipient = recipient,
                                    ContentType = part.ContentType.MimeType,
                                    SizeBytes = ms.Length,
                                    SavedPath = "",
                                    Md5 = md5,
                                    DownloadedAtUtc = DateTime.UtcNow,
                                    Success = true
                                });
                                continue;
                            }

                            var saveDir = await GetLocalRootPathAsync(ct);
                            saveDir = Path.Combine(saveDir, DateTime.UtcNow.ToString("yyyyMMdd"));
                            Directory.CreateDirectory(saveDir);

                            var safeName = SanitizeFileName(originalName);
                            var targetPath = Path.Combine(saveDir, EnsureUniqueFileName(saveDir, safeName));

                            ms.Position = 0;
                            await using (var fs = File.Create(targetPath))
                                await ms.CopyToAsync(fs, ct);

                            var fileInfo = new FileInfo(targetPath);

                            var entity = new EmailFile
                            {
                                EmailMessageId = message.MessageId ?? Guid.NewGuid().ToString(),   // ← must be provided
                                FileName = safeName,
                                EmailSender = sender,
                                EmailRecipient = recipient,
                                FilePath = targetPath,
                                ValidatedAt = null,
                                ValidationError = null,
                                ContentType = part.ContentType.MimeType,
                                Size = fileInfo.Length,
                                DownloadedAt = DateTime.UtcNow,
                                Uploaded = false,
                                Md5 = md5
                            };

                            _db.EmailFiles.Add(entity);
                            await _db.SaveChangesAsync(ct);

                            anyAttachmentSucceeded = true;

                            results.Add(new EmailAttachmentResult
                            {
                                FileName = safeName,
                                Sender = sender,
                                Recipient = recipient,
                                ContentType = part.ContentType.MimeType,
                                SizeBytes = fileInfo.Length,
                                SavedPath = targetPath,
                                Md5 = md5,
                                DownloadedAtUtc = entity.DownloadedAt,
                                Success = true
                            });
                        }

                        // ✅ Mark message as seen and move
                        if (_cfg.MarkSeen)
                            await folder.AddFlagsAsync(uid, MessageFlags.Seen, true, ct);

                        if (anyAttachmentSucceeded && !string.IsNullOrWhiteSpace(_cfg.MoveOnSuccess))
                        {
                            var dest = await GetOrCreateFolderAsync(client, _cfg.MoveOnSuccess, ct);
                            await folder.MoveToAsync(uid, dest, ct);
                        }
                        else if (!anyAttachmentSucceeded && !string.IsNullOrWhiteSpace(_cfg.MoveOnFailure))
                        {
                            var dest = await GetOrCreateFolderAsync(client, _cfg.MoveOnFailure, ct);
                            await folder.MoveToAsync(uid, dest, ct);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Failed processing message {Uid}", uid);

                        if (!string.IsNullOrWhiteSpace(_cfg.MoveOnFailure))
                        {
                            try
                            {
                                var dest = await GetOrCreateFolderAsync(client, _cfg.MoveOnFailure, ct);
                                await folder.MoveToAsync(uid, dest, ct);
                            }
                            catch (Exception moveEx)
                            {
                                _logger.LogError(moveEx, "⚠️ Failed moving message {Uid} to {Folder}", uid, _cfg.MoveOnFailure);
                            }
                        }
                    }
                }

                await client.DisconnectAsync(true, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Fatal error in ImapEmailReader");
            }

            return results;
        }

        private bool IsAllowedExtension(string ext)
        {
            if (string.IsNullOrWhiteSpace(_cfg.AllowedExtensions)) return true;

            var allowed = _cfg.AllowedExtensions
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.StartsWith('.') ? s.ToLowerInvariant() : "." + s.ToLowerInvariant())
                .ToHashSet();

            return allowed.Contains(ext);
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }

        private static string EnsureUniqueFileName(string dir, string fileName)
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var ext = Path.GetExtension(fileName);
            var final = fileName;
            int i = 1;

            while (File.Exists(Path.Combine(dir, final)))
            {
                final = $"{baseName}_{i}{ext}";
                i++;
            }

            return final;
        }

        private static string ComputeMd5(Stream stream)
        {
            using var md5 = MD5.Create();
            stream.Position = 0;
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        private async Task<string> GetLocalRootPathAsync(CancellationToken ct)
        {
            var path = await _db.Configurations
                .Where(c => c.Key == nameof(SftpConfiguration.LocalSftpRootPath))
                .Select(c => c.Value)
                .FirstOrDefaultAsync(ct);

            if (string.IsNullOrWhiteSpace(path))
            {
                path = Path.Combine(AppContext.BaseDirectory, "inbound");
            }

            Directory.CreateDirectory(path);
            return path;
        }

        private static async Task<IMailFolder> GetOrCreateFolderAsync(ImapClient client, string folderName, CancellationToken ct)
        {
            var personal = client.GetFolder(client.PersonalNamespaces[0]);

            try
            {
                return await personal.GetSubfolderAsync(folderName, ct)
                    ?? await personal.CreateAsync(folderName, true, ct);
            }
            catch
            {
                await personal.CreateAsync(folderName, true, ct);
                return await personal.GetSubfolderAsync(folderName, ct)
                       ?? throw new InvalidOperationException($"Could not create or access folder '{folderName}'");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SBSL.EmailFilesProcessor.Core.Interfaces
{
    public interface IEmailReader
    {
        Task<IReadOnlyList<EmailAttachmentResult>> DownloadNewAttachmentsAsync(CancellationToken ct = default);
    }

    public sealed class EmailAttachmentResult
    {
        public string FileName { get; init; } = "";
        public string Sender { get; init; } = "";
        public string Recipient { get; init; } = "";
        public string ContentType { get; init; } = "";
        public long SizeBytes { get; init; }
        public string SavedPath { get; init; } = "";
        public string Md5 { get; init; } = "";
        public DateTime DownloadedAtUtc { get; init; }
        public bool Success { get; init; }
        public string? Error { get; init; }
    }
}

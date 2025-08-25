using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailReader _emailReader;

        public IndexModel(ApplicationDbContext context, IEmailReader emailReader)
        {
            _context = context;
            _emailReader = emailReader;
        }

        // Dashboard summary data
        public DashboardViewModel Dashboard { get; set; } = new();

        // Latest files
        public List<EmailFile> RecentFiles { get; set; } = new();

        public async Task OnGetAsync()
        {
            // Populate dashboard
            Dashboard.TotalFiles = await _context.EmailFiles.CountAsync();
            Dashboard.ValidatedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid);
            Dashboard.FailedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid);
            Dashboard.UploadedFiles = await _context.EmailFiles.CountAsync(f => f.Uploaded);

            // Files processed per day (last 7 days)
            Dashboard.FilesPerDay = await _context.EmailFiles
                .GroupBy(f => f.DownloadedAt.Date)
                .Select(g => new ChartData { Label = g.Key.ToString("MM/dd"), Value = g.Count() })
                .OrderBy(x => x.Label)
                .Take(7)
                .ToListAsync();

            // Latest 10 files
            RecentFiles = await _context.EmailFiles
                .OrderByDescending(f => f.DownloadedAt)
                .Take(10)
                .ToListAsync();

            // Files processed per day (last 7 days)
            Dashboard.FilesPerDay = (await _context.EmailFiles
                .GroupBy(f => new
                {
                    Year = f.DownloadedAt.Year,
                    Month = f.DownloadedAt.Month,
                    Day = f.DownloadedAt.Day
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    g.Key.Day,
                    Count = g.Count()
                })
                .OrderBy(g => g.Year).ThenBy(g => g.Month).ThenBy(g => g.Day)
                .Take(7)
                .ToListAsync())
                .Select(g => new ChartData
                {
                    Label = $"{g.Month:D2}/{g.Day:D2}",
                    Value = g.Count
                })
                .ToList();

            // Latest 10 files
            RecentFiles = await _context.EmailFiles
                .OrderByDescending(f => f.DownloadedAt)
                .Take(10)
                .ToListAsync();
        }

        // Button: Fetch Emails
        public async Task<IActionResult> OnPostFetchEmailsAsync()
        {
            IReadOnlyList<EmailAttachmentResult> results = await _emailReader.DownloadNewAttachmentsAsync();
            TempData["FetchResult"] = $"Fetched {results.Count} attachment(s).";
            return RedirectToPage();
        }
    }

    // Dashboard container
    public class DashboardViewModel
    {
        public int TotalFiles { get; set; }
        public int ValidatedFiles { get; set; }
        public int FailedFiles { get; set; }
        public int UploadedFiles { get; set; }
        public List<ChartData> FilesPerDay { get; set; } = new();
    }

    // Small class for charts
    public class ChartData
    {
        public string Label { get; set; } = "";
        public int Value { get; set; }
    }
}

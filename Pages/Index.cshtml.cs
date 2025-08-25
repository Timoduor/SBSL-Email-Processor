using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<IndexModel> _logger;
        private readonly IEmailReader _emailReader;

        public IndexModel(ApplicationDbContext context, ILogger<IndexModel> logger, IEmailReader emailReader)
        {
            _context = context;
            _logger = logger;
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
            Dashboard.ValidatedFiles = await _context.EmailFiles.CountAsync(f => f.IsValid);
            Dashboard.FailedFiles = await _context.EmailFiles.CountAsync(f => !f.IsValid);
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
        }

        // Button: Fetch Emails
        public async Task<IActionResult> OnPostFetchEmailsAsync()
        {
            var results = await _emailReader.DownloadNewAttachmentsAsync();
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

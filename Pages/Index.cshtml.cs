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
<<<<<<< Updated upstream
<<<<<<< Updated upstream
<<<<<<< Updated upstream
            Dashboard.ValidatedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid);
            Dashboard.FailedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid);
            Dashboard.UploadedFiles = await _context.EmailFiles.CountAsync(f => f.Uploaded);
=======
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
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
<<<<<<< Updated upstream
<<<<<<< Updated upstream
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes

            // Latest 10 files
            RecentFiles = await _context.EmailFiles
                .OrderByDescending(f => f.DownloadedAt)
                .Take(10)
                .ToListAsync();
        }

<<<<<<< Updated upstream
<<<<<<< Updated upstream
            // Files processed per day (last 7 days)
            Dashboard.FilesPerDay = (await _context.EmailFiles
                .GroupBy(f => new {
                    Year = f.DownloadedAt.Year,
                    Month = f.DownloadedAt.Month,
                    Day = f.DownloadedAt.Day
                })
                .Select(g => new {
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
=======
>>>>>>> Stashed changes

            // Latest 10 files
            RecentFiles = await _context.EmailFiles
                .OrderByDescending(f => f.DownloadedAt)
                .Take(10)
                .ToListAsync();
        }

<<<<<<< Updated upstream

            // Latest 10 files
            RecentFiles = await _context.EmailFiles
                .OrderByDescending(f => f.DownloadedAt)
                .Take(10)
                .ToListAsync();
        }

=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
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

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        // Dashboard summary data
        public DashboardViewModel Dashboard { get; set; } = new();

        // Latest files
        public List<EmailFile> RecentFiles { get; set; } = new();

        public async Task OnGetAsync(DateTime? startDate = null, DateTime? endDate = null, int pageNumber = 1, int pageSize = 10)
        {
            // Populate dashboard
            Dashboard.TotalFiles = await _context.EmailFiles.CountAsync();
            Dashboard.ValidatedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid);
            Dashboard.FailedFiles = await _context.EmailFiles.CountAsync(f => f.FileIsValid == false);
            Dashboard.UploadedFiles = await _context.EmailFiles.CountAsync(f => f.Uploaded);

            // Files processed per day (last 7 days)
            DateTime sevenDaysAgo = DateTime.UtcNow.Date.AddDays(-7);

            var filesPerDayRaw = await _context.EmailFiles
                .Where(f => f.DownloadedAt >= sevenDaysAgo)
                .GroupBy(f => f.DownloadedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Count = g.Count()
                })
                .OrderBy(g => g.Date)
                .ToListAsync();

            Dashboard.FilesPerDay = filesPerDayRaw
                .Select(g => new ChartData
                {
                    Label = g.Date.ToString("MM/dd"),
                    Value = g.Count
                })
                .ToList();

            // ✅ Apply filters (date range + pagination)
            var query = _context.EmailFiles.AsQueryable();

            if (startDate.HasValue)
                query = query.Where(f => f.DownloadedAt >= startDate.Value.ToUniversalTime());

            if (endDate.HasValue)
                query = query.Where(f => f.DownloadedAt <= endDate.Value.ToUniversalTime());


            RecentFiles = await query
                .OrderByDescending(f => f.DownloadedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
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
}

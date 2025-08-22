using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(ApplicationDbContext context, ILogger<IndexModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Dashboard summary data
        public DashboardViewModel Dashboard { get; set; } = new DashboardViewModel();

        // Recent files table data
        public List<EmailFile> RecentFiles { get; set; } = new();

        public async Task OnGetAsync()
        {
            try
            {
                // ✅ Summary counts
                Dashboard.TotalFiles = await _context.EmailFiles.CountAsync();
                Dashboard.ValidatedFiles = await _context.EmailFiles.CountAsync(e => e.Validated);
                Dashboard.FailedFiles = await _context.EmailFiles.CountAsync(e => !e.Validated && e.ValidationError != null);
                Dashboard.UploadedFiles = await _context.EmailFiles.CountAsync(e => e.Uploaded);

                // ✅ Files per day (chart data)
                Dashboard.FilesPerDay = await _context.EmailFiles
                    .GroupBy(e => e.DowloadedAt.Date)
                    .Select(g => new
                    {
                       Date = g.Key,
                       Count = g.Count()
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync()
                    .ContinueWith(t => t.Result.Select(x => new ChartData
                    {
                       Label = x.Date.ToString("MM/dd"), // safe formatting in C#
                       Value = x.Count
                    }).ToList());


                // ✅ Latest 10 files
                RecentFiles = await _context.EmailFiles
                    .OrderByDescending(e => e.DowloadedAt)
                    .Take(10)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard data");
            }
        }
    }
}

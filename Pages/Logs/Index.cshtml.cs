using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.ViewModels;

using X.PagedList;

namespace SBSL.EmailFilesProcessor.Pages.Logs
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

        public StaticPagedList<Log> Logs { get; set; } = default!;

        public List<SelectListItem> Levels { get; set; } = new List<SelectListItem> {
                                          new SelectListItem { Value="0", Text=$"{LogLevel.Trace}" },
                                          new SelectListItem { Value="1", Text=$"{LogLevel.Debug}" },
                                          new SelectListItem { Value="2", Text=$"{LogLevel.Information}" },
                                          new SelectListItem { Value="3", Text=$"{LogLevel.Warning}" },
                                          new SelectListItem { Value="4", Text=$"{LogLevel.Error}" },
                                          new SelectListItem { Value="5", Text=$"{LogLevel.Critical}" },
                                          new SelectListItem { Value="6", Text=$"{LogLevel.None}" },
                                        };

        public int CurrentPage { get; set; } = 1;

        [BindProperty(Name = "CurrentLevel")]
        public LogLevel CurrentLevel { get; set; } = LogLevel.None;

        public async Task OnGetAsync(int pagenumber = 1, LogLevel level = LogLevel.None)//do not use page as the parameter name, it will conflict with the page property of the page model
        {
            try
            {
                CurrentPage = pagenumber;

                CurrentLevel = level;

                if (_context.Logs.Any())
                {
                    int count = 0;
                    int itemsPerPage = 10;

                    List<Log> logs = await _context.Logs.AsNoTracking().Where(l => level == LogLevel.None || l.LogLevel == level).OrderByDescending(f => f.Timestamp)
                        .Skip((pagenumber - 1) * itemsPerPage).OrderByDescending(f => f.Timestamp).ThenByDescending(f => f.LogLevel).Take(itemsPerPage).ToListAsync();

                    count = _context.Logs.AsNoTracking().Count(l => level == LogLevel.None || l.LogLevel == level);
                    ViewData["TotalCount"] = count;

                    Logs = new StaticPagedList<Log>(logs, pagenumber, itemsPerPage, count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching logs from database");
            }
        }

        public IActionResult OnPostLevel(int currentpage = 1)
        {
            CurrentPage = currentpage;

            return RedirectToPage("Index", new { pagenumber = CurrentPage, level = CurrentLevel });
        }
    }
}

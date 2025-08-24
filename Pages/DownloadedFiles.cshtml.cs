
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;

using X.PagedList;
using X.PagedList.Extensions;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class DownloadedFilesModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DownloadedFilesModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public string Search { get; set; }

        public IPagedList<EmailFile> EmailFiles { get; set; }

        public void OnGetAsync(int? page)
        {
            int pageNumber = page ?? 1;
            int pageSize = 10; // Adjust as needed

            IQueryable<EmailFile> query = _context.EmailFiles.AsQueryable();

            if (!string.IsNullOrWhiteSpace(Search?.Trim()))
            {
                query = query.Where(e =>
                    e.FileName.Contains(Search.Trim()) ||
                    e.EmailSender.Contains(Search.Trim()));
            }

            EmailFiles = query
                .OrderByDescending(e => e.DowloadedAt)
                .ToPagedList(pageNumber, pageSize);
        }
    }
}
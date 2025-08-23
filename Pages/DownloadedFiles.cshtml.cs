
using Microsoft.AspNetCore.Mvc.RazorPages;

using SBSL.EmailFilesProcessor.Data.Models;

using X.PagedList;
using X.PagedList.Extensions;

namespace SBSL.EmailFilesProcessor.Pages
{
    public class DownloadedFilesModel : PageModel
    {
        private readonly Data.ApplicationDbContext _context;

        public DownloadedFilesModel(Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IPagedList<EmailFile> EmailFiles { get; set; }

        public void OnGetAsync(int? page)
        {
            int pageNumber = page ?? 1;
            int pageSize = 10; // Adjust as needed

            EmailFiles = _context.EmailFiles
                .OrderByDescending(e => e.DowloadedAt)
                .ToPagedList(pageNumber, pageSize);
        }
    }
}
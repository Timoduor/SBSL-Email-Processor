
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
        private readonly IWebHostEnvironment _env;

        public DownloadedFilesModel(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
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
                .OrderByDescending(e => e.DownloadedAt)
                .ToPagedList(pageNumber, pageSize);
        }

        public IActionResult OnGetDownloadSample()
        {
            string filePath = Path.Combine(_env.ContentRootPath, "Downloads", "STATEMENT_TEMPLATE.ods");

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            string contentType = "application/vnd.oasis.opendocument.spreadsheet";
            string fileName = "SampleStatement.ods";
            byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, contentType, fileName);
        }
    }
}
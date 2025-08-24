using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Pages.Logs
{
    public class DetailsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DetailsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public Log Log { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(long id)
        {
            if (id == default || _context.Logs == null)
            {
                return NotFound();
            }

            Log? log = await _context.Logs.FirstOrDefaultAsync(m => m.Id == id);
            if (log == null)
            {
                return NotFound();
            }
            else
            {
                Log = log;
            }
            return Page();
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Pages.Configs
{
    public class EditConfigurationModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public EditConfigurationModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Configuration Configuration { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            Configuration = await _context.Configurations.FirstOrDefaultAsync(c => c.Id == id);

            if (Configuration == null)
            {
                return NotFound();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            Configuration? configInDb = await _context.Configurations.FindAsync(Configuration.Id);
            if (configInDb == null)
            {
                return NotFound();
            }

            configInDb.Value = Configuration.Value;
            _ = await _context.SaveChangesAsync();

            return RedirectToPage("Configurations");
        }
    }
}
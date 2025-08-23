using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Pages.Configs
{
    public class ConfigurationsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ConfigurationsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Configuration> Configurations { get; set; } = new List<Configuration>();

        public async Task OnGetAsync()
        {
            Configurations = await _context.Configurations
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public DbSet<Configuration> Configurations { get; set; }

        public DbSet<EmailFile> EmailFiles { get; set; }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
    }
}

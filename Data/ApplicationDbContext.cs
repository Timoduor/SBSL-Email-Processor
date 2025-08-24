using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public DbSet<Configuration> Configurations { get; set; }

        public DbSet<EmailFile> EmailFiles { get; set; }

        public DbSet<Log> Logs { get; set; }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);


            _ = modelBuilder.Ignore<Log>();
            _ = modelBuilder.Entity<Log>(dob =>
            {
                _ = dob.ToTable("Logs");
            });

            modelBuilder.Entity<Log>().Metadata.SetIsTableExcludedFromMigrations(true);

            ValueConverter<LogLevel, string> converter = new ValueConverter<LogLevel, string>(v => v.ToString(),
                v => (LogLevel)Enum.Parse(typeof(LogLevel), v));

            _ = modelBuilder
                .Entity<Log>()
                .Property(e => e.LogLevel)
                .HasConversion(converter)
                .IsUnicode(false);
        }
    }
}

using System.Globalization;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Infrastructure;
using SBSL.EmailFilesProcessor.Infrastructure.Extensions;
using SBSL.EmailFilesProcessor.Infrastructure.Messaging;
using Serilog;
using Serilog.Filters;
using Serilog.Formatting.Display;
using SBSL.EmailFilesProcessor.Config;
<<<<<<< Updated upstream
<<<<<<< Updated upstream
<<<<<<< Updated upstream
using TickerQ.Dashboard.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.EntityFrameworkCore.DependencyInjection;
using TickerQ.Utilities.Models.Ticker;
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes


namespace SBSL.EmailFilesProcessor
{
    public class Program
    {
        public const string AppName = "SBSL Email Files Processor";

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // === Serilog setup ===
            StartupExtensions.ChangeServiceStartParams();

            builder.Host.UseWindowsService(config => config.ServiceName = AppName)
                .UseSerilog((context, services, config) =>
                {
                    config.MinimumLevel.Information()
                          .Filter.ByExcluding(Matching.FromSource("Microsoft.EntityFrameworkCore"))
                          .Enrich.FromLogContext();
<<<<<<< Updated upstream
<<<<<<< Updated upstream
<<<<<<< Updated upstream

                    // Postgres logging
                    string connString = services.GetService<IConfiguration>().GetConnectionString("DefaultConnection");
                    config.WriteTo.PostgreSQL(
                        connectionString: connString,
                        tableName: "Logs",
                        needAutoCreateTable: true,
                        columnOptions: StartupExtensions.GetColumnWriterBases());

                    // File logging
                    var formatter = new MessageTemplateTextFormatter(
                        "${Timestamp} [{Level}] {Message:l}{NewLine:l}{Exception:l}",
                        CultureInfo.CurrentCulture);

                    config.WriteTo.File(
                        formatter,
                        Path.Combine(Directory.GetCurrentDirectory(),
                            Path.Combine(StartupExtensions.GetLoggingFilesPath(),
                                $"{DateTime.Now:yyyyMMdd}-SBSLETL.log")));

                    // Console & Debug
                    config.WriteTo.Console();
                    config.WriteTo.Debug();
                });

            // === Services ===
            string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
                    options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddRazorPages();
            builder.Services.AddHealthChecks();

            // Infrastructure services
            builder.Services.AddTransient<EmailSender>();
            builder.Services.AddSingleton<SftpFileUploadManager>();

            // === Inbound Mail Config + Reader ===
            builder.Services.Configure<InboundMailSettings>(
                builder.Configuration.GetSection("InboundMail"));

            // Register the email reader service (IMAP implementation)
            builder.Services.AddScoped<IEmailReader, ImapEmailReader>();

            _ = builder.Services.AddTickerQ(opt =>
            {
                // Set your class that implements ITickerExceptionHandler.  
                opt.SetExceptionHandler<SbslTickerExceptionHandler>();
                // Set the max thread concurrency for Ticker (default: Environment.ProcessorCount).
                opt.SetMaxConcurrency(4);

                opt.SetInstanceIdentifier("SbslEmailProcessor");

                _ = opt.AddOperationalStore<ApplicationDbContext>(efOpt =>
                {
                    efOpt.UseModelCustomizerForMigrations();

                    efOpt.CancelMissedTickersOnAppStart();
                    efOpt.IgnoreSeedMemoryCronTickers();

                    // Seed initial tickers (time-based and cron-based).
                    efOpt.UseTickerSeeder(
                        async timeTicker =>
                        {
                            _ = await timeTicker.AddAsync(new TimeTicker
                            {
                                Id = new Guid("B840FE61-8969-4C79-B926-1904643ED6D3"),
                                Function = "HeartbeatTimeTickerJob",
                                ExecutionTime = DateTime.UtcNow.AddSeconds(10),
                                Description = "Confirm background jobs startup"
                            });
                        },
                        async cronTicker =>
                        {
                            _ = await cronTicker.AddAsync(new CronTicker
                            {
                                Id = new Guid("C9E198BA-0E1D-43BC-A260-8CA268AB1F82"),
                                Expression = "* * * * *", // every minute
                                Function = "HeartbeatCronTickerJob",
                                Description = "Periodic heartbeat to confirm background jobs are running",
                            });
                        });
                });

                _ = opt.AddDashboard(dbopt =>
                {
                    dbopt.BasePath = "/background-jobs-dashboard";
                });
            });

            var app = builder.Build();

=======

                    // Postgres logging
                    string connString = services.GetService<IConfiguration>().GetConnectionString("DefaultConnection");
                    config.WriteTo.PostgreSQL(
                        connectionString: connString,
                        tableName: "Logs",
                        needAutoCreateTable: true,
                        columnOptions: StartupExtensions.GetColumnWriterBases());

                    // File logging
                    var formatter = new MessageTemplateTextFormatter(
                        "${Timestamp} [{Level}] {Message:l}{NewLine:l}{Exception:l}",
                        CultureInfo.CurrentCulture);

                    config.WriteTo.File(
                        formatter,
                        Path.Combine(Directory.GetCurrentDirectory(),
                            Path.Combine(StartupExtensions.GetLoggingFilesPath(),
                                $"{DateTime.Now:yyyyMMdd}-SBSLETL.log")));

=======

                    // Postgres logging
                    string connString = services.GetService<IConfiguration>().GetConnectionString("DefaultConnection");
                    config.WriteTo.PostgreSQL(
                        connectionString: connString,
                        tableName: "Logs",
                        needAutoCreateTable: true,
                        columnOptions: StartupExtensions.GetColumnWriterBases());

                    // File logging
                    var formatter = new MessageTemplateTextFormatter(
                        "${Timestamp} [{Level}] {Message:l}{NewLine:l}{Exception:l}",
                        CultureInfo.CurrentCulture);

                    config.WriteTo.File(
                        formatter,
                        Path.Combine(Directory.GetCurrentDirectory(),
                            Path.Combine(StartupExtensions.GetLoggingFilesPath(),
                                $"{DateTime.Now:yyyyMMdd}-SBSLETL.log")));

>>>>>>> Stashed changes
=======

                    // Postgres logging
                    string connString = services.GetService<IConfiguration>().GetConnectionString("DefaultConnection");
                    config.WriteTo.PostgreSQL(
                        connectionString: connString,
                        tableName: "Logs",
                        needAutoCreateTable: true,
                        columnOptions: StartupExtensions.GetColumnWriterBases());

                    // File logging
                    var formatter = new MessageTemplateTextFormatter(
                        "${Timestamp} [{Level}] {Message:l}{NewLine:l}{Exception:l}",
                        CultureInfo.CurrentCulture);

                    config.WriteTo.File(
                        formatter,
                        Path.Combine(Directory.GetCurrentDirectory(),
                            Path.Combine(StartupExtensions.GetLoggingFilesPath(),
                                $"{DateTime.Now:yyyyMMdd}-SBSLETL.log")));

>>>>>>> Stashed changes
                    // Console & Debug
                    config.WriteTo.Console();
                    config.WriteTo.Debug();
                });

            // === Services ===
            string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
                    options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddRazorPages();
            builder.Services.AddHealthChecks();

            // Infrastructure services
            builder.Services.AddTransient<EmailSender>();
            builder.Services.AddSingleton<SftpFileUploadManager>();

            // === Inbound Mail Config + Reader ===
            builder.Services.Configure<InboundMailSettings>(
                builder.Configuration.GetSection("InboundMail"));

            // Register the email reader service (IMAP implementation)
            builder.Services.AddScoped<IEmailReader, ImapEmailReader>();

            // If you want strongly typed config directly available:
            builder.Services.AddSingleton(resolver =>
                resolver.GetRequiredService<
                    Microsoft.Extensions.Options.IOptions<InboundMailSettings>>().Value);

            var app = builder.Build();

<<<<<<< Updated upstream
<<<<<<< Updated upstream
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
            // === Middleware Pipeline ===
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHealthChecks("/health", new HealthCheckOptions
            {
                ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapRazorPages().WithStaticAssets();

            // === DB Seed ===
            await DataSeeding.CreateDatabase(
                app.Services.GetRequiredService<IServiceScopeFactory>(),
                app.Services.GetRequiredService<ILogger<DataSeeding>>());
<<<<<<< Updated upstream
<<<<<<< Updated upstream
<<<<<<< Updated upstream

            app.UseTickerQ();
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes

            await app.RunAsync();
        }
    }
}

using System.Globalization;

using HealthChecks.UI.Client;

using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Infrastructure;
using SBSL.EmailFilesProcessor.Infrastructure.Extensions;
using SBSL.EmailFilesProcessor.Infrastructure.TickerQ;

using Serilog;
using Serilog.Filters;
using Serilog.Formatting.Display;

using TickerQ.Dashboard.DependencyInjection;
using TickerQ.DependencyInjection;
using TickerQ.EntityFrameworkCore.DependencyInjection;

namespace SBSL.EmailFilesProcessor
{
    public class Program
    {
        public const string AppName = "SBSL Email Files Processor";

        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            StartupExtensions.ChangeServiceStartParams();

            _ = builder.Host.UseWindowsService(config => config.ServiceName = AppName).UseSerilog((context, services, config) =>
            {
                _ = config.MinimumLevel.Information()
                    .Filter.ByExcluding(Matching.FromSource("Microsoft.EntityFrameworkCore"))
                    .Enrich.FromLogContext();

                //Postgres
                string connString = services.GetService<IConfiguration>().GetConnectionString("DefaultConnection");
                _ = config.WriteTo.PostgreSQL(connectionString: connString, tableName: "Logs", needAutoCreateTable: true, columnOptions: StartupExtensions.GetColumnWriterBases());

                //file
                MessageTemplateTextFormatter formatter = new MessageTemplateTextFormatter(
                    "${Timestamp} [{Level}] {Message:l}{NewLine:l}{Exception:l}", CultureInfo.CurrentCulture);
                _ = config.WriteTo.File(formatter,
                    Path.Combine(Directory.GetCurrentDirectory(),
                        Path.Combine(StartupExtensions.GetLoggingFilesPath(), $"{DateTime.Now.ToString("yyyyMMdd")}-SBSLETL.log")));

                //console and debug
                _ = config.WriteTo.Console();
                _ = config.WriteTo.Debug();
            });

            // Add services to the container.
            string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            _ = builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));
            _ = builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            _ = builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
                .AddEntityFrameworkStores<ApplicationDbContext>();
            _ = builder.Services.AddRazorPages();

            _ = builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme).AddNegotiate();

            _ = builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = options.DefaultPolicy;
            });

            _ = builder.Services.AddHealthChecks();

            _ = builder.Services.AddSingleton<SftpFileUploadManager>();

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
                    //efOpt.UseTickerSeeder(
                    //    async timeTicker =>
                    //    {
                    //        _ = await timeTicker.AddAsync(new TimeTicker
                    //        {
                    //            Id = new Guid("B840FE61-8969-4C79-B926-1904643ED6D3"),
                    //            Function = "HeartbeatTimeTickerJob",
                    //            ExecutionTime = DateTime.UtcNow.AddSeconds(10),
                    //            Description = "Confirm background jobs startup"
                    //        });
                    //    },
                    //    async cronTicker =>
                    //    {
                    //        _ = await cronTicker.AddAsync(new CronTicker
                    //        {
                    //            Id = new Guid("C9E198BA-0E1D-43BC-A260-8CA268AB1F82"),
                    //            Expression = "* * * * *", // every minute
                    //            Function = "HeartbeatCronTickerJob",
                    //            Description = "Periodic heartbeat to confirm background jobs are running",
                    //        });
                    //    });
                });

                _ = opt.AddDashboard(dbopt =>
                {
                    dbopt.BasePath = "/background-jobs-dashboard";
                });
            });

            _ = builder.Services.AddSignalR();

            WebApplication app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                _ = app.UseMigrationsEndPoint();
            }
            else
            {
                _ = app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                _ = app.UseHsts();
            }

            _ = app.UseHealthChecks("/health", new HealthCheckOptions
            {
                ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
            });


            _ = app.UseHttpsRedirection();
            _ = app.UseStaticFiles();
            _ = app.UseRouting();

            _ = app.UseAuthentication();
            _ = app.UseAuthorization();

            _ = app.MapStaticAssets();
            _ = app.MapRazorPages()
               .WithStaticAssets();

            await DataSeeding.CreateDatabase(app.Services.GetRequiredService<IServiceScopeFactory>(), app.Services.GetRequiredService<ILogger<DataSeeding>>());

            app.UseTickerQ();

            _ = app.MapHub<TickerNotificationHub>("/background-jobs-dashboard/ticker-notification-hub");

            await app.RunAsync();
        }
    }
}

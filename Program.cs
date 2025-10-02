using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticWebAssets;
using Microsoft.EntityFrameworkCore;
using SBSL.EmailFilesProcessor.Core;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using SBSL.EmailFilesProcessor.Infrastructure;
using SBSL.EmailFilesProcessor.Infrastructure.Configuration;
using SBSL.EmailFilesProcessor.Infrastructure.Extensions;
using SBSL.EmailFilesProcessor.Infrastructure.TickerQ;
using Serilog;
using Serilog.Filters;
using Serilog.Formatting.Display;
using System.Globalization;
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

            // ✅ Tell Kestrel to use settings from appsettings.json
            builder.WebHost.ConfigureKestrel((context, options) =>
            {
                options.Configure(context.Configuration.GetSection("Kestrel"));
            });

            // ✅ Configure Windows Service
            builder.Host.UseWindowsService(config =>
            {
                config.ServiceName = AppName;
            });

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
            {
                _ = options.UseNpgsql(connectionString);
                if (builder.Environment.IsDevelopment())
                {
                    _ = options.EnableDetailedErrors();
                    _ = options.EnableSensitiveDataLogging();
                }
            });

            // ✅ Add this to bind FilePaths section from appsettings.{env}.json
            builder.Services.Configure<FilePathSettings>(
                builder.Configuration.GetSection("FilePaths"));

            // ✅ Add this to bind SftpConfiguration section
            builder.Services.Configure<SftpConfiguration>(
                builder.Configuration.GetSection("SftpConfiguration"));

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

            _ = builder.Services.AddScoped<IAttachmentManager, AttachmentManager>();
            _ = builder.Services.AddScoped<IEmailManager, EmailManager>();
            _ = builder.Services.AddScoped<IDbStorageManager, DbStorageManager>();
            _ = builder.Services.AddScoped<INotificationManager, NotificationManager>();
            _ = builder.Services.AddScoped<IValidationManager, ValidationManager>();
            _ = builder.Services.AddScoped<ISftpUploaderManager, SftpUploadManager>();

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
                });

                _ = opt.AddDashboard(dbopt =>
                {
                    dbopt.BasePath = "/background-jobs-dashboard";
                });


            });

            _ = builder.Services.AddSignalR();

            WebApplication app = builder.Build();

            // ✅ Enable static web assets (very important for serving Chart.js and other vendor libs)
            StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);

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

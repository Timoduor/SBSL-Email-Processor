using System.Globalization;

using HealthChecks.UI.Client;

using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Infrastructure;
using SBSL.EmailFilesProcessor.Infrastructure.Extensions;
using SBSL.EmailFilesProcessor.Infrastructure.Messaging;

using Serilog;
using Serilog.Filters;
using Serilog.Formatting.Display;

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

            _ = builder.Services.AddTransient<EmailSender>();
            _ = builder.Services.AddSingleton<SftpFileUploadManager>();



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

            await app.RunAsync();
        }
    }
}

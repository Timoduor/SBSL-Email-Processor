using System.Diagnostics;

using Microsoft.EntityFrameworkCore;

using Npgsql;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.ViewModels;

using TickerQ.Utilities.Base;

namespace SBSL.EmailFilesProcessor.TickerJobs.System;

public class DatabaseBackupJob
{
    private readonly IServiceScopeFactory ServiceScopeFactory;

    private readonly ILogger<DatabaseBackupJob> Logger;

    public DatabaseBackupJob(IServiceScopeFactory serviceScopeFactory, ILogger<DatabaseBackupJob> logger)
    {
        ServiceScopeFactory = serviceScopeFactory;
        Logger = logger;
    }

    [TickerFunction(functionName: "DatabaseBackupExecutor", cronExpression: "0 0,12 * * *")] // run every 12 hours
    public async Task Execute()
    {
        using (IServiceScope scope = ServiceScopeFactory.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            string? connectionString = dbContext.Database.GetConnectionString();

            if (connectionString != null)
            {
                string backUpFolder = (await dbContext.Configurations.FirstOrDefaultAsync(b => b.Key == nameof(AppSetting.BackupFolder)))
                               ?.Value ??
                               @"D:\SBSLETL_DbBackup";

                if (!Directory.Exists(backUpFolder))
                {
                    _ = Directory.CreateDirectory(backUpFolder);
                }

                string pgDumpPath = (await dbContext.Configurations.FirstOrDefaultAsync(b => b.Key == nameof(AppSetting.PgBackupDllPath)))
                               ?.Value ?? @"C:\Program Files\PostgreSQL\17\bin\pg_dump.exe";

                if (!File.Exists(pgDumpPath))
                {
                    Logger.LogError(new Exception($"File does not exist {pgDumpPath}"), $" 'pg_dump.exe' not found. Ensure Path: '{pgDumpPath}' exists!");
                    return;
                }

                int deleteAfterDays = Convert.ToInt32((await dbContext.Configurations.FirstOrDefaultAsync(b => b.Key == nameof(AppSetting.DeleteFilesOlderThanInDays)))
                               ?.Value);


                string backUpDirectory = PerformDatabaseBackup(connectionString, backUpFolder, pgDumpPath);

                DeleteOldDatabaseBackupFiles(backUpDirectory, deleteAfterDays);

                Logger.LogInformation($"{nameof(DatabaseBackupJob)} job completed.");
            }
            else
            {
                Logger.LogError("Missing Database Connection string to Perform Backup");
            }
        }
    }

    private static void DeleteOldDatabaseBackupFiles(string backUpDirectory, int deleteAfterDays)
    {
        EnumerationOptions searchOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MatchCasing = MatchCasing.CaseInsensitive,
            IgnoreInaccessible = true
        };

        string[] files = Directory.GetFiles(backUpDirectory, "*.*", searchOptions);
        _ = files.Length;

        foreach (string file in files)
        {
            FileInfo props = new FileInfo(file);

            if (props.LastWriteTime < DateTime.UtcNow.AddDays(-deleteAfterDays) ||
                props.CreationTime < DateTime.UtcNow.AddDays(-deleteAfterDays))
            {
                File.Delete(file);
            }
        }
    }

    private string PerformDatabaseBackup(string connectionString, string backUpFolder, string pgDumpPaht)
    {
        string backUpDirectory = Path.Combine(backUpFolder, "SBSLETL_DB_Backup");

        _ = Directory.CreateDirectory(backUpDirectory);

        string backUpFile = Path.Combine(backUpDirectory, $"{DateTime.UtcNow:yyyy_MM_dd_HH_mm}.sql");

        PostgresDump(connectionString, backUpFile, pgDumpPaht);

        return backUpDirectory;
    }

    private void PostgresDump(string connectionString, string backupFilePath, string pgDumpPath)
    {
        NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder(connectionString);
        string userName = builder.Username ?? throw new Exception("Missing Postgresql Username");
        string password = builder.Password ?? throw new Exception("Missing Postgresql Password");
        string dbName = builder.Database ?? throw new Exception("Missing Postgresql DB_Name");
        string host = builder.Host ?? throw new Exception("Missing Postgresql Host");
        int port = builder.Port;

        // Create the pg_dump command
        string arguments = $"-h {host} -p {port} -U {userName} -F c -b -v -f \"{backupFilePath}\" {dbName}";

        // Set the environment variable for the password
        Environment.SetEnvironmentVariable("PGPASSWORD", password);

        // Execute the command
        ProcessStartInfo processStartInfo = new ProcessStartInfo
        {
            FileName = pgDumpPath,
            Arguments = arguments,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (Process process = new Process())
        {
            process.StartInfo = processStartInfo;
            _ = process.Start();

            // Read the output (optional)
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            Console.WriteLine(output);
        }
    }
}
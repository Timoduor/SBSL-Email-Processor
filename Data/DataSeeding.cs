using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

using TickerQ.Utilities.Interfaces.Managers;
using TickerQ.Utilities.Models.Ticker;

namespace SBSL.EmailFilesProcessor.Data;

public class DataSeeding
{

    internal static async Task CreateDatabase(IServiceScopeFactory serviceScopeFactory, ILogger logger)
    {
        try
        {
            logger.LogInformation("Creating Database tables...");

            using (IServiceScope scope = serviceScopeFactory.CreateScope())
            {
                ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                //this must always be called before EnsureCreated which bypasses it
                await dbContext.Database.MigrateAsync();

                _ = await dbContext.Database.EnsureCreatedAsync();
            }

            logger.LogInformation("Database tables created");

            await AddBasicConfigurations(serviceScopeFactory, logger);

            logger.LogInformation($"Seeded initial service configurations data to database for {Program.AppName}");

            await CreateDefaultTickerJobs(serviceScopeFactory, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating database tables");
        }
    }

    private static async Task CreateDefaultTickerJobs(IServiceScopeFactory serviceScopeFactory, ILogger logger)
    {
        using (IServiceScope scope = serviceScopeFactory.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (dbContext.Configurations.Any(c => c.Key == nameof(AppSetting.TickerJobsCreated)))
            {
                logger.LogInformation("Default ticker jobs already created, skipping...");
                return;
            }

            ITimeTickerManager<TimeTicker> timeTickerManager = scope.ServiceProvider.GetRequiredService<ITimeTickerManager<TimeTicker>>();

            _ = await timeTickerManager.AddAsync(new TimeTicker
            {
                Id = new Guid("B840FE61-8969-4C79-B926-1904643ED6D3"),
                Function = "HeartbeatTimeTickerJob",
                ExecutionTime = DateTime.UtcNow.AddSeconds(10),
                Description = "Confirm background jobs startup"
            });

            //ADD CRON JOBS
            ICronTickerManager<CronTicker> cronTickerManager = scope.ServiceProvider.GetRequiredService<ICronTickerManager<CronTicker>>();

            _ = await cronTickerManager.AddAsync(new CronTicker
            {
                Id = new Guid("C9E198BA-0E1D-43BC-A260-8CA268AB1F82"),
                Expression = "* * * * *", // every minute
                Function = "HeartbeatCronTickerJob",
                Description = "Periodic heartbeat to confirm background jobs are running",
            });

            _ = await cronTickerManager.AddAsync(new CronTicker
            {
                Id = new Guid("A2A90CB4-4C4D-4F7A-B3E0-A16206D6B59F"),
                Expression = "0 0,12 * * *", // every minute
                Function = "DatabaseBackupExecutor",
                Description = "Periodic database backup job"
            });

            _ = await cronTickerManager.AddAsync(new CronTicker
            {
                Id = new Guid("5941D38F-60FF-4345-A336-872AF708C5CE"),
                Expression = "0 */4 * * *", // every minute
                Function = "LogsCleanupExecutor",
                Description = "Periodic logs clean up job"
            });

            _ = await cronTickerManager.AddAsync(new CronTicker
            {
                Id = new Guid("97EE10B7-CED2-42A6-9A07-5A524D0E0EAB"),
                Expression = "0 0,12 * * *", // every minute
                Function = "FileArchiveExecutor",
                Description = "Periodic logs clean up job"
            });

            _ = await cronTickerManager.AddAsync(new CronTicker
            {
                Id = new Guid("B91D7473-7B5F-45F3-8BE2-88BB6D55645E"),
                Expression = "*/10 * * * *", // every minute
                Function = "EmailProcessorExecutor",
                Description = "Periodic logs clean up job"
            });

            _ = await dbContext.Configurations.AddAsync(new Configuration
            {
                ConfigType = ConfigType.AppSetting,
                Key = nameof(AppSetting.TickerJobsCreated),
                ValueType = ConfigValueType.Bool,
                Value = bool.TrueString,
                Description = "Indicates if the default ticker jobs have been created to avoid recreation errors"
            });

            _ = await dbContext.SaveChangesAsync();
        }
    }

   /* private static async Task AddBasicConfigurations(IServiceScopeFactory serviceScopeFactory, ILogger logger)
    {
        logger.LogInformation("Adding basic configurations...");

        using (IServiceScope scope = serviceScopeFactory.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();


            List<Configuration> configurations = new List<Configuration>();

            configurations.AddRange(GetSftpConfiguration());
            configurations.AddRange(GetSettingConfigurations());
            configurations.AddRange(GetSmtpConfiguration());

            //add missing or newly added configurations
            foreach (Configuration config in configurations)
            {
                if (!dbContext.Configurations.Any(c => c.Key == config.Key))
                {
                    _ = dbContext.Configurations.Add(config);
                }
            }

            _ = await dbContext.SaveChangesAsync();
        }
    } */

    private static List<Configuration> GetSftpConfiguration()
    {
        return new List<Configuration>
            {
                new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.Host),
                        Value = "192.168.100.32",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.Username),
                        Value = "tester",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.ConnectionType),
                        Value = ((int)SftpConnectionType.Password).ToString(),
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.Password),
                        Value = "password",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.Port),
                        Value = "22",
                        ValueType = ConfigValueType.Integer
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.UseUnicode),
                        Value = "False",
                        ValueType = ConfigValueType.Bool
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.LocalSftpRootPath),
                        Value = @"D:\Recon_Files\Files\PROD",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Sftp,
                        Key = nameof(SftpConfiguration.RemoteSftpRootPath),
                        Value = @"Recon_Files\",
                        ValueType = ConfigValueType.String
                    },
            };
    }

    private static List<Configuration> GetSettingConfigurations()
    {
        return new List<Configuration>
            {
                new Configuration
                    {
                        ConfigType = ConfigType.AppSetting,
                        Key = nameof(AppSetting.PgBackupDllPath),
                        Value = @"C:\Program Files\PostgreSQL\17\bin\pg_dump.exe",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.AppSetting,
                        Key = nameof(AppSetting.BackupFolder),
                        Value = @"C:\Archives",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.AppSetting,
                        Key = nameof(AppSetting.ArchiveAgeInDays),
                        Value = "30",
                        ValueType = ConfigValueType.Integer
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.AppSetting,
                        Key = nameof(AppSetting.DeleteFilesOlderThanInDays),
                        Value = "180",
                        ValueType = ConfigValueType.Integer
                    },
            };
    }

   /* private static List<Configuration> GetSmtpConfiguration()
    {
        return new List<Configuration>
            {
                new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.SmtpServer),
                        Value = "127.0.0.1",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.Port),
                        Value = "25",
                        ValueType = ConfigValueType.Integer
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.UserName),
                        Value = "smtpLoginName",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.Password),
                        Value = "smtpPassword",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.DefaultRecipients),
                        Value = "admin@sbsl.co.ke",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.EmailAddress),
                        Value = "email@aar.co.ke",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.Name),
                        Value = "OrgEmailName",
                        ValueType = ConfigValueType.String
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.UseDefaultCredentials),
                        Value = "False",
                        ValueType = ConfigValueType.Bool
                    },
                    new Configuration
                    {
                        ConfigType = ConfigType.Smtp,
                        Key = nameof(SmtpConfigModel.UseSsl),
                        Value = "False",
                        ValueType = ConfigValueType.Bool
                    }
            };
    }*/

    private static List<Configuration> GetImapConfiguration()
    {
        return new List<Configuration>
    {
        new Configuration
        {
            ConfigType = ConfigType.Imap,
            Key = "ImapHost",
            Value = "outlook.office365.com", // IMAP server for Office365
            ValueType = ConfigValueType.String
        },
        new Configuration
        {
            ConfigType = ConfigType.Imap,
            Key = "ImapPort",
            Value = "993",
            ValueType = ConfigValueType.Integer
        },
        new Configuration
        {
            ConfigType = ConfigType.Imap,
            Key = "ImapEmailUser",
            Value = "provider-statements@aar.co.ke",
            ValueType = ConfigValueType.String
        },
        new Configuration
        {
            ConfigType = ConfigType.Imap,
            Key = "ImapEmailPass",
            Value = "Kenya@2021!",
            ValueType = ConfigValueType.String
        },

        new Configuration
        {
           ConfigType = ConfigType.Imap,
           Key = "ImapConnectionType",
           Value = "Imap", // or "Graph" if you use Microsoft Graph
           ValueType = ConfigValueType.String
         },
    };
    }

    private static List<Configuration> GetSmtpConfiguration()
    {
        return new List<Configuration>
    {
        new Configuration
        {
            ConfigType = ConfigType.Smtp,
            Key = "SmtpHost",
            Value = "smtp.office365.com",
            ValueType = ConfigValueType.String
        },
        new Configuration
        {
            ConfigType = ConfigType.Smtp,
            Key = "SmtpPort",
            Value = "587",
            ValueType = ConfigValueType.Integer
        },
        new Configuration
        {
            ConfigType = ConfigType.Smtp,
            Key = "SmtpEmailUser",
            Value = "provider-statements@aar.co.ke",
            ValueType = ConfigValueType.String
        },
        new Configuration
        {
            ConfigType = ConfigType.Smtp,
            Key = "SmtpEmailPass",
            Value = "Kenya@2021!",
            ValueType = ConfigValueType.String
        }
    };
    }

    // Update AddBasicConfigurations to include IMAP configs
    private static async Task AddBasicConfigurations(IServiceScopeFactory serviceScopeFactory, ILogger logger)
    {
        logger.LogInformation("Adding basic configurations...");

        using (IServiceScope scope = serviceScopeFactory.CreateScope())
        {
            ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            List<Configuration> configurations = new List<Configuration>();

            configurations.AddRange(GetSftpConfiguration());
            configurations.AddRange(GetSettingConfigurations());
            configurations.AddRange(GetSmtpConfiguration());
            configurations.AddRange(GetImapConfiguration()); // <-- Add this line

            //add missing or newly added configurations
            foreach (Configuration config in configurations)
            {
                if (!dbContext.Configurations.Any(c => c.Key == config.Key))
                {
                    _ = dbContext.Configurations.Add(config);
                }
            }

            _ = await dbContext.SaveChangesAsync();
        }
    }


}
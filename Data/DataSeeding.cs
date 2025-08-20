using Microsoft.EntityFrameworkCore;

using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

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
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating database tables");
        }
    }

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

    private static List<Configuration> GetSmtpConfiguration()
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
    }

}
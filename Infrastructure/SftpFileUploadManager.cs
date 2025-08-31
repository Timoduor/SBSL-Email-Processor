using System.Text;

using Renci.SshNet;

using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using SBSL.EmailFilesProcessor.Infrastructure.Helpers;

namespace SBSL.EmailFilesProcessor.Infrastructure
{
    /// <summary>
    /// Upload files to SFTP server
    /// Archive old files
    /// </summary>
    public class SftpFileUploadManager
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<SftpFileUploadManager> _logger;
        private SftpConfiguration SftpConfiguration = default!;

        public SftpFileUploadManager(IServiceScopeFactory serviceScopeFactory, ILogger<SftpFileUploadManager> logger)
        {
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
        }

        public async Task UploadLatestFiles(CancellationToken cancellationToken = default)
        {
            using (IServiceScope scope = _serviceScopeFactory.CreateScope())
            {
                ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                SftpConfiguration = GetSftpConfiguration(dbContext);

                string[] filesToUpload = GetFilesToUpload(dbContext);

                List<string> filesToSave = new List<string>();

                Renci.SshNet.ConnectionInfo? connectionInfo = null;

                switch (SftpConfiguration.ConnectionType)
                {
                    case SftpConnectionType.Password:
                        {
                            connectionInfo = new Renci.SshNet.ConnectionInfo(SftpConfiguration.Host, SftpConfiguration.Port, SftpConfiguration.Username,
                                new PasswordAuthenticationMethod(SftpConfiguration.Username, SftpConfiguration.Password));

                            break;
                        }

                    case SftpConnectionType.KeyFiles:
                        {
                            PrivateKeyFile[] keyFiles = Directory.GetFiles(SftpConfiguration.KeyFilesPath).Select(f => new PrivateKeyFile(f)).ToArray();

                            connectionInfo = new Renci.SshNet.ConnectionInfo(SftpConfiguration.Host, SftpConfiguration.Port, SftpConfiguration.Username,
                                new PrivateKeyAuthenticationMethod(SftpConfiguration.Username, keyFiles));

                            break;
                        }
                    default:
                        {
                            connectionInfo = new Renci.SshNet.ConnectionInfo(SftpConfiguration.Host, SftpConfiguration.Port, SftpConfiguration.Username,
                                new NoneAuthenticationMethod(SftpConfiguration.Username));

                            break;
                        }
                }

                connectionInfo.Timeout = TimeSpan.FromSeconds(30);
                connectionInfo.Encoding = SftpConfiguration.UseUnicode ? Encoding.Unicode : Encoding.UTF8;

                using (SftpClient client = new SftpClient(connectionInfo))
                {
                    await client.ConnectAsync(cancellationToken);

                    int count = 0;
                    int total = filesToUpload.Length;

                    foreach (string file in filesToUpload)
                    {
                        try
                        {
                            string fileName = Path.GetFileName(file);

                            string remotePath = Path.Combine(SftpConfiguration.RemoteSftpRootPath, fileName);

                            if (SftpUploadHelpers.UploadFile(file, remotePath, client, _logger))
                            {
                                filesToSave.Add(file);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error uploading file: {file} to SFTP server");
                        }

                        count++;
                    }

                    client.Disconnect();

                    await SaveUploadedFiles(filesToSave, dbContext, cancellationToken);

                    _logger.LogInformation($"Finished uploading {filesToSave.Count} of {filesToUpload.Length} files to SFTP server");
                }
            }
        }

        private string[] GetHashesToUpload(ApplicationDbContext dbContext)
        {
            return dbContext.EmailFiles.Where(f => f.FileIsValid).Select(f => f.Md5.ToLower()).ToArray();
        }

        private string[] GetFilesToUpload(ApplicationDbContext dbContext)
        {
            string[] fileHashes = GetHashesToUpload(dbContext);

            string[] filesInLocalRootDirectory = Directory.GetFiles(SftpConfiguration.LocalSftpRootPath, "*.*",
                                        new EnumerationOptions()
                                        {
                                            MatchCasing = MatchCasing.CaseInsensitive,
                                            RecurseSubdirectories = true
                                        });

            return filesInLocalRootDirectory.Where(f => fileHashes.Contains(FileHelpers.GetMd5FileHash(f).ToLower())).ToArray();
        }

        private SftpConfiguration GetSftpConfiguration(ApplicationDbContext dbContext)
        {
            IQueryable<Configuration> configs = dbContext.Configurations.Where(c => c.ConfigType == ConfigType.Sftp);

            //this needs to be seeded
            SftpConfiguration sftpConfiguration = new SftpConfiguration()
            {
                Host = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Host))?.Value ?? throw new Exception("SFTP HOST Configuration cannot be null!"),
                Port = int.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Port))?.Value ?? throw new Exception("SFTP PORT Configuration cannot be null!")),
                Username = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Username))?.Value ?? throw new Exception("SFTP USERNAME Configuration cannot be null!"),
                ConnectionType = (SftpConnectionType)Enum.Parse(typeof(SftpConnectionType), configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.ConnectionType))?.Value ?? "1"),
                Password = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Password))?.Value ?? string.Empty,
                KeyFilesPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.KeyFilesPath))?.Value ?? string.Empty,
                LocalSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.LocalSftpRootPath))?.Value ?? throw new Exception("Local SFTP Root Files Path must be specified!"),
                RemoteSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.RemoteSftpRootPath))?.Value ?? "/", //this is a relative path
                UseUnicode = bool.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.UseUnicode))?.Value ?? "0")
            };

            if (string.IsNullOrEmpty(sftpConfiguration.Password) && string.IsNullOrEmpty(sftpConfiguration.KeyFilesPath) && sftpConfiguration.ConnectionType != SftpConnectionType.None)
            {
                throw new Exception("Either Password or KeyFilesPath must be specified to be used for authentication");
            }

            return sftpConfiguration;
        }

        private async Task SaveUploadedFiles(List<string> filePaths, ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
        {
            foreach (string filePath in filePaths)
            {

                string md5 = FileHelpers.GetMd5FileHash(filePath);

                EmailFile? fileToUpdate = dbContext.EmailFiles.FirstOrDefault(f => f.Md5.ToLower() == md5.ToLower());

                if (fileToUpdate != null)
                {
                    fileToUpdate.Uploaded = true;
                    fileToUpdate.UploadedAt = DateTime.UtcNow;
                    fileToUpdate.UpdatedAt = DateTime.UtcNow;
                }
            }

            _ = await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}

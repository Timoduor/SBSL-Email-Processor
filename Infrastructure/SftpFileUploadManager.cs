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

        public async Task UploadValidFiles(CancellationToken cancellationToken = default)
        {
            using (var scope = _serviceScopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                SftpConfiguration = GetSftpConfiguration(dbContext);

                _logger.LogInformation("LocalSftpRootPath: {Path}", SftpConfiguration.LocalSftpRootPath);

                string[] filesToUpload = GetFilesToUpload(dbContext);
                List<string> filesToSave = new List<string>();

                var connectionInfo = new Renci.SshNet.ConnectionInfo(
                    SftpConfiguration.Host,
                    SftpConfiguration.Port,
                    SftpConfiguration.Username,
                    new PasswordAuthenticationMethod(SftpConfiguration.Username, SftpConfiguration.Password)
                );

                using (var sftp = new SftpClient(connectionInfo))
                {
                    try
                    {
                        sftp.Connect();
                        _logger.LogInformation("Connected to SFTP server {Host}:{Port}", SftpConfiguration.Host, SftpConfiguration.Port);

                        foreach (string file in filesToUpload)
                        {
                            try
                            {
                                string fileName = Path.GetFileName(file);

                                // Ensure "Validated" root folder exists remotely
                                string remoteValidatedRoot = $"{SftpConfiguration.RemoteSftpRootPath.TrimEnd('/')}/Validated";
                                CreateRemoteDirectoryRecursive(sftp, remoteValidatedRoot);

                                // Final remote path with file name
                                string remotePath = $"{remoteValidatedRoot}/{fileName}";

                                using (var fs = new FileStream(file, FileMode.Open))
                                {
                                    sftp.UploadFile(fs, remotePath, true);
                                }

                                filesToSave.Add(file);
                               // _logger.LogInformation("Uploaded file [{File}] to [{Remote}] successfully!", file, remotePath);
                            }
                            catch (Exception ex)
                            {
                              //  _logger.LogError(ex, "Error uploading file: {File}", file);
                            }
                        }

                        sftp.Disconnect();
                    }
                    catch (Exception ex)
                    {
                      //  _logger.LogError(ex, "Error connecting or uploading to SFTP server.");
                    }
                }

                await SaveUploadedFiles(filesToSave, dbContext, cancellationToken);
                _logger.LogInformation("Finished uploading {Uploaded}/{Total} files to SFTP server", filesToSave.Count, filesToUpload.Length);
            }
        }

        // Recursively create remote directories if missing
        private void CreateRemoteDirectoryRecursive(SftpClient sftp, string path)
        {
            var parts = path.Trim('/').Split('/');
            string current = "";

            foreach (var part in parts)
            {
                current += "/" + part;
                if (!sftp.Exists(current))
                {
                    sftp.CreateDirectory(current);
                    _logger.LogInformation("Created remote directory: {Dir}", current);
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

            return filesInLocalRootDirectory
                .Where(f => fileHashes.Contains(FileHelpers.GetMd5FileHash(f).ToLower()))
                .ToArray();
        }

        private SftpConfiguration GetSftpConfiguration(ApplicationDbContext dbContext)
        {
            IQueryable<Configuration> configs = dbContext.Configurations.Where(c => c.ConfigType == ConfigType.Sftp);

            SftpConfiguration sftpConfiguration = new SftpConfiguration()
            {
                Host = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Host))?.Value
                    ?? throw new Exception("SFTP HOST Configuration cannot be null!"),
                Port = int.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Port))?.Value
                    ?? throw new Exception("SFTP PORT Configuration cannot be null!")),
                Username = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Username))?.Value
                    ?? throw new Exception("SFTP USERNAME Configuration cannot be null!"),
                ConnectionType = (SftpConnectionType)Enum.Parse(typeof(SftpConnectionType),
                    configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.ConnectionType))?.Value ?? "1"),
                Password = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Password))?.Value ?? string.Empty,
                KeyFilesPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.KeyFilesPath))?.Value ?? string.Empty,
                LocalSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.LocalSftpRootPath))?.Value
                    ?? throw new Exception("Local SFTP Root Files Path must be specified!"),
                RemoteSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.RemoteSftpRootPath))?.Value ?? "/",
                UseUnicode = bool.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.UseUnicode))?.Value ?? "0")
            };

            if (string.IsNullOrEmpty(sftpConfiguration.Password)
                && string.IsNullOrEmpty(sftpConfiguration.KeyFilesPath)
                && sftpConfiguration.ConnectionType != SftpConnectionType.None)
            {
                throw new Exception("Either Password or KeyFilesPath must be specified to be used for authentication");
            }

            // ✅ Ensure "Validated" subfolder exists under LocalSftpRootPath
            string validatedPath = Path.Combine(sftpConfiguration.LocalSftpRootPath, "Validated");
            if (!Directory.Exists(validatedPath))
            {
                Directory.CreateDirectory(validatedPath);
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

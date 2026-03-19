using Microsoft.Extensions.Options;
using Renci.SshNet;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using SBSL.EmailFilesProcessor.Infrastructure.Configuration;
using SBSL.EmailFilesProcessor.Infrastructure.Helpers;

using System.Text;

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
        private readonly FilePathSettings _filePathSettings;
        private SftpConfiguration SftpConfiguration = default!;

        public SftpFileUploadManager(IServiceScopeFactory serviceScopeFactory,
                                     ILogger<SftpFileUploadManager> logger,
                                      IOptions<FilePathSettings> filePathOptions)
        {
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
            _filePathSettings = filePathOptions.Value;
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
                                string original = Path.GetFileName(file);
                                string prefix = SftpConfiguration.UploadPrefix ?? "Provider-Statement. ";
                                string fileName = $"{prefix}{original}";


                                // Ensure "Validated" root folder exists remotely
                                string remoteValidatedRoot = $"{SftpConfiguration.RemoteSftpRootPath.TrimEnd('/')}/Validated";
                                CreateRemoteDirectoryRecursive(sftp, remoteValidatedRoot);

                                // Final remote path with file name
                                string remotePath = $"{remoteValidatedRoot}/{fileName}";

                                using (var fs = new FileStream(file, FileMode.Open))
                                {
                                    sftp.UploadFile(fs, remotePath, true);
                                    filesToSave.Add(file); // only if upload succeeds
                                    _logger.LogInformation("✅ Uploaded {File} to {Remote}", fileName, remotePath);
                                }

                                 _logger.LogInformation("Uploaded file [{File}] to [{Remote}] successfully!", file, remotePath);
                            }
                            catch (Exception ex)
                            {
                                 _logger.LogError(ex, "Error uploading file: {File}", file);
                            }
                        }

                        sftp.Disconnect();
                    }
                    catch (Exception ex)
                    {
                         _logger.LogError(ex, "Error connecting or uploading to SFTP server.");
                    }
                }

                await SaveUploadedFiles(filesToSave, dbContext, cancellationToken);
                _logger.LogInformation("Finished uploading {Uploaded}/{Total} files to SFTP server", filesToSave.Count, filesToUpload.Length);
            }
        }

        // Recursively create remote directories if missing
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

        /// <summary>
        /// Resolve the validated path (absolute), ensuring it exists
        /// </summary>
        private string GetValidatedPath()
        {
            string validatedPath = SftpConfiguration.ValidatedPath
                ?? throw new Exception("ValidatedPath not resolved in configuration!");

            if (!Directory.Exists(validatedPath))
            {
                Directory.CreateDirectory(validatedPath);
                _logger.LogInformation("📂 Created missing validated folder: {Path}", validatedPath);
            }

            return validatedPath;
        }



        private string[] GetHashesToUpload(ApplicationDbContext dbContext)
        {
            return dbContext.EmailFiles.Where(f => f.FileIsValid).Select(f => f.Md5.ToLower()).ToArray();
        }

        private string[] GetFilesToUpload(ApplicationDbContext dbContext)
        {
            string[] fileHashes = GetHashesToUpload(dbContext);
            string validatedPath = GetValidatedPath();

            string[] filesInValidatedDirectory = Directory.GetFiles(validatedPath, "*.*", new EnumerationOptions()
            {
                MatchCasing = MatchCasing.CaseInsensitive,
                RecurseSubdirectories = false
            });

            return filesInValidatedDirectory
                .Where(f => fileHashes.Contains(FileHelpers.GetMd5FileHash(f).ToLower()))
                .ToArray();
        }


        private SftpConfiguration GetSftpConfiguration(ApplicationDbContext dbContext)
        {
            IQueryable<SBSL.EmailFilesProcessor.Data.Models.Configuration> configs =
                dbContext.Configurations.Where(c => c.ConfigType == ConfigType.Sftp);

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

            // Authentication guard
            if (string.IsNullOrEmpty(sftpConfiguration.Password)
                && string.IsNullOrEmpty(sftpConfiguration.KeyFilesPath)
                && sftpConfiguration.ConnectionType != SftpConnectionType.None)
            {
                throw new Exception("Either Password or KeyFilesPath must be specified to be used for authentication");
            }

            // Validate LocalSftpRootPath
            if (string.IsNullOrWhiteSpace(sftpConfiguration.LocalSftpRootPath))
            {
                throw new Exception("Local SFTP Root Files Path must be specified in configuration!");
            }

            // app root (where the exe runs from — published folder or bin\Debug)
            var appRoot = AppContext.BaseDirectory;

            // Make LocalSftpRootPath absolute if relative
            if (!Path.IsPathRooted(sftpConfiguration.LocalSftpRootPath))
            {
                sftpConfiguration.LocalSftpRootPath =
                    Path.GetFullPath(Path.Combine(appRoot, sftpConfiguration.LocalSftpRootPath));
            }

            // Get logical folder names from FilePathSettings (fallbacks)
            string attachmentsRootName = string.IsNullOrWhiteSpace(_filePathSettings.AttachmentsRoot)
                ? "attachments"
                : _filePathSettings.AttachmentsRoot.Trim(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            string validatedFolderName = string.IsNullOrWhiteSpace(_filePathSettings.ValidatedPath)
                ? "validated"
                : _filePathSettings.ValidatedPath.Trim(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            // Prevent duplication when LocalSftpRootPath already points to the attachments folder
            string localRootLeaf = Path.GetFileName(sftpConfiguration.LocalSftpRootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) ?? "";
            string attachmentsPath;
            if (string.Equals(localRootLeaf, attachmentsRootName, StringComparison.OrdinalIgnoreCase))
            {
                attachmentsPath = sftpConfiguration.LocalSftpRootPath; // already points to attachments
            }
            else
            {
                attachmentsPath = Path.Combine(sftpConfiguration.LocalSftpRootPath, attachmentsRootName);
            }

            // Validated must live under attachments
            string validatedPath = Path.Combine(attachmentsPath, validatedFolderName);

            // Ensure both exist
            foreach (var path in new[] { attachmentsPath, validatedPath })
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                    _logger.LogInformation("📂 Created missing folder: {Path}", path);
                }
            }

            // Save absolute resolved paths into SftpConfiguration
            sftpConfiguration.AttachmentsPath = Path.GetFullPath(attachmentsPath);
            sftpConfiguration.ValidatedPath = Path.GetFullPath(validatedPath);

            // Optional: log them clearly
            _logger.LogInformation("Resolved AttachmentsPath: {Path}", sftpConfiguration.AttachmentsPath);
            _logger.LogInformation("Resolved ValidatedPath: {Path}", sftpConfiguration.ValidatedPath);

            return sftpConfiguration;
        }




        private async Task SaveUploadedFiles(List<string> filePaths, ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
        {
            foreach (string filePath in filePaths)
            {
                string md5 = FileHelpers.GetMd5FileHash(filePath).ToLower();

                var fileToUpdate = dbContext.EmailFiles.FirstOrDefault(f => f.Md5.ToLower() == md5);

                if (fileToUpdate != null)
                {
                    fileToUpdate.Uploaded = true;
                    fileToUpdate.UploadedAt = DateTime.UtcNow;
                    fileToUpdate.UpdatedAt = DateTime.UtcNow;

                    _logger.LogInformation("✅ Marked {File} as uploaded in DB", fileToUpdate.FileName ?? Path.GetFileName(filePath));
                }
                else
                {
                    _logger.LogWarning("⚠️ No DB record found for uploaded file {File}", Path.GetFileName(filePath));
                }
            }

            int affected = await dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("💾 Saved {Count} DB changes after upload", affected);
        }



    }
}

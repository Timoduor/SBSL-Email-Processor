using Renci.SshNet;
using SBSL.EmailFilesProcessor.Data;
using SBSL.EmailFilesProcessor.Data.Enums;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Infrastructure.Helpers
{
    public static class SftpUploadHelpers
    {
        private static readonly object _locker = new object();

        /// <summary>
        /// Uploads a local file to a remote path on SFTP server using SSH.NET
        /// </summary>
        public static bool UploadFile(string localFilePath, string remoteFilePath, SftpClient client, ILogger logger)
        {
            lock (_locker)
            {
                try
                {
                    string directoryPath = Path.GetDirectoryName(remoteFilePath) ?? "/";
                    CreateAllDirectories(client, directoryPath);

                    using (FileStream fileStream = File.OpenRead(localFilePath))
                    {
                        client.UploadFile(fileStream, remoteFilePath, true);
                    }

                    logger.LogInformation($"Uploaded file [{localFilePath}] to [{remoteFilePath}] successfully!");
                    return true;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Failed uploading file [{localFilePath}] to [{remoteFilePath}]");
                    return false;
                }
            }
        }

        /// <summary>
        /// Reads SFTP configuration from the database
        /// </summary>
        public static SftpConfiguration GetSftpConfiguration(ApplicationDbContext dbContext)
        {
            var configs = dbContext.Configurations.Where(c => c.ConfigType == ConfigType.Sftp);

            var sftpConfiguration = new SftpConfiguration
            {
                Host = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Host))?.Value
                       ?? throw new Exception("SFTP HOST Configuration cannot be null!"),
                Port = int.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Port))?.Value
                                 ?? throw new Exception("SFTP PORT Configuration cannot be null!")),
                Username = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Username))?.Value
                           ?? throw new Exception("SFTP USERNAME Configuration cannot be null!"),
                Password = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.Password))?.Value ?? string.Empty,
                KeyFilesPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.KeyFilesPath))?.Value ?? string.Empty,
                LocalSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.LocalSftpRootPath))?.Value
                                    ?? throw new Exception("Local SFTP Root Files Path must be specified!"),
                RemoteSftpRootPath = configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.RemoteSftpRootPath))?.Value ?? "/",
                UseUnicode = bool.Parse(configs.FirstOrDefault(c => c.Key == nameof(SftpConfiguration.UseUnicode))?.Value ?? "0")
            };

            if (string.IsNullOrEmpty(sftpConfiguration.Password) && string.IsNullOrEmpty(sftpConfiguration.KeyFilesPath))
                throw new Exception("Either Password or KeyFilesPath must be specified for authentication");

            return sftpConfiguration;
        }

        /// <summary>
        /// Ensures that all directories in the given path exist on the SFTP server
        /// </summary>
        public static void CreateAllDirectories(SftpClient client, string path)
        {
            client.ChangeDirectory("/");

            path = path.Replace("\\", "/");
            foreach (string dir in path.Split('/'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;

                if (!client.Exists(dir))
                    client.CreateDirectory(dir);

                client.ChangeDirectory(dir);
            }

            client.ChangeDirectory("/");
        }
    }
}

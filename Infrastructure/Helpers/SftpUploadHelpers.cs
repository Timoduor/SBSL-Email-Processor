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

        public static bool UploadFile(string localFilePath, string remoteFilePath, SftpClient client, ILogger<SftpFileUploadManager> logger)
        {
            lock (_locker)
            {
                try
                {
                    string directoryPath = Path.GetDirectoryName(remoteFilePath) ?? "/";

                    CreateAllDirectories(client, directoryPath);

                    using (FileStream s = File.OpenRead(localFilePath))
                    {
                        client.UploadFile(s, remoteFilePath, true);
                    }

                    logger.LogInformation($"Uploaded file [{localFilePath}] to [{remoteFilePath}] Successfully!");

                    return true;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, $"Failed in uploading file [{localFilePath}] to [{remoteFilePath}]");
                }
            }

            return false;
        }

        public static SftpConfiguration GetSftpConfiguration(ApplicationDbContext dbContext)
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

        private static void CreateAllDirectories(SftpClient client, string path)
        {
            client.ChangeDirectory("/");

            // Consistent forward slashes
            path = path.Replace(@"\", "/");

            foreach (string dir in path.Split('/'))
            {
                // Ignoring leading/ending/multiple slashes
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    if (!client.Exists(dir))
                    {
                        client.CreateDirectory(dir);
                    }

                    client.ChangeDirectory(dir);
                }
            }

            // Going back to default directory
            client.ChangeDirectory("/");
        }


    }
}

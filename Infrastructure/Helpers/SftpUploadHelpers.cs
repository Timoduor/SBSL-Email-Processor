using Renci.SshNet;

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
                        client.CreateDirectory(dir);

                    client.ChangeDirectory(dir);
                }
            }

            // Going back to default directory
            client.ChangeDirectory("/");
        }
    }
}

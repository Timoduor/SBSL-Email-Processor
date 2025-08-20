using System.Security.Cryptography;

namespace SBSL.EmailFilesProcessor.Infrastructure.Helpers
{
    public static class FileHelpers
    {
        public static string GetMd5FileHash(string filePath)
        {
            using (MD5 md5 = MD5.Create())
            {
                using (FileStream stream = File.OpenRead(filePath))
                {
                    byte[] hash = md5.ComputeHash(stream);

                    stream.Close();

                    return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                }
            }
        }

        public static bool ArchiveOldFile(string filePath, string archivePath)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }

            FileInfo fileInfo = new FileInfo(filePath);

            if (!Directory.Exists(archivePath))
            {
                _ = Directory.CreateDirectory(archivePath);
            }

            string archiveFilePath = Path.Combine(archivePath, fileInfo.Name);

            if (File.Exists(archiveFilePath))
            {
                File.Delete(archiveFilePath);
            }

            File.Move(filePath, archiveFilePath);

            return true;
        }

        public static bool IsFileExtensionValid(this IFormFile FormFile, string[] permittedExtensions)
        {
            string ext = Path.GetExtension(FormFile.FileName).ToLowerInvariant();

            if (string.IsNullOrEmpty(ext) || !permittedExtensions.Contains(ext))
            {
                return false;
            }

            return true;
        }

    }


}

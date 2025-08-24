namespace SBSL.EmailFilesProcessor.Infrastructure.Extensions
{
    public static class FileHelperExtensions
    {
        public static byte[] ReadAllBytes2(this string filePath, FileAccess fileAccess = FileAccess.Read,
            FileShare shareMode = FileShare.ReadWrite)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Open, fileAccess, shareMode))
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    fs.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
    }
}

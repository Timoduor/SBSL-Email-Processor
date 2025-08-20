using SBSL.EmailFilesProcessor.Data.Enums;

namespace SBSL.EmailFilesProcessor.Data.ViewModels
{
    public class SftpConfiguration
    {
        public string Host { get; set; }

        public int Port { get; set; }

        public string Username { get; set; }

        public SftpConnectionType ConnectionType { get; set; }

        public string Password { get; set; }

        public string KeyFilesPath { get; set; }

        public string LocalSftpRootPath { get; set; }

        public string RemoteSftpRootPath { get; set; }

        public bool UseUnicode { get; set; }
    }
}

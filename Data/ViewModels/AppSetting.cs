namespace SBSL.EmailFilesProcessor.Data.ViewModels
{
    public class AppSetting
    {
        public string? PgBackupDllPath { get; set; }

        public string? BackupFolder { get; set; }

        public int ArchiveAgeInDays { get; set; }

        public int DeleteFilesOlderThanInDays { get; set; }

        public bool QuartzTablesCreated { get; set; }
    }
}

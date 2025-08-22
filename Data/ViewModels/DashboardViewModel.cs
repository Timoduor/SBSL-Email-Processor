using System.Collections.Generic;

namespace SBSL.EmailFilesProcessor.Data.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalFiles { get; set; }
        public int ValidatedFiles { get; set; }
        public int FailedFiles { get; set; }
        public int UploadedFiles { get; set; }

        public List<ChartData> FilesPerDay { get; set; } = new();
    }

    public class ChartData
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using SBSL.EmailFilesProcessor.Infrastructure.Extensions;

using X.PagedList;

namespace SBSL.EmailFilesProcessor.Pages.Logs
{
    public class LogFilesModel : PageModel
    {
        private readonly string _logsFolder;
        private readonly ILogger<LogFilesModel> _logger;

        public LogFilesModel(ILogger<LogFilesModel> logger)
        {
            _logsFolder = StartupExtensions.GetLoggingFilesPath();

            _logger = logger;
        }

        public StaticPagedList<FileInfo> Files { get; set; } = default!;

        public void OnGet(int pageNumber = 1)
        {
            try
            {
                int itemsPerPage = 10;

                IEnumerable<FileInfo> latestFiles = GetLogFiles(pageNumber, itemsPerPage, out int count);


                IOrderedEnumerable<FileInfo> fileInfos = latestFiles.OrderByDescending(f => f.LastWriteTime) ??
                                new List<FileInfo>().OrderByDescending(f => f.LastWriteTime);

                Files = new StaticPagedList<FileInfo>(fileInfos, pageNumber, itemsPerPage, count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
            }
        }

        public IActionResult OnGetDownloadLogFile(string filename)
        {
            try
            {
                IEnumerable<FileInfo> files = Directory.GetFiles(_logsFolder).Select(f => new FileInfo(f));

                FileInfo? file = files.FirstOrDefault(f => f.Name == filename);

                if (file != null)
                {
                    byte[] bytes = file.FullName.ReadAllBytes2();
                    return File(bytes, "text/plain", filename);
                }
                else
                {
                    return RedirectToPage("OnGet");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                return RedirectToPage("OnGet");
            }
        }

        private IEnumerable<FileInfo> GetLogFiles(int page, int itemsPerPage, out int totalCount)
        {
            IEnumerable<FileInfo> files = Directory.GetFiles(_logsFolder).Select(f => new FileInfo(f));

            IEnumerable<FileInfo> latestFiles = files
                .OrderByDescending(f => f.LastWriteTime).Skip(itemsPerPage * (page - 1)).Take(itemsPerPage);

            totalCount = files.Count();

            return latestFiles;
        }


    }
}

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IJobFilesManager
{
    string GetOutputFolder(Guid jobId);
}
using SBSL.EmailFilesProcessor.Data.Models;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IValidationManager
{
    Task<bool> Validate(EmailFile attachment);
}